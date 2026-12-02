using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Front.Services.Ticket;

public class TicketViewerCircuit(TicketCurrentUserService viewers, CurrentUserService user) : CircuitHandler
{
    private Guid? _ticketId;
    private bool _connected;

    public void Open(Guid ticketId)
    {
        _ticketId = ticketId;
        Update();
    }

    public void Close(Guid ticketId)
    {
        if (_ticketId != ticketId) return;
        _ticketId = null;
        Update();
    }

    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _connected = true;
        Update();
        return Task.CompletedTask;
    }

    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _connected = false;
        Update();
        return Task.CompletedTask;
    }

    private void Update() => viewers.SetTicket(user.SessionId, user.UserId, _connected ? _ticketId : null);
}
