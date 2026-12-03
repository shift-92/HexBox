using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HexBox.Diagnostics;

public readonly record struct ConsoleLine(long Number, DateTimeOffset Time, LogLevel Level, string Text);
public sealed record ConsoleCursor(Guid Instance, long Number);
public sealed record ConsoleBatch(ConsoleCursor Cursor, ConsoleLine[] Lines, long Skipped);

public sealed class ApplicationConsole : ILoggerProvider
{
    private const int Capacity = 500;
    private readonly ConsoleLine[] _lines = new ConsoleLine[Capacity];
    private readonly Lock _lock = new();
    private readonly Guid _instance = Guid.NewGuid();
    private long _number;

    public static void Register(ILoggingBuilder logging)
    {
        logging.Services.AddSingleton<ApplicationConsole>();
        logging.Services.AddSingleton<ILoggerProvider>(services => services.GetRequiredService<ApplicationConsole>());
    }

    public ILogger CreateLogger(string categoryName) => new ConsoleLogger(this, categoryName);
    public void Dispose() { }

    private void Append(LogLevel level, string text)
    {
        if (text.Length > 2000) text = string.Concat(text.AsSpan(0, 1999), "…");
        lock (_lock)
        {
            long number = ++_number;
            _lines[(number - 1) % Capacity] = new(number, DateTimeOffset.UtcNow, level, text);
        }
    }

    public ConsoleBatch Read(ConsoleCursor? cursor)
    {
        lock (_lock)
        {
            var after = cursor == null ? Math.Max(0, _number - 20)
                : cursor.Instance == _instance ? Math.Clamp(cursor.Number, 0, _number) : 0;
            var oldest = Math.Max(0, _number - Capacity);
            var first = Math.Max(oldest, after);
            var end = first;
            var chars = 0;
            // A Worker reply also travels through SignalR's 32 KiB inbound message limit.
            while (end < _number && end - first < 64)
            {
                var line = _lines[end % Capacity];
                if (chars + line.Text.Length > 3200) break;
                chars += line.Text.Length;
                end++;
            }
            var lines = new ConsoleLine[end - first];
            for (var i = 0; i < lines.Length; i++) lines[i] = _lines[(first + i) % Capacity];
            return new(new(_instance, end), lines, first - after);
        }
    }

    private sealed class ConsoleLogger(ApplicationConsole console, string category) : ILogger
    {
        private readonly bool _framework = category.StartsWith("Microsoft.", StringComparison.Ordinal)
            || category.StartsWith("System.", StringComparison.Ordinal);
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => level != LogLevel.None &&
            level >= (_framework && category != "Microsoft.Hosting.Lifetime" ? LogLevel.Warning : LogLevel.Information);

        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(level)) return;
            var message = formatter(state, exception);
            console.Append(level, exception == null ? message : $"{message}\n{exception.Message}");
        }
    }
}
