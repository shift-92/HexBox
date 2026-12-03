using System.Text.Json;

namespace Common.Ticket.Models;

// В снимке заявки поле IP правила хранит GUID адреса либо ключ хоста до назначения адреса.
public static class DeferredRuleIp
{
    public static bool Supports(string type, string field) => type switch
    {
        RuleServerNet.OBJECT_TYPE => field is nameof(RuleServerNet.SourceId) or nameof(RuleServerNet.TargetId),
        RuleExternalNet.OBJECT_TYPE or RuleUserNetAccess.OBJECT_TYPE => field == nameof(RuleExternalNet.IpId),
        _ => false
    };

    public static EntityKey? Host(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object) return null;
        var host = value.Deserialize<EntityKey>(ChangeJson.Options);
        if (host.Type is not (Vm.OBJECT_TYPE or Cluster.OBJECT_TYPE) || host.Id == Guid.Empty || value.EnumerateObject().Count() != 2)
            throw new ChangeValidationException("Выберите сервер или кластер заявки.");
        return host;
    }

    public static IEnumerable<(TicketEntityState Rule, string Field, EntityKey Host)> Pending(EditorState state)
    {
        foreach (var row in state.Entities.Values.Where(row => !row.IsDeleted))
            foreach (var (field, value) in row.Properties)
                if (Supports(row.Key.Type, field) && Host(value) is { } host)
                    yield return (row, field, host);
    }

    public static string OwnerField(EntityKey host) => host.Type == Vm.OBJECT_TYPE ? nameof(Ip.VmId) : nameof(Ip.ClusterId);

    public static bool AllowsHost(string ruleType, bool isNewHost) => ruleType == RuleServerNet.OBJECT_TYPE || isNewHost;

    private static bool OwnedBy(TicketEntityState ip, EntityKey host) =>
        ip.Key.Type == Ip.OBJECT_TYPE && !ip.IsDeleted && ip.Properties.TryGetValue(OwnerField(host), out var value) &&
        value.ValueKind == JsonValueKind.String && value.GetGuid() == host.Id;

    public static void ValidateChoice(EditorState original, EditorState current, EditorState final, TicketEntityState rule,
        string field, JsonElement value, bool rollback)
    {
        if (Host(value) is not { } selected) return;
        if (!AllowsHost(rule.Key.Type, !original.Entities.ContainsKey(selected)))
            throw new ChangeValidationException("Отложить выбор IP можно для нового сервера или кластера заявки.");
        if (rule.Key.Type == RuleServerNet.OBJECT_TYPE)
        {
            var subnet = field == nameof(RuleServerNet.SourceId) ? nameof(RuleServerNet.ObjectSourceId) : nameof(RuleServerNet.ObjectTargetId);
            if (rule.Properties[subnet].ValueKind != JsonValueKind.Null)
                throw new ChangeValidationException("Для одной стороны правила нельзя выбрать одновременно хост и сетевой объект.");
        }
        if (rollback) return;
        var before = current.Entities.GetValueOrDefault(rule.Key)?.Properties.GetValueOrDefault(field);
        var previous = before.HasValue ? Host(before.Value) : null;
        if (selected != previous && final.Entities.Values.Any(ip => OwnedBy(ip, selected)))
            throw new ChangeValidationException("У хоста уже есть IP. Выберите конкретный адрес.");
    }
}
