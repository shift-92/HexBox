using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;
using static Back.Services.NetBoxService;

namespace Back.Controllers.Custom;

[Route("api/" + Subnet.OBJECT_TYPE)]
public class SubnetController(IDbContextFactory<DataContext> dataContextFactory, ConnectionHub hub, IHttpClientFactory clientFactory, DefaultService defaultService, IConfiguration configuration) : CmdbControllerBase<Subnet>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;
    private readonly string _url = configuration.GetSection("NetBox:Url").Value ?? throw new InvalidOperationException("Не найден NetBox.Url.");
    private readonly string _token = "";// configuration.GetSection("NetBox:Token").Value ?? throw new InvalidOperationException("Не найден NetBox.Token.");
    private readonly string _keyHook = "";// configuration.GetSection("NetBoxHook:Token").Value ?? throw new InvalidOperationException("Не найден NetBoxHook.Token.");

    [AllowAnonymous]
    [HttpPost, Route("[action]/{ev}")]
    public async Task<IActionResult> Hook([FromRoute] string ev, [FromBody] ItemSubnet item)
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
                var subnet = new Subnet
                {
                    Key = item.Id,
                    Mask = item.Prefix,
                    Description = item.Description,
                    Status = Enum.Parse<EnumSubnetStatus>(item.Status.Value, true)
                };
                var vrf = item.Vrf != null ? await parameter.Context.Set<Vrf>().Where(x => x.Key.Equals(item.Vrf.Id)).FirstOrDefaultAsync() : null;
                subnet.VrfId = vrf?.Id;
                var entity = await parameter.Context.Set<Vrf>().FirstOrDefaultAsync(x => x.Key.Equals(subnet.Key));
                if (entity == null) parameter.Context.Add(subnet);
                else parameter.Context.Entry(entity).CurrentValues.SetValues(subnet);
                return await SaveResult(parameter) ?? Ok();
            case "deleted":
                var s = await parameter.Context.Set<Subnet>().Where(x => x.Key.Equals(item.Id)).FirstOrDefaultAsync();
                if (s != null) parameter.Context.Set<Subnet>().Remove(s);
                return await SaveResult(parameter) ?? Ok();
        }
        return Ok();
    }

    [HttpPut, Route("[action]")]
    public async Task<IActionResult> UpdateOut([FromQuery] bool force = false)
    {
        var updated = !force && DateTime.TryParse(await defaultService.GetValue("NETBOX_SUBNET_UPDATED"), out var result) ? result : new DateTime(1990, 1, 1);
        using var netBox = new NetBoxService(clientFactory, _url, _token);
        using var context = _dataContextFactory.CreateDbContext();
        var parameter = new Parameter { Context = context, HttpContext = HttpContext };
        var items = (await netBox.GetSubnets(updated)).Select(x => x.JsonDeserialize(new NetBox<ItemSubnet>())).SelectMany(x => x.Results).DistinctBy(x => x.Id).ToArray();
        var subnets = await parameter.Context.Set<Subnet>().ToArrayAsync();
        var vrfIds = items.Select(x => x.Vrf?.Id).OfType<long>().Distinct().ToArray();
        var vrfs = await parameter.Context.Set<Vrf>().AsNoTracking().Where(x => vrfIds.Contains(x.Key)).ToArrayAsync();
        foreach (var item in items)
        {
            var i = new Subnet
            {
                Key = item.Id,
                Mask = item.Prefix,
                Description = item.Description,
                Status = Enum.Parse<EnumSubnetStatus>(item.Status.Value, true),
                VrfId = vrfs.FirstOrDefault(x => x.Key.Equals(item.Vrf?.Id))?.Id,
            };
            var subnet = subnets.FirstOrDefault(x => x.Key.Equals(i.Key));
            if (subnet != null) parameter.Context.Entry(subnet).CurrentValues.SetValues(i);
            else parameter.Context.Set<Subnet>().Add(i);
            updated = updated < item.Updated ? item.Updated : updated;
        }

        if (force) foreach (var subnet in subnets.Where(x => !items.Any(i => i.Id.Equals(x.Key)))) parameter.Context.Set<Subnet>().Remove(subnet);

        await Save(parameter, true);
        await defaultService.SetValue("NETBOX_SUBNET_UPDATED", updated.ToString("yyyy-MM-ddTHH:mm:ss.fff"));
        return Ok();
    }

    public class ItemSubnet
    {
        public int Id { get; set; }
        public string Prefix { get; set; } = string.Empty;
        public string? Description { get; set; }
        [JsonPropertyName("last_updated")]
        public DateTime Updated { get; set; }
        public ChildItemSubnet Status { get; set; } = new();
        public ChildItemSubnet? Vrf { get; set; }
    }

    public class ChildItemSubnet
    {
        public long Id { get; set; }
        public string Value { get; set; } = string.Empty;
    }
}
