using Front.UniversalTables.Models;
using System.Text.Json;

namespace Front.UniversalTables.Services;

public sealed record PendingOperation(CommandEnvelope Command, bool Active);

// Circuit-scoped. Owns pending operations independently from transient editors/dialogs.
public sealed class CommandDispatcher : IDisposable
{
    private sealed class Entry(CommandEnvelope command)
    {
        public CommandEnvelope Command { get; } = command;
        public HashSet<string> Scopes { get; } = command.Context.IsCatalog &&
            command.Request.Deserialize<EditRequest>(TableJson.Options) is { Kind: ChangeKind.BulkEdit or ChangeKind.DeleteMany, BulkRows: { } rows }
            ? rows.Select(row => command.Context.OperationScope(row.Root)).Append(command.Scope).ToHashSet() : [command.Scope];
        public bool Active { get; set; } = true;
        public CommandCompletion? Outcome { get; set; }
        public TaskCompletionSource<CommandCompletion> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
    private readonly object _gate = new();
    private readonly Dictionary<Guid,Entry> _entries = [];
    private readonly ICommandTransport _transport;
    private bool _disposed;
    public CommandDispatcher(ICommandTransport transport) { _transport = transport; transport.Completed += Receive; }
    public IReadOnlyList<PendingOperation> Pending
    {
        get { lock (_gate) return _entries.Values.Select(e => new PendingOperation(e.Command, e.Active)).ToArray(); }
    }
    public bool IsBlocked(string scope) { lock (_gate) return _entries.Values.Any(e => e.Scopes.Contains(scope)); }

    public async Task<DispatchResult> SendAsync(CommandEnvelope command, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (timeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeout));
        Entry entry;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            entry = new(command with { Request = command.Request.Clone() });
            if (_entries.Values.Any(e => e.Scopes.Overlaps(entry.Scopes))) throw new InvalidOperationException("An active or unconfirmed operation exists in this scope.");
            if (command.ActionId == Guid.Empty || _entries.ContainsKey(command.ActionId)) throw new ArgumentException("Invalid or duplicate ActionId.");
            _entries.Add(command.ActionId, entry);
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            var response = await _transport.SendAsync(entry.Command, deadline.Token).WaitAsync(deadline.Token);
            if (response.Status == TransportStatus.Rejected)
            {
                var result = Finish(entry, new(command.ActionId, CompletionStatus.Rejected, response.Message));
                return result.Status == DispatchStatus.Rejected ? result with { FieldErrors = response.FieldErrors } : result;
            }
            if (response.Status == TransportStatus.Unknown) return Unknown(entry, response.Message ?? "Результат отправки неизвестен.");
            var completion = await entry.Completion.Task.WaitAsync(deadline.Token);
            return Finish(entry, completion);
        }
        catch (OperationCanceledException)
        {
            return Unknown(entry, "Подтверждение не получено. Операция могла выполниться.");
        }
        catch (Exception ex)
        {
            return Unknown(entry, ex.Message);
        }
    }
    private DispatchResult Unknown(Entry entry, string message)
    {
        lock (_gate)
        {
            if (entry.Outcome is not null) return FinishLocked(entry, entry.Outcome);
            entry.Active = false;
            return new(entry.Command.ActionId, DispatchStatus.Unknown, message);
        }
    }
    private DispatchResult Finish(Entry entry, CommandCompletion completion)
    {
        lock (_gate) return FinishLocked(entry, entry.Outcome ?? completion);
    }
    private DispatchResult FinishLocked(Entry entry, CommandCompletion completion)
    {
        _entries.Remove(entry.Command.ActionId);
        return new(completion.ActionId, completion.Status switch
        {
            CompletionStatus.Confirmed => DispatchStatus.Confirmed,
            CompletionStatus.NotChanged => DispatchStatus.NotChanged,
            _ => DispatchStatus.Rejected
        }, completion.Message);
    }
    private void Receive(CommandCompletion completion)
    {
        lock (_gate)
        {
            if (!_entries.TryGetValue(completion.ActionId, out var entry)) return;
            entry.Outcome = completion;
            entry.Completion.TrySetResult(completion);
            if (!entry.Active) _entries.Remove(completion.ActionId);
        }
    }
    public async Task<CommandCompletion?> ReconcileAsync(Guid actionId, CancellationToken cancellationToken = default)
    {
        Entry? entry;
        lock (_gate)
        {
            _entries.TryGetValue(actionId, out entry);
            if (entry?.Active == true) throw new InvalidOperationException("Operation is still active.");
        }
        if (entry is null) return null;
        return await ReconcileAsync(entry.Command, cancellationToken);
    }
    internal async Task<CommandCompletion?> ReconcileAsync(CommandEnvelope command, CancellationToken ct)
    {
        // Позднее событие уже могло снять блокировку открытой формы.
        var result = await _transport.GetOutcomeAsync(command, ct);
        if (result is not null)
        {
            if (result.ActionId != command.ActionId) throw new InvalidOperationException("Outcome ActionId mismatch.");
            Receive(result);
        }
        return result;
    }
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _transport.Completed -= Receive;
            foreach (var entry in _entries.Values) entry.Completion.TrySetCanceled();
        }
    }
}
