using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom;

[Route("api/" + Group.OBJECT_TYPE)]
public class GroupController(IDbContextFactory<DataContext> dataContextFactory, IConfiguration configuration, DefaultService defaultService, ConnectionHub hub) : CmdbControllerBase<Group>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;
    private readonly ConnectionHub _hub = hub;
    private readonly string _server = configuration.GetSection("ActiveDirectory:Server").Value ?? throw new Exception("Не найден Active Directory Server.");
    private readonly int _port = configuration.GetSection("ActiveDirectory:Port").Get<int?>() ?? throw new Exception("Не найден Active Directory Port.");
    private readonly string _baseDn = configuration.GetSection("ActiveDirectory:Dn").Value ?? throw new Exception("Не найден Active Directory Dn.");

    /// <summary>
    /// Обновить группы
    /// </summary>
    [HttpPut, Route("[action]")]
    [ServiceFilter<DirectorySyncFilter<Group>>]
    public async Task<IActionResult> UpdateOut()
    {
        var ous = (await defaultService.GetValue("GROUP_DN")).JsonDeserialize(Array.Empty<string>());
        var exceptions = (await defaultService.GetValue("GROUP_DN_EXCEPTIONS")).JsonDeserialize(Array.Empty<string>());
        var userWhenChanged = DateTime.TryParse(await defaultService.GetValue("GROUP_WHEN_CHANGED"), out var result) ? result : new DateTime(1990, 1, 1);
        if (ous.Length == 0) return Conflict("Не указаны DN для поиска.");
        using var context = _dataContextFactory.CreateDbContext();
        var parameter = new Parameter { Context = context, HttpContext = HttpContext };
        var whenChanged = userWhenChanged;
        using var ad = new ActiveDirectoryService(_server, _port, _baseDn);

        var tasks = ous.Select(async ou => (await ad.GetAttributesFromCollection($"(&(objectCategory=group)(whenChanged>={userWhenChanged:yyyyMMddHHmmss}.0Z))", ["objectGUID", "whenChanged", "sAMAccountName", "description", "distinguishedName"], ou)).Select(x => new Group
        {
            Id = new Guid((byte[])x["objectGUID"]!),
            WhenChanged = (DateTime)x["whenChanged"]!,
            Name = ((string)x["sAMAccountName"]!).ToUpper(),
            Description = string.Join(", ", (string[]?)x["description"] ?? []),
            DistinguishedName = (string)x["distinguishedName"]!,
            Deleted = false
        }).ToArray());
        await Task.WhenAll(tasks);
        var adGroups = tasks.SelectMany(x => x.Result).Where(x => exceptions.Length == 0 || !exceptions.Any(e => x.DistinguishedName.EndsWith(e, StringComparison.OrdinalIgnoreCase))).ToArray();
        var ids = adGroups.Select(x => x.Id).ToArray();
        var entities = await parameter.Context.Set<Group>().Where(x => ids.Contains(x.Id)).ToArrayAsync();
        foreach (var adGroup in adGroups)
        {
            whenChanged = whenChanged < adGroup.WhenChanged ? adGroup.WhenChanged : whenChanged;
            var entity = entities.FirstOrDefault(x => x.Id.Equals(adGroup.Id));
            if (entity == null) parameter.Context.Set<Group>().Add(adGroup);
            else parameter.Context.Entry(entity).CurrentValues.SetValues(adGroup);
        }

        // отметить удаленных
        var deleteGroups = (await ad.GetDeletedGroups(userWhenChanged)).ToDictionary(x => new Guid((byte[])x["objectGUID"]!), x => (DateTime)x["whenChanged"]!);
        var dbGroups = await parameter.Context.Set<Group>().Where(x => deleteGroups.Keys.Contains(x.Id)).ToArrayAsync();
        foreach (var dbGroup in dbGroups)
        {
            dbGroup.WhenChanged = deleteGroups[dbGroup.Id];
            whenChanged = whenChanged < dbGroup.WhenChanged ? dbGroup.WhenChanged : whenChanged;
            dbGroup.Deleted = true;
        }

        await Save(parameter, true);
        await defaultService.SetValue("GROUP_WHEN_CHANGED", whenChanged.ToString("yyyy-MM-ddTHH:mm:ss.fff"));
        return Ok();
    }
}
