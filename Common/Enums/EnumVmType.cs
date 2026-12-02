namespace Common.Enums;

public enum EnumVmType : int
{
    Physical = 1,
    Virtual
}

public static class VmTypeGuid
{
    public static Guid ToGuid(this EnumVmType role) => role switch
    {
        EnumVmType.Physical => Guid.Parse("00000000-0000-4000-8000-000000000001"),
        EnumVmType.Virtual => Guid.Parse("00000000-0000-4000-8000-000000000002"),
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };

    public static List<Guid> GetList() => [.. Enum.GetValues<EnumVmType>().Select(x => x.ToGuid())];
}