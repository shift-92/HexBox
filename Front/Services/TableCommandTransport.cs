using Common.Models.Team;
using Front.Models;
using Common.Interfaces.Models;
using Front.Services.Ticket;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;
using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;

namespace Front.Services;

internal static class CatalogFieldAccess
{
    public static bool CanManage(CurrentUserService user, string objectType) =>
        objectType != Common.Models.Sys.FieldSetting.OBJECT_TYPE || user.IsAdmin();

    public static bool CanReadModel(CurrentUserService user, MetaDataService.Meta? meta) => meta is not null &&
        (user.IsAccess(meta, EnumLevelAccess.Read) || meta.Fields.Any(field => user.IsAccess(field, EnumLevelAccess.Read)));

    public static bool CanFillCreationForm(ModelRegistration model, IServiceProvider services, WebDataService cache,
        CurrentUserService user, ITableDataSource data, string? fixedParent = null)
    {
        if (!model.CatalogCreate || !user.IsAccess(cache.Meta.MetaData.GetValueOrDefault(model.ObjectType), EnumLevelAccess.Add)) return false;
        var fields = model.CatalogEditColumns(services, creating: true).Where(c => c.FormVisible && c.FormEditable != false).ToArray();
        bool CanFill(Front.UniversalTables.Configuration.TableColumn field) =>
            CanWrite(cache, user, model.ObjectType, field.SettingsField, creating: true) &&
            (field.Reference is not { } link || data.CanReadReferenceType(link.TargetType));
        return fields.Any(CanFill) && fields.Where(c => c.Reference is { Nullable: false } || c.Required).All(CanFill) &&
            (fixedParent is null || fields.Any(c => c.SettingsField == fixedParent && c.Reference is not null && CanFill(c)));
    }

    public static bool CanWrite(WebDataService cache, CurrentUserService user, string objectType, string property, bool creating = false)
    {
        var model = cache.Meta.MetaData.GetValueOrDefault(objectType);
        var field = model?.Fields.FirstOrDefault(f => f.Name == property);
        return CanManage(user, objectType) && user.IsAccess(model, creating ? EnumLevelAccess.Add : EnumLevelAccess.Write) &&
            user.IsAccess(field, EnumLevelAccess.Read) &&
            (user.IsAccess(field, EnumLevelAccess.Write) || creating && user.IsAccess(field, EnumLevelAccess.Add));
    }
}

