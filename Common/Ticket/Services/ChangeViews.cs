using Common.Ticket.Engine;
using Common.Ticket.Metadata;
using System.Reflection;
using System.Text.Json;

namespace Common.Ticket.Services;

public enum ChangeDetailKind { Added, PropertyChanged, Deleted, Restored }

public sealed record ChangeDetail(ChangeDetailKind Kind, EntityKey Entity, string EntityType, string EntityName, string? Property, string? PropertyTitle, string? Before, string? After)
{
    public Guid? BeforeUserId { get; init; }
    public Guid? AfterUserId { get; init; }
}

public sealed record ChangeLogEntry(long Sequence, Guid ActionId, DateTimeOffset CreatedAt, Guid UserId, string Title, IReadOnlyList<ChangeDetail> Details)
{
    public string UserName { get; init; } = "Пользователь недоступен";
}

public enum WorkItemKind { Create, Modify, Remove }

public sealed record WorkFieldChange(string Property, string Title, string Before, string After)
{
    public Guid? BeforeUserId { get; init; }
    public Guid? AfterUserId { get; init; }
}

public sealed record WorkItem(WorkItemKind Kind, EntityKey Entity, string EntityType, string EntityName, string Title, IReadOnlyList<WorkFieldChange> Fields);

public sealed record ChangeViews(EditorState Current, IReadOnlyList<ChangeLogEntry> Log, IReadOnlyList<WorkItem> Work);

public sealed class ChangePresentationOptions
{
    public Func<Type, TicketEntityState, EditorState, string?>? EntityName { get; init; }
    public Func<Type, Guid, string?>? ReferenceName { get; init; }
    public Func<WorkItemKind, string, string?>? WorkTitle { get; init; }
}

