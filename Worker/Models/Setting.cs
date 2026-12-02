using System.Text.Json.Serialization;

namespace Worker.Models;

public class Setting
{
    public int[] Hours { get; set; } = [];
    public int Interval { get; set; }
    public bool Enable { get; set; }
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(Setting))]
public partial class SettingSerializerContext : JsonSerializerContext
{
}