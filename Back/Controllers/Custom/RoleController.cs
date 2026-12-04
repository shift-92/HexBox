using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

namespace Back.Controllers.Custom;

[Route("api/" + Role.OBJECT_TYPE)]
public class RoleController(IDbContextFactory<DataContext> dataContextFactory, ConnectionHub hub) : CmdbControllerBase<Role>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;

    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet("AccessHistory")]
    public async Task<ActionResult<AccessHistoryPage>> AccessHistory([FromQuery] string? type, [FromQuery] Guid? subject,
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? before, [FromQuery] long? ticks,
        [FromQuery] int source, [FromQuery] long sequence, CancellationToken ct)
    {
        if (!ModelState.IsValid || from >= before || ticks is < 0 || ticks > DateTime.MaxValue.Ticks ||
            source < 0 || source >= AccessHistorySection.All.Count || sequence < 0 ||
            type != null && !AccessHistorySection.All.Any(s => s.Type == type)) return BadRequest();
        if (HttpContext.Items[ClaimsTransformer.TrustedServiceUserKey] is not Guid userId || userId == Guid.Empty)
            return Forbid();
        await using var db = await _dataContextFactory.CreateDbContextAsync(ct);
        var roles = await UserRoleAccess.Roles(db, userId).Include(r => r.Accesses).AsNoTracking().ToListAsync(ct);
        var page = await new AccessHistoryReader(db, roles).ReadAsync(type, subject, from?.UtcDateTime, before?.UtcDateTime,
            ticks.HasValue ? new(ticks.Value, source, sequence) : null, ct);
        return page is null ? Forbid() : Ok(page);
    }

    [HttpGet, Route("[action]/{userId}")]
    public async Task<IActionResult> GetRoles(Guid userId)
    {
        using var context = _dataContextFactory.CreateDbContext();
        return Ok(await context.Set<Role>()
            .Include(x => x.Accesses)
            .Include(x => x.Teams).ThenInclude(x => x.Team).ThenInclude(x => x.TeamUsers)
            .Include(x => x.Users)
            .Where(x => x.Name.Equals(DefaultService.ALL_USERS)
                || x.Teams.Any(t => t.Team.TeamUsers.Any(u => u.UserId.Equals(userId)))
                || x.Users.Any(u => u.UserId.Equals(userId)))
            .Select(x => new
            {
                x.Id,
                x.Name,
                Accesses = x.Accesses.Select(a => new
                {
                    a.Access,
                    Level = (int)a.Level
                }).ToArray()
            })
            .ToArrayAsync());
    }
}
