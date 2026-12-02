using Worker.Services;

namespace Worker.Workers;

public class GroupUpdateWorker(StateService state, ILogger<GroupUpdateWorker> logger, BackService back) : HostedService(state, logger, nameof(GroupUpdateWorker), FILTER)
{
    private const string FILTER = "Status != 200 and Path = \"Group/UpdateOut\"";
    private readonly BackService _back = back;

    protected override async Task ExecuteAsync(CancellationToken ct) => await _back.UpdateOut("Group", ct);
}