using Worker.Services;

namespace Worker;

public abstract class HostedService(StateService state, ILogger logger, string name, string filter) : IHostedService, IDisposable
{
    private Task? _executingTask;
    private CancellationTokenSource _cts = new();
    private readonly StateService _state = state;
    private readonly ILogger _logger = logger;
    private readonly string _name = name;
    private readonly string _filter = filter;

    public List<string> Errors = [];
    public int Interval => _state.GetSetting(_name)?.Interval ?? 60000;
    public int[] Hours => _state.GetSetting(_name)?.Hours ?? [];
    public bool Enable => _state.GetSetting(_name)?.Enable ?? false;

    protected abstract Task ExecuteAsync(CancellationToken cancellationToken);

    public virtual async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!Enable)
        {
            await UpdateState(_name, State.Stopped);
            return;
        }
        if (_executingTask != null) return;
        await UpdateState(_name, State.RunningWait);
        _cts = new();
        _executingTask = WorkLoopAsync(_cts.Token);
    }

    public virtual async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_executingTask == null) return;
        await UpdateState(_name, State.Stopped);
        _cts.Cancel();
        _executingTask = null;
    }

    public virtual async Task StartForceAsync(CancellationToken cancellationToken)
    {
        if (_executingTask != null) return;
        await UpdateState(_name, State.RunningWait);
        _cts = new();
        _executingTask = WorkUnitAsync(_cts.Token, true);
    }

    private async Task WorkUnitAsync(CancellationToken cancellationToken, bool force = false)
    {
        await UpdateState(GetType().Name, State.Running);
        try
        {
            await ExecuteAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError("{ex}", ex);
            await UpdateState(GetType().Name, State.Error, ex, _filter);
        }
        await UpdateState(GetType().Name, State.Completed, Errors.Count == 0 ? null : new Exception(string.Join(";", Errors)));
        Errors = [];
        if (force)
        {
            await StopAsync(CancellationToken.None);
            return;
        }
        await UpdateState(GetType().Name, State.RunningWait);
        await Task.Delay(Interval < 60000 ? 60000 : Interval, cancellationToken);
    }

    private async Task WorkLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            if (Hours.Length > 0 && !Hours.Contains(DateTime.UtcNow.Hour))
            {
                await Task.Delay(300000, cancellationToken);
                continue;
            }
            await WorkUnitAsync(cancellationToken);
        }
    }

    private async Task UpdateState(string name, State state, Exception? exception = null, string? filter = null)
        => await _state.UpdateState(name, (int)state, exception, filter, CancellationToken.None);

    public virtual void Dispose()
    {
        _cts.Cancel();
        GC.SuppressFinalize(this);
    }
}

public enum State : int
{
    RunningWait,
    Running,
    Completed,
    Error,
    Stopped
}