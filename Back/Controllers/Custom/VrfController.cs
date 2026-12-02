using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;
using static Back.Services.NetBoxService;

namespace Back.Controllers.Custom;

[Route("api/" + Vrf.OBJECT_TYPE)]
public class VrfController(IDbContextFactory<DataContext> dataContextFactory, IHttpClientFactory clientFactory, DefaultService defaultService, IConfiguration configuration, ConnectionHub hub) : CmdbControllerBase<Vrf>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;
    private readonly string _url = configuration.GetSection("NetBox:Url").Value ?? throw new InvalidOperationException("Не найден NetBox.Url.");
    private readonly string _token = "";//  configuration.GetSection("NetBox:Token").Value ?? throw new InvalidOperationException("Не найден NetBox.Token.");
    private readonly string _keyHook = "";// configuration.GetSection("NetBoxHook:Token").Value ?? throw new InvalidOperationException("Не найден NetBoxHook.Token.");

    [AllowAnonymous]
    [HttpPost, Route("[action]/{ev}")]
    public async Task<IActionResult> Hook(string ev, [FromBody] ItemVrf item)
    {
        var authorization = HttpContext.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authorization) || !authorization.Equals(PassWorkService.Decrypt(_keyHook))) return Unauthorized();
        HttpContext.Request.Headers.TryAdd("cmdb-user-id", "60B854EB-37B7-4745-8D92-B7BFD7E3AAA8");
        using var context = _dataContextFactory.CreateDbContext();
        var parameter = new Parameter { HttpContext = HttpContext, Context = context };
        switch (ev)
        {
            case "created":
            case "updated":
                var vrf = new Vrf
                {
                    Key = item.Id,
                    Name = item.Name,
                    Description = item.Description
                };
                var entity = await parameter.Context.Set<Vrf>().FirstOrDefaultAsync(x => x.Key.Equals(vrf.Key));
                if (entity == null) parameter.Context.Add(vrf);
                else parameter.Context.Entry(entity).CurrentValues.SetValues(vrf);
                return await SaveResult(parameter) ?? Ok();
            case "deleted":
                var v = await parameter.Context.Set<Vrf>().Where(x => x.Key.Equals(item.Id)).FirstOrDefaultAsync();
                if (v != null) parameter.Context.Set<Vrf>().Remove(v);
                return await SaveResult(parameter) ?? Ok();
        }
        return Ok();
    }

    [HttpPut, Route("[action]")]
    public async Task<IActionResult> UpdateOut([FromQuery] bool force = false)
    {
        var updated = !force && DateTime.TryParse(await defaultService.GetValue("NETBOX_VRF_UPDATED"), out var result) ? result : new DateTime(1990, 1, 1);
        using var netBox = new NetBoxService(clientFactory, _url, _token);
        using var context = _dataContextFactory.CreateDbContext();
        var parameter = new Parameter { Context = context, HttpContext = HttpContext };
        var items = (await netBox.GetVrfs(updated)).Select(x => x.JsonDeserialize(new NetBox<ItemVrf>())).SelectMany(x => x.Results).DistinctBy(x => x.Id).ToArray();
        var vrfs = await parameter.Context.Set<Vrf>().ToArrayAsync();
        foreach (var item in items)
        {
            var i = new Vrf
            {
                Id = Guid.NewGuid(),
                Key = item.Id,
                Name = item.Name,
                Description = item.Description
            };
            var vrf = vrfs.FirstOrDefault(x => x.Key.Equals(i.Key));
            if (vrf != null) parameter.Context.Entry(vrf).CurrentValues.SetValues(i);
            else parameter.Context.Set<Vrf>().Add(i);
            updated = updated < item.Updated ? item.Updated : updated;
        }

        if (force) foreach (var vrf in vrfs.Where(x => !items.Any(i => i.Id.Equals(x.Key)))) parameter.Context.Set<Vrf>().Remove(vrf);

        await Save(parameter, true);
        await defaultService.SetValue("NETBOX_VRF_UPDATED", updated.ToString("yyyy-MM-ddTHH:mm:ss.fff"));
        return Ok();
    }

    public class ItemVrf
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        [JsonPropertyName("last_updated")]
        public DateTime Updated { get; set; }
    }
}