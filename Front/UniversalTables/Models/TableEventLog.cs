namespace Front.UniversalTables.Models;

public sealed class TableEventLog
{
    public Func<DateTimeOffset, string>? FormatTime { get; init; }
    private readonly List<TableNotice> _entries = [];
    public IReadOnlyList<TableNotice> Entries => _entries;
    public event Action? Changed;

    public void AddError(string message, Guid? actionId = null) =>
        Add(new(DateTimeOffset.UtcNow, message, true, actionId));

    public void Add(TableNotice notice) => AddRange([notice]);

    internal void AddRange(IEnumerable<TableNotice> notices)
    {
        var changed = false;
        foreach (var notice in notices)
        {
            if (notice.ActionId is Guid id && _entries.Any(entry => entry.ActionId == id &&
                entry.IsError == notice.IsError && (!notice.IsError || entry.Message == notice.Message))) continue;
            _entries.Add(notice);
            if (_entries.Count > 30) _entries.RemoveAt(0);
            changed = true;
        }
        if (changed) Changed?.Invoke();
    }

    internal void Clear()
    {
        if (_entries.Count == 0) return;
        _entries.Clear();
        Changed?.Invoke();
    }
}
