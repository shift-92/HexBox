using System.Text.Json;
using Front.UniversalTables.Models;

namespace Front.UniversalTables.Query;

internal static class QueryLinkCodec
{
    private sealed record Filters(int Version, List<FilterRule> Rules, FilterGroup? Group);

    private static string Encode<T>(T value) => Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(value, TableJson.Options));
    public static string? EncodeFilter(QueryState query) => query.Filters.Count == 0 && query.AdvancedFilter is null
        ? null : Encode(new Filters(query.Version, query.Filters, query.AdvancedFilter));
    public static string? EncodeSort(QueryState query) => query.Sorts.Count == 0 ? null : Encode(query.Sorts);

    public static QueryState DecodeFilter(string? encoded)
    {
        if (encoded is null) return new();
        var filters = JsonSerializer.Deserialize<Filters>(Convert.FromBase64String(encoded), TableJson.Options)
            ?? throw new JsonException("Пустой фильтр.");
        return new() { Version = filters.Version, Filters = filters.Rules, AdvancedFilter = filters.Group };
    }

    public static List<SortRule> DecodeSort(string? encoded)
    {
        if (encoded is null) return [];
        return JsonSerializer.Deserialize<List<SortRule>>(Convert.FromBase64String(encoded), TableJson.Options)
            ?? throw new JsonException("Пустая сортировка.");
    }
}
