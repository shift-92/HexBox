using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;

namespace Back.Controllers;

public partial class CmdbControllerBase<T>
{
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet("HistoryEvents/{id:guid}")]
    public async Task<IActionResult> HistoryEvents(Guid id, [FromQuery] string[] fields, [FromQuery] bool singleField,
        [FromQuery] int page, [FromQuery] int size, [FromQuery] DateTime? lastDate, CancellationToken ct)
    {
        if (!ModelState.IsValid || fields.Length == 0 || singleField && fields.Length != 1 ||
            page < 0 || size is < 1 or > 100 || (long)page * size > int.MaxValue) return BadRequest();
        if (HttpContext.Items[ClaimsTransformer.TrustedServiceUserKey] is not Guid userId || userId == Guid.Empty)
            return Forbid();

        await using var db = await dataContextFactory.CreateDbContextAsync(ct);
        var roles = await UserRoleAccess.Roles(db, userId).Include(r => r.Accesses).AsNoTracking().ToListAsync(ct);
        var admin = roles.Any(r => r.Id == EnumRole.Administrator.ToGuid());
        var model = db.Model.FindEntityType(typeof(T))!;
        bool CanReadField(PropertyInfo p) => !p.IsDefined(typeof(HistoryIgnoreAttribute)) &&
            UserRoleAccess.Allows(p, roles, EnumLevelAccess.Read) && UserRoleAccess.Allows(p, roles, EnumLevelAccess.History);
        if (typeof(T) == typeof(FieldSetting) && !admin || !singleField && !UserRoleAccess.Allows(typeof(T), roles, EnumLevelAccess.History) ||
            fields.Any(f => model.FindProperty(f)?.PropertyInfo is not { } p || !CanReadField(p))) return Forbid();

        var teams = admin ? null : db.Set<TeamUser>().Where(m => m.UserId == userId).Select(m => (Guid?)m.TeamId);
        var visible = VisibleCatalogObjects(db.Set<T>(), model, teams).Cast<T>();
        if (!await visible.AnyAsync(row => row.Id == id, ct)) return NotFound();

        var type = new T().GetObjectType();
        var types = HistoryEvent.TypesFor(type);
        var key = id.ToString("D").ToUpperInvariant();
        var events = db.Set<History>().Where(h => h.Key == key && types.Contains(h.Type));
        if (lastDate.HasValue) events = events.Where(h => h.DateTimeUtc < lastDate.Value);
        var values = db.Set<HistoryValue>().Where(v => fields.Contains(v.Field));
        foreach (var profile in types.Skip(1))
        {
            var profileType = Data.DataTypes[profile].Type;
            var hidden = fields.Where(f => profileType.GetProperty(f) is { } p && !CanReadField(p)).ToArray();
            if (hidden.Length > 0) values = values.Where(v => v.History.Type != profile || !hidden.Contains(v.Field));
        }

        var feed = events.Where(h => values.Any(v => v.HistoryId == h.Id) ||
            !singleField && h.Type == type && h.Action != EnumHistoryType.Update && !h.Values.Any());
        var total = await feed.CountAsync(ct);
        var headers = await feed.OrderByDescending(h => h.DateTimeUtc).ThenByDescending(h => h.SequenceId)
            .Skip(page * size).Take(size).Select(h => new { h.Id, h.DateTimeUtc, h.UserId, h.Action }).ToListAsync(ct);
        var ids = headers.Select(h => h.Id).ToArray();

        // Add и Delete ограничивают историю одного экземпляра, даже если событие не содержит этого поля.
        var details = await (
            from v in values.Where(v => ids.Contains(v.HistoryId))
            from prior in events.Where(h => v.History.Action == EnumHistoryType.Update && h.Type == v.History.Type &&
                (h.DateTimeUtc < v.History.DateTimeUtc || h.DateTimeUtc == v.History.DateTimeUtc && h.SequenceId < v.History.SequenceId) &&
                (h.Action != EnumHistoryType.Update || h.Values.Any(old => old.Field == v.Field)))
                .OrderByDescending(h => h.DateTimeUtc).ThenByDescending(h => h.SequenceId).Take(1).DefaultIfEmpty()
            from old in db.Set<HistoryValue>().Where(old => old.HistoryId == prior.Id && prior.Action != EnumHistoryType.Delete &&
                old.Field == v.Field).OrderByDescending(old => old.SequenceId).Take(1).DefaultIfEmpty()
            orderby v.SequenceId
            select new { v.HistoryId, v.Field, v.Value, v.Comment, v.History.Action, PreviousId = (Guid?)old.Id, Previous = old.Value }
        ).ToListAsync(ct);
        var changes = details.ToLookup(v => v.HistoryId, v => v.Action == EnumHistoryType.Delete
            ? new HistoryFieldChange(v.Field, true, v.Value, null, v.Comment)
            : new HistoryFieldChange(v.Field, v.PreviousId.HasValue, v.Previous, v.Value, v.Comment));
        return Ok(new { Total = total, Content = headers.Select(h => new HistoryEvent(h.Id,
            DateTime.SpecifyKind(h.DateTimeUtc, DateTimeKind.Utc), h.UserId, h.Action, [.. changes[h.Id]])) });
    }
}
