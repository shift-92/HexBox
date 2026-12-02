using Common.Models.Role;
using Front.Models;
using Front.UniversalTables.Models;
using System.Text.Json;
using Operation = Front.Services.EventHubService.Operation;

namespace Front.Services;

internal sealed class RoleAccessCommands(WebDataService cache, CurrentUserService user, BackService back)
{
    private sealed record Change(Guid Id, Operation Operation, object[] Patch);

    private Role ReadRole(Guid id) => cache.GetList<Role>(user).FirstOrDefault(role => role.Id == id)
        ?? throw new InvalidOperationException("Роль недоступна.");

    private void Require(Guid roleId, EnumLevelAccess operation)
    {
        if (!RoleAccessPolicy.CanChange(cache, user, roleId, operation))
            throw new InvalidOperationException("Недостаточно прав для изменения доступов роли.");
    }

    private static Change Add(Guid role, string access, EnumLevelAccess level) => new(Guid.NewGuid(), Operation.Add,
        [new { op = "add", path = "/RoleId", value = role }, new { op = "add", path = "/Access", value = access },
         new { op = "add", path = "/Level", value = (int)level }]);

    private static Change Modify(RoleAccess grant, EnumLevelAccess level)
    {
        var deleting = level == EnumLevelAccess.None;
        return new(grant.Id, deleting ? Operation.Delete : Operation.Update,
            [new { op = "test", path = "/RoleId", value = grant.RoleId },
             new { op = "test", path = "/Level", value = (int)grant.Level },
             deleting ? (object)new { op = "remove", path = "/" } : new { op = "replace", path = "/Level", value = (int)level }]);
    }

    internal Task ToggleAsync(Guid roleId, string access, EnumLevelAccess mask, CancellationToken ct)
    {
        if (mask == EnumLevelAccess.None) return Task.CompletedTask;
        var grant = ReadRole(roleId).Accesses.FirstOrDefault(item => item.Access == access);
        var level = grant?.Level ?? EnumLevelAccess.None;
        level = level.HasFlag(mask) ? level & ~mask : level | mask;
        Require(roleId, grant is null ? EnumLevelAccess.Add : level == EnumLevelAccess.None ? EnumLevelAccess.Remove : EnumLevelAccess.Write);
        return SendAsync([grant is null ? Add(roleId, access, level) : Modify(grant, level)], false, ct);
    }

    internal Task CopyAsync(Guid targetId, Guid sourceId, CancellationToken ct)
    {
        Require(targetId, EnumLevelAccess.Add);
        Require(targetId, EnumLevelAccess.Remove);
        if (targetId == sourceId) throw new InvalidOperationException("Выберите другую роль.");
        var target = ReadRole(targetId);
        var source = ReadRole(sourceId);
        return SendAsync([.. target.Accesses.Select(item => Modify(item, EnumLevelAccess.None)),
            .. source.Accesses.Select(item => Add(targetId, item.Access, item.Level))], true, ct);
    }

    private async Task SendAsync(List<Change> changes, bool copy, CancellationToken ct)
    {
        if (changes.Count == 0) return;
        const string type = RoleAccess.OBJECT_TYPE;
        var actionId = Guid.NewGuid();
        var session = user.SessionId;
        var actor = user.UserId;
        var pending = changes.Select(change => (new TableKey(type, change.Id), change.Operation)).ToHashSet();
        var applied = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnApplied(Guid action, Guid origin, Guid userId, TableKey key, Operation operation)
        {
            if (action != actionId || origin != session || userId != actor) return;
            lock (pending)
            {
                if (pending.Remove((key, operation)) && pending.Count == 0) applied.TrySetResult();
            }
        }

        cache.CatalogActionApplied += OnApplied;
        try
        {
            var first = changes[0];
            try
            {
                var response = copy ? await back.BulkAction(type, changes.Select(change =>
                    new BulkItem { Id = change.Id, Document = change.Patch }).ToList(), ct, actionId)
                    : await back.Action(type, JsonSerializer.Serialize(first.Patch), first.Id, ct, actionId);
                if (JsonSerializer.Deserialize<Guid>(response) != actionId)
                    throw new InvalidOperationException("Ответ сервера относится к другой команде.");
            }
            catch (HttpRequestException ex) when (ex.StatusCode is null)
            {
                if (!JsonSerializer.Deserialize<bool>(await back.Get($"{type}/CatalogCommand/{first.Id}/{actionId}/{first.Operation}", ct: ct))) throw;
            }

            // Успешная квитанция позволяет перечитать строки, если уведомление SignalR потерялось.
            lock (pending)
            {
                foreach (var group in pending.GroupBy(item => item.Operation))
                    cache.RefreshCatalogAction(group.Select(item => item.Item1), actionId, session, actor, group.Key);
            }
            try { await applied.Task.WaitAsync(TimeSpan.FromSeconds(30), ct); }
            catch (TimeoutException) { throw new TimeoutException("Сервер применил изменения, но кэш ещё не подтвердил все строки."); }
        }
        finally { cache.CatalogActionApplied -= OnApplied; }
    }
}
