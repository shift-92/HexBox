namespace Common.Enums;

public enum EnumHardwareType : int
{
    ServerRack = 1,
    ServerBlade,
    Shd,
    ServerBackup,
    San,
    Chassis,
    Crypt,
    TapeLibrary,
    Reserve9,
    Reserve10,
    Reserve11,
    Reserve12,
    Reserve13,
    Reserve14,
    Reserve15,
    Reserve16,
    Reserve17,
    Reserve18,
    Reserve19,
    Reserve20,
    Reserve21,
    Reserve22,
    Reserve23,
    Reserve24,
    Reserve25,
    Reserve26,
    Reserve27,
    Reserve28,
    Reserve29,
    Reserve30
}

public static class HardwareTypeGuid
{
    public static Guid ToGuid(this EnumHardwareType role) => role switch
    {
        EnumHardwareType.ServerRack => Guid.Parse("00000000-0000-4000-8000-000000000001"),
        EnumHardwareType.ServerBlade => Guid.Parse("00000000-0000-4000-8000-000000000002"),
        EnumHardwareType.Shd => Guid.Parse("00000000-0000-4000-8000-000000000003"),
        EnumHardwareType.ServerBackup => Guid.Parse("00000000-0000-4000-8000-000000000004"),
        EnumHardwareType.San => Guid.Parse("00000000-0000-4000-8000-000000000005"),
        EnumHardwareType.Chassis => Guid.Parse("00000000-0000-4000-8000-000000000006"),
        EnumHardwareType.Crypt => Guid.Parse("00000000-0000-4000-8000-000000000007"),
        EnumHardwareType.TapeLibrary => Guid.Parse("00000000-0000-4000-8000-000000000008"),
        EnumHardwareType.Reserve9 => Guid.Parse("00000000-0000-4000-8000-000000000009"),
        EnumHardwareType.Reserve10 => Guid.Parse("00000000-0000-4000-8000-00000000000A"),
        EnumHardwareType.Reserve11 => Guid.Parse("00000000-0000-4000-8000-00000000000B"),
        EnumHardwareType.Reserve12 => Guid.Parse("00000000-0000-4000-8000-00000000000C"),
        EnumHardwareType.Reserve13 => Guid.Parse("00000000-0000-4000-8000-00000000000D"),
        EnumHardwareType.Reserve14 => Guid.Parse("00000000-0000-4000-8000-00000000000E"),
        EnumHardwareType.Reserve15 => Guid.Parse("00000000-0000-4000-8000-00000000000F"),
        EnumHardwareType.Reserve16 => Guid.Parse("00000000-0000-4000-8000-000000000010"),
        EnumHardwareType.Reserve17 => Guid.Parse("00000000-0000-4000-8000-000000000011"),
        EnumHardwareType.Reserve18 => Guid.Parse("00000000-0000-4000-8000-000000000012"),
        EnumHardwareType.Reserve19 => Guid.Parse("00000000-0000-4000-8000-000000000013"),
        EnumHardwareType.Reserve20 => Guid.Parse("00000000-0000-4000-8000-000000000014"),
        EnumHardwareType.Reserve21 => Guid.Parse("00000000-0000-4000-8000-000000000015"),
        EnumHardwareType.Reserve22 => Guid.Parse("00000000-0000-4000-8000-000000000016"),
        EnumHardwareType.Reserve23 => Guid.Parse("00000000-0000-4000-8000-000000000017"),
        EnumHardwareType.Reserve24 => Guid.Parse("00000000-0000-4000-8000-000000000018"),
        EnumHardwareType.Reserve25 => Guid.Parse("00000000-0000-4000-8000-000000000019"),
        EnumHardwareType.Reserve26 => Guid.Parse("00000000-0000-4000-8000-00000000001A"),
        EnumHardwareType.Reserve27 => Guid.Parse("00000000-0000-4000-8000-00000000001B"),
        EnumHardwareType.Reserve28 => Guid.Parse("00000000-0000-4000-8000-00000000001C"),
        EnumHardwareType.Reserve29 => Guid.Parse("00000000-0000-4000-8000-00000000001D"),
        EnumHardwareType.Reserve30 => Guid.Parse("00000000-0000-4000-8000-00000000001E"),

        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };

    public static List<Guid> GetList() => [.. Enum.GetValues<EnumHardwareType>().Select(x => x.ToGuid())];
}