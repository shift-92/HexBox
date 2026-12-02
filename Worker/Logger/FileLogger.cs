using System.Text.Json;

namespace Worker.Logger;

public class FileLogger(string path) : ILogger, IDisposable
{
    private readonly string _path = path;
    private static readonly Lock _lock = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => this;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (_lock)
        {
            File.AppendAllText($"{_path}\\cmdb-{DateTime.UtcNow:yyyy.MM.dd}.log",
                JsonSerializer.Serialize(new Log(DateTime.UtcNow, logLevel.ToString(), formatter(state, exception)), typeof(Log), LogContext.Default) + Environment.NewLine);
        }
    }

    public void Dispose() => GC.SuppressFinalize(this);
}