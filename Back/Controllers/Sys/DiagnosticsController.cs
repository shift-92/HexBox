using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Sys;

[ApiController]
[Route("api/Diagnostics")]
[Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
public sealed class DiagnosticsController(IDbContextFactory<DataContext> contexts) : ControllerBase
{
    [HttpGet("Journal")]
    public async Task<IActionResult> Journal(long after, CancellationToken ct)
    {
        await using var db = await contexts.CreateDbContextAsync(ct);
        if (!await CanReadAsync(db, ct)) return Forbid();
        var rows = await db.Set<ApiLog>().Where(row => row.SequenceId > after)
            .OrderByDescending(row => row.SequenceId).Take(500)
            .Select(row => new ApiLogSummary(row.SequenceId, row.Id, DateTime.SpecifyKind(row.DateTimeUtc, DateTimeKind.Utc), row.Method, row.Path,
                row.Status, row.Duration, row.Service, row.User)).ToArrayAsync(ct);
        return new JsonResult(rows, System.Text.Json.JsonSerializerOptions.Web);
    }

    private Task<bool> CanReadAsync(DataContext db, CancellationToken ct)
    {
        var user = HttpContext.GetUserId();
        var admin = EnumRole.Administrator.ToGuid();
        return user != Guid.Empty && User.HasClaim(Configure.ROLE_TYPE, DefaultService.ADMINISTRATOR)
            ? UserRoleAccess.Roles(db, user).AnyAsync(role => role.Id == admin, ct)
            : Task.FromResult(false);
    }
}
