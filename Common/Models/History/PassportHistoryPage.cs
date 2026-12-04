namespace Common.Models.History;

public sealed record PassportHistoryCursor(long Ticks, int Source, long Sequence);
public sealed record PassportHistoryType(string Code, string Title);
public sealed record PassportHistoryPage(PassportHistoryItem[] Items, PassportHistoryCursor? Next)
{
    public PassportHistoryType[] Types { get; init; } = [];
}
public sealed record PassportSnapshotPage(bool Exists, PassportHistoryType[] Types, string[] Columns,
    string?[][] Rows, long? Next);
public sealed record PassportHistoryItem(DateTime DateUtc, Guid? UserId, string ObjectTitle, string? ObjectName,
    EnumHistoryType? Action, PassportFieldChange[] Changes, Guid? TicketId = null);
public sealed record PassportFieldChange(string Title, string? Before, string? After);
