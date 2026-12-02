using DirectoryUser = Common.Models.User.User;
using Front.Models.Cmdb.ItSystem;
using Common.Models.Rule;
using Front.Models.Cmdb.Rule;
using IpModel = Common.Models.Ip.Ip;
using Common.Models.Hardware;
using Common.Models.Shd;
using Common;
using Common.Interfaces.Models;
using Common.Models.Sys;
using Front.Models;
using DbTicket = Common.Models.Ticket.Ticket;
using Front.Models.Cmdb.Ip;
using Front.UniversalTables.Services;
using Front.UniversalTables.Models;
using System.Collections;
using System.Collections.Concurrent;
using static Front.Services.EventHubService;

namespace Front.Services;

public partial class WebDataService : IDisposable, ITableFieldSettings
{
    public readonly BackService Back;

    public readonly EventHubService EventHub;

    public readonly MetaDataService Meta;

    public readonly UserService User;
    private readonly ILogger<WebDataService>? _logger;

    public WebDataService(IServiceProvider provider, EventHubService eventHub, MetaDataService meta, UserService user)
    {
        using var scope = provider.CreateScope();
        Back = scope.ServiceProvider.GetRequiredService<BackService>();
        EventHub = eventHub;
        Meta = meta;
        User = user;
        _logger = provider.GetService<ILogger<WebDataService>>();
    }

    private readonly ConcurrentQueue<(CatalogCache Setting, Guid SessionId, Guid UserId, Operation Operation, Dictionary<string, string[]> Ids, Guid? ActionId)> _queue = [];

    internal event Action<Guid, Guid, Guid, TableKey, Operation>? CatalogActionApplied;
    internal sealed record CatalogChange(string Type, Guid UserId, Operation Operation, Guid? ActionId, IReadOnlyList<IModel> Rows);
    internal event Func<CatalogChange, Task>? CatalogRowsChanged;
    internal void RefreshCatalogAction(IEnumerable<TableKey> rows, Guid actionId, Guid sessionId, Guid userId, Operation operation)
    {
        foreach (var group in rows.GroupBy(row => row.ObjectType))
            _queue.Enqueue((_data[group.Key], sessionId, userId, operation, group.ToDictionary(row => row.Id.ToString(), _ => Array.Empty<string>()), actionId));
    }

    public delegate Task WebDataEventHandler(string type, Guid sessionId, Guid userId, Operation Operation, string? message);

    public event WebDataEventHandler? WebDataEvent;

    public async Task Start(CancellationToken ct)
    {
        InitializationData();
        foreach (var cache in _data.Values.OrderBy(cache => cache.Order))
        {
            await cache.LoadAsync(ct);
            RefreshRelations(cache.Type);
        }
        RefreshFieldSettings();
        EventHub.FrontHub += Event;

        var arguments = new QueryParameters
        {
            Select = $"new({nameof(DbTicket.MainObjectKey)},{nameof(DbTicket.Status)})",
            Size = -1,
            Where = $"new[] {{{(int)EnumTicketStatus.Project},{(int)EnumTicketStatus.Open},{(int)EnumTicketStatus.InWork}}}.Contains(int({nameof(DbTicket.Status)}))"
        };
        var tickets = (await Back.Get(DbTicket.OBJECT_TYPE, arguments, ct)).JsonDeserialize(new Result<DbTicket>()).Content;
        foreach (var ticket in tickets) ActiveTickets.TryAdd(ticket.MainObjectKey, ticket.Status);
        EventHub.TicketHub += EventTicket;
        _ = Queue(ct);
    }

    public ConcurrentDictionary<Guid, EnumTicketStatus> ActiveTickets = [];

    public delegate Task TicketEventHandler(Guid ticketId, Guid objectId, EnumTicketStatus status);

    public event TicketEventHandler? TicketEvent;

