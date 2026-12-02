using Worker.Services;

namespace Worker.Workers;

public class UserUpdateWorker(StateService state, ILogger<UserUpdateWorker> logger, BackService back) : HostedService(state, logger, nameof(UserUpdateWorker), FILTER)
{
    private const string FILTER = "Status != 200 and Path = \"User/UpdateOut\"";
    private readonly BackService _back = back;

    protected override async Task ExecuteAsync(CancellationToken ct) => await _back.UpdateOut("User", ct);
}