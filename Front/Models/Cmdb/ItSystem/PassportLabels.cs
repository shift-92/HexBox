using RoleModel = Common.Models.Role.Role;
using Common.Models.Role;
using IChildUser = Common.Interfaces.IChildUser;
using TeamModel = Common.Models.Team.Team;
using DirectoryUser = Common.Models.User.User;
using Common.Interfaces.Models;
using Common.Models.ItSystem;
using Common.Models.Vm;
using Front.UniversalTables.Models;
using VmModel = Common.Models.Vm.Vm;

namespace Front.Models.Cmdb.ItSystem;

internal static class PassportLabels
{
    internal static bool Supports(IModel row) => row is VmDisk or VmAlias or VmSoftware or VmDnsName or VmOwner or VmAdmin or ItSystemTeam
        or RoleModel or Common.Models.Group.Group or Common.Models.Service.Service or Common.Models.Ticket.TicketType
        or RoleAccess or RoleService or Common.Models.Ticket.TicketApproval or DirectoryUser or IChildUser or RoleTeam or TeamModel;

    internal static ReferenceOption? For(IModel row, Func<IModel, string, bool> read, Func<Type, Guid, IModel?> find)
    {
        if (!Supports(row)) return null;
        string? Value(string field, string? text) => read(row, field) ? text : null;
        T? Parent<T>(string field, Guid? id) where T : class, IModel =>
            id.HasValue && read(row, field) ? find(typeof(T), id.Value) as T : null;
        string? Name<T>(string field, Guid? id) where T : class, IModel, IName =>
            Parent<T>(field, id) is { } target && read(target, nameof(IName.Name)) ? target.Name : null;
        string? Person(string field, Guid id) => Parent<DirectoryUser>(field, id) is { } user
            ? user.ReadableName(key => read(user, key)) : null;
        string? RoleName(string field, Guid id) => Parent<RoleModel>(field, id) is { } role && read(role, nameof(role.Name)) ? role.Name : null;
        static string Join(string? a, string? b) => string.Join(" / ", new[] { a, b }.Where(value => !string.IsNullOrWhiteSpace(value)));

        string? label;
        string? description;
        switch (row)
        {
            case DirectoryUser user:
                label = user.ReadableName(field => read(user, field));
                description = string.Join(" / ", new[] { label, Value(nameof(user.Login), user.Login), Value(nameof(user.Mail), user.Mail),
                    Value(nameof(user.Title), user.Title), Value(nameof(user.DepartmentName), user.DepartmentName) }.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
                break;
            case TeamModel teamRow:
                label = Value(nameof(teamRow.Name), teamRow.Name);
                description = Join(label, Value(nameof(teamRow.Description), teamRow.Description));
                break;
            case INameDescription named when row is RoleModel or Common.Models.Group.Group or Common.Models.Service.Service or Common.Models.Ticket.TicketType:
                label = Value(nameof(named.Name), named.Name);
                description = Join(label, Value(nameof(named.Description), named.Description));
                break;
            case RoleAccess grant:
                description = label = Value(nameof(grant.Access), grant.Access);
                break;
            case RoleService assignment:
                description = label = Join(RoleName(nameof(assignment.RoleId), assignment.RoleId),
                    Name<Common.Models.Service.Service>(nameof(assignment.ServiceId), assignment.ServiceId));
                break;
            case Common.Models.Ticket.TicketApproval approval:
                description = label = Join(Name<Common.Models.Ticket.TicketType>(nameof(approval.TypeId), approval.TypeId),
                    RoleName(nameof(approval.RoleId), approval.RoleId));
                break;
            case RoleTeam roleTeam:
                description = label = Join(RoleName(nameof(roleTeam.RoleId), roleTeam.RoleId), Name<TeamModel>(nameof(roleTeam.TeamId), roleTeam.TeamId));
                break;
            case RoleUser roleUser:
                description = label = Join(RoleName(nameof(roleUser.RoleId), roleUser.RoleId), Person(nameof(roleUser.UserId), roleUser.UserId));
                break;
            case IChildUser member:
                description = label = Person(nameof(member.UserId), member.UserId);
                break;
            case VmDisk disk:
                description = label = Join(Name<VmModel>(nameof(disk.VmId), disk.VmId), Value(nameof(disk.Number), disk.Number));
                break;
            case VmAlias alias:
                label = Value(nameof(alias.Name), alias.Name);
                description = Join(label, Name<VmModel>(nameof(alias.VmId), alias.VmId) ?? Name<Cluster>(nameof(alias.ClusterId), alias.ClusterId));
                break;
            case VmSoftware software:
                label = Value(nameof(software.Name), software.Name);
                description = Join(Name<VmModel>(nameof(software.VmId), software.VmId), label);
                break;
            case VmDnsName dns:
                label = Value(nameof(dns.Name), dns.Name);
                description = Join(Name<Cluster>(nameof(dns.ClusterId), dns.ClusterId), label);
                break;
            case VmAdmin admin:
                label = Person(nameof(admin.UserId), admin.UserId);
                description = Join(Name<VmModel>(nameof(admin.VmId), admin.VmId), label);
                break;
            case VmOwner owner:
                description = label = Person(nameof(owner.UserId), owner.UserId);
                break;
            case ItSystemTeam assignment:
                var team = Parent<TeamModel>(nameof(assignment.TeamId), assignment.TeamId);
                label = team is not null && read(team, nameof(team.Name)) ? team.Name : null;
                description = Join(label, team is not null && read(team, nameof(team.Description)) ? team.Description : null);
                break;
            default:
                return null;
        }
        if (string.IsNullOrWhiteSpace(label)) label = row.Id.ToString();
        return new(row.Id, label) { Item = row, Description = string.IsNullOrWhiteSpace(description) ? label : description };
    }
}
