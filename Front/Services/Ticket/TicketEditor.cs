using ItSystemModel = Common.Models.ItSystem.ItSystem;
using Common.Ticket.Engine;
using Common.Ticket.Services;
using Common.Ticket.Metadata;
using Front.Models.Cmdb.ItSystem;
using System.Text.Json;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.Services.Ticket;

public class TicketEditor(BackService back, TableModelRegistry registry, ModelRegistry schema, ChangePresentationOptions presentation, WebDataService cache, EditorObjectFactory factory, CurrentUserService currentUser, IServiceProvider services) : ICommandTransport
{
    public TicketSession? Session { get; private set; }

    public event Action<CommandCompletion>? Completed;
    private long _readNumber;
    private readonly SemaphoreSlim _refresh = new(1, 1);

    public async Task<Guid?> CreateAsync(Guid itSystemId, bool add, CancellationToken ct)
    {
        var ticket = await back.GetItSystemFromTicket(itSystemId, add, ct);
        return ticket.TicketId;
    }

    private async Task<TicketSnapshot> ReadAsync(Guid id, CancellationToken ct)
    {
        var session = Session;
        try
        {
            for (var attempt = 0; attempt < 2; attempt++)
                if (await ReadSnapshotAsync(id, ct) is { } snapshot) return snapshot;
            throw new InvalidOperationException("Права изменились во время чтения заявки. Обновите паспорт.");
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            if (session?.Id == id) Revoke(session, ct);
            throw;
        }
    }

    private void Revoke(TicketSession session, CancellationToken ct)
    {
        if (ct.IsCancellationRequested || !ReferenceEquals(Session, session)) return;
        Session = null;
        session.RevokeAccess();
    }

    private async Task<TicketSnapshot?> ReadSnapshotAsync(Guid id, CancellationToken ct)
    {
        var readNumber = Interlocked.Increment(ref _readNumber);
        var ticket = await back.GetTicket(id, ct);
        List<StoredAction> actions = [];
        long sequence = 0;
        while (sequence < ticket.LastSequence)
        {
            var page = await back.GetTicketActions(id, sequence, ct);
            if (page.AccessVersion != ticket.AccessVersion) return null;
            if (page.Actions.Count == 0) throw new InvalidOperationException("История заявки неполная.");
            foreach (var action in page.Actions)
            {
                if (action.Sequence != sequence + 1) throw new InvalidOperationException("Нарушена последовательность истории заявки.");
                actions.Add(action);
                sequence = action.Sequence;
                if (sequence == ticket.LastSequence) break;
            }
        }
        return new(id, ticket.LastSequence, [.. ticket.OriginalRows], [.. ticket.CurrentRows], [.. actions], ticket.Status, ticket.Statuses, ticket.Statuses.Length, ticket.ReadableFields, ticket.AccessVersion, readNumber, ticket.RequiredFields, ticket.OuterKey);
    }

    public async Task RefreshAsync(TicketSession session, CancellationToken ct)
    {
        await _refresh.WaitAsync(ct);
        try
        {
            if (!ReferenceEquals(Session, session)) return;
            if (await RefreshActionsAsync(session, ct)) return;
            var snapshot = await ReadAsync(session.Id, ct);
            if (!ct.IsCancellationRequested && ReferenceEquals(Session, session)) session.Update(snapshot);
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            Revoke(session, ct);
            throw;
        }
        finally { _refresh.Release(); }
    }

    private async Task<bool> RefreshActionsAsync(TicketSession session, CancellationToken ct)
    {
        var after = session.Sequence;
        long? head = null;
        List<StoredAction> pending = [];
        do
        {
            var start = after;
            var page = await back.GetTicketActions(session.Id, after, ct, includeRequirements: true);
            ct.ThrowIfCancellationRequested();
            if (!ReferenceEquals(Session, session)) return true;
            if (!session.MatchesHistory(page)) return false;
            head ??= page.HeadSequence;
            if (page.HeadSequence < head || head < after) return false;
            foreach (var action in page.Actions)
            {
                if (action.Sequence > head) break;
                if (action.TicketId != session.Id || action.SchemaVersion != 1 || action.Sequence != after + 1) return false;
                pending.Add(action);
                after = action.Sequence;
            }
            if (after < head && (after == start || !page.HasMore)) return false;
        } while (after < head);
        session.AppendActions(pending);
        return true;
    }

