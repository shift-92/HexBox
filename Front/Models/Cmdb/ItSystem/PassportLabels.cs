using RoleModel = Common.Models.Role.Role;
using Common.Models.Role;
using IChildUser = Common.Interfaces.IChildUser;
using IChildItSystem = Common.Interfaces.IChildItSystem;
using ItSystemModel = Common.Models.ItSystem.ItSystem;
using TeamModel = Common.Models.Team.Team;
using Common.Models.Team;
using DirectoryUser = Common.Models.User.User;
using Common.Interfaces.Models;
using Common.Models.Agreement;
using Common.Models.Hardware;
using Common.Models.Handbook;
using Common.Models.Ip;
using Common.Models.ItSystem;
using Common.Models.Shd;
using Common.Models.Sys;
using Common.Models.Vm;
using Front.UniversalTables.Models;
using VmModel = Common.Models.Vm.Vm;
using static Common.Models.ModelDescription;

namespace Front.Models.Cmdb.ItSystem;

internal static class PassportLabels
{
    internal static bool Supports(IModel row) => row is VmDisk or VmAlias or VmSoftware or VmDnsName or VmOwner or VmAdmin or ItSystemTeam or ItSystemDependency
        or INameDescription or Agreement or HardwareModel or IHardwareProfile or ShdLun or ShdLunCluster or Subnet
        or RoleAccess or RoleService or Common.Models.Ticket.TicketApproval or DirectoryUser or IChildUser or RoleTeam
        or TeamGroup or CpuType or SiteType or RamType or FieldSetting;

