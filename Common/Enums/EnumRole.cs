namespace Common.Enums;

public enum EnumRole : int
{
    Administrator = 1,
    AllUser = 2,
    OwnerItSystem = 3,
    Architect = 4,
    InformationSecurity = 5,
    NetworkInfrastructure = 6,
    ServerInfrastructure = 7,
    ManagerItSystem = 8,
    DirectorySyncOperator = 9
}

public static class RoleGuid
{
    public static Guid ToGuid(this EnumRole role) => role switch
    {
        EnumRole.Administrator => Guid.Parse("00000000-0000-4000-8000-000000000001"),
        EnumRole.AllUser => Guid.Parse("00000000-0000-4000-8000-000000000002"),
        EnumRole.OwnerItSystem => Guid.Parse("00000000-0000-4000-8000-000000000003"),
        EnumRole.Architect => Guid.Parse("00000000-0000-4000-8000-000000000004"),
        EnumRole.InformationSecurity => Guid.Parse("00000000-0000-4000-8000-000000000005"),
        EnumRole.NetworkInfrastructure => Guid.Parse("00000000-0000-4000-8000-000000000006"),
        EnumRole.ServerInfrastructure => Guid.Parse("00000000-0000-4000-8000-000000000007"),
        EnumRole.ManagerItSystem => Guid.Parse("00000000-0000-4000-8000-000000000008"),
        EnumRole.DirectorySyncOperator => Guid.Parse("00000000-0000-4000-8000-000000000009"),
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };

    public static List<Guid> GetList() => [.. Enum.GetValues<EnumRole>().Select(x => x.ToGuid())];

    public static bool AllowsCustomAccesses(Guid roleId) =>
        roleId != EnumRole.Administrator.ToGuid() && roleId != EnumRole.DirectorySyncOperator.ToGuid();
}
