using Common.Interfaces.Models;
using IpModel = Common.Models.Ip.Ip;
using static Common.Models.ModelDescription;

namespace Common.Models.Rule;

public sealed class NetworkDescriptions(Func<IModel, string, bool> read, Func<Type, Guid, IModel?>? find = null)
{
    public static NetworkDescriptions Full { get; } = new((_, _) => true);

    public string? TryFormat(IModel row, bool shortLabel = false) => row switch
    {
        IpModel ip when !shortLabel => Format(ip),
        RuleServerNet rule => Format(rule, shortLabel),
        RuleExternalNet rule => Format(rule),
        RuleExternalIp range => Format(range, shortLabel),
        RuleNetObjectSubnet link => Format(link, shortLabel),
        RuleUserNet rule => Format(rule, shortLabel),
        RuleUserNetAccess access => Format(access, shortLabel),
        _ => null
    };

    private T? Lookup<T>(Guid? id, Func<T?> navigation) where T : class, IModel =>
        find is null ? navigation() : id.HasValue ? find(typeof(T), id.Value) as T : null;

    private T? Related<T>(IModel row, string field, Guid? id, Func<T?> navigation) where T : class, IModel =>
        read(row, field) ? Lookup(id, navigation) : null;

    private string? ReferenceText<T>(IModel row, string field, Guid? id, Func<T?> navigation, Func<T, string?> text) where T : class, IModel
    {
        if (!read(row, field)) return null;
        var target = Lookup(id, navigation);
        return target is null ? NameOrId(null, id.GetValueOrDefault()) : text(target);
    }

    private string? Name<T>(T? row) where T : class, IModel, IName =>
        row is not null && read(row, nameof(row.Name)) ? row.Name : null;

    private string? Address(IpModel? ip) => ip is not null && read(ip, nameof(ip.Address)) ? ip.Address : null;

    private string? HardwareName(IHardwareProfile? profile) => profile is null ? null :
        Name(Related(profile, nameof(profile.Id), profile.Id, () => profile.Hardware));

    public string Format(IpModel ip)
    {
        var type = Related(ip, nameof(ip.TypeId), ip.TypeId, () => ip.Type);
        var owner = HardwareName(Related(ip, nameof(ip.ServerId), ip.ServerId, () => ip.Server))
            ?? HardwareName(Related(ip, nameof(ip.BackupId), ip.BackupId, () => ip.Backup))
            ?? HardwareName(Related(ip, nameof(ip.ShdId), ip.ShdId, () => ip.Shd))
            ?? HardwareName(Related(ip, nameof(ip.SanId), ip.SanId, () => ip.San))
            ?? Name(Related(ip, nameof(ip.VmId), ip.VmId, () => ip.Vm))
            ?? Name(Related(ip, nameof(ip.ClusterId), ip.ClusterId, () => ip.Cluster))
            ?? HardwareName(Related(ip, nameof(ip.OtherId), ip.OtherId, () => ip.Other));
        return Join(Address(ip), Name(type), owner);
    }

    public string Format(RuleNetObjectSubnet link, bool shortLabel = false)
    {
        var name = ReferenceText(link, nameof(link.ObjectId), link.ObjectId, () => link.Object, Name);
        var subnetText = ReferenceText(link, nameof(link.SubnetId), link.SubnetId, () => link.Subnet, subnet =>
        {
            var mask = read(subnet, nameof(subnet.Mask)) ? subnet.Mask : null;
            return shortLabel ? mask : Join(mask, Name(Related(subnet, nameof(subnet.VrfId), subnet.VrfId, () => subnet.Vrf)));
        });
        return Join(name, subnetText);
    }

    private string? Protocol(IModel row, EnumPortType protocol, int? start, int? end)
    {
        if (!read(row, nameof(RuleServerNet.PortType))) return null;
        var ports = RuleRanges.Ports(protocol, read(row, nameof(RuleServerNet.StartPort)) ? start : null,
            read(row, nameof(RuleServerNet.EndPort)) ? end : null);
        if (!ports.Start.HasValue) return protocol.ToString();
        return ports.End.HasValue ? $"{protocol} {ports.Start}-{ports.End}" : $"{protocol} {ports.Start}";
    }

    public string Format(RuleServerNet rule, bool shortLabel = false)
    {
        var source = ReferenceText(rule, nameof(rule.SourceId), rule.SourceId, () => rule.Source, Address)
            ?? ReferenceText(rule, nameof(rule.ObjectSourceId), rule.ObjectSourceId, () => rule.ObjectSource, Name);
        var target = ReferenceText(rule, nameof(rule.TargetId), rule.TargetId, () => rule.Target, Address)
            ?? ReferenceText(rule, nameof(rule.ObjectTargetId), rule.ObjectTargetId, () => rule.ObjectTarget, Name);
        return Join(Route(source, target), Protocol(rule, rule.PortType, rule.StartPort, rule.EndPort),
            !shortLabel && read(rule, nameof(rule.Description)) ? rule.Description : null);
    }

    public string Format(RuleExternalNet rule)
    {
        var source = ReferenceText(rule, nameof(rule.IpId), rule.IpId, () => rule.Ip, Address);
        if (!string.IsNullOrWhiteSpace(source) && read(rule, nameof(rule.Port)))
            source = $"{source}:{rule.Port}";
        return Join(Route(source, Name(rule)), Protocol(rule, rule.PortType, rule.StartPort, rule.EndPort));
    }

    public string Format(RuleExternalIp range, bool shortLabel = false)
    {
        var rule = ReferenceText(range, nameof(range.RuleId), range.RuleId, () => range.Rule, Format);
        var start = read(range, nameof(range.Ip)) ? range.Ip : null;
        if (shortLabel) return Join(rule, start);
        var end = read(range, nameof(range.EndIp)) ? range.EndIp : null;
        var addresses = string.IsNullOrWhiteSpace(start) ? end :
            string.IsNullOrWhiteSpace(end) || start == end ? start : $"{start}–{end}";
        return Join(rule, addresses);
    }

    public string Format(RuleUserNet rule, bool shortLabel = false)
    {
        var system = ReferenceText(rule, nameof(rule.ItSystemId), rule.ItSystemId, () => rule.ItSystem, Name);
        var groupText = ReferenceText(rule, nameof(rule.GroupId), rule.GroupId, () => rule.Group,
            group => Join(Name(group), !shortLabel && read(group, nameof(group.Description)) ? group.Description : null));
        return Join(system, groupText);
    }

    public string Format(RuleUserNetAccess access, bool shortLabel = false)
    {
        var rule = ReferenceText(access, nameof(access.UserNetId), access.UserNetId, () => access.UserNet, parent => Format(parent, shortLabel: true));
        var ip = ReferenceText(access, nameof(access.IpId), access.IpId, () => access.Ip, Address);
        return Join(rule, ip, Protocol(access, access.PortType, access.StartPort, access.EndPort),
            !shortLabel && read(access, nameof(access.Description)) ? access.Description : null);
    }
}
