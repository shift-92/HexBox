using Common.Ticket.Metadata;
using Common.Ticket.Models;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Data;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;

namespace Back.Controllers;

public partial class CmdbControllerBase<T>
{
    private sealed record CatalogChange(PropertyInfo Field, object? Original, object? Value);

    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    [HttpGet("CatalogCreation/{id:guid}/{actionId:guid}")]
    public Task<IActionResult> CatalogCreationOutcome(Guid id, Guid actionId, CancellationToken ct) =>
        CatalogCommandOutcome(id, actionId, EnumHistoryType.Add, ct);

    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    [HttpGet("CatalogCommand/{id:guid}/{actionId:guid}/{operation}")]
    public async Task<IActionResult> CatalogCommandOutcome(Guid id, Guid actionId, EnumHistoryType operation, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        if (userId == Guid.Empty || !User.HasClaim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_SERVICE))
            return Forbid();
        await using var db = await dataContextFactory.CreateDbContextAsync(ct);
        var type = new T().GetObjectType();
        return Ok(await db.Set<CatalogCommand>().AnyAsync(r => r.ActionId == actionId && r.UserId == userId &&
            r.RowId == id && r.ObjectType == type && r.Operation == operation, ct));
    }

    private sealed record CatalogRow(Guid Id, EnumHistoryType Operation, List<CatalogChange> Changes, Dictionary<string, Guid?> Parents);

    private static CatalogRow ParseCatalogRow(BulkPatchItem item, Microsoft.EntityFrameworkCore.Metadata.IEntityType model)
    {
        if (item.Id is not Guid id || id == Guid.Empty || id == DefaultGuid.ND || item.Document?.Operations is not { Count: > 0 } operations)
            throw new ChangeValidationException("Некорректная строка команды каталога.");
        var creating = operations[0].op == "add";
        var deleting = operations[^1].op == "remove";
        var parents = new Dictionary<string, Guid?>(StringComparer.Ordinal);
        // Для удаления доступа проверяем роль и исходные флаги, показанные в форме.
        if (typeof(T) == typeof(RoleAccess) && deleting)
        {
            if (operations.Count != 3 || operations[0].op != "test" || operations[0].path != "/RoleId" ||
                operations[1].op != "test" || operations[1].path != "/Level" || operations[2].path != "/")
                throw new ChangeValidationException("Требуется исходная роль и уровень доступа.");
            var level = typeof(RoleAccess).GetProperty(nameof(RoleAccess.Level))!;
            var original = ScalarValues.Read(level, JsonSerializer.SerializeToElement(operations[1].value));
            var owner = ScalarValues.Read(typeof(RoleAccess).GetProperty(nameof(RoleAccess.RoleId))!, JsonSerializer.SerializeToElement(operations[0].value));
            return new(id, EnumHistoryType.Delete, [new(level, original, original)], new() { [nameof(RoleAccess.RoleId)] = (Guid?)owner });
        }
        if (deleting)
        {
            if (model[DataContextConfig.CatalogDeleteParents] is not string[] parentFields ||
                operations.Count != parentFields.Length + 1 || operations[^1].path != "/")
                throw new ChangeValidationException("Для удаления требуется подтверждение текущего родителя.");
            foreach (var test in operations.SkipLast(1))
            {
                if (test.op != "test" || test.path is not ['/', ..] || !parentFields.Contains(test.path[1..]))
                    throw new ChangeValidationException("Недопустимая проверка родителя.");
                var property = model.FindProperty(test.path[1..])!;
                var value = ScalarValues.Read(property.PropertyInfo!, JsonSerializer.SerializeToElement(test.value));
                if ((value is null && !property.IsNullable) || !parents.TryAdd(property.Name, (Guid?)value))
                    throw new ChangeValidationException("Некорректное значение родителя.");
            }
        }
        // Замена из окна владельца: test владельца, test исходного значения, replace того же поля.
        else if (operations.Count == 3 && operations[0].op == "test" && operations[0].path is ['/', ..] &&
            operations[1].op == "test" && operations[1].path is ['/', ..] && operations[2].op == "replace" && operations[2].path == operations[1].path &&
            model.FindProperty(operations[1].path[1..]) is { PropertyInfo: { } guardedField } guarded &&
            guarded[DataContextConfig.CatalogReplaceParents] is string[] allowedParents && allowedParents.Contains(operations[0].path[1..]))
        {
            var parent = model.FindProperty(operations[0].path[1..])!;
            if (ScalarValues.Read(parent.PropertyInfo!, JsonSerializer.SerializeToElement(operations[0].value)) is not Guid owner ||
                owner == Guid.Empty || owner == DefaultGuid.ND)
                throw new ChangeValidationException("Укажите владельца записи.");
            parents.Add(parent.Name, owner);
            var before = ScalarValues.Read(guardedField, JsonSerializer.SerializeToElement(operations[1].value));
            var after = ScalarValues.Read(guardedField, JsonSerializer.SerializeToElement(operations[2].value));
            if (!guarded.IsNullable && (before is null || after is null)) throw new ChangeValidationException("Требуется значение поля.");
            return new(id, EnumHistoryType.Update, [new(guardedField, before, after)], parents);
        }
        else if (!creating && operations.Count % 2 != 0)
            throw new ChangeValidationException("Для каждого поля требуются операции test и replace.");
        if (creating && model[DataContextConfig.CatalogCreate] is not true) throw new ChangeValidationException("Создание в каталоге недоступно.");
        var changes = new List<CatalogChange>();
        var fields = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; !deleting && index < operations.Count; index += creating ? 1 : 2)
        {
            var test = operations[index];
            var replace = creating ? test : operations[index + 1];
            if ((creating ? test.op != "add" : test.op != "test" || replace.op != "replace") || test.path != replace.path ||
                test.path is not ['/', ..] || !fields.Add(test.path[1..]))
                throw new ChangeValidationException("Некорректная пара операций над полем.");
            var property = model.FindProperty(test.path[1..]);
            if (property is null || (property[DataContextConfig.CatalogEditable] is not true && !(creating && property[DataContextConfig.CatalogCreateOnly] is true)) ||
                property.PropertyInfo is not { CanWrite: true } field || property.IsPrimaryKey())
                throw new ChangeValidationException("Редактирование поля в каталоге недоступно.");
            var original = creating ? null : ScalarValues.Read(field, JsonSerializer.SerializeToElement(test.value));
            var value = ScalarValues.Read(field, JsonSerializer.SerializeToElement(replace.value));
            if (value is null && !property.IsNullable) throw new ChangeValidationException($"Поле {field.Name} не допускает null.");
            changes.Add(new(field, original, value));
        }
        return new(id, deleting ? EnumHistoryType.Delete : creating ? EnumHistoryType.Add : EnumHistoryType.Update, changes, parents);
    }

    private async Task<IActionResult> ApplyCatalogCommand(List<BulkPatchItem> items, Parameter parameter, Guid actionId, bool bulk, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        if (userId == Guid.Empty || !User.HasClaim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_SERVICE)) return Forbid();
        if (items is not { Count: > 0 } || items.Any(i => i is null) || items.DistinctBy(i => i.Id).Count() != items.Count)
            return BadRequest("Требуется непустой набор уникальных строк.");
        await using var db = await dataContextFactory.CreateDbContextAsync(ct);
        parameter.Context = db;
        parameter.IsCatalogCommand = true;
        var model = db.Model.FindEntityType(typeof(T))!;
        var accessMatrix = typeof(T) == typeof(RoleAccess);
        List<CatalogRow> rows;
        try { rows = items.Select(item => ParseCatalogRow(item, model)).ToList(); }
        catch (ChangeValidationException ex) { return BadRequest(ex.Message); }
        var bulkDelete = bulk && !accessMatrix && rows.All(row => row.Operation == EnumHistoryType.Delete);
        if (bulk && !accessMatrix && !bulkDelete &&
            (model[DataContextConfig.CatalogBulkEdit] is not true || rows.Any(row => row.Operation != EnumHistoryType.Update || row.Parents.Count != 0)))
            return BadRequest("Групповая команда должна содержать только разрешённые изменения полей или только удаления.");

        Guid? targetRole = null;
        if (accessMatrix)
        {
            foreach (var row in rows)
            {
                var owner = row.Operation == EnumHistoryType.Add
                    ? (Guid?)row.Changes.Find(c => c.Field.Name == nameof(RoleAccess.RoleId))?.Value
                    : row.Parents.GetValueOrDefault(nameof(RoleAccess.RoleId));
                if (!owner.HasValue || owner == Guid.Empty || targetRole.HasValue && owner != targetRole ||
                    row.Operation == EnumHistoryType.Add && row.Changes.Count != 3 || bulk && row.Operation == EnumHistoryType.Update)
                    return BadRequest("Ожидается изменение доступов одной роли.");
                if (!RoleGuid.AllowsCustomAccesses(owner.Value)) return Forbid();
                targetRole = owner;
            }
        }
        var root = rows[0];
        var type = new T().GetObjectType();
        var hash = accessMatrix ? SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            Bulk = bulk, Rows = rows.Select(r => new { r.Id, r.Operation, r.Parents, Fields = r.Changes.Select(c => new { c.Field.Name, c.Original, c.Value }) })
        })) : root.Operation switch
        {
            EnumHistoryType.Delete when bulkDelete => SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
                rows.Select(row => new { row.Id, Parents = row.Parents.OrderBy(p => p.Key, StringComparer.Ordinal) }))),
            // Сохраняем хеш старых квитанций для моделей с единственным родителем.
            EnumHistoryType.Delete when root.Parents.Count == 1 && root.Parents.Values.Single() is Guid parent => SHA256.HashData(parent.ToByteArray()),
            EnumHistoryType.Delete => SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(root.Parents.OrderBy(p => p.Key, StringComparer.Ordinal))),
            EnumHistoryType.Add => SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
                root.Changes.OrderBy(c => c.Field.Name, StringComparer.Ordinal).Select(c => new { c.Field.Name, c.Value }))),
            EnumHistoryType.Update when root.Parents.Count > 0 => SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
                { root.Id, root.Parents, Fields = root.Changes.Select(c => new { c.Field.Name, c.Original, c.Value }) })),
            _ => SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(rows.Select(r => new { r.Id, Fields = r.Changes.Select(c => new { c.Field.Name, c.Original, c.Value }) })))
        };
        List<HubOperation> notifications = [];
        var result = await db.Database.CreateExecutionStrategy().ExecuteAsync<IActionResult>(async () =>
        {
            db.ChangeTracker.Clear();
            notifications.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var roles = await UserRoleAccess.Roles(db, userId).Include(r => r.Accesses).AsNoTracking().ToListAsync(ct);
            if (typeof(T) == typeof(FieldSetting) && !roles.Any(role => role.Id == EnumRole.Administrator.ToGuid())) return Forbid();
            var teamIds = rows.Select(ManagedTeamId).OfType<Guid>().Distinct().ToArray();
            var ownedTeams = teamIds.Length == 0 ? [] : await db.Set<TeamOwner>()
                .Where(o => o.UserId == userId && teamIds.Contains(o.TeamId)).Select(o => o.TeamId).ToHashSetAsync(ct);
            bool OwnsTeam(CatalogRow row) => ManagedTeamId(row) is Guid teamId && ownedTeams.Contains(teamId);
            if (accessMatrix)
            {
                if (!CanChangeRoleAccess(roles, root.Operation, bulk)) return Forbid();
            }
            else
            {
                var access = root.Operation switch { EnumHistoryType.Delete => EnumLevelAccess.Remove, EnumHistoryType.Add => EnumLevelAccess.Add, _ => EnumLevelAccess.Write };
                var roleCanChange = UserRoleAccess.Allows(typeof(T), roles, access);
                foreach (var row in rows)
                {
                    var owner = OwnsTeam(row);
                    if (!roleCanChange && !owner) return Forbid();
                    foreach (var change in row.Changes)
                    {
                        if (owner && (typeof(T) == typeof(TeamUser) || change.Field.Name == nameof(Team.GroupId))) continue;
                        if (!roleCanChange || !UserRoleAccess.Allows(change.Field, roles, EnumLevelAccess.Read) ||
                            !(UserRoleAccess.Allows(change.Field, roles, EnumLevelAccess.Write) ||
                              row.Operation == EnumHistoryType.Add && UserRoleAccess.Allows(change.Field, roles, EnumLevelAccess.Add))) return Forbid();
                    }
                    if (row.Operation == EnumHistoryType.Update && row.Parents.Keys.Any(field =>
                        !UserRoleAccess.Allows(model.FindProperty(field)!.PropertyInfo!, roles, EnumLevelAccess.Read))) return Forbid();
                    if (row.Operation == EnumHistoryType.Delete && !owner && !CanReadCatalogType(typeof(T), roles)) return Forbid();
                }
            }
            var receipt = await db.Set<CatalogCommand>().FromSql(
                $"SELECT * FROM [system].[catalog_commands] WITH (UPDLOCK, HOLDLOCK) WHERE [action_id] = {actionId}")
                .AsNoTracking().SingleOrDefaultAsync(ct);
            if (receipt is not null)
                return receipt.UserId == userId && receipt.RowId == root.Id && receipt.ObjectType == type &&
                    receipt.Operation == root.Operation && receipt.RequestHash.SequenceEqual(hash) ? Ok(actionId) : Conflict("Идентификатор команды уже использован.");
            if (accessMatrix && bulk)
            {
                var current = await db.Set<RoleAccess>().Where(grant => grant.RoleId == targetRole).Select(grant => grant.Id).ToListAsync(ct);
                if (!rows.Where(r => r.Operation == EnumHistoryType.Delete).Select(r => r.Id).ToHashSet().SetEquals(current))
                    return Conflict("Состав доступов роли изменился. Откройте копирование заново.");
            }
            foreach (var change in rows)
            {
                var error = await ApplyCatalogRow(change, parameter, roles, notifications, userId, type, ct, OwnsTeam(change));
                if (error is not null) return error;
                db.ChangeTracker.Clear();
            }
            db.Add(new CatalogCommand { ActionId = actionId, UserId = userId, RowId = root.Id, ObjectType = type, Operation = root.Operation, RequestHash = hash });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Ok(actionId);
        });
        if (result is OkObjectResult) await hub.SendFrontHub(notifications, HttpContext, actionId);
        return result;
    }

    private static Guid? ManagedTeamId(CatalogRow row)
    {
        if (typeof(T) == typeof(Team) && row.Operation == EnumHistoryType.Update &&
            row.Changes.Any(c => c.Field.Name == nameof(Team.GroupId))) return row.Id;
        if (typeof(T) != typeof(TeamUser)) return null;
        if (row.Operation == EnumHistoryType.Delete) return row.Parents.GetValueOrDefault(nameof(TeamUser.TeamId));
        return row.Operation == EnumHistoryType.Add && row.Changes.All(c => c.Field.Name is nameof(TeamUser.TeamId) or nameof(TeamUser.UserId))
            ? (Guid?)row.Changes.Find(c => c.Field.Name == nameof(TeamUser.TeamId))?.Value : null;
    }

    private static bool CanChangeRoleAccess(List<Role> roles, EnumHistoryType operation, bool copy)
    {
        bool Allows(EnumLevelAccess access) => UserRoleAccess.Allows(typeof(RoleAccess), roles, access);
        bool Field(string name, EnumLevelAccess access) => UserRoleAccess.Allows(typeof(RoleAccess).GetProperty(name)!, roles, access);
        string[] fields = [nameof(RoleAccess.RoleId), nameof(RoleAccess.Access), nameof(RoleAccess.Level)];
        if (!CanReadCatalogType(typeof(Role), roles) || fields.Any(name => !Field(name, EnumLevelAccess.Read))) return false;
        if ((copy || operation == EnumHistoryType.Delete) && !Allows(EnumLevelAccess.Remove)) return false;
        if (copy || operation == EnumHistoryType.Add)
            return Allows(EnumLevelAccess.Add) && fields.All(name => Field(name, EnumLevelAccess.Write) || Field(name, EnumLevelAccess.Add));
        return operation == EnumHistoryType.Delete || Allows(EnumLevelAccess.Write) && Field(nameof(RoleAccess.Level), EnumLevelAccess.Write);
    }

    protected Task<IActionResult?> UpdateCatalogField(Guid id, PropertyInfo field, object? original, object? value,
        Parameter parameter, List<Role> roles, List<HubOperation> notifications, Guid userId, CancellationToken ct) =>
        ApplyCatalogRow(new(id, EnumHistoryType.Update, [new(field, original, value)], []), parameter, roles,
            notifications, userId, new T().GetObjectType(), ct);

    private async Task<IActionResult?> ApplyCatalogRow(CatalogRow command, Parameter parameter, List<Role> roles,
        List<HubOperation> notifications, Guid userId, string type, CancellationToken ct, bool teamOwner = false)
    {
        var (id, operation, changes, parents) = command;
        var creating = operation == EnumHistoryType.Add;
        var deleting = operation == EnumHistoryType.Delete;
        var db = parameter.Context;
        var model = db.Model.FindEntityType(typeof(T))!;
        IQueryable<Guid?>? teams = roles.Any(role => role.Id == EnumRole.Administrator.ToGuid()) ? null :
            db.Set<TeamUser>().Where(member => member.UserId == userId).Select(member => (Guid?)member.TeamId);
        var candidates = VisibleCatalogRows(db.Set<T>(), model, teams).Cast<T>();
        var row = await candidates.SingleOrDefaultAsync(item => item.Id == id, ct);
        if (creating)
        {
            if (row is not null) return Conflict("Объект с таким идентификатором уже существует.");
            row = new T { Id = id };
            db.Add(row);
        }
        else if (row is null) return NotFound();
        else if (model[DataContextConfig.CatalogReservation] is string reservation && db.Entry(row).Property(reservation).CurrentValue is not null)
            return Conflict("Запись зарезервирована заявкой.");
        if (!creating && changes.Any(c => !CatalogValuesEqual(c.Field.GetValue(row), c.Original)))
            return Conflict("Значение уже изменилось. Откройте редактор ещё раз.");
        var entry = db.Entry(row);
        if (parents.Any(p => !Equals(entry.Property(p.Key).CurrentValue, p.Value)))
            return Conflict("Родитель записи изменился. Откройте подтверждение заново.");

        // При замене из карточки владелец должен оставаться доступен пользователю.
        if (!deleting && !creating)
            foreach (var parent in parents.Keys)
            {
                var ownerKey = model.FindProperty(parent)!.GetContainingForeignKeys().Single();
                if (!CanReadCatalogType(ownerKey.PrincipalEntityType.ClrType, roles) || !await CanReadCatalogReference(entry, ownerKey, teams, ct)) return Forbid();
            }

        var modified = changes.Where(c => creating || !CatalogValuesEqual(c.Original, c.Value)).ToArray();
        if (!deleting && modified.Length == 0) return null;
        var key = id.ToString("D").ToUpperInvariant();
        var history = db.Set<History>().Where(h => h.Type == type && h.Key == key);
        var previousSequence = await history.MaxAsync(h => (long?)h.SequenceId, ct) ?? 0;
        if (deleting)
            db.Remove(row);
        foreach (var change in modified)
        {
            var foreignKey = model.FindProperty(change.Field.Name)!.GetContainingForeignKeys().SingleOrDefault();
            if (!creating && row is Ip && change.Original is Guid && foreignKey?.PrincipalEntityType[DataContextConfig.CatalogOwnerTeam] is not null &&
                !await CanReadCatalogReference(entry, foreignKey, teams, ct)) return Forbid();
            change.Field.SetValue(row, change.Value);
            if (foreignKey is null || change.Value is null) continue;
            if (!(teamOwner && row is TeamUser) && !CanReadCatalogType(foreignKey.PrincipalEntityType.ClrType, roles)) return Forbid();
            if (change.Value is not Guid targetId || targetId == Guid.Empty || targetId == DefaultGuid.ND)
                return BadRequest($"Поле {change.Field.Name}: выбранный объект недоступен.");
            if (!await CanReadCatalogReference(entry, foreignKey, teams, ct))
            {
                // UpdateGroupTeam создаёт TeamGroup при первом назначении группы каталога AD.
                if (row is not Team || change.Field.Name != nameof(Team.GroupId) || !CanReadCatalogType(typeof(Group), roles) ||
                    !await db.Set<Group>().AnyAsync(group => group.Id == targetId && !group.Deleted, ct))
                    return BadRequest($"Поле {change.Field.Name}: выбранный объект недоступен.");
            }
        }
        if (creating && model.GetForeignKeys().Any(fk => fk.IsRequired && fk.Properties.Any(p =>
            (p.FindAnnotation(DataContextConfig.CatalogEditable)?.Value is true || p.FindAnnotation(DataContextConfig.CatalogCreateOnly)?.Value is true) &&
            !changes.Any(c => c.Field.Name == p.Name))))
            return BadRequest("Заполните обязательные ссылки.");
        var error = await SaveResult(parameter, notifications);
        if (error is not null) return error;

        if (deleting && !await history.AnyAsync(h => h.SequenceId > previousSequence && h.Action == EnumHistoryType.Delete, ct))
        {
            var (parentType, parentKey) = CatalogHistoryParent(entry);
            await db.AddChangeHistory(HttpContext.GetServiceId(), userId, operation, parentType, parentKey, type, key,
                parents.ToDictionary(p => p.Key, p => ((string?)p.Value?.ToString(), (string?)null)));
        }
        if (!deleting)
        {
            var recorded = await history.Where(h => h.SequenceId > previousSequence)
                .SelectMany(h => h.Values.Select(v => v.Field)).ToListAsync(ct);
            var missing = modified.Where(c => !recorded.Contains(c.Field.Name)).ToDictionary(c => c.Field.Name,
                c => (HistoryText(c.Field.GetValue(row)), (string?)null));
            if (missing.Count > 0)
            {
                var (parentType, parentKey) = CatalogHistoryParent(entry);
                await db.AddChangeHistory(HttpContext.GetServiceId(), userId, operation, parentType, parentKey, type, key, missing);
            }
        }
        return null;
    }

    private static (string? Type, string? Key) CatalogHistoryParent(EntityEntry<T> entry)
    {
        if (entry.Metadata[DataContextConfig.CatalogHistoryParents] is string[] fields)
            foreach (var field in fields)
            {
                var property = entry.Property(field);
                if (property.CurrentValue is not Guid id) continue;
                var parent = property.Metadata.GetContainingForeignKeys().Single().PrincipalEntityType.ClrType;
                return (Data.DataNameTypes[parent], id.ToString());
            }
        return (null, null);
    }

    protected static bool CanReadCatalogType(Type type, List<Role> roles) =>
        UserRoleAccess.Allows(type, roles, EnumLevelAccess.Read) || type.GetProperties().Any(p => UserRoleAccess.Allows(p, roles, EnumLevelAccess.Read));

    private static Task<bool> CanReadCatalogReference(EntityEntry<T> entry, Microsoft.EntityFrameworkCore.Metadata.IForeignKey key,
        IQueryable<Guid?>? teams, CancellationToken ct)
    {
        var rows = entry.Reference(key.DependentToPrincipal!.Name).Query();
        return VisibleCatalogRows(rows, key.PrincipalEntityType, teams).Cast<IModel>().AnyAsync(ct);
    }

    private static IQueryable VisibleCatalogRows(IQueryable rows, Microsoft.EntityFrameworkCore.Metadata.IEntityType model, IQueryable<Guid?>? teams)
    {
        if (teams is null || model[DataContextConfig.CatalogOwnerTeam] is not string path) return rows;
        var item = Expression.Parameter(model.ClrType, "item");
        var owner = path.Split('.').Aggregate((Expression)item, Expression.Property);
        var contains = Expression.Call(typeof(Queryable), nameof(Queryable.Contains), [typeof(Guid?)],
            teams.Expression, Expression.Convert(owner, typeof(Guid?)));
        var where = Expression.Call(typeof(Queryable), nameof(Queryable.Where), [model.ClrType], rows.Expression,
            Expression.Quote(Expression.Lambda(contains, item)));
        return rows.Provider.CreateQuery(where);
    }

    private static bool CatalogValuesEqual(object? first, object? second) =>
        first is byte[] a && second is byte[] b ? a.AsSpan().SequenceEqual(b) : Equals(first, second);

    private static string? HistoryText(object? value)
    {
        if (value is null) return null;
        var json = JsonSerializer.SerializeToElement(value, ChangeJson.Options);
        return json.ValueKind == JsonValueKind.String ? json.GetString() : json.GetRawText();
    }
}
