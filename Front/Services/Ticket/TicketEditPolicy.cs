using Common.Models.ItSystem;
using Common.Models.Vm;
using ItSystemModel = Common.Models.ItSystem.ItSystem;
using VmModel = Common.Models.Vm.Vm;
using IpModel = Common.Models.Ip.Ip;
using Common.Models.Rule;
using Front.Models.Cmdb.Ip;
using Front.Models.Cmdb.ItSystem;
using Front.Models.Cmdb.Rule;
using System.Text.Json;

namespace Front.Services.Ticket;

internal sealed record TicketEditPolicy(string[] Parents, string? SystemField = null, bool RequireParent = false)
{
    internal static readonly IReadOnlyDictionary<string, TicketEditPolicy> ByType = new Dictionary<string, TicketEditPolicy>(StringComparer.OrdinalIgnoreCase)
    {
        [ItSystemModel.OBJECT_TYPE] = new([]),
        [ItSystemTeam.OBJECT_TYPE] = new([nameof(ItSystemTeam.ItSystemId)], nameof(ItSystemTeam.ItSystemId)),
        [VmModel.OBJECT_TYPE] = new([nameof(VmModel.ClusterId)], nameof(VmModel.ItSystemId)),
        [Cluster.OBJECT_TYPE] = new([], nameof(Cluster.ItSystemId)),
        [VmDisk.OBJECT_TYPE] = new([nameof(VmDisk.VmId)], RequireParent: true),
        [VmSoftware.OBJECT_TYPE] = new([nameof(VmSoftware.VmId)], RequireParent: true),
        [VmAdmin.OBJECT_TYPE] = new([nameof(VmAdmin.VmId)], RequireParent: true),
        [VmDnsName.OBJECT_TYPE] = new([nameof(VmDnsName.ClusterId)], RequireParent: true),
        [VmAlias.OBJECT_TYPE] = new([nameof(VmAlias.VmId), nameof(VmAlias.ClusterId)], RequireParent: true),
        [IpModel.OBJECT_TYPE] = new([nameof(IpModel.VmId), nameof(IpModel.ClusterId)], RequireParent: true),
        [RuleServerNet.OBJECT_TYPE] = new([nameof(RuleServerNet.SourceId), nameof(RuleServerNet.TargetId)], RequireParent: true),
        [RuleExternalNet.OBJECT_TYPE] = new([nameof(RuleExternalNet.IpId)], RequireParent: true),
        [RuleExternalIp.OBJECT_TYPE] = new([nameof(RuleExternalIp.RuleId)], RequireParent: true),
        [RuleUserNet.OBJECT_TYPE] = new([nameof(RuleUserNet.ItSystemId)], nameof(RuleUserNet.ItSystemId)),
        [RuleUserNetAccess.OBJECT_TYPE] = new([nameof(RuleUserNetAccess.UserNetId)], RequireParent: true),
    };

    internal void Validate(TicketEntityState row)
    {
        if (RequireParent && !Parents.Any(field => row.Properties.TryGetValue(field, out var link) &&
            (IsLink(link) || DeferredRuleIp.Supports(row.Key.Type, field) && DeferredRuleIp.Host(link).HasValue)))
            throw new ChangeValidationException("Укажите родительский объект.");
    }

    internal static bool IsLink(JsonElement value) => value.ValueKind == JsonValueKind.String && value.TryGetGuid(out var id) && id != Guid.Empty;
}
