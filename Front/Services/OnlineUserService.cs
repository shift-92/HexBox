namespace Front.Services;

public sealed class OnlineUserService
{
    public sealed class Visit(Guid userId, DateTimeOffset time, string url)
    {
        public Guid UserId { get; } = userId;
        public DateTimeOffset Time { get; } = time;
        public string Url { get; } = url;
    }

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Visit> _sessions = [];

    public event Action? Changed;

    public Visit[] GetVisits()
    {
        lock (_lock)
            return _sessions.Values.OrderByDescending(visit => visit.Time).ToArray();
    }

    internal void Update(Guid sessionId, Visit? visit)
    {
        lock (_lock)
        {
            if (visit is null)
            {
                if (!_sessions.Remove(sessionId)) return;
            }
            else
            {
                _sessions[sessionId] = visit;
            }
        }
        Changed?.Invoke();
    }
}
