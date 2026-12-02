using DirectoryGroup = Common.Models.Group.Group;
using ItSystemModel = Common.Models.ItSystem.ItSystem;
using Common.Interfaces.Models;
using Common.Models.Ip;
using Common.Models.Rule;
using Front.Models.Cmdb.ItSystem;
using IpModel = Common.Models.Ip.Ip;

namespace Front.Models.Cmdb.Rule;

internal static class RuleLabels
{
    internal static string? For(IModel row, Func<IModel, string, bool> read, Func<Type, Guid, IModel?> find)
    {
        string? Value<T>(IModel owner, string key, Guid? id, string field, Func<T, string?> text) where T : class, IModel =>
            id.HasValue && read(owner, key) && find(typeof(T), id.Value) is T target && read(target, field) ? text(target) : null;

        string? Address(string key, Guid? id) => Value<IpModel>(row, key, id, nameof(IpModel.Address), ip => ip.Address);
        string? ObjectName(string key, Guid? id) => Value<RuleNetObject>(row, key, id, nameof(RuleNetObject.Name), net => net.Name);
        string? Group(RuleUserNet rule) => Value<DirectoryGroup>(rule, nameof(rule.GroupId), rule.GroupId, nameof(DirectoryGroup.Name), group => group.Name);
        static string Join(params string?[] names) => string.Join(" / ", names.Where(name => !string.IsNullOrWhiteSpace(name)));
        string? label;
        switch (row)
        {
            case RuleServerNet rule:
                var source = Address(nameof(rule.SourceId), rule.SourceId) ?? ObjectName(nameof(rule.ObjectSourceId), rule.ObjectSourceId);
                var target = Address(nameof(rule.TargetId), rule.TargetId) ?? ObjectName(nameof(rule.ObjectTargetId), rule.ObjectTargetId);
                label = string.Join(" → ", new[] { source, target }.Where(name => name is not null));
                if (read(rule, nameof(rule.PortType)))
                {
                    if (rule.PortType != EnumPortType.ICMP && read(rule, nameof(rule.StartPort)) && rule.StartPort.HasValue)
                    {
                        label += $":{rule.StartPort}";
                        if (read(rule, nameof(rule.EndPort)) && rule.EndPort.HasValue) label += $"-{rule.EndPort}";
                    }
                    label = $"{label} {rule.PortType}".Trim();
                }
                break;
            case RuleNetObjectSubnet link:
                label = Join(ObjectName(nameof(link.ObjectId), link.ObjectId),
                    Value<Subnet>(link, nameof(link.SubnetId), link.SubnetId, nameof(Subnet.Mask), subnet => subnet.Mask));
                break;
            case RuleExternalNet rule:
                label = Join(read(rule, nameof(rule.Name)) ? rule.Name : null, Address(nameof(rule.IpId), rule.IpId));
                break;
            case RuleExternalIp range:
                label = Join(Value<RuleExternalNet>(range, nameof(range.RuleId), range.RuleId, nameof(RuleExternalNet.Name), rule => rule.Name),
                    read(range, nameof(range.Ip)) ? range.Ip : null);
                break;
            case RuleUserNet rule:
                label = Group(rule);
                break;
            case RuleUserNetAccess access:
                var userRule = read(access, nameof(access.UserNetId)) ? find(typeof(RuleUserNet), access.UserNetId) as RuleUserNet : null;
                label = Join(userRule is null ? null : Value<ItSystemModel>(userRule, nameof(userRule.ItSystemId), userRule.ItSystemId, nameof(ItSystemModel.Name), system => system.Name),
                    Address(nameof(access.IpId), access.IpId), userRule is null ? null : Group(userRule));
                break;
            default:
                return null;
        }
        return string.IsNullOrWhiteSpace(label) ? row.Id.ToString() : label;
    }
}
