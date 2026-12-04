using DirectoryGroup = Common.Models.Group.Group;
using DirectoryUser = Common.Models.User.User;
using Front.Models.Cmdb.ItSystem;
using IpModel = Common.Models.Ip.Ip;
using Common.Models.Vm;
using VmModel = Common.Models.Vm.Vm;
using Common.Models.Rule;
using Common.Interfaces.Models;
using Common.Ticket.Services;
using Common.Ticket.Metadata;
using Common.Ticket.Engine;
using Front.Models.Cmdb.Ip;
using Front.Models.Cmdb.Rule;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.Services.Ticket;

public sealed record TicketSnapshot(Guid Id, long LastSequence, TicketEntityState[] OriginalRows, TicketEntityState[] CurrentRows, StoredAction[] Actions, EnumTicketStatus CurrentStatus, TicketStatusDto[] Statuses, int StatusRevision, Dictionary<string, string[]>? ReadableFields, string? AccessVersion, long ReadNumber, Dictionary<string, string[]>? RequiredFields = null, string? OuterKey = null);

public sealed class TicketSession
{
    public Guid Id { get; }
    public string? OuterKey { get; private set; }

    public long Sequence { get; private set; }

    public EnumTicketStatus Status { get; private set; }

    private int _statusRevision = -1;
    internal bool MatchesHistory(HistoryPageDto page) => page.AccessVersion == AccessVersion && page.StatusRevision == _statusRevision &&
        page.RequiredFields is { } required && _requiredFields.SetEquals(required.SelectMany(pair => pair.Value.Select(field => (pair.Key, field))));
    private long _lastRead;

    public Guid ItSystemId { get; }

    public CompositeTableDataSource Data { get; }
    public TableEventLog EventLog { get; }

    private readonly TableModelRegistry _registry;

    private EditorState _original = new(), _current = new();

    internal EditorState Original => _original;

    internal EditorState Current => _current;

    internal IReadOnlyList<StoredAction> Actions { get; private set; } = [];

    public IReadOnlyList<ChangeLogEntry> Log { get; private set; } = [];

    public IReadOnlyList<WorkItem> Work { get; private set; } = [];

    public TicketStatusDto[] Statuses { get; private set; } = [];

    private Dictionary<CellKey, CellDifference> _collectionChanges = [];
    private Dictionary<string, HashSet<Guid>> _changedRows = [];
    private HashSet<(string Type, string Field)> _requiredFields = [];
    private Dictionary<string, string[]> _requirements = [];
    private HashSet<CellKey> _missingFields = [];

    private readonly ModelRegistry _fullSchema;
    private readonly ChangePresentationOptions _presentation;
    internal ModelRegistry Schema { get; private set; } = null!;
    internal HistoryEngine Engine { get; private set; } = null!;
    internal CommandPlanner Planner { get; private set; } = null!;
    internal ChangePresenter Presenter { get; private set; } = null!;
    internal string? AccessVersion { get; private set; }
    internal bool AccessRevoked { get; private set; }
    private Dictionary<string, string[]>? _readableFields;
    private ChangeViewBuilder _views = null!;

    private readonly ILookup<string, (string Child, string Parent, string Column, string ForeignKey)> _relations;

    private Dictionary<Type, IReadOnlyList<object>> _rows = [];

    private Dictionary<EntityKey, object>? _originalRows;

    private Dictionary<Type, HashSet<Guid>> _deleted = [];
    private readonly Dictionary<Guid, EntityKey> _optionHosts = [];
    private Dictionary<Guid, ReferenceOption> _hostOptions = [];

