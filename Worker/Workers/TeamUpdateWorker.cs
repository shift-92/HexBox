using Worker.Services;

namespace Worker.Workers;

public class TeamUpdateWorker(StateService state, ILogger<TeamUpdateWorker> logger, BackService back) : HostedService(state, logger, nameof(TeamUpdateWorker), FILTER)
{
    private const string FILTER = "Status != 200 and Path = \"Team/UpdateOut\"";
    private readonly BackService _back = back;

    protected override async Task ExecuteAsync(CancellationToken ct) => await _back.UpdateOut("Team", ct);
}