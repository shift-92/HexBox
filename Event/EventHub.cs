using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using HexBox.Diagnostics;

namespace Event;

[Authorize(Roles = "cmdb")]
public class EventHub(ApplicationConsole console, IConfiguration configuration, ConsoleSources sources) : Hub
{
    public override Task OnConnectedAsync()
    {
        var source = Context.GetHttpContext()?.Request.Query["consoleSource"].ToString();
        if (source is "Worker" or "Back" && IsConsoleClient(source))
        {
            sources.Connect(source, Context.ConnectionId);
            Context.Items["consoleSource"] = source;
        }
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue("consoleSource", out var value) && value is string source)
            sources.Disconnect(source, Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    public async Task<ConsoleBatch?> ReadApplicationConsole(string source, ConsoleCursor? cursor)
    {
        if (!IsConsoleClient("Reader")) throw new HubException("Нет доступа к консоли.");
        if (source == "Event") return console.Read(cursor);
        var id = sources.Find(source);
        if (id == null) return null;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Context.ConnectionAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try { return await Clients.Client(id).InvokeAsync<ConsoleBatch>("ReadConsole", cursor, timeout.Token); }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested) { return null; }
        catch (IOException) { return null; }
    }

    private bool IsConsoleClient(string role)
    {
        var principal = Context.User;
        var client = (principal?.FindFirst("client_id") ?? principal?.FindFirst("clientId"))?.Value;
        return !string.IsNullOrEmpty(client) && client == (configuration[$"Diagnostics:{role}ClientId"] ?? configuration["Token:ClientId"]);
    }

    public Task UserSettingHub(Guid userId, string type) => Clients.All.SendAsync("UserSetting", userId, type);
    public async Task FrontHub(string type, Guid sessionId, Guid userId, string data) => await Clients.All.SendAsync("Front", type, sessionId, userId, data);
    public async Task TicketHub(Guid ticketId, Guid objectId, int status, Guid sessionId, Guid userId) => await Clients.All.SendAsync("Ticket", ticketId, objectId, status, sessionId, userId);
    public async Task WorkerStateHub(string name, string action, string? setting) => await Clients.All.SendAsync("WorkerState", name, action, setting);
}