    private Guid HostOptionId(EntityKey key)
    {
        // Ссылки с фильтром таблицы должны работать и после повторного открытия заявки.
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes($"HexBox/TicketRuleHost/{key.Type}/{key.Id:D}"));
        var id = new Guid(digest.AsSpan(0, 16));
        _optionHosts[id] = key;
        return id;
    }

    internal JsonElement EndpointValue(string type, string field, JsonElement value) =>
        DeferredRuleIp.Supports(type, field) && value.ValueKind == JsonValueKind.String &&
        _optionHosts.TryGetValue(value.GetGuid(), out var host) ? ChangeJson.Value(host) : value;

    public bool IsChangedRow(object row) => row is IModel item &&
        _changedRows.TryGetValue(item.GetObjectType(), out var ids) && ids.Contains(item.Id);

    public bool HasTableChanges(Type type, Func<object, bool>? scope = null)
    {
        var objectType = _registry.Get(type).ObjectType;
        return _changedRows.TryGetValue(objectType, out var ids) &&
            (scope is null || _rows[type].Any(row => ids.Contains(((IModel)row).Id) && scope(row)));
    }

    public TicketSession(TicketSnapshot snapshot, TableModelRegistry registry, ModelRegistry schema, ChangePresentationOptions presentation, WebDataService cache, CurrentUserService currentUser)
    {
        Id = snapshot.Id;
        EventLog = new() { FormatTime = currentUser.FormatTicketTime };
        ItSystemId = snapshot.OriginalRows.Single(r => r.Key.Type == "ItSystem").Key.Id;
        _registry = registry;
        _fullSchema = schema;
        _presentation = presentation;
        _relations = registry.All.SelectMany(parent => parent.Type.GetProperties()
            .Where(p => p.GetCustomAttribute<HistoryIgnoreAttribute>() == null)
            .Select(p => (Property: p, Link: p.GetCustomAttribute<PredictFieldAttribute>()))
            .Where(p => p.Link is not null)
            .Select(p => (Child: p.Property.PropertyType.GetGenericArguments().Single(), Column: parent.Type == typeof(IpModel) && p.Property.Name == nameof(IpModel.UserNetAccesses)
                ? IpTableConfiguration.UserAccessColumn : p.Property.Name, p.Link!.ForeignKey))
            .Where(relation => registry.Contains(relation.Child))
            .Select(relation => (Child: registry.Get(relation.Child).ObjectType, Parent: parent.ObjectType, relation.Column, relation.ForeignKey))).ToLookup(r => r.Child);
        // Только справочные строки. Для внутренних FK (например, ClusterId) кэш не подмешиваем.
        IReadOnlyList<object> ReferenceRows(Type type) => !AccessRevoked &&
            LiveTableData.IsExternalReference(type)
            ? LiveTableData.CatalogRows(type, cache, currentUser) : [];
        var network = new NetworkDescriptions(ReadLabelField, FindLabelRow);
        Data = new(new(TableMode.Ticket, currentUser.UserId, Id), registry, ReferenceRows, t => _rows[t], t => _rows.ContainsKey(t), t => _deleted[t],
                k => new(_current.Entities[new(k.ObjectType, k.Id)].IsDeleted, !_original.Entities.ContainsKey(new(k.ObjectType, k.Id))), Difference, _ => true, k => OriginalRow(new(k.ObjectType, k.Id)),
                CanReadSnapshotField)
        {
            EventLog = this.EventLog,
            RequiredField = (type, field) => _requiredFields.Contains((type, field)),
            MissingField = cell => _missingFields.Contains(cell),
            AdditionalReferences = type => type == typeof(IpModel) ? _hostOptions : null,
            IsActiveTicketRow = key => _current.Entities.TryGetValue(new(key.ObjectType, key.Id), out var row) && !row.IsDeleted,
            SessionReference = row =>
            {
                if (PassportLabels.For(row, ReadLabelField, FindLabelRow) is { } option) return option;
                var label = RuleLabels.For(row, ReadLabelField, FindLabelRow);
                if (row is IpModel ip)
                {
                    if (!ReadLabelField(ip, nameof(ip.Address))) label = ip.Id.ToString();
                    else
                    {
                        var owner = ReadLabelField(ip, nameof(ip.VmId)) && ip.VmId.HasValue ? (IName?)ip.Vm :
                            ReadLabelField(ip, nameof(ip.ClusterId)) ? ip.Cluster : null;
                        label = owner is IModel host && ReadLabelField(host, nameof(IName.Name)) && !string.IsNullOrWhiteSpace(owner.Name)
                            ? $"{ip.Address} — {host.GetObjectName()} {owner.Name}" : ip.Address;
                    }
                }
                return label is null ? ReferenceOption.FromModel(row) : new(row.Id, label) { Item = row, Description = network.TryFormat(row) ?? label };
            },
            CachedReference = row => AccessRevoked ? null : cache.PassportReference(row, currentUser),
            CollectionItemAccess = item => !AccessRevoked && (!LiveTableData.IsCatalogReference(item.GetType()) ||
                cache.GetCache(item.GetType()).CanReadRow(item, currentUser)),
            CollectionFieldAccess = (type, field) => type == typeof(DirectoryUser) || type == typeof(DirectoryGroup) ||
                LiveTableData.IsCatalogReference(type)
                ? !AccessRevoked && currentUser.IsAccess(cache.Meta.MetaData.GetValueOrDefault(cache.GetCache(type).Name)?.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read)
                : CanReadSnapshotField(type, field)
        };
        Update(snapshot);

        IModel? FindLabelRow(Type type, Guid id)
        {
            var key = new EntityKey(registry.Get(type).ObjectType, id);
            if (_current.Entities.TryGetValue(key, out var state))
                return state.IsDeleted ? null : _rows[type].Cast<IModel>().FirstOrDefault(row => row.Id == id);
            return LiveTableData.IsExternalReference(type)
                ? cache.FindCatalogRow(type, id) : null;
        }
        bool ReadLabelField(IModel row, string field) => _current.Entities.ContainsKey(new(row.GetObjectType(), row.Id))
            ? CanReadSnapshotField(row.GetType(), field) : cache.CanReadField(row, field, currentUser);

        bool CanReadSnapshotField(Type type, string field) => registry.Contains(type) &&
            (_readableFields is null || _readableFields.TryGetValue(registry.Get(type).ObjectType, out var fields) && fields.Contains(field));
    }

    internal void RevokeAccess()
    {
        AccessRevoked = true;
        _readableFields = [];
        _original = new();
        _current = new();
        _originalRows = null;
        _hostOptions.Clear();
        _optionHosts.Clear();
        foreach (var type in _rows.Keys.ToArray()) _rows[type] = [];
        _collectionChanges.Clear();
        _changedRows.Clear();
        _requiredFields.Clear();
        _requirements = [];
        _missingFields.Clear();
        foreach (var keys in _deleted.Values) keys.Clear();
        Actions = [];
        Log = [];
        Work = [];
        Statuses = [];
        OuterKey = null;
        EventLog.Clear();
        Data.PublishInvalidation(new(_registry.All.Select(x => x.ObjectType).ToHashSet(), Sequence));
    }

    public void Update(TicketSnapshot snapshot)
    {
        if (AccessRevoked || snapshot.Id != Id || snapshot.ReadNumber < _lastRead) return;
        _lastRead = snapshot.ReadNumber;
        if (snapshot.LastSequence < Sequence || snapshot.StatusRevision < _statusRevision) return;
        var required = snapshot.RequiredFields ?? [];
        var requiredFields = required.SelectMany(pair => pair.Value.Select(field => (pair.Key, field))).ToHashSet();
        bool accessChanged;
        if (Schema is null || AccessVersion != snapshot.AccessVersion)
        {
            accessChanged = true;
            Schema = snapshot.ReadableFields is null ? _fullSchema : _fullSchema.ForReadableFields(snapshot.ReadableFields);
            Engine = new HistoryEngine(Schema);
            Planner = new CommandPlanner(new BulkDeletePlanner(Schema), new RestorePlanner(Engine));
            Presenter = new ChangePresenter(Schema, _presentation);
            _views = new ChangeViewBuilder(Engine, new EditorStateDiffer(Schema), Presenter);
            AccessVersion = snapshot.AccessVersion;
            _readableFields = snapshot.ReadableFields;
        }
        else
        {
            accessChanged = false;
            if (snapshot.LastSequence == Sequence && snapshot.StatusRevision == _statusRevision && snapshot.OuterKey == OuterKey && _requiredFields.SetEquals(requiredFields)) return;
        }
        var previousSequence = Sequence;
        var previousStatuses = Statuses;
        var initialLoad = _statusRevision < 0;
        var current = StateJson.FromRows(snapshot.CurrentRows);
        var original = StateJson.FromRows(snapshot.OriginalRows);

        var work = snapshot.LastSequence == 0 ? [] : _views.BuildWork(original, current);
        // История заявки дописывается. При сохранении не воспроизводим повторно весь журнал.
        var extendsHistory = !accessChanged && Actions.Count <= snapshot.Actions.Length && Actions.Select(a => a.ActionId).SequenceEqual(snapshot.Actions.Take(Actions.Count).Select(a => a.ActionId));
        var log = extendsHistory && Actions.Count > 0 ? [.. Log, .. _views.BuildLog(_current, snapshot.Actions[Actions.Count..])] : _views.BuildLog(original, snapshot.Actions);
        UpdateRows(original, current, work, required, snapshot.CurrentStatus);
        _requiredFields = requiredFields;
        _requirements = required;
        (Log, Actions, Sequence) = (log.Where(entry => entry.Details.Count > 0).ToArray(), snapshot.Actions, snapshot.LastSequence);
        _originalRows = null;
        (Status, _statusRevision) = (snapshot.CurrentStatus, snapshot.StatusRevision);
        OuterKey = snapshot.OuterKey;
        Statuses = snapshot.Statuses.OrderBy(s => s.DateTimeUtc).ThenBy(s => s.SequenceId).ToArray();
        if (accessChanged) EventLog.Clear();
        if (!initialLoad)
        {
            var actions = ActionNotices(Log.Where(entry => entry.Sequence > previousSequence));
            var statuses = Statuses.ExceptBy(previousStatuses.Select(status => status.SequenceId), status => status.SequenceId)
                .Select(status => new TableNotice(DateTime.SpecifyKind(status.DateTimeUtc, DateTimeKind.Utc), $"Статус заявки — {Helper.GetStatus(status.Status)}", false));
            EventLog.AddRange(actions.Concat(statuses).OrderBy(notice => notice.Time));
        }
        Data.PublishInvalidation(new(_registry.All.Select(x => x.ObjectType).ToHashSet(), Sequence));
    }

    internal void AppendActions(IReadOnlyList<StoredAction> actions)
    {
        if (actions.Count == 0) return;
        var (current, log, changed) = _views.ReplayCommitted(_current, actions);
        if (changed.Count > 0)
        {
            var candidates = Work.Select(item => item.Entity).Union(changed);
            var work = _views.BuildWork(_original, current, candidates);
            UpdateRows(_original, current, work, _requirements, Status, changed);
        }
        var visible = log.Where(entry => entry.Details.Count > 0).ToArray();
        Actions = [.. Actions, .. actions];
        Log = [.. Log, .. visible];
        Sequence = actions[^1].Sequence;
        EventLog.AddRange(ActionNotices(visible));
        Data.PublishInvalidation(new(changed.Select(key => key.Type).ToHashSet(), Sequence));
    }

    private IEnumerable<TableNotice> ActionNotices(IEnumerable<ChangeLogEntry> log) => log.Select(entry =>
        TableNotice.ByUser(entry.CreatedAt, entry.UserId, entry.UserId == Data.Context.UserId ? "Вы" : entry.UserName, entry.Title, entry.ActionId));

    private void UpdateRows(EditorState original, EditorState current, IReadOnlyList<WorkItem> work, Dictionary<string, string[]> required,
        EnumTicketStatus status, IReadOnlySet<EntityKey>? changed = null)
    {
        var missing = TicketRequiredFields.Missing(Schema, current, required, status)
            .Select(cell => new CellKey(new(cell.Entity.Type, cell.Entity.Id), cell.Field)).ToHashSet();
        var collections = CollectionChanges(original, current, work);
        var deletedByType = current.Entities.Values.Where(row => row.IsDeleted).ToLookup(row => row.Key.Type, row => row.Key.Id);
        var deleted = _registry.All.ToDictionary(model => model.Type, model => deletedByType[model.ObjectType].ToHashSet());
        var rows = Materialize(current, changed);
        (_original, _current, _rows, _deleted) = (original, current, rows, deleted);
        (Work, _collectionChanges, _missingFields) = (work, collections, missing);
        _changedRows = work.Select(item => new TableKey(item.Entity.Type, item.Entity.Id))
            .Concat(collections.Keys.Select(cell => cell.Entity))
            .GroupBy(key => key.ObjectType).ToDictionary(group => group.Key, group => group.Select(key => key.Id).ToHashSet());
        _hostOptions = BuildHostOptions();
    }

    internal void RefreshChangeLabels()
    {
        if (AccessRevoked || Actions.Count == 0) return;
        Work = _views.BuildWork(_original, _current, Work.Select(item => item.Entity));
        Log = _views.BuildLog(_original, Actions).Where(entry => entry.Details.Count > 0).ToArray();
    }

    private Dictionary<Type, IReadOnlyList<object>> Materialize(EditorState state, IReadOnlySet<EntityKey>? changed = null)
    {
        IEnumerable<TicketEntityState> states = changed is null ? state.Entities.Values : changed.Select(key => state.Entities[key]);
        var byType = states.ToLookup(r => r.Key.Type);
        Dictionary<Type, IReadOnlyList<object>> rows = changed is null ? [] : new(_rows);
        foreach (var model in _registry.All)
        {
            if (changed is not null && !byType.Contains(model.ObjectType)) continue;
            var updated = byType[model.ObjectType].Select(row => FlatMapper.MaterializeRow(model.Type, row, HostOptionId));
            if (changed is null) rows[model.Type] = updated.ToArray();
            else
            {
                var replacements = updated.ToDictionary(row => row.Id);
                var merged = new List<object>(_rows[model.Type].Count);
                foreach (var row in _rows[model.Type])
                    merged.Add(replacements.Remove(((IModel)row).Id, out var replacement) ? replacement : row);
                merged.AddRange(replacements.Values);
                rows[model.Type] = merged;
            }
        }
        RowRelations.Rebuild(rows, child => !state.Entities[new(((IModel)child).GetObjectType(), ((IModel)child).Id)].IsDeleted);
        return rows;
    }

    private Dictionary<Guid, ReferenceOption> BuildHostOptions()
    {
        var options = new Dictionary<Guid, ReferenceOption>();
        var knownHosts = _optionHosts.Values.ToHashSet();
        foreach (var type in new[] { typeof(VmModel), typeof(Cluster) })
            foreach (var row in _rows[type].Cast<IModel>())
            {
                var key = new EntityKey(row.GetObjectType(), row.Id);
                var hasIp = row is VmModel vm ? vm.Ips.Count > 0 : ((Cluster)row).Ips.Count > 0;
                if (hasIp && !knownHosts.Contains(key)) continue;
                var selectable = !hasIp && !_deleted[type].Contains(row.Id) && Data.CanReadField(type, nameof(IName.Name)) &&
                    Data.CanReadField(typeof(IpModel), DeferredRuleIp.OwnerField(key));
                var name = Data.CanReadField(type, nameof(IName.Name)) ? ((IName)row).Name : null;
                var label = $"{row.GetObjectName()} {name} — IP будет назначен позже";
                var id = HostOptionId(key);
                options.Add(id, new(id, label, selectable) { Item = new TicketRuleHost(id, key, row), Description = label });
            }
        return options;
    }

    private object? OriginalRow(EntityKey key)
    {
        _originalRows ??= Materialize(_original).SelectMany(group => group.Value.Select(row => KeyValuePair.Create(new EntityKey(_registry.Get(group.Key).ObjectType, ((IModel)row).Id), row))).ToDictionary();
        return _originalRows.GetValueOrDefault(key);
    }

    private CellDifference Difference(CellKey cell)
    {
        if (_collectionChanges.TryGetValue(cell, out var collection)) return collection;
        var key = new EntityKey(cell.Entity.ObjectType, cell.Entity.Id);
        if (!_original.Entities.TryGetValue(key, out var original) || !original.Properties.TryGetValue(cell.ColumnId, out var before) || !_current.Entities[key].Properties.TryGetValue(cell.ColumnId, out var after) || JsonElement.DeepEquals(before, after)) return CellDifference.None;
        if (DeferredRuleIp.Supports(key.Type, cell.ColumnId))
        {
            return new(true, Presenter.Value(key, cell.ColumnId, before, _original), Presenter.Value(key, cell.ColumnId, after, _current));
        }
        var property = Schema.Get(key.Type).Properties.GetValueOrDefault(cell.ColumnId);
        var labels = property?.GetCustomAttribute<BooleanLabelsAttribute>();
        return new(true, TableOptions.FormatJsonValue(before, property?.PropertyType, booleanLabels: labels),
            TableOptions.FormatJsonValue(after, property?.PropertyType, booleanLabels: labels));
    }

    // Индекс только итоговых отличий: удаление свеже-добавленной строки или полная отмена правки остаются в журнале, но не должны подсвечивать коллекцию.
    private Dictionary<CellKey, CellDifference> CollectionChanges(EditorState original, EditorState current, IReadOnlyList<WorkItem> work)
    {
        var counts = new Dictionary<CellKey, (int Added, int Changed, int Removed)>();
        foreach (var item in work)
            foreach (var relation in _relations[item.Entity.Type])
            {
                Guid? Parent(EditorState state) => state.Entities.TryGetValue(item.Entity, out var row) && !row.IsDeleted && row.Properties.TryGetValue(relation.ForeignKey, out var fk) && fk.ValueKind == JsonValueKind.String ? fk.GetGuid() : null;
                var before = Parent(original);
                var after = Parent(current);
                foreach (var id in new[] { before, after }.OfType<Guid>().Distinct())
                {
                    var cell = new CellKey(new(relation.Parent, id), relation.Column);
                    var count = counts.GetValueOrDefault(cell);
                    if (before == after) count.Changed++;
                    else if (id == before) count.Removed++;
                    else count.Added++;
                    counts[cell] = count;
                }
            }
        return counts.ToDictionary(x => x.Key, x => new CellDifference(true, "Исходная коллекция", $"Добавлено: {x.Value.Added}, изменено: {x.Value.Changed}, удалено из коллекции: {x.Value.Removed}"));
    }
}
