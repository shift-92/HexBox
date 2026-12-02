using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Event;

[Authorize(Roles = "cmdb")]
public class WorkerHub : Hub
{
    public async Task WorkerStateHub(string name, int state, DateTime date) => await Clients.All.SendAsync("WorkerState", name, state, date);
}