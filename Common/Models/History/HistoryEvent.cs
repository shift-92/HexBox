namespace Common.Models.History;

public sealed record HistoryEvent(Guid Id, DateTime DateTimeUtc, Guid UserId, EnumHistoryType Action,
    HistoryFieldChange[] Changes)
{
    public static string[] TypesFor(string type) => type == HardwareMain.OBJECT_TYPE
        ? [type, HardwareServer.OBJECT_TYPE, HardwareShd.OBJECT_TYPE, HardwareSan.OBJECT_TYPE, HardwareBackup.OBJECT_TYPE, HardwareOther.OBJECT_TYPE]
        : [type];
}

public sealed record HistoryFieldChange(string Field, bool HasBefore, string? Before, string? After, string? Comment);
