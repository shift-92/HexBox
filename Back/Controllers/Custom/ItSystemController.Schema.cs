using System.Data;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom;

public partial class ItSystemController
{
    private static readonly PropertyInfo SchemaField = typeof(ItSystem).GetProperty(nameof(ItSystem.Schema))!;

    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet("{id:guid}/schema")]
    public async Task<IActionResult> GetSchema(Guid id, CancellationToken ct)
    {
        await using var db = await _dataContextFactory.CreateDbContextAsync(ct);
        var userId = HttpContext.GetUserId();
        var roles = await SchemaRoles(db, userId, ct);
        if (!UserRoleAccess.Allows(SchemaField, roles, EnumLevelAccess.Read)) return Forbid();
        var row = await TicketReadAccess.VisibleSystems(db, roles, userId).Where(system => system.Id == id)
            .Select(system => new { system.Schema })
            .SingleOrDefaultAsync(ct);
        if (row is null) return NotFound();
        await schemaFiles.PruneAsync(id);
        return Ok(await schemaFiles.ReadAsync(id, row.Schema, false, ct));
    }

    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [RequestSizeLimit(8 * 1024 * 1024)]
    [HttpLogging(HttpLoggingFields.All & ~HttpLoggingFields.RequestBody)]
    [HttpPut("{id:guid}/schema")]
    public async Task<IActionResult> ChangeSchema(Guid id, PassportSchemaChange change, CancellationToken ct)
    {
        var content = change.Image;
        string? version;
        try { version = PassportSchemaFiles.FileName(change); }
        catch (ChangeValidationException ex) { return BadRequest(ex.Message); }
        var userId = HttpContext.GetUserId();
        await using var db = await _dataContextFactory.CreateDbContextAsync(ct);
        List<HubOperation> notifications = [];
        var result = await db.Database.CreateExecutionStrategy().ExecuteAsync<IActionResult>(async () =>
        {
            db.ChangeTracker.Clear();
            notifications.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var roles = await SchemaRoles(db, userId, ct);
            if (!UserRoleAccess.Allows(SchemaField, roles, EnumLevelAccess.Read) ||
                !UserRoleAccess.Allows(SchemaField, roles, EnumLevelAccess.Write) ||
                !UserRoleAccess.Allows(typeof(ItSystem), roles, EnumLevelAccess.Write)) return Forbid();
            var visible = TicketReadAccess.VisibleSystems(db, roles, userId).Select(system => system.Id);
            var current = await db.Set<ItSystem>().FromSql(
                $"SELECT * FROM [it_system].[it_systems] WITH (UPDLOCK, HOLDLOCK) WHERE [id] = {id}")
                .Where(system => visible.Contains(system.Id)).Select(system => new { system.Schema }).SingleOrDefaultAsync(ct);
            if (current is null) return NotFound();
            if (current.Schema == version)
            {
                // После потери ответа предыдущая транзакция уже могла завершиться.
                if (version != change.ExpectedVersion)
                    notifications.Add(new(ItSystem.OBJECT_TYPE, id, [nameof(ItSystem.Schema)], Operation.Update));
                return Ok();
            }
            if (current.Schema != change.ExpectedVersion) return Conflict("Схема уже изменилась. Проверьте актуальную версию.");

            var parameter = new Parameter { Context = db, HttpContext = HttpContext, IsCatalogCommand = true, IsPassportSchemaChange = true };
            var error = await UpdateCatalogField(id, SchemaField, current.Schema, version, parameter, roles, notifications, userId, ct);
            if (error is not null) return error;
            if (content is not null) await schemaFiles.WriteAsync(id, version!, content, ct);
            await transaction.CommitAsync(ct);
            return Ok();
        });
        if (result is OkResult)
        {
            await schemaFiles.PruneAsync(id);
            if (notifications.Count > 0) await _hub.SendFrontHub(notifications, HttpContext);
        }
        return result;
    }

    private static Task<List<Role>> SchemaRoles(DataContext db, Guid userId, CancellationToken ct) =>
        userId == Guid.Empty ? Task.FromResult(new List<Role>()) :
            UserRoleAccess.Roles(db, userId).Include(role => role.Accesses).AsNoTracking().ToListAsync(ct);

}