public sealed class TableCommandTransport : ICommandTransport, IDisposable
{
    private readonly TicketEditor _tickets;
    private readonly WebDataService _cache;
    private readonly CurrentUserService _user;
    private readonly BackService _back;
    private readonly IServiceProvider _services;
    private readonly TableModelRegistry _registry;
    private sealed record Pending(HashSet<TableKey> Remaining, EventHubService.Operation Operation)
    {
        public TaskCompletionSource Applied { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
    private readonly ConcurrentDictionary<Guid, Pending> _pending = new();

    public TableCommandTransport(TicketEditor tickets, WebDataService cache, CurrentUserService user, BackService back, IServiceProvider services)
    {
        (_tickets, _cache, _user, _back) = (tickets, cache, user, back);
        _services = services;
        _registry = services.GetRequiredService<TableModelRegistry>();
        _tickets.Completed += OnCompleted;
        _cache.CatalogActionApplied += OnCatalogAction;
    }

    public event Action<CommandCompletion>? Completed;
    private void OnCompleted(CommandCompletion completion) => Completed?.Invoke(completion);
    private void OnCatalogAction(Guid actionId, Guid sessionId, Guid userId, TableKey row, EventHubService.Operation operation)
    {
        if (sessionId != _user.SessionId || userId != _user.UserId ||
            !_pending.TryGetValue(actionId, out var pending) || pending.Operation != operation) return;
        lock (pending)
        {
            if (!pending.Remaining.Remove(row) || pending.Remaining.Count != 0 || !_pending.TryRemove(actionId, out _)) return;
        }
        pending.Applied.TrySetResult();
        OnCompleted(new(actionId, CompletionStatus.Confirmed));
    }

    public async Task<TransportReceipt> SendAsync(CommandEnvelope command, CancellationToken ct)
    {
        if (command.Context.Mode == TableMode.Ticket) return await _tickets.SendAsync(command, ct);
        if (command.Context.Mode != TableMode.Live || !command.Context.IsCatalog || command.Context.UserId != _user.UserId)
            return new(TransportStatus.Rejected, "Недоступный контекст каталога.");
        var edit = command.Request.Deserialize<EditRequest>(TableJson.Options);
        if (edit is not { Kind: ChangeKind.Edit or ChangeKind.Add or ChangeKind.Copy or ChangeKind.Delete or ChangeKind.DeleteMany or ChangeKind.BulkEdit, Collections.Count: 0 } ||
            edit.Root.Id == Guid.Empty || command.ActionId == Guid.Empty || command.Scope != command.Context.OperationScope(edit.Root))
            return new(TransportStatus.Rejected, "Некорректная команда каталога.");
        var creating = edit.Kind is ChangeKind.Add or ChangeKind.Copy;
        var deleting = edit.Kind is ChangeKind.Delete or ChangeKind.DeleteMany;
        if (!_cache.GetData().TryGetValue(edit.Root.ObjectType, out var setting) || !_registry.Contains(setting.Type))
            return new(TransportStatus.Rejected, "Строка недоступна.");
        if (!CatalogFieldAccess.CanManage(_user, edit.Root.ObjectType))
            return new(TransportStatus.Rejected, "Нет доступа к изменению настроек каталога.");
        var registration = _registry.Get(setting.Type);
        var meta = _cache.Meta.MetaData.GetValueOrDefault(edit.Root.ObjectType);
        if (deleting && (registration.CatalogDelete is null || edit.Fields.Count != 0 || edit.SelectedRoots is not null || edit.SourceId.HasValue))
            return new(TransportStatus.Rejected, "Удаление записи недоступно.");
        var assigning = edit.Kind == ChangeKind.Add && registration.CatalogAssignmentFields.Count > 0;
        if (creating && !(registration.CatalogCreate || assigning))
            return new(TransportStatus.Rejected, "Создание недоступно.");
        var bulk = edit.Kind is ChangeKind.BulkEdit or ChangeKind.DeleteMany;
        if (bulk && ((!deleting && !registration.CatalogBulkEdit) || edit.ExpectedParents is not null ||
            edit.BulkRows is not { Count: > 0 } batch || batch[0].Root != edit.Root ||
            batch.Any(r => r.Root.ObjectType != edit.Root.ObjectType || r.Root.Id == Guid.Empty) ||
            batch.DistinctBy(r => r.Root).Count() != batch.Count || edit.Fields.Count != 0))
            return new(TransportStatus.Rejected, "Некорректный набор выделенных строк.");
        IReadOnlyList<BulkRowChange> rows = bulk ? edit.BulkRows! : [new(edit.Root, edit.Fields) { ExpectedParents = edit.ExpectedParents }];
        if (edit.Kind != ChangeKind.Add)
        {
            var needed = rows.Select(row => creating ? edit.SourceId.GetValueOrDefault() : row.Root.Id).ToHashSet();
            foreach (var source in setting.Rows)
            {
                if (needed.Contains(source.Id) && setting.CanReadRow(source, _user)) needed.Remove(source.Id);
                if (needed.Count == 0) break;
            }
            if (needed.Count != 0)
                return new(TransportStatus.Rejected, "Исходная строка недоступна.");
        }
        if (!creating && edit.FixedValues.Count != 0) return new(TransportStatus.Rejected, "Редактирование не поддерживает фиксированные поля.");
        var columns = registration.CatalogEditColumns(_services, creating);
        var replacing = !deleting && edit.ExpectedParents is not null;
        var items = new List<BulkItem>(rows.Count);
        foreach (var row in rows)
        {
            var fields = row.Fields.Concat(edit.FixedValues.Select(p => new FieldChange(p.Key, [new PathSegment(p.Key)], p.Value))).ToArray();
            var ownerMember = false;
            if (setting.Type == typeof(TeamUser))
            {
                Guid? teamId = row.ExpectedParents?.GetValueOrDefault(nameof(TeamUser.TeamId));
                if (creating && fields.FirstOrDefault(f => f.Path is [{ Property: nameof(TeamUser.TeamId) }])?.Value is { ValueKind: JsonValueKind.String } value &&
                    value.TryGetGuid(out var selectedTeam)) teamId = selectedTeam;
                ownerMember = teamId is Guid id && _user.OwnsTeam(id);
            }
            if (deleting && !ownerMember && (!_user.IsAccess(meta, EnumLevelAccess.Remove) || !CatalogFieldAccess.CanReadModel(_user, meta)))
                return new(TransportStatus.Rejected, "Удаление записи недоступно.");
            if (creating && !ownerMember && !_user.IsAccess(meta, EnumLevelAccess.Add))
                return new(TransportStatus.Rejected, "Создание недоступно.");
            var patch = new List<object>();
            if (replacing)
            {
                if (edit.Kind != ChangeKind.Edit || registration.CatalogReplacement is not { } replacement ||
                    edit.Fields is not [var field] || field.ColumnId != replacement.Field || edit.ExpectedParents!.Count != 1)
                    return new(TransportStatus.Rejected, "Замена из окна владельца недоступна.");
                var owner = edit.ExpectedParents.Single();
                if (!replacement.Parents.Contains(owner.Key) || owner.Value is null || owner.Value == Guid.Empty ||
                    !_user.IsAccess(meta?.Fields.FirstOrDefault(f => f.Name == owner.Key), EnumLevelAccess.Read))
                    return new(TransportStatus.Rejected, "Владелец записи недоступен.");
                patch.Add(new { op = "test", path = "/" + owner.Key, value = owner.Value });
            }
            if (deleting && registration.CatalogDelete is { } deletion)
            {
                if (row.Fields.Count != 0 || deletion.ProtectedKeys?.Contains(row.Root.Id) == true ||
                    row.ExpectedParents is not { } parents || !parents.Keys.ToHashSet().SetEquals(deletion.Parents))
                    return new(TransportStatus.Rejected, "Удаление записи недоступно.");
                foreach (var field in deletion.Parents)
                    patch.Add(new { op = "test", path = "/" + field, value = parents[field] });
                patch.Add(new { op = "remove", path = "/" });
            }
            var changed = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in fields)
            {
                if (field.Path is not [{ Property: var property, ElementId: null }] || !changed.Add(property) ||
                    (!creating && field.OriginalValue.ValueKind == JsonValueKind.Undefined) || field.Value.ValueKind == JsonValueKind.Undefined ||
                    !(columns.Any(c => c.Id == field.ColumnId && c.SettingsField == property) || (replacing && field.ColumnId == property) ||
                        (assigning && field.ColumnId == property && registration.CatalogAssignmentFields.Contains(property))) ||
                    !(CatalogFieldAccess.CanWrite(_cache, _user, edit.Root.ObjectType, property, creating) ||
                      creating && ownerMember && property is nameof(TeamUser.TeamId) or nameof(TeamUser.UserId) ||
                      edit.Kind == ChangeKind.Edit && setting.Type == typeof(Team) && property == nameof(Team.GroupId) && _user.OwnsTeam(row.Root.Id)))
                    return new(TransportStatus.Rejected, "Поле недоступно для изменения в каталоге.");
                var path = "/" + property;
                if (!creating) patch.Add(new { op = "test", path, value = field.OriginalValue });
                patch.Add(new { op = creating ? "add" : "replace", path, value = field.Value });
            }

            if (patch.Count == 0) return new(TransportStatus.Rejected, "Заполните поля формы.");
            items.Add(new() { Id = row.Root.Id, Document = patch });
        }
        var operation = deleting ? EventHubService.Operation.Delete : creating ? EventHubService.Operation.Add : EventHubService.Operation.Update;
        var keys = rows.Select(row => row.Root).ToArray();
        var pending = new Pending(keys.ToHashSet(), operation);
        if (!_pending.TryAdd(command.ActionId, pending)) return new(TransportStatus.Rejected, "Команда уже отправлена.");
        try
        {
            var response = bulk ? await _back.BulkAction(edit.Root.ObjectType, items, ct, command.ActionId)
                : await _back.Action(edit.Root.ObjectType, JsonSerializer.Serialize(items[0].Document), edit.Root.Id, ct, command.ActionId);
            if (JsonSerializer.Deserialize<Guid>(response) != command.ActionId) return new(TransportStatus.Unknown, "Не удалось сопоставить ответ с командой.");
            // При потере уведомления SignalR успешный ответ инициирует ту же загрузку из Back.
            if (_pending.ContainsKey(command.ActionId))
                _cache.RefreshCatalogAction(keys, command.ActionId, _user.SessionId, _user.UserId, operation);
            return new(TransportStatus.Accepted);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Forbidden or
            HttpStatusCode.Unauthorized or HttpStatusCode.NotFound or HttpStatusCode.Conflict)
        {
            _pending.TryRemove(command.ActionId, out _);
            return new(TransportStatus.Rejected, ex.Message) { FieldErrors = (ex as BackService.ActionException)?.Error.Errors };
        }
    }

