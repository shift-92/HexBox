using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using HexBox.Diagnostics;

namespace Back.Hub;

public class ConnectionHub(IConfiguration configuration, TokenService tokenService, ILogger<ConnectionHub> logger, KafkaProducerService kafkaProducer, ApplicationConsole console) : BackgroundService
{
    private readonly int _maxObjectsPerMessage = GetMaxObjectsPerMessage(configuration);
    private readonly SemaphoreSlim _connecting = new(1);
    private readonly HubConnection _connection = new HubConnectionBuilder().WithUrl($"{configuration.GetSection("EventUrl").Value}/eventHub?consoleSource=Back", config =>
    {
        config.AccessTokenProvider = async () => await tokenService.GetToken();
        config.HttpMessageHandlerFactory = x => Handler.GetHandler(configuration);
    }).WithAutomaticReconnect(new RetryPolicyLoop()).Build();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var subscription = _connection.On<ConsoleCursor?, ConsoleBatch>("ReadConsole", console.Read);
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await EnsureConnectedAsync(stoppingToken);
                }
                catch (Exception) when (!stoppingToken.IsCancellationRequested)
                {
                    // The initial connection can fail before SignalR's automatic reconnect starts.
                }
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
        finally { await _connection.DisposeAsync(); }
    }

    private async Task EnsureConnectedAsync(CancellationToken ct)
    {
        if (_connection.State is HubConnectionState.Connected or HubConnectionState.Reconnecting) return;
        await _connecting.WaitAsync(ct);
        try
        {
            if (_connection.State == HubConnectionState.Disconnected) await _connection.StartAsync(ct);
        }
        finally { _connecting.Release(); }
    }

    public static (EntityEntry Entry, HubOperation Operation) Build(EntityEntry entry)
    {
        if (!Data.DataNameTypes.TryGetValue(entry.Entity.GetType(), out var type)) throw new Exception("Не удалось найти тип данных.");
        var id = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue!;
        var operation = entry.State.ToString();
        if (entry.State == EntityState.Deleted) return (entry, new HubOperation(type, id, [], Operation.Delete));
        if (entry.State == EntityState.Added) return (entry, new HubOperation(type, id, [], Operation.Add));
        var fields = entry.Properties.Where(p => p.IsModified).Select(p => p.Metadata.Name).ToList();
        return (entry, new HubOperation(type, id, fields, fields.Count > 0 ? Operation.Update : Operation.NotChange));
    }

    private static int GetMaxObjectsPerMessage(IConfiguration configuration)
    {
        var limit = configuration.GetValue("Kafka:MaxObjectsPerMessage", 1000);
        return limit > 0 ? limit : throw new InvalidOperationException("Kafka:MaxObjectsPerMessage должен быть больше нуля.");
    }

    public async Task SendFrontHub(List<HubOperation> hubs, HttpContext? context = null, Guid? actionId = null)
    {
        var sessionId = Guid.TryParse(context?.Request.Headers["cmdb-session-id"].ToString(), out var session) ? session : default;
        var userId = Guid.TryParse(context?.Request.Headers["cmdb-user-id"].ToString(), out var user) ? user : default;
        foreach (var operations in hubs.GroupBy(x => x.Operation).OrderBy(x => x.Key))
        {
            var types = operations.Key == Operation.Delete ? operations.GroupBy(x => x.Type)
                .OrderByDescending(x => Data.DataTypes.TryGetValue(x.Key, out var i) ? i.Order : throw new InvalidOperationException($"Тип '{x.Key}' не поддерживается."))
                : operations.GroupBy(x => x.Type).OrderBy(x => Data.DataTypes.TryGetValue(x.Key, out var i) ? i.Order : throw new InvalidOperationException($"Тип '{x.Key}' не поддерживается."));
            foreach (var items in types)
            {
                foreach (var batch in items.GroupBy(x => x.Id.ToString()!).Chunk(_maxObjectsPerMessage))
                {
                    var ids = batch.ToDictionary(item => item.Key, item => item.SelectMany(x => x.Fields).Distinct().ToArray());
                    await SendAsync("FrontHub", items.Key, sessionId, userId,
                        new DataHub<string> { Ids = ids, Action = (int)operations.Key, ActionId = actionId });
                }
            }
        }
    }

    public async Task SendFrontHub<T>(string type, T id, string[] fields, Operation action, HttpContext? context = null) where T : notnull
        => await SendAsync<T>("FrontHub",
            type,
            context != null && context.Request.Headers.TryGetValue("cmdb-session-id", out var session) && Guid.TryParse(session.ToString(), out var sessionId) ? sessionId : default,
            context != null && context.Request.Headers.TryGetValue("cmdb-user-id", out var user) && Guid.TryParse(user.ToString(), out var userId) ? userId : default,
            new DataHub<T> { Ids = new() { { id, fields } }, Action = (int)action });

    public async Task SendTicketHub(Guid ticketId, Guid objectId, EnumTicketStatus status, HttpContext? context = null)
        => await SendAsync("TicketHub", [
            ticketId,
            objectId,
            (int)status,
            context != null && context.Request.Headers.TryGetValue("cmdb-session-id", out var session) && Guid.TryParse(session.ToString(), out var sessionId) ? sessionId : default,
            context != null && context.Request.Headers.TryGetValue("cmdb-user-id", out var user) && Guid.TryParse(user.ToString(), out var userId) ? userId : default
        ]);

    public async Task SendAsync<T>(string method, string type, Guid sessionId, Guid userId, DataHub<T> data, CancellationToken ct = default) where T : notnull
    {
        var json = data.JsonSerialize();
        await SendAsync(method, [type, sessionId, userId, json], ct);
        if (data.Action == (int)Operation.NotChange || (data.Action == (int)Operation.Update && data.Ids.All(x => x.Value.Length == 0))) return;
        _ = kafkaProducer.SendMessageAsync(type, userId, json);
    }

    public async Task SendAsync(string method, object?[] args, CancellationToken ct = default)
    {
        try
        {
            await EnsureConnectedAsync(ct);

            if (_connection.State == HubConnectionState.Connected)
                await _connection.SendCoreAsync(method, args, ct);
        }
        catch (Exception ex)
        {
            logger.LogError("{ex}", ex.ToString());
        }
    }
}
