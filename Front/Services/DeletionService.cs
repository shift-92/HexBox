using Common.Ticket.Engine;
using Front.Services.Ticket;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;
using System.Text.Json;

namespace Front.Services;

public class DeletionService(TicketEditor editor, TableModelRegistry registry) : IDeletionService
{
    public Task<DeletePreview> PreviewDeleteAsync(TableKey root, CancellationToken ct) => Preview([root], "delete", ct);

    public Task<DeletePreview> PreviewRestoreAsync(TableKey root, CancellationToken ct) => Preview([root], "restore", ct);

    public Task<DeletePreview> PreviewDeleteManyAsync(IReadOnlyList<TableKey> roots, CancellationToken ct) => Preview(roots, "deleteMany", ct);

    private Task<DeletePreview> Preview(IReadOnlyList<TableKey> roots, string kind, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var session = editor.Session ?? throw new InvalidOperationException("Заявка уже закрыта.");
        var selected = roots.Select(key => new EntityKey(key.ObjectType, key.Id)).ToList();
        if (selected.Count == 0) return Task.FromResult(new DeletePreview(false, "Объекты не выбраны.", [], []));
        var root = selected[0];
        var many = kind == "deleteMany";
        var command = new ChangeCommand
        {
            TicketId = session.Id, ActionId = Guid.NewGuid(), ExpectedSequence = session.Sequence, Kind = kind, Title = "Предпросмотр",
            Entity = many ? null : root, Entities = many ? selected : []
        };
        DeletionObject Describe(EntityKey key) => new(registry.Get(key.Type).Title, session.Presenter.EntityTitle(key, session.Current));
        var objects = selected.Select(Describe).ToArray();

        DependencyGroup[] Dependencies(IEnumerable<EntityKey> keys) => keys.SelectMany(key => session.Schema.Get(key.Type).References
                .Where(r => r.TargetType == root.Type && session.Current.Entities[key].Properties[r.Property] is { ValueKind: JsonValueKind.String } fk && fk.GetGuid() == root.Id)
                .Select(r => (key.Type, r.Property)))
            .GroupBy(link => link)
            .Select(g => new DependencyGroup(registry.Get(g.Key.Type).Title, g.Key.Type, g.Key.Property, root.Id, g.Count())).ToArray();
        try
        {
            var plan = session.Planner.Plan(command, session.Original, session.Current, session.Actions, session.Sequence);
            session.Engine.Apply(session.Current, plan.Operations);
            var affected = plan.Operations.Select(op => Patch.Parse(op.Path)).ToLookup(path => path.Key);
            var selectedKeys = selected.ToHashSet();
            return Task.FromResult(new DeletePreview(true, null, many ? [] : Dependencies(affected.Select(group => group.Key)),
                [.. affected.Select(group => new TableKey(group.Key.Type, group.Key.Id))], session.Sequence.ToString(System.Globalization.CultureInfo.InvariantCulture))
            {
                SelectedObjects = objects,
                Effects = [.. affected.Where(group => !selectedKeys.Contains(group.Key)).Select(group => new DependencyEffect(Describe(group.Key),
                    [.. group.Where(path => path.Part == "property").Select(path => session.Presenter.PropertyTitle(group.Key.Type, path.Property!))]))]
            });
        }
        catch (ChangeValidationException ex)
        {
            var reason = ex.Message;
            if (ex is DeletionValidationException error)
            {
                var item = Describe(error.Entity);
                var field = error.Property is null ? "" : $" (поле «{session.Presenter.PropertyTitle(error.Entity.Type, error.Property)}»)";
                reason = $"{error.Reason} {item.TypeTitle} «{item.Name}»{field}.";
            }
            var dependencies = kind == "delete" ? Dependencies(session.Current.Entities.Values.Where(row => !row.IsDeleted).Select(row => row.Key)) : [];
            return Task.FromResult(new DeletePreview(false, reason, dependencies, []) { SelectedObjects = objects });
        }
    }
}
