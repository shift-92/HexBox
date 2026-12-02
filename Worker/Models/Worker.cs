using System.Text.Json;
using System.Text.Json.Serialization;

namespace Worker.Models;

public class Worker
{
    public string Name { get; set; } = string.Empty;
    public string? Setting { get; set; }
    public Setting? Set => Setting == null ? null : JsonSerializer.Deserialize(Setting, SettingSerializerContext.Default.Setting);
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(Worker[]))]
public partial class WorkerArraySerializerContext : JsonSerializerContext
{
}