public sealed class ChangePresenter(ModelRegistry registry, ChangePresentationOptions options)
{
    public string UserName(Guid id) => options.ReferenceName?.Invoke(typeof(User), id) ?? "Пользователь недоступен";
    public string TypeTitle(string type) => registry.Get(type).ClrType.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? registry.Get(type).ClrType.Name;
    public string PropertyTitle(string type, string property) => registry.Get(type).Properties.TryGetValue(property, out var p) ? p.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? property : property;
    public string EntityTitle(EntityKey key, EditorState state)
    {
        if (state.Entities.TryGetValue(key, out var row))
        {
            foreach (var field in new[] { "Name", "Address", "Title" })
                if (row.Properties.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())) return value.GetString()!;
            var label = options.EntityName?.Invoke(registry.Get(key.Type).ClrType, row, state);
            if (!string.IsNullOrWhiteSpace(label)) return label;
        }
        return "Название недоступно";
    }
    public string Value(EntityKey key, string property, JsonElement value, EditorState state) =>
        Value(key, property, value, state, out _);

    internal WorkFieldChange FieldChange(EntityKey key, string property, JsonElement before, EditorState original, JsonElement after, EditorState current)
    {
        var beforeText = Value(key, property, before, original, out var beforeUser);
        var afterText = Value(key, property, after, current, out var afterUser);
        return new(property, PropertyTitle(key.Type, property), beforeText, afterText)
            { BeforeUserId = beforeUser, AfterUserId = afterUser };
    }

    private string Value(EntityKey key, string property, JsonElement value, EditorState state, out Guid? userId)
    {
        userId = null;
        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return "-";
        if (DeferredRuleIp.Supports(key.Type, property) && DeferredRuleIp.Host(value) is { } host)
            return $"{TypeTitle(host.Type)} «{EntityTitle(host, state)}» — указать IP";
        var model = registry.Get(key.Type);
        var field = model.Properties[property];
        if (value.ValueKind is JsonValueKind.True or JsonValueKind.False && field.GetCustomAttribute<BooleanLabelsAttribute>() is { } labels)
            return labels.Format(value.GetBoolean());
        if ((Nullable.GetUnderlyingType(field.PropertyType) ?? field.PropertyType) == typeof(DateOnly) &&
            ScalarValues.Read(field, value) is DateOnly date)
            return date.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture);
        if (value.ValueKind == JsonValueKind.String && value.TryGetGuid(out var id) &&
            field.GetCustomAttribute<MainObjectAttribute>() is { } link)
        {
            if (id == Guid.Empty || id == DefaultGuid.ND) return "Не задано";
            var type = model.ClrType.GetProperty(link.NavigationProperty)!.PropertyType;
            if (type.GetCustomAttribute<HistoryTypeAttribute>() is { } history)
            {
                var target = new EntityKey(history.Name, id);
                if (state.Entities.ContainsKey(target)) return EntityTitle(target, state);
            }
            if ((model.ExternalReferences.Contains(property) || link.AllowOutsideSnapshot) &&
                options.ReferenceName?.Invoke(type, id) is { } label)
            {
                if (type == typeof(User)) userId = id;
                return label;
            }
            return "Объект недоступен";
        }
        return value.ValueKind switch { JsonValueKind.String => value.GetString() ?? "", JsonValueKind.True => "Да", JsonValueKind.False => "Нет", _ => value.GetRawText() };
    }
    public string WorkTitle(WorkItemKind kind, string type) => options.WorkTitle?.Invoke(kind, type) ?? kind switch
    {
        WorkItemKind.Create => "Создать",
        WorkItemKind.Modify => "Изменить параметры",
        WorkItemKind.Remove => "Удалить",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
public sealed class ChangeViewBuilder(HistoryEngine engine, EditorStateDiffer differ, ChangePresenter presenter)
{
    private ChangeDetail PropertyChange(EntityKey key, string title, string property, JsonElement before, JsonElement after, EditorState state)
    {
        var field = presenter.FieldChange(key, property, before, state, after, state);
        return new(ChangeDetailKind.PropertyChanged, key, presenter.TypeTitle(key.Type), title, property, field.Title, field.Before, field.After)
            { BeforeUserId = field.BeforeUserId, AfterUserId = field.AfterUserId };
    }

    public IReadOnlyList<ChangeLogEntry> BuildLog(EditorState original, IReadOnlyList<StoredAction> history) =>
        history.Count == 0 ? [] : ReplayCommitted(original, history).Log;

    // Журнал уже зафиксирован сервером. Копируем только изменяемые строки, остальные доступны для подписей ссылок.
    public (EditorState Current, IReadOnlyList<ChangeLogEntry> Log, IReadOnlySet<EntityKey> Changed) ReplayCommitted(EditorState original, IReadOnlyList<StoredAction> history)
    {
        var changed = history.SelectMany(action => action.Operations).Select(op => Patch.Parse(op.Path).Key).ToHashSet();
        var display = new EditorState();
        foreach (var (key, row) in original.Entities)
            display.Entities.Add(key, changed.Contains(key) ? row.Copy() : row);
        var log = new List<ChangeLogEntry>();
        foreach (var action in history.OrderBy(x => x.Sequence))
        {
            // Ссылка может указывать на строку, добавленную следующей операцией того же действия.
            foreach (var addition in action.Operations.Where(op => op.Op == "add"))
                engine.ApplyOne(display, addition);
            var details = new List<ChangeDetail>();
            foreach (var op in action.Operations)
            {
                var path = Patch.Parse(op.Path);
                var key = path.Key;
                if (op.Op == "add")
                {
                    var row = display.Entities[key];
                    var addedTitle = presenter.EntityTitle(key, display);
                    details.Add(new(ChangeDetailKind.Added, key, presenter.TypeTitle(key.Type), addedTitle, null, null, null, "Создан"));
                    foreach (var property in row.Properties)
                        details.Add(PropertyChange(key, addedTitle, property.Key, default, property.Value, display));
                    continue;
                }
                var entity = display.Entities[key];
                var title = presenter.EntityTitle(key, display);
                if (path.Part == "deleted")
                {
                    var deleted = op.Value.GetBoolean();
                    details.Add(new(deleted ? ChangeDetailKind.Deleted : ChangeDetailKind.Restored, key, presenter.TypeTitle(key.Type), title, null, "Состояние", entity.IsDeleted ? "Удалён" : "Активен", deleted ? "Удалён" : "Активен"));
                }
                else
                {
                    var property = path.Property!;
                    details.Add(PropertyChange(key, title, property, entity.Properties[property], op.Value, display));
                }
                engine.ApplyOne(display, op);
            }
            log.Add(new(action.Sequence, action.ActionId, action.CreatedAt, action.UserId, action.Title, details) { UserName = presenter.UserName(action.UserId) });
        }
        return (display, log, changed);
    }
    public IReadOnlyList<WorkItem> BuildWork(EditorState original, EditorState current, IEnumerable<EntityKey>? candidates = null)
    {
        var differences = candidates is null ? differ.Compare(original, current) :
            differ.CompareRows(original, candidates.Select(key => current.Entities[key]));
        return [.. differences.Select(change =>
        {
            var kind = change.Kind switch { EntityChangeKind.Added => WorkItemKind.Create, EntityChangeKind.Modified => WorkItemKind.Modify, _ => WorkItemKind.Remove };
            var fields = new List<WorkFieldChange>();
            if (kind == WorkItemKind.Create)
                fields.AddRange(change.Current.Properties.Select(x => presenter.FieldChange(change.Key, x.Key, default, original, x.Value, current)));
            else if (kind == WorkItemKind.Modify)
                fields.AddRange(change.Properties.Select(x => presenter.FieldChange(change.Key, x.Property, x.Before, original, x.After, current)));
            return new WorkItem(kind, change.Key, presenter.TypeTitle(change.Key.Type), presenter.EntityTitle(change.Key, kind == WorkItemKind.Create ? current : original), presenter.WorkTitle(kind, change.Key.Type), fields);
        })];
    }
}
