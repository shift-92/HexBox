using Worker.Services;

namespace Worker.Workers;

public class ItSystemUpdateWorker(StateService state, ILogger<ItSystemUpdateWorker> logger, BackService back) : HostedService(state, logger, nameof(ItSystemUpdateWorker), FILTER)
{
    private const string FILTER = "Status != 200 and Path = \"ItSystem/UpdateOut\"";
    private readonly BackService _back = back;

    protected override async Task ExecuteAsync(CancellationToken ct) => await _back.UpdateOut("ItSystem", ct);
}