using Common.Ticket.Metadata;
using System.Reflection;
using System.Text.Json;

namespace Common.Ticket.Services;

public static class TicketRequiredFields
{
    public static bool IsEmpty(object? value) => value switch
    {
        null => true,
        string text => string.IsNullOrWhiteSpace(text),
        Guid id => id == Guid.Empty,
        DateTime date => date == default,
        DateOnly date => date == default,
        _ => false
    };

    public static Dictionary<string, string[]> ForRole(ModelRegistry registry, IReadOnlyList<string> grants)
    {
        Dictionary<string, string[]> fields = [];
        foreach (var model in registry.All)
        {
            var required = model.Properties.Values.Where(p => p.GetCustomAttribute<AccessAttribute>() is { } access &&
                access.Levels.HasFlag(EnumLevelAccess.TicketRequired) &&
                grants.Any(grant => access.Access.StartsWith(grant, StringComparison.OrdinalIgnoreCase)))
                .Select(p => p.Name).ToArray();
            if (required.Length > 0) fields.Add(model.Name, required);
        }
        if (fields.TryGetValue(Ip.OBJECT_TYPE, out var ipFields) && ipFields.Contains(nameof(Ip.Address)))
        {
            fields[Vm.OBJECT_TYPE] = [.. fields.GetValueOrDefault(Vm.OBJECT_TYPE) ?? [], nameof(Vm.Ips)];
            fields[Cluster.OBJECT_TYPE] = [.. fields.GetValueOrDefault(Cluster.OBJECT_TYPE) ?? [], nameof(Cluster.Ips)];
        }
        return fields;
    }

    public static IEnumerable<(EntityKey Entity, string Field)> Missing(ModelRegistry registry, EditorState state, IReadOnlyDictionary<string, string[]> fields, EnumTicketStatus? status = null)
    {
        HashSet<EntityKey> ownersWithIp = status == EnumTicketStatus.Project
            ? DeferredRuleIp.Pending(state).Select(endpoint => endpoint.Host).ToHashSet() : [];
        if (fields.TryGetValue(Ip.OBJECT_TYPE, out var ipFields) && ipFields.Contains(nameof(Ip.Address)))
        {
            foreach (var ip in state.Entities.Values.Where(row => row.Key.Type == Ip.OBJECT_TYPE && !row.IsDeleted))
            {
                if (!ip.Properties.TryGetValue(nameof(Ip.Address), out var address) || string.IsNullOrWhiteSpace(address.GetString())) continue;
                AddOwner(Vm.OBJECT_TYPE, nameof(Ip.VmId));
                AddOwner(Cluster.OBJECT_TYPE, nameof(Ip.ClusterId));

                void AddOwner(string type, string foreignKey)
                {
                    if (ip.Properties.TryGetValue(foreignKey, out var value) && value.ValueKind == JsonValueKind.String && value.TryGetGuid(out var id))
                        ownersWithIp.Add(new(type, id));
                }
            }
        }
        foreach (var row in state.Entities.Values)
        {
            if (row.IsDeleted || !fields.TryGetValue(row.Key.Type, out var required)) continue;
            var model = registry.Get(row.Key.Type);
            foreach (var field in required)
            {
                if (field == nameof(Vm.Ips) && row.Key.Type is Vm.OBJECT_TYPE or Cluster.OBJECT_TYPE)
                {
                    if (!ownersWithIp.Contains(row.Key)) yield return (row.Key, field);
                }
                else if (!row.Properties.TryGetValue(field, out var value) || IsEmpty(ScalarValues.Read(model.Properties[field], value)))
                    yield return (row.Key, field);
            }
        }
    }
}
