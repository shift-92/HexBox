using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Event;

[Authorize(Roles = "cmdb")]
public class EventHub : Hub
{
    public Task UserSettingHub(Guid userId, string type) => Clients.All.SendAsync("UserSetting", userId, type);
    public async Task FrontHub(string type, Guid sessionId, Guid userId, string data) => await Clients.All.SendAsync("Front", type, sessionId, userId, data);
    public async Task TicketHub(Guid ticketId, Guid objectId, int status, Guid sessionId, Guid userId) => await Clients.All.SendAsync("Ticket", ticketId, objectId, status, sessionId, userId);
    public async Task WorkerStateHub(string name, string action, string? setting) => await Clients.All.SendAsync("WorkerState", name, action, setting);
}