    public async Task<TicketSession> OpenAsync(Guid itSystemId, Guid id, CancellationToken ct)
    {
        var snapshot = await ReadAsync(id, ct);
        ct.ThrowIfCancellationRequested();
        if (!snapshot.OriginalRows.Any(row => row.Key.Type == ItSystemModel.OBJECT_TYPE && row.Key.Id == itSystemId)) throw new InvalidOperationException("Заявка не принадлежит указанной ИТ-системе.");
        return Session = new(snapshot, registry, schema, presentation, cache, currentUser);
    }

    public async Task<TransportReceipt> SendAsync(CommandEnvelope envelope, CancellationToken ct)
    {
        var session = Session;
        if (session is null || !ReferenceEquals(envelope.Context, session.Data.Context)) return new(TransportStatus.Rejected, "Заявка уже закрыта.");
        var edit = envelope.Request.Deserialize<EditRequest>(TableJson.Options);
        if (edit is null || !TicketEditPolicy.ByType.TryGetValue(edit.Root.ObjectType, out var policy) || edit.Collections.Count != 0 || edit.Fields.Any(f => f.Path.Count != 1 || f.Path[0].ElementId is not null) || (edit.FixedValues.Count != 0 && edit.Kind is not (ChangeKind.Add or ChangeKind.Copy)))
            return new(TransportStatus.Rejected, "Нельзя применить эту правку к заявке.");
        var key = new EntityKey(edit.Root.ObjectType, edit.Root.Id);
        if (key.Type == ItSystemModel.OBJECT_TYPE && (edit.Kind != ChangeKind.Edit || key.Id != session.ItSystemId))
            return new(TransportStatus.Rejected, "В паспорте можно только изменить поля текущей ИТ-системы.");
        var columns = registry.Get(key.Type).CreateColumns(services, session.Data);
        foreach (var field in edit.Fields)
        {
            if (!columns.Any(c => c.Id == field.ColumnId && c.Collection is null && !c.OneToOne && (c.Reference?.ForeignKeyPath ?? c.PropertyPath) == field.Path[0].Property && field.Path[0].Property != policy.SystemField && ((c.FormVisible && (c.FormEditable ?? c.CellEditable)) || (edit.Kind == ChangeKind.Edit && c.CellEditable))))
                return new(TransportStatus.Rejected, $"Недоступное поле: {field.Path[0].Property}.");
        }
        List<PatchOperation> operations = [];
        List<EntityKey> entities = [];
        var expectedSequence = session.Sequence;
        string kind = "patch", title;
        switch (edit.Kind)
        {
            case ChangeKind.Edit when session.Data.CanEdit(edit.Root):
                if (edit.Fields.Count == 0)
                {
                    Completed?.Invoke(new(envelope.ActionId, CompletionStatus.NotChanged));
                    return new(TransportStatus.Accepted);
                }
                title = $"Изменение {key.Type}: {string.Join(", ", edit.Fields.Select(f => f.ColumnId))}";
                operations.AddRange(edit.Fields.Select(f => Patch.Set(key, f.Path[0].Property, session.EndpointValue(key.Type, f.Path[0].Property, f.Value))));
                break;
            case ChangeKind.Add:
            case ChangeKind.Copy:
                try
                {
                    var values = new Dictionary<string, object?>(StringComparer.Ordinal);
                    if (edit.Kind == ChangeKind.Copy)
                    {
                        TicketEntityState? defaults = null;
                        foreach (var column in columns.Where(c => !c.CopyValue && c.Collection is null && !c.OneToOne))
                        {
                            var property = column.Reference?.ForeignKeyPath ?? column.PropertyPath;
                            defaults ??= factory.Create(key.Type).Rows.Single();
                            if (defaults.Properties.TryGetValue(property, out var value)) values[property] = value;
                        }
                    }
                    foreach (var field in edit.Fields) values[field.Path[0].Property] = session.EndpointValue(key.Type, field.Path[0].Property, field.Value);
                    foreach (var (property, value) in edit.FixedValues)
                    {
                        if (!policy.Parents.Contains(property) || !TicketEditPolicy.IsLink(value)) return new(TransportStatus.Rejected, "Недопустимая привязка к родителю.");
                        values[property] = value;
                    }
                    if (policy.SystemField is not null && (edit.Kind == ChangeKind.Add || session.Schema.Get(key.Type).Properties.ContainsKey(policy.SystemField)))
                        values[policy.SystemField] = session.ItSystemId;
                    PreparedAddition addition;
                    if (edit.Kind == ChangeKind.Copy)
                    {
                        var source = new EntityKey(key.Type, edit.SourceId ?? throw new ChangeValidationException("Не указан источник копии."));
                        kind = "copy";
                        entities.Add(source);
                        addition = new EditorObjectFactory(session.Schema).Copy(session.Current, source, rootValues: values, rootId: key.Id);
                    }
                    else addition = factory.Create(key.Type, values, key.Id);
                    policy.Validate(addition.Rows.Single(r => r.Key == addition.Root));
                    key = addition.Root;
                    operations = addition.ToOperations();
                }
                catch (ChangeValidationException ex) { return new(TransportStatus.Rejected, ex.Message); }
                title = edit.Kind == ChangeKind.Copy ? $"Копирование {key.Type}" : $"Добавление {key.Type}";
                break;
            case ChangeKind.Delete when session.Data.CanEdit(edit.Root):
                kind = "delete";
                title = $"Удаление {key.Type}";
                break;
            case ChangeKind.DeleteMany when edit.SelectedRoots is { Count: > 0 } roots && roots.Contains(edit.Root) &&
        roots.All(k => k.ObjectType == key.Type && session.Data.CanEdit(k)):
                if (edit.PreviewVersion != expectedSequence.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    return new(TransportStatus.Rejected, "Заявка изменилась. Проверьте план удаления ещё раз.");
                kind = "deleteMany";
                entities = [.. roots.Select(k => new EntityKey(k.ObjectType, k.Id)).Distinct()];
                title = $"Удаление выделенных {key.Type}: {entities.Count}";
                break;
            case ChangeKind.Restore when session.Data.CanRestore(edit.Root):
                kind = "restore";
                title = $"Восстановление {key.Type}";
                break;
            default:
                return new(TransportStatus.Rejected, "Операция недоступна для этой строки.");
        }
        var command = new ChangeCommand
        {
            Kind = kind,
            TicketId = session.Id,
            ActionId = envelope.ActionId,
            ExpectedSequence = expectedSequence,
            Title = title,
            Entity = key,
            Entities = entities,
            Operations = operations
        };
        StoredAction action;
        try
        {
            action = await back.SubmitTicketAction(command, ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Conflict or System.Net.HttpStatusCode.BadRequest or System.Net.HttpStatusCode.Forbidden)
        {
            string message = ex.Message;
            try { message = JsonSerializer.Deserialize<ChangeErrorDto>(message, ChangeJson.Options)?.Message ?? message; }
            catch (JsonException) { }
            return new(TransportStatus.Rejected, message);
        }
        if (action?.ActionId != envelope.ActionId || action.TicketId != session.Id) return new(TransportStatus.Unknown, "Не удалось сопоставить подтверждение с командой.");
        if (!session.Actions.Any(a => a.ActionId == envelope.ActionId)) await RefreshAsync(session, ct);
        if (!ReferenceEquals(Session, session) || !session.Actions.Any(a => a.ActionId == envelope.ActionId))
            return new(TransportStatus.Unknown, "Изменение ещё не найдено в истории заявки.");
        Completed?.Invoke(new(envelope.ActionId, CompletionStatus.Confirmed));
        return new(TransportStatus.Accepted);
    }

    public async Task<CommandCompletion?> GetOutcomeAsync(CommandEnvelope envelope, CancellationToken ct)
    {
        if (envelope.Context.TicketId is not Guid id) return null;
        if (Session is { } session && session.Id == id)
        {
            await RefreshAsync(session, ct);
            return ReferenceEquals(Session, session) && session.Actions.Any(a => a.ActionId == envelope.ActionId)
                ? new(envelope.ActionId, CompletionStatus.Confirmed) : null;
        }
        var snapshot = await ReadAsync(id, ct);
        return snapshot.Actions.Any(a => a.ActionId == envelope.ActionId) ? new(envelope.ActionId, CompletionStatus.Confirmed) : null;
    }
}
