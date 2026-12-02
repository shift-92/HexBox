using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom;

[Route("api/" + History.OBJECT_TYPE)]

public class HistoryController(IDbContextFactory<DataContext> dataContextFactory, ConnectionHub hub) : CmdbControllerBase<History>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;

    public override async Task<IActionResult> Add([FromBody] History item) => Conflict(Errors.NOT_SUPPORT);

    public override async Task<IActionResult> Update([FromBody] History item) => Conflict(Errors.NOT_SUPPORT);

    public override async Task<IActionResult> AddOrUpdate([FromBody] History item) => Conflict(Errors.NOT_SUPPORT);

    public override async Task<IActionResult> Action(Guid? id, [FromBody] JsonPatchDocument<History> document) => Conflict(Errors.NOT_SUPPORT);

    public override async Task<IActionResult> Delete(Guid id) => Conflict(Errors.NOT_SUPPORT);

    /// <summary>
    /// Получить из истории изменений объект
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet, Route("[action]")]
    public async Task<IActionResult> GetHistoryObject([FromQuery] string type, [FromQuery] string key, [FromQuery] DateTime date, CancellationToken ct = default)
    {
        using var context = _dataContextFactory.CreateDbContext();
        var obj = await context.Set<HistoryValue>().Include(x => x.History).Where(x => x.History.DateTimeUtc < date && x.History.Type.Equals(type) && x.History.Key.Equals(key))
            .GroupBy(x => x.Field)
            .Select(x => x.OrderBy(x => x.History.DateTimeUtc).Last())
            .ToDictionaryAsync(x => x.Field, x => x.Value, ct);
        obj.Add("Id", key);
        return Ok(obj);
    }

    /// <summary>
    /// Получить из истории изменений массив объектов
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet, Route("[action]")]
    public async Task<IActionResult> GetHistoryObjects([FromQuery] string type, [FromQuery] string[] mainFields, [FromQuery] string mainKey, [FromQuery] DateTime date, CancellationToken ct = default)
    {
        using var context = _dataContextFactory.CreateDbContext();
        // получить уникальные ключи всех объектов
        var keys = await context.Set<HistoryValue>()
            .Include(x => x.History)
            .Where(x => x.History.DateTimeUtc < date && x.History.Type.Equals(type) && mainFields.Contains(x.Field) && x.Value == mainKey)
            .Select(x => x.History.Key)
            .Distinct()
            .ToArrayAsync(ct);
        // исключить ключи удаленных объектов
        keys = await context.Set<History>()
            .Where(x => x.DateTimeUtc < date && x.Type.Equals(type) && keys.Contains(x.Key))
            .GroupBy(x => x.Key)
            .Where(x => x.OrderBy(x => x.DateTimeUtc).Last().Action != EnumHistoryType.Delete)
            .Select(x => x.OrderBy(x => x.DateTimeUtc).Last().Key)
            .Distinct()
            .ToArrayAsync(ct);

        var histories = await context.Set<HistoryValue>().Include(x => x.History).Where(x => x.History.DateTimeUtc < date && x.History.Type.Equals(type) && keys.Contains(x.History.Key))
            .GroupBy(x => new { x.History.Key, x.Field })
            .Select(x => x.OrderBy(x => x.History.DateTimeUtc).Last()).ToArrayAsync(ct);

        List<Dictionary<string, string?>> objects = [];
        foreach (var properties in histories.GroupBy(x => x.History.Key))
        {
            var obj = properties.ToDictionary(x => x.Field, x => x.Value);
            if (!obj.Any(x => mainFields.Contains(x.Key) && x.Value == mainKey)) continue;
            obj.Add("Id", properties.Key);
            objects.Add(obj);
        }
        return Ok(objects);
    }
}