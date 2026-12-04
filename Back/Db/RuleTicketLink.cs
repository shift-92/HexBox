using Common.Ticket.Services;

namespace Back.Db;

internal sealed class RuleTicketLink
{
    public required string RuleType { get; init; }
    public Guid RuleId { get; init; }
    public Guid TicketId { get; init; }
    public bool Created { get; init; }
    public Ticket Ticket { get; init; } = null!;

    internal static IEnumerable<RuleTicketLink> FromChanges(Guid ticketId, EditorState final, IReadOnlyList<EntityDifference> changes)
    {
        Dictionary<EntityKey, bool> rules = [];
        void IncludeParent(TicketEntityState? address)
        {
            if (address?.Properties.TryGetValue(nameof(RuleExternalIp.RuleId), out var value) != true) return;
            var parent = new EntityKey(RuleExternalNet.OBJECT_TYPE, value.GetGuid());
            if (final.Entities.TryGetValue(parent, out var row) && !row.IsDeleted) rules.TryAdd(parent, false);
        }

        foreach (var change in changes)
        {
            if (change.Key.Type == RuleExternalIp.OBJECT_TYPE)
            {
                IncludeParent(change.Original);
                if (!change.Current.IsDeleted) IncludeParent(change.Current);
            }
            else if (change.Key.Type is RuleServerNet.OBJECT_TYPE or RuleExternalNet.OBJECT_TYPE or RuleUserNetAccess.OBJECT_TYPE &&
                change.Kind != EntityChangeKind.Deleted)
            {
                rules[change.Key] = change.Kind == EntityChangeKind.Added;
            }
        }
        return rules.Select(pair => new RuleTicketLink
        {
            TicketId = ticketId, RuleType = pair.Key.Type, RuleId = pair.Key.Id, Created = pair.Value
        });
    }
}
