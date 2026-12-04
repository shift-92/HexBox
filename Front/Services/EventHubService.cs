using Microsoft.AspNetCore.SignalR.Client;
using Front.UniversalTables.Models;
using HexBox.Diagnostics;

namespace Front.Services;

public class EventHubService : IAsyncDisposable
{
    private readonly HubConnection _hub;
    private readonly HubConnection _workerHub;
    private readonly Lock _workerStartLock = new();
    private Task _workerStart = Task.CompletedTask;

    public EventHubService(TokenService token, IConfiguration configuration)
    {
        HubConnection CreateConnection(string hub) => new HubConnectionBuilder().WithUrl($"{configuration["EventUrl"]}/{hub}", config =>
        {
            config.AccessTokenProvider = async () => await token.GetToken();
            config.HttpMessageHandlerFactory = _ => Configure.GetHandler(configuration);
        }).WithAutomaticReconnect(new Configure.RetryPolicyLoop()).Build();

        _hub = CreateConnection("EventHub");
        _workerHub = CreateConnection("workerhub");
        _workerHub.On<string, int, DateTime>("WorkerState", async (name, state, date) =>
        {
            if (WorkerStateChanged is { } subscribers)
                await Task.WhenAll(subscribers.GetInvocationList().Cast<WorkerStateHandler>()
                    .Select(async handler => await handler(name, state, date)));
        });
    }

    public delegate Task WorkerStateHandler(string name, int state, DateTime date);
    public event WorkerStateHandler? WorkerStateChanged;

    public Task EnsureWorkerHubStartedAsync()
    {
        lock (_workerStartLock)
        {
            if (_workerStart.IsCompleted && _workerHub.State == HubConnectionState.Disconnected)
                _workerStart = _workerHub.StartAsync();
            return _workerStart;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _workerHub.DisposeAsync();
        await _hub.DisposeAsync();
    }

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