    public async Task<CommandCompletion?> GetOutcomeAsync(CommandEnvelope command, CancellationToken ct)
    {
        if (command.Context.Mode == TableMode.Ticket) return await _tickets.GetOutcomeAsync(command, ct);
        if (command.Context.IsCatalog && command.Context.UserId == _user.UserId &&
            command.Request.Deserialize<EditRequest>(TableJson.Options) is { Kind: ChangeKind.Add or ChangeKind.Copy or ChangeKind.Delete or ChangeKind.DeleteMany or ChangeKind.Edit or ChangeKind.BulkEdit } edit &&
            _cache.GetData().ContainsKey(edit.Root.ObjectType))
        {
            var operation = edit.Kind switch
            {
                ChangeKind.Delete or ChangeKind.DeleteMany => EventHubService.Operation.Delete,
                ChangeKind.Add or ChangeKind.Copy => EventHubService.Operation.Add,
                _ => EventHubService.Operation.Update
            };
            var path = $"{edit.Root.ObjectType}/CatalogCommand/{edit.Root.Id}/{command.ActionId}/{operation}";
            if (!JsonSerializer.Deserialize<bool>(await _back.Get(path, ct: ct))) return null;
            TableKey[] keys = edit.BulkRows?.Select(row => row.Root).ToArray() ?? [edit.Root];
            var pending = _pending.GetOrAdd(command.ActionId, _ => new(keys.ToHashSet(), operation));
            _cache.RefreshCatalogAction(keys, command.ActionId, _user.SessionId, _user.UserId, operation);
            try { await pending.Applied.Task.WaitAsync(TimeSpan.FromSeconds(10), ct); }
            catch (TimeoutException) { return null; }
            return new(command.ActionId, CompletionStatus.Confirmed);
        }
        return null;
    }

    public void Dispose()
    {
        _cache.CatalogActionApplied -= OnCatalogAction;
        _tickets.Completed -= OnCompleted;
    }
}
