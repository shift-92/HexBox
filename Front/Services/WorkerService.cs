namespace Front.Services;

public class WorkerService(ILogger<WorkerService> logger, EventHubService eventHub, MetaDataService meta, WebDataService webData) : IHostedService
{
    public static DateTime Start { get; private set; }

    public Task StartAsync(CancellationToken ct)
    {
        _ = Work(ct);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private async Task Work(CancellationToken ct)
    {
        try
        {
            await eventHub.Start(ct);
            await meta.Start(ct);
            await webData.Start(ct);
            Start = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            logger.LogError("{ex}", ex);
        }
    }
}
