namespace Front.Services.Ticket;

public class TicketCurrentUserService
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, (Guid TicketId, Guid UserId)> _sessions = [];

    public event Action<Guid>? ViewersChanged;

    public Guid[] Get(Guid ticketId)
    {
        lock (_lock)
            return _sessions.Values.Where(view => view.TicketId == ticketId).Select(view => view.UserId).Distinct().ToArray();
    }

    public void SetTicket(Guid sessionId, Guid userId, Guid? ticketId)
    {
        Guid? previous = null;
        lock (_lock)
        {
            if (_sessions.TryGetValue(sessionId, out var view))
            {
                if (ticketId == view.TicketId && userId == view.UserId) return;
                previous = view.TicketId;
            }
            if (ticketId.HasValue)
                _sessions[sessionId] = (ticketId.Value, userId);
            else
                _sessions.Remove(sessionId);
        }

        if (previous.HasValue && previous != ticketId) ViewersChanged?.Invoke(previous.Value);
        if (ticketId.HasValue) ViewersChanged?.Invoke(ticketId.Value);
    }
}
