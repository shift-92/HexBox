using HexBox.Diagnostics;

namespace Front.Services;

public sealed record ApplicationConsoleEntry(string Source, Guid Instance, ConsoleLine Line);
public sealed record ApplicationConsoleSnapshot(ApplicationConsoleEntry[] Entries, string[] Unavailable, long Received, long Skipped);

public sealed class ApplicationConsoleFeed(ApplicationConsole local, EventHubService events, IHostApplicationLifetime lifetime)
{
    public const int Capacity = 500;
    public static IReadOnlyList<string> Sources { get; } = Array.AsReadOnly<string>(["Front", "Back", "Event", "Worker"]);
    private readonly ConsoleCursor?[] _cursors = new ConsoleCursor?[Sources.Count];
    private readonly Lock _lock = new();
    private readonly Queue<ApplicationConsoleEntry> _entries = new(Capacity);
    private long _nextRead;
    private ApplicationConsoleSnapshot _snapshot = new([], [], 0, 0);
    private Task<ApplicationConsoleSnapshot>? _refresh;

    public Task<ApplicationConsoleSnapshot> ReadAsync(CancellationToken reader)
    {
        lock (_lock)
        {
            long now = Environment.TickCount64;
            if (_refresh == null || _refresh.IsCompleted && now >= _nextRead)
            {
                _nextRead = now + 3000;
                _refresh = RefreshAsync();
            }
            return _refresh.WaitAsync(reader);
        }
    }

    private async Task<ApplicationConsoleSnapshot> RefreshAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.ApplicationStopping);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        var batches = await Task.WhenAll(Sources.Select(async (source, i) =>
        {
            try
            {
                return source == "Front" ? local.Read(_cursors[i])
                    : await events.ReadConsole(source, _cursors[i], timeout.Token).ConfigureAwait(false);
            }
            catch (Exception) when (!lifetime.ApplicationStopping.IsCancellationRequested) { return null; }
        })).ConfigureAwait(false);

        int added = 0;
        List<string> unavailable = [];
        var skipped = _snapshot.Skipped;
        for (int i = 0; i < Sources.Count; i++)
        {
            if (batches[i] is not { } batch) { unavailable.Add(Sources[i]); continue; }
            _cursors[i] = batch.Cursor;
            skipped += batch.Skipped;
            foreach (var line in batch.Lines)
            {
                if (_entries.Count == Capacity) _entries.Dequeue();
                _entries.Enqueue(new(Sources[i], batch.Cursor.Instance, line));
                added++;
            }
        }
        if (added == 0 && unavailable.SequenceEqual(_snapshot.Unavailable)) return _snapshot;

        // Retain the latest arrivals even when service clocks differ. Sort only the displayed copy.
        var entries = _entries.OrderByDescending(x => x.Line.Time).ThenByDescending(x => x.Line.Number).ToArray();
        return _snapshot = new(entries, [.. unavailable], _snapshot.Received + added, skipped);
    }
}
