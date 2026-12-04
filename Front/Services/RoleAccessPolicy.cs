using Common.Models.Role;
using Common.Models.Team;
using Common.Models.History;

namespace Front.Services;

internal static class RoleAccessPolicy
{
    internal static IReadOnlySet<string> Events { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Role.OBJECT_TYPE, RoleAccess.OBJECT_TYPE, RoleUser.OBJECT_TYPE, RoleTeam.OBJECT_TYPE, RoleService.OBJECT_TYPE, TeamUser.OBJECT_TYPE
    };

    internal static bool CanRead(WebDataService data, CurrentUserService user)
    {
        if (!CatalogFieldAccess.CanReadModel(user, data.Meta.MetaData.GetValueOrDefault(Role.OBJECT_TYPE)) ||
            !data.Meta.MetaData.TryGetValue(RoleAccess.OBJECT_TYPE, out var meta)) return false;
        bool Field(string name) => user.IsAccess(meta.Fields.FirstOrDefault(field => field.Name == name), EnumLevelAccess.Read);
        return Field(nameof(RoleAccess.RoleId)) && Field(nameof(RoleAccess.Access)) && Field(nameof(RoleAccess.Level));
    }

    internal static bool CanReadHistory(MetaDataService meta, CurrentUserService user, AccessHistorySection section)
    {
        if (!meta.MetaData.TryGetValue(section.Type, out var model) || !user.IsAccess(model, EnumLevelAccess.History)) return false;
        return section.Fields.All(name => model.Fields.FirstOrDefault(field => field.Name == name) is { } field &&
            user.IsAccess(field, EnumLevelAccess.Read) && user.IsAccess(field, EnumLevelAccess.History));
    }

    internal static bool CanChange(WebDataService data, CurrentUserService user, Guid roleId, EnumLevelAccess operation)
    {
        if (!RoleGuid.AllowsCustomAccesses(roleId) || !CanRead(data, user) ||
            !user.IsAccess(data.Meta.MetaData[RoleAccess.OBJECT_TYPE], operation)) return false;
        bool CanWrite(string field) => CatalogFieldAccess.CanWrite(data, user, RoleAccess.OBJECT_TYPE, field, creating: operation == EnumLevelAccess.Add);
        return operation switch
        {
            EnumLevelAccess.Add => CanWrite(nameof(RoleAccess.RoleId)) && CanWrite(nameof(RoleAccess.Access)) && CanWrite(nameof(RoleAccess.Level)),
            EnumLevelAccess.Write => CanWrite(nameof(RoleAccess.Level)),
            EnumLevelAccess.Remove => true,
            _ => false
        };
    }
}
