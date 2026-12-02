using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Sys;

[Route("api/[controller]")]
[ApiController]
public class AdController(IConfiguration configuration) : ControllerBase
{
    private readonly string _server = configuration.GetSection("ActiveDirectory:Server").Value ?? throw new Exception("Не найден Active Directory Server.");
    private readonly int _port = configuration.GetSection("ActiveDirectory:Port").Get<int?>() ?? throw new Exception("Не найден Active Directory Port.");
    private readonly string _baseDn = configuration.GetSection("ActiveDirectory:Dn").Value ?? throw new Exception("Не найден Active Directory Dn.");

    [HttpGet, Route("[action]")]
    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    public async Task<IActionResult> GetGroupByName([FromQuery] string name)
    {
        using var ad = new ActiveDirectoryService(_server, _port, _baseDn);
        return Ok((await ad.GetAttributesFromCollection($"(&(objectCategory=group)(sAMAccountName={ActiveDirectoryService.EscapeLdapSearchFilter(name)}))", ["objectGUID", "whenChanged", "sAMAccountName"])).Select(x => new TeamGroup
        {
            Id = new Guid((byte[])x["objectGUID"]!),
            UpdatedUtc = (DateTime)x["whenChanged"]!,
            Name = (string)x["sAMAccountName"]!,
        }).FirstOrDefault());
    }

    [HttpGet, Route("[action]")]
    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    public async Task<IActionResult> GetGroupById([FromQuery] Guid id)
    {
        using var ad = new ActiveDirectoryService(_server, _port, _baseDn);
        return Ok((await ad.GetAttributesFromCollection($"(&(objectCategory=group)(objectGUID=\\{string.Join("\\", id.ToByteArray().Select(b => b.ToString("X2")))}))", ["objectGUID", "whenChanged", "sAMAccountName"])).Select(x => new TeamGroup
        {
            Id = new Guid((byte[])x["objectGUID"]!),
            UpdatedUtc = (DateTime)x["whenChanged"]!,
            Name = (string)x["sAMAccountName"]!,
        }).FirstOrDefault());
    }
}