    private async Task EventTicket(Guid ticketId, Guid objectId, EnumTicketStatus status, Guid sessionId, Guid userId)
    {
        if (status is not (EnumTicketStatus.Project or EnumTicketStatus.Open or EnumTicketStatus.InWork))
        {
            ActiveTickets.TryRemove(objectId, out _);
        }
        else
        {
            ActiveTickets[objectId] = status;
        }
        if (TicketEvent is { } subscribers)
            await Task.WhenAll(subscribers.GetInvocationList().Cast<TicketEventHandler>().Select(async handler => await handler(ticketId, objectId, status)));
    }

    public IReadOnlyDictionary<string, CatalogCache> GetData() => _data;

    public Dictionary<string, string> GetPages() => _data.ToDictionary(x => x.Value.DisplayName, x => x.Value.Name);

    public (string ObjectManyName, string ObjectType) GetPage<T>() where T : IModel
    {
        var setting = GetCache(typeof(T));
        return (setting.DisplayName, setting.Name);
    }

    public (string ObjectManyName, string ObjectType) GetPage(string type)
    {
        if (!_data.TryGetValue(type, out var setting)) throw new Exception(string.Format("Тип данных '{0}' не найден.", type));
        return (setting.DisplayName, setting.Name);
    }

    public List<T> GetList<T>(CurrentUserService currentUser) where T : class, IModel
    {
        var setting = GetCache(typeof(T));
        return setting.Rows.Cast<T>().Where(row => setting.CanReadRow(row, currentUser)).ToList();
    }

    internal string? ReadableRowLabel(IModel? row, CurrentUserService user)
    {
        if (row is null || !_data.TryGetValue(row.GetObjectType(), out var cache) || !cache.CanReadRow(row, user)) return null;
        var meta = Meta.MetaData.GetValueOrDefault(cache.Name);
        if (!CatalogFieldAccess.CanReadModel(user, meta)) return null;
        bool CanRead(string field) => user.IsAccess(meta!.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read);
        if (row is Common.Models.Ip.Subnet subnet) return CanRead(nameof(subnet.Mask)) ? subnet.Mask : subnet.Id.ToString();
        if (row is IpModel ip)
        {
            if (!CanRead(nameof(ip.Address))) return ip.Id.ToString();
            var owner = IpTableConfiguration.ReadOwner(ip, this, user, name: true);
            return string.IsNullOrEmpty(owner) ? ip.Address : $"{owner} / {ip.Address}";
        }
        if (PassportLabels.For(row, (item, field) => CanReadField(item, field, user), FindCatalogRow) is { } option) return option.Label;
        if (RuleLabels.For(row, (item, field) => CanReadField(item, field, user), FindCatalogRow) is { } ruleLabel) return ruleLabel;
        if (row is IHardwareProfile profile)
            return CanRead(nameof(IModel.Id)) ? ReadableRowLabel(profile.Hardware, user) ?? row.Id.ToString() : row.Id.ToString();
        if (row is ShdLunCluster link)
        {
            var lun = CanRead(nameof(link.LunId)) ? ReadableRowLabel(link.Lun, user) : null;
            var cluster = CanRead(nameof(link.ClusterId)) ? ReadableRowLabel(link.Cluster, user) : null;
            return lun is null || cluster is null ? link.Id.ToString() : $"{cluster}/{lun}";
        }
        if (user.IsAccess(meta, EnumLevelAccess.Read)) return row.ToString();
        var name = cache.ReadableName(row, CanRead);
        return string.IsNullOrWhiteSpace(name) ? row.Id.ToString() : name;
    }

    private void RefreshRelations(Type type)
    {
        _relations.Refresh(type);
        if (type == typeof(DirectoryUser)) User.Refresh(Users);
    }

    internal IModel? FindCatalogRow(Type type, Guid id) => GetCache(type).Rows.FirstOrDefault(row => row.Id == id);
    internal bool CanReadField(IModel row, string field, CurrentUserService user) =>
        GetCache(row.GetType()).CanReadRow(row, user) &&
        user.IsAccess(Meta.MetaData.GetValueOrDefault(row.GetObjectType())?.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read);

