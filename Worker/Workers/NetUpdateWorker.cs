using Worker.Services;

namespace Worker.Workers;

public class NetUpdateWorker(StateService state, ILogger<NetUpdateWorker> logger, BackService back) : HostedService(state, logger, nameof(NetUpdateWorker), FILTER)
{
    private const string FILTER = "Status != 200 and Path = \"VRF/UpdateOut\" and Path = \"Subnet/UpdateOut\"";
    private readonly BackService _back = back;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await _back.UpdateOut("VRF", ct);
        await _back.UpdateOut("Subnet", ct);
    }
}