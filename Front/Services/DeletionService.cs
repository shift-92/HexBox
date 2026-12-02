using Common.Ticket.Engine;
using Common.Ticket.Metadata;
using Front.Services.Ticket;
using System.Text.Json;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.Services;

public class DeletionService(TicketEditor editor, TableModelRegistry registry) : IDeletionService
{
    public Task<DeletePreview> PreviewDeleteAsync(TableKey root, CancellationToken ct) => PreviewAsync(root, false, ct);

    public Task<DeletePreview> PreviewRestoreAsync(TableKey root, CancellationToken ct) => PreviewAsync(root, true, ct);

    public Task<DeletePreview> PreviewDeleteManyAsync(IReadOnlyList<TableKey> roots, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var session = editor.Session ?? throw new InvalidOperationException("Заявка уже закрыта.");
        var command = new ChangeCommand
        {
            TicketId = session.Id,
            ActionId = Guid.NewGuid(),
            ExpectedSequence = session.Sequence,
            Kind = "deleteMany",
            Title = "Предпросмотр",
            Entities = [.. roots.Select(k => new EntityKey(k.ObjectType, k.Id))]
        };
        try
        {
            var plan = session.Planner.Plan(command, session.Original, session.Current, session.Actions, session.Sequence);
            session.Engine.Apply(session.Current, plan.Operations);
            var selected = roots.ToHashSet();
            var affected = plan.Operations.Select(op => Patch.Parse(op.Path)).GroupBy(p => new TableKey(p.Key.Type, p.Key.Id)).ToArray();
            return Task.FromResult(new DeletePreview(true, null, [], [.. affected.Select(g => g.Key)], session.Sequence.ToString(System.Globalization.CultureInfo.InvariantCulture))
            {
                Effects = [.. affected.Where(g => !selected.Contains(g.Key)).Select(g => new DependencyEffect(registry.Get(g.Key.ObjectType).Title,
                    g.Key, [.. g.Where(p => p.Part == "property").Select(p => p.Property!)]))]
            });
        }
        catch (ChangeValidationException e) { return Task.FromResult(new DeletePreview(false, e.Message, [], [])); }
    }

    private Task<DeletePreview> PreviewAsync(TableKey root, bool restore, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var session = editor.Session ?? throw new InvalidOperationException("Заявка уже закрыта.");
        var command = new ChangeCommand
        {
            TicketId = session.Id,
            ActionId = Guid.NewGuid(),
            ExpectedSequence = session.Sequence,
            Entity = new EntityKey(root.ObjectType, root.Id),
            Kind = restore ? "restore" : "delete",
            Title = "Предпросмотр"
        };
        DependencyGroup[] Dependencies(IEnumerable<EntityKey> keys) => keys
            .SelectMany(key => session.Schema.Get(key.Type).References
                .Where(r => r.TargetType == root.ObjectType && session.Current.Entities[key].Properties[r.Property] is { ValueKind: JsonValueKind.String } fk && fk.GetGuid() == root.Id)
                .Select(r => (key.Type, r.Property)))
            .GroupBy(link => link)
            .Select(g => new DependencyGroup(registry.Get(g.Key.Type).Title, g.Key.Type, g.Key.Property, root.Id, g.Count())).ToArray();
        try
        {
            var plan = session.Planner.Plan(command, session.Original, session.Current, session.Actions, session.Sequence);
            session.Engine.Apply(session.Current, plan.Operations);
            var affected = plan.Operations.Select(op => Patch.Parse(op.Path).Key).Distinct().ToArray();
            return Task.FromResult(new DeletePreview(true, null, Dependencies(affected), [.. affected.Select(k => new TableKey(k.Type, k.Id))]));
        }
        catch (ChangeValidationException e)
        {
            var dependencies = restore ? [] : Dependencies(session.Current.Entities.Values.Where(row => !row.IsDeleted).Select(row => row.Key));
            return Task.FromResult(new DeletePreview(false, e.Message, dependencies, []));
        }
    }
}
