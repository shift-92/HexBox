using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom;

[Route("api/" + Team.OBJECT_TYPE)]
public class TeamController(IDbContextFactory<DataContext> dataContextFactory, IConfiguration configuration, ConnectionHub hub) : CmdbControllerBase<Team>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;
    private readonly ConnectionHub _hub = hub;
    private readonly string _server = configuration.GetSection("ActiveDirectory:Server").Value ?? throw new Exception("Не найден Active Directory Server.");
    private readonly int _port = configuration.GetSection("ActiveDirectory:Port").Get<int?>() ?? throw new Exception("Не найден Active Directory Port.");
    private readonly string _baseDn = configuration.GetSection("ActiveDirectory:Dn").Value ?? throw new Exception("Не найден Active Directory Dn.");

    public override async Task<IActionResult> Action(Guid? id, [FromBody] JsonPatchDocument<Team> document)
    {
        using var ad = new ActiveDirectoryService(_server, _port, _baseDn);
        return await Action(id, document, new Parameter { HttpContext = HttpContext, ActiveDirectory = ad });
    }

    [HttpGet, Route("[action]/{groupId}")]
    public async Task<IActionResult> GetChildGroupsAndUsers(Guid groupId)
    {
        using var ad = new ActiveDirectoryService(_server, _port, _baseDn);
        var (childGroups, users) = (await ad.GetChildGroupsAndUsers(groupId));
        return Ok(new { childGroups, users });
    }

    [HttpGet, Route("[action]")]
    public async Task<IActionResult> GetTeamGroups()
    {
        using var context = _dataContextFactory.CreateDbContext();
        return Ok(await context.Set<Team>().Where(x => x.GroupId.HasValue).Select(x => x.GroupId!.Value).ToArrayAsync());
    }
    /// <summary>
    /// Обновить группы команд
    /// </summary>
    [HttpPut, Route("[action]")]
    public async Task<IActionResult> UpdateOut()
    {
        using var context = _dataContextFactory.CreateDbContext();
        var parameter = new Parameter { Context = context };
        var teams = await context.Set<Team>().Include(x => x.TeamUsers).Where(x => x.GroupId.HasValue).ToArrayAsync();
        if (teams.Length == 0)
        {
            await context.Set<TeamGroup>().ExecuteDeleteAsync();
            return Ok();
        }
        var deleteGroups = await context.Set<TeamGroup>().Where(x => !teams.Select(x => x.GroupId).Contains(x.Id)).ToArrayAsync();
        context.RemoveRange(deleteGroups);

        using var ad = new ActiveDirectoryService(_server, _port, _baseDn);
        var teamGroups = await context.Set<TeamGroup>().Include(x => x.ChildGroups).ToArrayAsync();

        var ids = teamGroups.Select(x => new { x.Id, x.UpdatedUtc }).Concat(teamGroups.SelectMany(x => x.ChildGroups).Select(x => new { Id = x.Key, x.UpdatedUtc })).Distinct().ToArray();
        var whenChanged = ids.Max(x => x.UpdatedUtc);
        var adGroups = (await ad.GetAttributesFromCollection($"(&(objectCategory=group)(whenChanged>={whenChanged:yyyyMMddHHmmss}.0Z)(|{string.Join("", ids.Select(x => $"(objectGUID=\\{string.Join("\\", x.Id.ToByteArray().Select(b => b.ToString("X2")))})"))}))", ["objectGUID", "whenChanged", "sAMAccountName"]))
            .Select(x => new { Id = new Guid((byte[])x["objectGUID"]!), UpdatedUtc = (DateTime)x["whenChanged"]!, Name = (string)x["sAMAccountName"]! }).ToArray();

        foreach (var teamGroup in teamGroups)
        {
            if (adGroups.Any(x => (x.Id.Equals(teamGroup.Id) && x.UpdatedUtc > teamGroup.UpdatedUtc) || teamGroup.ChildGroups.Any(c => x.Id.Equals(c.Key) && x.UpdatedUtc > c.UpdatedUtc)))
            {
                var (childGroups, users) = await ad.GetChildGroupsAndUsers(teamGroup.Id);
                foreach (var team in teams.Where(x => x.GroupId == teamGroup.Id))
                {
                    var exceptUsers = team.TeamUsers.ExceptBy(users.Keys, x => x.UserId).ToArray();
                    foreach (var exceptUser in exceptUsers) parameter.Context.Set<TeamUser>().Remove(exceptUser);
                    foreach (var user in users)
                    {
                        var teamUser = team.TeamUsers.FirstOrDefault(x => x.UserId.Equals(user.Key));
                        if (teamUser == null) parameter.Context.Set<TeamUser>().Add(new TeamUser { TeamId = team.Id, UserId = user.Key, Groups = user.Value });
                        else
                        {
                            teamUser.UserId = user.Key;
                            teamUser.Groups = user.Value;
                        }
                    }
                }
                teamGroup.UpdatedUtc = adGroups.FirstOrDefault(x => x.Id.Equals(teamGroup.Id))?.UpdatedUtc ?? teamGroup.UpdatedUtc;
                teamGroup.Name = adGroups.FirstOrDefault(x => x.Id.Equals(teamGroup.Id))?.Name ?? teamGroup.Name;
                teamGroup.ChildGroups = [.. childGroups.Select(x => new TeamChildGroup { Key = x.Key, UpdatedUtc = x.Value })];
            }
        }
        await Save(parameter, true);
        return Ok();
    }
}