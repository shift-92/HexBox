using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Worker.Logger;

public class Log(DateTime timeStamp, string level, string message)
{
    public DateTime Timestamp { get; private set; } = timeStamp;
    public string Level { get; private set; } = level;
    public string Message { get; private set; } = message;
}

[JsonSourceGenerationOptions, JsonSerializable(typeof(Log))]
public partial class LogContext : JsonSerializerContext
{
    static LogContext() => Default = new LogContext(GetOptions(Default));
    private static JsonSerializerOptions GetOptions(LogContext defaultContext) => new(defaultContext.GeneratedSerializerOptions!) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
}