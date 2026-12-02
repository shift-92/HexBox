using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;

namespace Front.UniversalTables.Configuration;

public sealed class TableOptions
{
    public RenderFragment? CellLoadingTemplate { get; set; }
    public RenderFragment? BlockingOperationTemplate { get; set; }
    public CultureInfo? Culture { get; set; }
    public CultureInfo EffectiveCulture => Culture ?? CultureInfo.CurrentCulture;
    public string Format(object? value) => FormatValue(value, EffectiveCulture);

    internal static string FormatValue(object? value, CultureInfo? culture = null) => value switch
    {
        bool flag => flag ? "да" : "нет",
        Guid id when id == Guid.Empty => "",
        IFormattable formatted => formatted.ToString(null, culture) ?? "",
        _ => value?.ToString() ?? ""
    };

    internal static string FormatKey(Guid id, IReadOnlyDictionary<Guid, string>? keyNames) =>
        keyNames?.GetValueOrDefault(id) ?? FormatValue(id);

    internal static string FormatJsonValue(JsonElement value, Type? type, IReadOnlyDictionary<Guid, string>? keyNames = null) => value.ValueKind switch
    {
        JsonValueKind.True or JsonValueKind.False => FormatValue(value.GetBoolean()),
        JsonValueKind.String when (type == typeof(Guid) || type == typeof(Guid?)) && value.TryGetGuid(out var id) => FormatKey(id, keyNames),
        _ => value.ToString()
    };
}
