using Microsoft.AspNetCore.SignalR.Client;
using Front.UniversalTables.Models;
using HexBox.Diagnostics;

namespace Front.Services;

public class EventHubService(TokenService token, IConfiguration configuration)
{
    private readonly HubConnection _hub = new HubConnectionBuilder().WithUrl($"{configuration.GetSection("EventUrl").Value}/EventHub", config =>
    {
        config.AccessTokenProvider = async () => await token.GetToken();
        config.HttpMessageHandlerFactory = x => Configure.GetHandler(configuration);
    }).WithAutomaticReconnect(new Configure.RetryPolicyLoop()).Build();

    public async Task Start(CancellationToken ct)
    {
        _hub.On<Guid, string>("UserSetting", (userId, type) => LayoutInvalidated?.Invoke(new(type, userId)));
        _hub.Reconnected += _ =>
        {
            LayoutInvalidated?.Invoke(null);
            return Task.CompletedTask;
        };
        _hub.On<string, Guid, Guid, string>("Front", (type, sessionId, userId, json) =>
        {
            FrontHub?.Invoke(type, sessionId, userId, json);
        });
        _hub.On<Guid, Guid, int, Guid, Guid>("Ticket", async (ticketId, objectId, status, sessionId, userId) =>
        {
            if (TicketHub is { } subscribers)
                await Task.WhenAll(subscribers.GetInvocationList().Cast<TicketHubHandler>()
                    .Select(async handler => await handler(ticketId, objectId, (EnumTicketStatus)status, sessionId, userId)));
        });
        await _hub.StartAsync(ct);
    }

    public delegate Task FrontHubHandler(string type, Guid sessionId, Guid userId, string data);

    public event FrontHubHandler? FrontHub;
    public event Action<TableLayoutKey?>? LayoutInvalidated;

    public Task<ConsoleBatch?> ReadConsole(string source, ConsoleCursor? cursor, CancellationToken ct) =>
        _hub.InvokeAsync<ConsoleBatch?>("ReadApplicationConsole", source, cursor, ct);

    public delegate Task TicketHubHandler(Guid issueId, Guid objectId, EnumTicketStatus status, Guid sessionId, Guid userId);

    public event TicketHubHandler? TicketHub;

    public class DataHub<T> where T : notnull
    {
        public Operation Action { get; set; }
        public Guid? ActionId { get; set; }

        public Dictionary<T, string[]> Ids { get; set; } = [];
    }

    public enum Operation
    {
        NotChange = 0,
        Add = 1,
        Update = 2,
        Delete = 3
    }
}
