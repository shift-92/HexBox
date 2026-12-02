using System.Text.Json.Serialization;

namespace Worker.Models;


[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(Dictionary<string, DateTime>))]
[JsonSerializable(typeof(Guid[]))]
[JsonSerializable(typeof(string))]
public partial class WorkerSerializerContext : JsonSerializerContext
{
}