    internal ReferenceOption? PassportReference(IModel row, CurrentUserService user)
    {
        if (!Common.Models.Data.DataNameTypes.ContainsKey(row.GetType())) return ReferenceOption.FromModel(row);
        if (PassportLabels.Supports(row))
            return GetCache(row.GetType()).CanReadRow(row, user) && CatalogFieldAccess.CanReadModel(user, Meta.MetaData.GetValueOrDefault(row.GetObjectType()))
                ? PassportLabels.For(row, (item, field) => CanReadField(item, field, user), FindCatalogRow) : null;
        var label = ReadableRowLabel(row, user);
        if (label is null) return null;
        var description = row switch
        {
            IpModel ip => ip.AddressLabel(this, user),
            HardwareMain hardware => HardwareDescription(hardware, label, user),
            IHardwareProfile or ShdLunCluster or RuleNetObjectSubnet or RuleServerNet or RuleExternalNet or RuleExternalIp or RuleUserNet or RuleUserNetAccess => label,
            _ => user.IsAccess(Meta.MetaData.GetValueOrDefault(row.GetObjectType()), EnumLevelAccess.Read) ? row.ToDescription() : label
        };
        return new(row.Id, label) { Item = row, Description = description };
    }

    private string HardwareDescription(HardwareMain hardware, string label, CurrentUserService user)
    {
        bool Read(string type, string field) => user.IsAccess(Meta.MetaData.GetValueOrDefault(type)?.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read);
        if (!Read(HardwareMain.OBJECT_TYPE, nameof(hardware.ModelId)) || hardware.Model is not { } model) return label;
        var type = Read(HardwareModel.OBJECT_TYPE, nameof(model.TypeId)) ? ReadableRowLabel(model.Type, user) : null;
        var vendor = Read(HardwareModel.OBJECT_TYPE, nameof(model.VendorId)) ? ReadableRowLabel(model.Vendor, user) : null;
        return string.Join(" / ", new[] { type, vendor, ReadableRowLabel(model, user), label }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    public IModel? GetItem(string type, string id) =>
        _data.TryGetValue(type, out var cache) && Guid.TryParse(id, out var key)
            ? cache.Rows.FirstOrDefault(row => row.Id == key) : null;

    public string GetDisplayNameField(string type, string name) => Meta.MetaData.TryGetValue(type, out var meta) ? meta.Fields.FirstOrDefault(f => f.Name == name)?.DisplayName ?? string.Empty : string.Empty;

    private volatile Dictionary<(string Type, string Field), TableFieldSetting> _tableFields = [];
    public event Action<string>? FieldSettingsChanged;
    public TableFieldSetting? GetFieldSetting(string objectType, string field) => _tableFields.GetValueOrDefault((CanonicalCatalog(objectType), field));

    internal static string CanonicalCatalog(string name) =>
        string.Equals(name, Common.Models.Ip.Vrf.OBJECT_TYPE, StringComparison.OrdinalIgnoreCase) ? Common.Models.Ip.Vrf.OBJECT_TYPE : name;

    private void RefreshFieldSettings()
    {
        var previous = _tableFields;
        var current = FieldSettings.GroupBy(s => (Type: CanonicalCatalog(s.Type), s.Field)).ToDictionary(group => group.Key, group =>
        {
            var s = group.MaxBy(setting => setting.SequenceId)!;
            return new TableFieldSetting(s.Description, string.IsNullOrWhiteSpace(s.Title) ? null : s.Title, s.Order, s.Width, s.Visible);
        });
        _tableFields = current;
        foreach (var type in previous.Keys.Union(current.Keys)
            .Where(key => previous.GetValueOrDefault(key) != current.GetValueOrDefault(key)).Select(key => key.Type).Distinct())
            FieldSettingsChanged?.Invoke(type);
    }

    private async Task Event(string type, Guid sessionId, Guid userId, string json)
    {
        var data = json.JsonDeserialize(new DataHub<string>());
        if (!_data.TryGetValue(type, out var setting)) return;
        _queue.Enqueue((setting, sessionId, userId, data.Action, data.Ids, data.ActionId));
    }

    private async Task Queue(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            if (_queue.TryDequeue(out var data))
            {
                if (data.Operation.Equals(Operation.NotChange))
                {
                    WebDataEvent?.Invoke(data.Setting.Name, data.SessionId, data.UserId, data.Operation, string.Empty);
                    continue;
                }
                // Ограничение длины URL действует на загрузку, а журнал получает одну операцию.
                IEnumerable<Dictionary<string, string[]>> batches = data.ActionId.HasValue && data.Ids.Count > 32
                    ? data.Ids.Chunk(32).Select(chunk => chunk.ToDictionary()) : [data.Ids];
                List<IModel> changed = [];
                List<string?> refreshMessages = [];
                List<TableKey> applied = [];
                foreach (var ids in batches)
                {
                    (bool yes, string? message) result;
                    try
                    {
                        result = await data.Setting.ApplyAsync(data.Operation, ids, ct,
                            data.ActionId.HasValue && data.Operation is Operation.Delete or Operation.Update, changed);
                    }
                    catch (Exception ex) when (data.ActionId.HasValue && !ct.IsCancellationRequested)
                    {
                        _logger?.LogError(ex, "Не удалось обновить данные после команды {ActionId}", data.ActionId);
                        continue;
                    }
                    if (result.yes) RefreshRelations(data.Setting.Type);
                    if (result.yes && data.Setting.Type == typeof(FieldSetting)) RefreshFieldSettings();
                    if (result.yes) refreshMessages.Add(result.message);
                    if (data.ActionId.HasValue && data.Operation is Operation.Update or Operation.Add or Operation.Delete)
                        foreach (var key in ids.Keys)
                            if (Guid.TryParse(key, out var id) && (data.Operation != Operation.Add ||
                                data.Setting.Rows.Any(row => row.Id == id)))
                                applied.Add(new(data.Setting.Name, id));
                }
                var delivery = Task.CompletedTask;
                if (changed.Count > 0 && CatalogRowsChanged is { } subscribers)
                {
                    var change = new CatalogChange(data.Setting.Name, data.UserId, data.Operation, data.ActionId, changed);
                    delivery = Task.WhenAll(subscribers.GetInvocationList().Cast<Func<CatalogChange, Task>>().Select(async notify => await notify(change)));
                }
                // До обновления выборок открытые окна ещё знают, какие строки принадлежали прежнему родителю.
                foreach (var message in refreshMessages)
                    WebDataEvent?.Invoke(data.Setting.Name, data.SessionId, data.UserId, data.Operation, message);
                if (data.ActionId is Guid actionId)
                    foreach (var row in applied)
                        CatalogActionApplied?.Invoke(actionId, data.SessionId, data.UserId, row, data.Operation);
                try { await delivery; }
                catch (Exception ex) { _logger?.LogError(ex, "Не удалось обновить журнал каталога {Type}", data.Setting.Name); }
            }
            else await Task.Delay(1000, ct);
        }
    }

    internal static async Task<string> GetFromBack(BackService back, string objectType, string select, string? filter, CancellationToken ct)
    {
        try
        {
            return await back.Get(objectType, new() { Size = -1, Select = select, Where = filter }, ct);
        }
        catch (Exception ex)
        {
            throw new Exception(objectType, ex);
        }
    }

    public void Dispose()
    {
        EventHub.FrontHub -= Event;
        EventHub.TicketHub -= EventTicket;
        GC.SuppressFinalize(this);
    }
}
