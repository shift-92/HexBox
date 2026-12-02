using Common.Interfaces.Models;
using Front.Models;
using System.Reflection;
using static Front.Services.EventHubService;

namespace Front.Services;

public abstract class CatalogCache
{
    internal CatalogCache(Type type, string name, string objectName, string title, int order, bool disabledExport)
    {
        Type = type;
        Name = name;
        ObjectName = objectName;
        DisplayName = title;
        Order = order;
        DisabledExport = disabledExport;
        EventTypes = [name];
        HistoryTypes = [name];
        ProjectedProperties = type.GetProperties().Where(p => p.IsDefined(typeof(SelectAttribute), false)).ToArray();
        if (ProjectedProperties.All(p => p.Name != nameof(IModel.Id)))
            throw new InvalidOperationException($"В проекции {name} отсутствует Id.");
        Projection = $"new({string.Join(',', ProjectedProperties.Select(p => p.GetCustomAttribute<SelectAttribute>()!.Value))})";
    }

    public Type Type { get; }
    public string Name { get; }
    public string ObjectName { get; }
    public string DisplayName { get; }
    public int Order { get; }
    public bool DisabledExport { get; }
    public IReadOnlyList<PropertyInfo> ProjectedProperties { get; }
    internal string Projection { get; }
    public string[] EventTypes { get; internal set; }
    public string[] HistoryTypes { get; protected init; }
    public abstract IReadOnlyList<IModel> Rows { get; }
    public virtual bool CanReadRow(IModel row, CurrentUserService user) => Type.IsInstanceOfType(row) && row.Id != Common.DefaultGuid.ND;
    public virtual string? ReadableName(IModel row, Func<string, bool> canRead) =>
        row switch
        {
            Common.Models.User.User user => user.ReadableName(canRead),
            IName named when canRead(nameof(IName.Name)) => named.Name,
            _ => null
        };

    internal abstract Task LoadAsync(CancellationToken ct);
    internal abstract Task<(bool, string?)> ApplyAsync(Operation operation, Dictionary<string, string[]> ids, CancellationToken ct,
        bool reconcileRows, List<IModel> changed);
}

