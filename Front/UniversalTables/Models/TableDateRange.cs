namespace Front.UniversalTables.Models;

public readonly record struct TableDateRange(DateOnly? From, DateOnly? Through)
{
    public (DateTime? FromUtc, DateTime? UntilUtc) UtcBounds(int offsetMinutes)
    {
        long Midnight(DateOnly day) => (long)day.DayNumber * TimeSpan.TicksPerDay - (long)offsetMinutes * TimeSpan.TicksPerMinute;
        DateTime Utc(long ticks) => new(Math.Clamp(ticks, 0, DateTime.MaxValue.Ticks), DateTimeKind.Utc);
        var end = Through is { } last ? Midnight(last) + TimeSpan.TicksPerDay : (long?)null;
        return (From is { } first ? Utc(Midnight(first)) : null, end <= DateTime.MaxValue.Ticks ? Utc(end.Value) : null);
    }
}