    internal static ReferenceOption? For(IModel row, Func<IModel, string, bool> read, Func<Type, Guid, IModel?> find)
    {
        if (!Supports(row)) return null;
        string? Value(string field, string? text) => read(row, field) ? text : null;
        T? Parent<T>(string field, Guid? id, IModel? source = null) where T : class, IModel =>
            id.HasValue && read(source ?? row, field) ? find(typeof(T), id.Value) as T : null;
        string? Name<T>(string field, Guid? id) where T : class, IModel, IName =>
            Parent<T>(field, id) is { } target && read(target, nameof(IName.Name)) ? target.Name : null;
        (T? Target, string? Name) Reference<T>(string field, Guid id) where T : class, IModel, IName
        {
            if (!read(row, field)) return (null, null);
            if (find(typeof(T), id) is T target)
                return (target, read(target, nameof(target.Name)) ? NameOrId(target.Name, id) : null);
            return (null, NameOrId(null, id));
        }
        string? ReferenceName<T>(string field, Guid id) where T : class, IModel, IName => Reference<T>(field, id).Name;
        string? Person(string field, Guid id) => Parent<DirectoryUser>(field, id) is { } user
            ? user.ReadableName(key => read(user, key)) : null;
        (string Label, string Description) UserAssignment<T>(string field, Guid parentId, Guid userId, string? detail = null) where T : class, IModel, IName
        {
            var parent = ReferenceName<T>(field, parentId);
            if (!read(row, nameof(IChildUser.UserId))) return (Join(parent), Join(parent, detail));
            var user = find(typeof(DirectoryUser), userId) as DirectoryUser;
            var fullName = user?.ReadableFullName(key => read(user, key));
            var login = user is null || read(user, nameof(user.Login)) ? NameOrId(user?.Login, userId) : null;
            return (Join(parent, login), Join(parent, fullName, login, detail));
        }
        HardwareMain? Hardware(IHardwareProfile profile) => Parent<HardwareMain>(nameof(profile.Id), profile.Id, profile);
        string? StorageName(ShdLun? lun) =>
            lun is not null && Parent<HardwareShd>(nameof(lun.ShdId), lun.ShdId, lun) is { } shd &&
            Hardware(shd) is { } hardware && read(hardware, nameof(hardware.Name)) ? hardware.Name : null;
        (string Label, string Description) Assignment<T>(string? parent, string field, Guid id) where T : class, IModel, INameDescription
        {
            var (target, name) = Reference<T>(field, id);
            var detail = target is not null && read(target, nameof(target.Description)) ? target.Description : null;
            var label = Join(parent, name);
            return (label, Join(label, detail));
        }

        string? label;
        string? description;
        switch (row)
        {
            case DirectoryUser user:
                label = Value(nameof(user.Login), user.Login);
                description = Join(user.ReadableFullName(field => read(user, field)), label, Value(nameof(user.Mail), user.Mail));
                break;
            case TeamGroup group:
                label = Value(nameof(group.Name), group.Name);
                description = Join(label, Value(nameof(group.Id), group.Id.ToString()));
                break;
            case CpuType cpu:
                label = Value(nameof(cpu.Name), cpu.Name);
                description = CpuType.FormatDescription(label, Value(nameof(cpu.Frequency), cpu.Frequency),
                    read(cpu, nameof(cpu.Cores)) ? cpu.Cores : null);
                break;
            case IName simple when row is SiteType or RamType:
                description = label = Value(nameof(simple.Name), simple.Name);
                break;
            case FieldSetting setting:
                description = label = Join(Value(nameof(setting.Type), setting.Type), Value(nameof(setting.Field), setting.Field));
                break;
            case Agreement agreement:
                label = Value(nameof(agreement.Name), agreement.Name);
                description = Join(label, Name<AgreementType>(nameof(agreement.TypeId), agreement.TypeId),
                    Name<Contragent>(nameof(agreement.ContragentId), agreement.ContragentId));
                break;
            case HardwareModel model:
                label = Value(nameof(model.Name), model.Name);
                description = Join(Name<HardwareType>(nameof(model.TypeId), model.TypeId),
                    Name<HardwareVendor>(nameof(model.VendorId), model.VendorId), label);
                break;
            case IHardwareProfile profile:
                var hardware = Hardware(profile);
                label = hardware is not null && read(hardware, nameof(hardware.Name)) ? hardware.Name : null;
                description = Join(label, hardware is not null && read(hardware, nameof(hardware.InventoryNumber)) ? hardware.InventoryNumber : null);
                break;
            case ShdLun lun:
                label = Value(nameof(lun.Name), lun.Name);
                description = Join(StorageName(lun), label);
                break;
            case ShdLunCluster lunCluster:
                var (linkedLun, lunName) = Reference<ShdLun>(nameof(lunCluster.LunId), lunCluster.LunId);
                var clusterName = ReferenceName<VmVirtualizationCluster>(nameof(lunCluster.ClusterId), lunCluster.ClusterId);
                label = Join(clusterName, lunName);
                description = Join(clusterName, StorageName(linkedLun), lunName);
                break;
            case Subnet subnet:
                label = Value(nameof(subnet.Mask), subnet.Mask);
                description = Join(label, Value(nameof(subnet.Description), subnet.Description));
                break;
            case INameDescription named:
                label = Value(nameof(named.Name), named.Name);
                description = Join(label, Value(nameof(named.Description), named.Description));
                if (row is Common.Models.Handbook.Site site)
                    description = Join(description, Value(nameof(site.Address), site.Address));
                break;
            case RoleAccess grant:
                label = Join(ReferenceName<RoleModel>(nameof(grant.RoleId), grant.RoleId), Value(nameof(grant.Access), grant.Access));
                description = Join(label, read(grant, nameof(grant.Level)) ? RoleAccess.FormatLevel(grant.Level) : null);
                break;
            case RoleService assignment:
                (label, description) = Assignment<Common.Models.Service.Service>(ReferenceName<RoleModel>(nameof(assignment.RoleId), assignment.RoleId),
                    nameof(assignment.ServiceId), assignment.ServiceId);
                break;
            case Common.Models.Ticket.TicketApproval approval:
                var ticketType = ReferenceName<Common.Models.Ticket.TicketType>(nameof(approval.TypeId), approval.TypeId);
                var approvalRole = ReferenceName<RoleModel>(nameof(approval.RoleId), approval.RoleId);
                description = label = Join(ticketType, Value(nameof(approval.Order), approval.Order.ToString()), approvalRole);
                break;
            case RoleTeam roleTeam:
                (label, description) = Assignment<TeamModel>(ReferenceName<RoleModel>(nameof(roleTeam.RoleId), roleTeam.RoleId),
                    nameof(roleTeam.TeamId), roleTeam.TeamId);
                break;
            case RoleUser roleUser:
                (label, description) = UserAssignment<RoleModel>(nameof(roleUser.RoleId), roleUser.RoleId, roleUser.UserId);
                break;
            case TeamOwner teamOwner:
                (label, description) = UserAssignment<TeamModel>(nameof(teamOwner.TeamId), teamOwner.TeamId, teamOwner.UserId);
                break;
            case TeamUser teamUser:
                (label, description) = UserAssignment<TeamModel>(nameof(teamUser.TeamId), teamUser.TeamId, teamUser.UserId,
                    Value(nameof(teamUser.Groups), teamUser.Groups));
                break;
            case IChildUser member when row is IChildItSystem link:
                (label, description) = UserAssignment<ItSystemModel>(nameof(link.ItSystemId), link.ItSystemId, member.UserId);
                break;
            case IChildUser member:
                description = label = Person(nameof(member.UserId), member.UserId);
                break;
            case VmDisk disk:
                label = Join(ReferenceName<VmModel>(nameof(disk.VmId), disk.VmId), ReferenceName<ShdLun>(nameof(disk.LunId), disk.LunId),
                    Value(nameof(disk.Number), disk.Number));
                description = Join(label, Value(nameof(disk.Mount), disk.Mount));
                break;
            case VmAlias alias:
                label = Value(nameof(alias.Name), alias.Name);
                if (alias.VmId.HasValue && read(alias, nameof(alias.VmId)))
                    description = Join(label, "ВМ", Name<VmModel>(nameof(alias.VmId), alias.VmId));
                else if (alias.ClusterId.HasValue && read(alias, nameof(alias.ClusterId)))
                    description = Join(label, "Кластер", Name<Cluster>(nameof(alias.ClusterId), alias.ClusterId));
                else
                    description = label;
                break;
            case VmSoftware software:
                description = label = Join(ReferenceName<VmModel>(nameof(software.VmId), software.VmId),
                    Value(nameof(software.Name), software.Name));
                break;
            case VmDnsName dns:
                label = Value(nameof(dns.Name), dns.Name);
                description = Join(Name<Cluster>(nameof(dns.ClusterId), dns.ClusterId), label);
                break;
            case VmAdmin admin:
                (label, description) = UserAssignment<VmModel>(nameof(admin.VmId), admin.VmId, admin.UserId, Value(nameof(admin.Logins), admin.Logins));
                break;
            case VmOwner owner:
                (label, description) = UserAssignment<VmModel>(nameof(owner.VmId), owner.VmId, owner.UserId);
                break;
            case ItSystemTeam assignment:
                (label, description) = Assignment<TeamModel>(ReferenceName<ItSystemModel>(nameof(assignment.ItSystemId), assignment.ItSystemId),
                    nameof(assignment.TeamId), assignment.TeamId);
                break;
            case ItSystemDependency dependency:
                var parentName = ReferenceName<ItSystemModel>(nameof(dependency.ParentId), dependency.ParentId);
                var childName = ReferenceName<ItSystemModel>(nameof(dependency.ChildId), dependency.ChildId);
                label = Route(parentName, childName);
                description = ItSystemDependency.FormatDescription(parentName, childName);
                break;
            default:
                return null;
        }
        if (string.IsNullOrWhiteSpace(label)) label = row.Id.ToString();
        return new(row.Id, label) { Item = row, Description = string.IsNullOrWhiteSpace(description) ? label : description };
    }
}