internal abstract class CatalogCache<T>(WebDataService data, List<T> rows, string name, string objectName, string title, int order, bool disabledExport)
    : CatalogCache(typeof(T), name, objectName, title, order, disabledExport) where T : class, IModel
{
    protected List<T> Items { get; } = rows;
    // Читатели таблиц перечисляют опубликованный состав, пока очередь применяет следующую порцию изменений.
    private volatile T[] _published = [];
    public override IReadOnlyList<T> Rows => _published;

    private Task<string> ReadAsync(string? filter, CancellationToken ct) =>
        WebDataService.GetFromBack(data.Back, Name, Projection, filter, ct);

    internal override async Task LoadAsync(CancellationToken ct)
    {
        var json = await ReadAsync(null, ct);
        foreach (var row in json.JsonDeserialize<Result<T>>(new()).Content) await Add(row);
        _published = Items.ToArray();
    }

    protected abstract Task Add(T row);
    protected abstract Task Remove(T row);
    protected abstract Task<bool> Update(T row, T incoming);

    internal override async Task<(bool, string?)> ApplyAsync(Operation operation, Dictionary<string, string[]> ids,
        CancellationToken ct, bool reconcileRows, List<IModel> changed)
    {
        var result = await ApplyRows(operation, ids, ct, reconcileRows, changed);
        if (result.Item1 && (operation != Operation.Update || reconcileRows))
            _published = Items.ToArray();
        return result;
    }

    private async Task<(bool, string?)> ApplyRows(Operation operation, Dictionary<string, string[]> ids,
        CancellationToken ct, bool reconcileRows, List<IModel> changed)
    {
        switch (operation)
        {
            case Operation.Add:
            case Operation.Delete or Operation.Update when reconcileRows:
                {
                    var array = string.Join(',', ids.Keys.Select(x => $"Guid.Parse(\"{x}\")"));
                    var result = (await ReadAsync($"{nameof(IModel.Id)} in ({array})", ct)).JsonDeserialize<Result<T>>();
                    if (result?.Content is not { } items)
                    {
                        if (reconcileRows) throw new InvalidOperationException("Не удалось сверить строки с каталогом.");
                        return (false, null);
                    }
                    List<string> itemNames = [];
                    if (reconcileRows)
                    {
                        // При поздней сверке строка могла быть удалена или создана повторно.
                        var absent = ids.Keys.Select(Guid.Parse).Except(items.Select(item => item.Id)).ToHashSet();
                        foreach (var removed in Items.Where(item => absent.Contains(item.Id)).ToList())
                        {
                            itemNames.Add(removed.ToString());
                            await Remove(removed);
                            if (operation == Operation.Delete) changed.Add(removed);
                        }
                    }
                    foreach (var item in items)
                    {
                        var existing = Items.FirstOrDefault(row => row.Id == item.Id);
                        if (existing is null) await Add(item);
                        else if (!await Update(existing, item))
                        {
                            // При повторной сверке часть строк Bulk уже может быть актуальна.
                            if (operation == Operation.Update) changed.Add(existing);
                            continue;
                        }
                        if (operation == Operation.Update || (operation == Operation.Add && existing is null))
                            changed.Add(existing ?? item);
                        itemNames.Add(item.ToString());
                    }
                    if (itemNames.Count == 0) return (false, null);
                    return (true, string.Join(", ", itemNames));
                }
            case Operation.Update:
                {
                    var array = string.Join(',', ids.Keys.Select(x => $"Guid.Parse(\"{x}\")"));
                    var items = (await ReadAsync($"{nameof(IModel.Id)} in ({array})", ct)).JsonDeserialize<Result<T>>(new()).Content;
                    if (items.Count == 0) return (false, null);
                    List<string> itemNames = [];
                    foreach (var newItem in items)
                    {
                        var item = Items.FirstOrDefault(x => x.Id == newItem.Id);
                        if (item == null) continue;
                        var name = item.ToString();
                        if (await Update(item, newItem))
                        {
                            itemNames.Add(name);
                            changed.Add(item);
                        }
                    }
                    if (itemNames.Count == 0) return (false, null);
                    return (true, string.Join(", ", itemNames));
                }
            case Operation.Delete:
                {
                    List<string> itemNames = [];
                    foreach (var item in Items.Where(x => ids.ContainsKey(x.Id.ToString()!)).ToList())
                    {
                        var name = item.ToString();
                        await Remove(item);
                        changed.Add(item);
                        itemNames.Add(name);
                    }
                    if (itemNames.Count == 0) return (false, null);
                    return (true, string.Join(", ", itemNames));
                }
            default: return (false, null);
        }
    }
}

internal sealed class CommonModelCache<T> : CatalogCache<T> where T : class, IModel, new()
{
    private readonly Func<T, CurrentUserService, bool>? _canReadRow;

    internal CommonModelCache(WebDataService data, int order, bool disabledExport, Func<T, CurrentUserService, bool>? canReadRow, string[]? historyTypes)
        : this(data, new T(), order, disabledExport)
    {
        _canReadRow = canReadRow;
        if (historyTypes is not null) HistoryTypes = historyTypes;
    }

    public override bool CanReadRow(IModel row, CurrentUserService user) =>
        base.CanReadRow(row, user) && (_canReadRow?.Invoke((T)row, user) ?? true);

    private CommonModelCache(WebDataService data, T model, int order, bool disabledExport)
        : base(data, [], model.GetObjectType(), model.GetObjectName(), model.GetTitle(), order, disabledExport)
    {
        if (Common.Models.Data.DataTypes[Name].Type != typeof(T))
            throw new InvalidOperationException($"Тип {typeof(T).Name} не соответствует регистрации {Name}.");
    }

    protected override Task Add(T row)
    {
        Items.Add(row);
        return Task.CompletedTask;
    }

    protected override Task Remove(T row)
    {
        Items.Remove(row);
        return Task.CompletedTask;
    }

    protected override Task<bool> Update(T row, T incoming)
    {
        var changed = false;
        foreach (var property in ProjectedProperties)
        {
            var value = property.GetValue(incoming);
            var previous = property.GetValue(row);
            if (Equals(previous, value) || previous is byte[] bytes && value is byte[] incomingBytes && bytes.AsSpan().SequenceEqual(incomingBytes)) continue;
            property.SetValue(row, value);
            changed = true;
        }
        return Task.FromResult(changed);
    }
}
