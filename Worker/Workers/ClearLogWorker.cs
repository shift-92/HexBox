using Worker.Services;

namespace Worker.Workers;

public class ClearLogWorker(StateService state, ILogger<ClearLogWorker> logger, BackService back) : HostedService(state, logger, nameof(ClearLogWorker), FILTER)
{
    private const string FILTER = "Status != 200 and Path = \"System/ClearApiLog\"";
    private readonly BackService _back = back;

    protected override async Task ExecuteAsync(CancellationToken cancellationToken) => await _back.ClearApiLog(cancellationToken);
}