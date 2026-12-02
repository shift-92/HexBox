using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom;

[Route("api/" + Role.OBJECT_TYPE)]
public class RoleController(IDbContextFactory<DataContext> dataContextFactory, ConnectionHub hub) : CmdbControllerBase<Role>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;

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