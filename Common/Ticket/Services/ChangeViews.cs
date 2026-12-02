using Common.Ticket.Engine;
using Common.Ticket.Metadata;
using System.Reflection;
using System.Text.Json;

namespace Common.Ticket.Services;

public enum ChangeDetailKind { Added, PropertyChanged, Deleted, Restored }

public sealed record ChangeDetail(ChangeDetailKind Kind, EntityKey Entity, string EntityType, string EntityName, string? Property, string? PropertyTitle, string? Before, string? After);

public sealed record ChangeLogEntry(long Sequence, Guid ActionId, DateTimeOffset CreatedAt, Guid UserId, string Title, IReadOnlyList<ChangeDetail> Details)
{
    public string UserName { get; init; } = "Пользователь недоступен";
}

public enum WorkItemKind { Create, Modify, Remove }

public sealed record WorkFieldChange(string Property, string Title, string Before, string After);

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
    public string Value(EntityKey key, string property, JsonElement value, EditorState state)
    {
        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return "-";
        if (DeferredRuleIp.Supports(key.Type, property) && DeferredRuleIp.Host(value) is { } host)
            return $"{TypeTitle(host.Type)} «{EntityTitle(host, state)}» — указать IP";
        var model = registry.Get(key.Type);
        if (value.ValueKind == JsonValueKind.String && value.TryGetGuid(out var id) &&
            model.Properties[property].GetCustomAttribute<MainObjectAttribute>() is { } link)
        {
            if (id == Guid.Empty || id == DefaultGuid.ND) return "Не задано";
            var type = model.ClrType.GetProperty(link.NavigationProperty)!.PropertyType;
            if (type.GetCustomAttribute<HistoryTypeAttribute>() is { } history)
            {
                var target = new EntityKey(history.Name, id);
                if (state.Entities.ContainsKey(target)) return EntityTitle(target, state);
            }
            if ((model.ExternalReferences.Contains(property) || link.AllowOutsideSnapshot) &&
                options.ReferenceName?.Invoke(type, id) is { } label) return label;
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
                    foreach (var property in row.Properties) details.Add(new(ChangeDetailKind.PropertyChanged, key, presenter.TypeTitle(key.Type), addedTitle, property.Key, presenter.PropertyTitle(key.Type, property.Key), "-", presenter.Value(key, property.Key, property.Value, display)));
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
                    details.Add(new(ChangeDetailKind.PropertyChanged, key, presenter.TypeTitle(key.Type), title, property, presenter.PropertyTitle(key.Type, property), presenter.Value(key, property, entity.Properties[property], display), presenter.Value(key, property, op.Value, display)));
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
                    fields.AddRange(change.Current.Properties.Select(x => new WorkFieldChange(x.Key, presenter.PropertyTitle(change.Key.Type, x.Key), "-", presenter.Value(change.Key, x.Key, x.Value, current))));
            else if (kind == WorkItemKind.Modify)
                fields.AddRange(change.Properties.Select(x => new WorkFieldChange(x.Property, presenter.PropertyTitle(change.Key.Type, x.Property), presenter.Value(change.Key, x.Property, x.Before, original), presenter.Value(change.Key, x.Property, x.After, current))));
            return new WorkItem(kind, change.Key, presenter.TypeTitle(change.Key.Type), presenter.EntityTitle(change.Key, kind == WorkItemKind.Create ? current : original), presenter.WorkTitle(kind, change.Key.Type), fields);
        })];
    }
}
