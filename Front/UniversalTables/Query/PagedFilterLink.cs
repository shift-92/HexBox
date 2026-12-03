using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;
using System.Text.Json;

namespace Front.UniversalTables.Query;

internal static class PagedFilterLink
{
    public static string? Encode(IReadOnlyDictionary<string, PagedFilterValue> filters)
    {
        var state = new QueryState();
        foreach (var (field, filter) in filters)
        {
            if (filter.Selected.Length > 0)
                state.Filters.Add(new(field, FilterOperator.Array, [.. filter.Selected]));
            else if (filter.Periods.Length > 0 || filter.IncludeEmptyDate)
            {
                var values = filter.Periods.Select(period => JsonSerializer.SerializeToElement(period, TableJson.Options)).ToList();
                if (filter.IncludeEmptyDate) values.Add(JsonSerializer.SerializeToElement<CalendarPeriod?>(null));
                state.Filters.Add(new(field, FilterOperator.DateTree, values));
            }
            else if (filter.Dates != default)
            {
                var (from, through) = filter.Dates;
                var op = from is null ? FilterOperator.LessOrEqual : through is null ? FilterOperator.GreaterOrEqual : FilterOperator.Between;
                var values = new[] { from, through }.Where(date => date.HasValue).Select(date => JsonSerializer.SerializeToElement(date)).ToList();
                state.Filters.Add(new(field, op, values));
            }
            else
                state.Filters.Add(new(field, filter.Exact ? FilterOperator.Equal : FilterOperator.Contains, [JsonSerializer.SerializeToElement(filter.Text)]));
        }
        return QueryLinkCodec.EncodeFilter(state);
    }

    public static bool Restore<T>(string? encoded, IReadOnlyList<PagedTableColumn<T>> columns, Dictionary<string, PagedFilterValue> filters)
    {
        filters.Clear();
        try
        {
            var state = QueryLinkCodec.DecodeFilter(encoded);
            if (state.Version != 1 || state.Filters is null) return false;
            var complete = state.AdvancedFilter is null;
            foreach (var rule in state.Filters)
            {
                var column = columns.FirstOrDefault(c => c.Field == rule?.ColumnId);
                if (column is null || rule?.Values is null) { complete = false; continue; }
                try
                {
                    if (Read(rule, column) is { } filter) filters[column.Field] = filter;
                    else complete = false;
                }
                catch (Exception ex) when (ex is JsonException or FormatException) { complete = false; }
            }
            return complete;
        }
        catch (Exception ex) when (ex is JsonException or FormatException) { return false; }
    }

    private static PagedFilterValue? Read<T>(FilterRule rule, PagedTableColumn<T> column)
    {
        var values = rule.Values;
        if (values.Count == 0) return null;
        if (column.Kind == PagedFilterKind.Date)
        {
            if (rule.Operator == FilterOperator.DateTree)
            {
                List<CalendarPeriod> periods = [];
                var empty = false;
                foreach (var value in values)
                {
                    if (value.ValueKind == JsonValueKind.Null) empty = true;
                    else if (value.Deserialize<CalendarPeriod>(TableJson.Options) is { } period && period.Start <= period.End)
                        periods.Add(period);
                    else return null;
                }
                if (empty && typeof(T).GetProperty(column.Field)?.PropertyType == typeof(DateTime)) return null;
                return new() { Periods = [.. periods], IncludeEmptyDate = empty };
            }
            var dates = rule.Operator switch
            {
                FilterOperator.GreaterOrEqual when values.Count == 1 => new TableDateRange(values[0].Deserialize<DateOnly>(), null),
                FilterOperator.LessOrEqual when values.Count == 1 => new TableDateRange(null, values[0].Deserialize<DateOnly>()),
                FilterOperator.Between when values.Count == 2 => new TableDateRange(values[0].Deserialize<DateOnly>(), values[1].Deserialize<DateOnly>()),
                _ => default
            };
            return dates == default || dates.From > dates.Through ? null : new(Dates: dates);
        }
        if (rule.Operator == FilterOperator.Array)
        {
            var type = typeof(T).GetProperty(column.Field)?.PropertyType;
            if (type is null) return null;
            // Проверяем JSON-тип до передачи выбранных значений в серверный запрос.
            foreach (var value in values) value.Deserialize(type);
            return new() { Selected = [.. values] };
        }
        if (values.Count != 1 || values[0].ValueKind != JsonValueKind.String ||
            rule.Operator != FilterOperator.Equal && (rule.Operator != FilterOperator.Contains || column.Kind != PagedFilterKind.Text))
            return null;
        var manual = new PagedFilterValue(values[0].GetString()!, Exact: rule.Operator == FilterOperator.Equal);
        return manual.Condition(column.Field, column.Kind, 0, []) is null ? null : manual;
    }
}
