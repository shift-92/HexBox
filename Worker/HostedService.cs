using Worker.Services;

namespace Worker;

public abstract class HostedService(StateService state, ILogger logger, string name, string filter) : IHostedService, IDisposable
{
    private Task? _executingTask;
    private CancellationTokenSource? _cts;
    private readonly StateService _state = state;
    private readonly ILogger _logger = logger;
    private readonly string _name = name;
    private readonly string _filter = filter;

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
        if (_executingTask is { IsCompleted: false }) return;
        await UpdateState(_name, State.RunningWait);
        _cts?.Dispose();
        _cts = new();
        _executingTask = WorkLoopAsync(_cts.Token);
    }

    public virtual async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_executingTask == null || _cts == null) return;
        _cts.Cancel();
        try { await _executingTask.WaitAsync(cancellationToken); }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
        _executingTask = null;
        await UpdateState(_name, State.Stopped);
    }

    public virtual Task StartForceAsync(CancellationToken cancellationToken)
    {
        if (_executingTask is { IsCompleted: false }) return Task.CompletedTask;
        _cts?.Dispose();
        _cts = new();
        _executingTask = RunOnceAsync(_cts.Token);
        return Task.CompletedTask;
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        await WorkUnitAsync(cancellationToken);
        if (!cancellationToken.IsCancellationRequested) await UpdateState(_name, State.Stopped);
    }

    private async Task WorkUnitAsync(CancellationToken cancellationToken)
    {
        await UpdateState(_name, State.Running);
        try
        {
            await ExecuteAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            await UpdateState(_name, State.Completed);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            _logger.LogError("{ex}", ex);
            await UpdateState(_name, State.Error, ex, _filter);
        }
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
            cancellationToken.ThrowIfCancellationRequested();
            await UpdateState(_name, State.RunningWait);
            await Task.Delay(Math.Max(60000, Interval), cancellationToken);
        }
    }

    private async Task UpdateState(string name, State state, Exception? exception = null, string? filter = null)
        => await _state.UpdateState(name, (int)state, exception, filter, CancellationToken.None);

    public virtual void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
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