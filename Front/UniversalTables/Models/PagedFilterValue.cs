using Front.UniversalTables.Configuration;
using Front.UniversalTables.Query;
using System.Globalization;
using System.Text.Json;

namespace Front.UniversalTables.Models;

public sealed record PagedValueCount(JsonElement Value, long Count);

public sealed record PagedFilterValue(string Text = "", TableDateRange Dates = default, bool Exact = false)
{
    public static PagedFilterValue Empty { get; } = new();
    public JsonElement[] Selected { get; init; } = [];
    public CalendarPeriod[] Periods { get; init; } = [];
    public bool IncludeEmptyDate { get; init; }

    public string? Condition(string field, PagedFilterKind kind, int offsetMinutes, List<string> values)
    {
        if (kind is PagedFilterKind.Date or PagedFilterKind.CalendarDate)
        {
            List<string> alternatives = [];
            if (IncludeEmptyDate) alternatives.Add($"{field} == null");
            foreach (var period in Periods) AddRange(new(period.Start, period.End));
            AddRange(Dates);
            return alternatives.Count == 0 ? null : $"({string.Join(" or ", alternatives)})";

            void AddRange(TableDateRange range)
            {
                if (range.From > range.Through) throw new FormatException("Конец периода раньше начала.");
                List<string> parts = [];
                if (kind == PagedFilterKind.CalendarDate)
                {
                    if (range.From is { } first) parts.Add($"{field} >= \"{first:yyyy-MM-dd}\"");
                    if (range.Through is { } last) parts.Add($"{field} <= \"{last:yyyy-MM-dd}\"");
                }
                else
                {
                    var (from, until) = range.UtcBounds(offsetMinutes);
                    if (from.HasValue) parts.Add($"{field} >= DateTime({from.Value.Ticks}L)");
                    if (until.HasValue) parts.Add($"{field} < DateTime({until.Value.Ticks}L)");
                }
                if (parts.Count > 0) alternatives.Add(string.Join(" and ", parts));
            }
        }
        var text = Text.Trim();
        if (text.Length == 0) return null;
        if (kind == PagedFilterKind.Guid)
            return Guid.TryParse(text, out var id) ? $"{field} == Guid(\"{id}\")" : throw new FormatException("Введите GUID или выберите объект.");
        if (kind is PagedFilterKind.Number or PagedFilterKind.Enum)
        {
            if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number))
                throw new FormatException("Введите число.");
            return kind == PagedFilterKind.Enum ? $"int({field}) == {number.ToString(CultureInfo.InvariantCulture)}"
                : $"{field} == {number.ToString(CultureInfo.InvariantCulture)}";
        }
        var argument = $"@{values.Count}";
        values.Add(text);
        return Exact || kind == PagedFilterKind.Choice ? $"{field} == {argument}" : $"({field} != null and {field}.Contains({argument}))";
    }
}
