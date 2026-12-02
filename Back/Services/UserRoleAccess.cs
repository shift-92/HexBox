using System.Reflection;

namespace Back.Services;

internal static class UserRoleAccess
{
    public static IQueryable<Role> Roles(DataContext db, Guid userId)
    {
        var allUsers = EnumRole.AllUser.ToGuid();
        return db.Set<Role>().Where(r => r.Id == allUsers || r.Users.Any(u => u.UserId == userId)
            || r.Teams.Any(t => t.Team.TeamUsers.Any(u => u.UserId == userId)));
    }

    public static bool Allows(MemberInfo member, List<Role> roles, EnumLevelAccess level)
    {
        var access = member.GetCustomAttribute<AccessAttribute>();
        return access != null && access.Levels.HasFlag(level)
            && roles.Any(r => r.Id == EnumRole.Administrator.ToGuid() || r.Accesses.Any(a =>
                a.Level.HasFlag(level) && access.Access.StartsWith(a.Access, StringComparison.OrdinalIgnoreCase)));
    }
}
