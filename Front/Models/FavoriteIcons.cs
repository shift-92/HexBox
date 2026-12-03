using System.Reflection;
using MudBlazor;

namespace Front.Models;

public static class FavoriteIcons
{
    public const string Default = "Filled.Star";
    private static readonly Dictionary<string, string> IconsByName =
        typeof(Icons.Material).GetNestedTypes().Append(typeof(Images))
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Select(field => (Name: type.Name + "." + field.Name, Icon: (string)field.GetRawConstantValue()!)))
            .OrderBy(item => item.Name, StringComparer.Ordinal)
            .ToDictionary(item => item.Name, item => item.Icon);

    public static IEnumerable<string> Names => IconsByName.Keys;
    public static string Resolve(string? name) => name is not null && IconsByName.TryGetValue(name, out var icon) ? icon : Icons.Material.Filled.Star;
    public static string NameOf(string? icon) => IconsByName.FirstOrDefault(item => item.Value == icon).Key ?? Default;
}
