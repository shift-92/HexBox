using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom;

public partial class ItSystemController
{
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<PassportHistoryPage>> PassportHistory(Guid id, [FromQuery] long? ticks,
        [FromQuery] int source, [FromQuery] long sequence, CancellationToken ct,
        [FromQuery] string? objectType = null, [FromQuery] DateTimeOffset? from = null, [FromQuery] DateTimeOffset? before = null,
        [FromQuery] bool typesOnly = false)
    {
        if (!ModelState.IsValid || ticks is < 0 || ticks > DateTime.MaxValue.Ticks || source < 0 || sequence < 0)
            return BadRequest("Некорректная позиция в истории.");
        if (from >= before) return BadRequest("Конец периода должен быть позже начала.");
        await using var db = await _dataContextFactory.CreateDbContextAsync(ct);
        var (roles, error) = await HistoryAccess(db, id, ct);
        if (error is not null) return error;
        return await new PassportHistoryReader(db, roles).ReadAsync(id,
            ticks.HasValue ? new(ticks.Value, source, sequence) : null, ct, objectType, from?.UtcDateTime, before?.UtcDateTime, typesOnly);
    }

    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet("{id:guid}/snapshot")]
    public async Task<ActionResult<PassportSnapshotPage>> PassportSnapshot(Guid id, [FromQuery] DateTimeOffset? at,
        [FromQuery] string? objectType, [FromQuery] long? after, CancellationToken ct)
    {
        if (!ModelState.IsValid || !at.HasValue || at > DateTimeOffset.UtcNow || after < 0)
            return BadRequest("Укажите прошедшую дату и корректную позицию в списке.");
        await using var db = await _dataContextFactory.CreateDbContextAsync(ct);
        var (roles, error) = await HistoryAccess(db, id, ct);
        if (error is not null) return error;
        var page = await new PassportHistoryReader(db, roles).SnapshotAsync(id, at.Value.UtcDateTime, objectType, after, ct);
        return page is null ? Forbid() : Ok(page);
    }

    private async Task<(List<Role> Roles, ActionResult? Error)> HistoryAccess(DataContext db, Guid id, CancellationToken ct)
    {
        if (HttpContext.Items[ClaimsTransformer.TrustedServiceUserKey] is not Guid userId || userId == Guid.Empty)
            return ([], Forbid());
        var roles = await SchemaRoles(db, userId, ct);
        if (!UserRoleAccess.Allows(typeof(ItSystem), roles, EnumLevelAccess.History)) return ([], Forbid());
        return await TicketReadAccess.VisibleSystems(db, roles, userId).AnyAsync(s => s.Id == id, ct)
            ? (roles, null) : ([], NotFound());
    }
}
