using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom;

[Route("api/" + HistoryValue.OBJECT_TYPE)]
public class HistoryValueController(IDbContextFactory<DataContext> dataContextFactory, ConnectionHub hub) : CmdbControllerBase<HistoryValue>(dataContextFactory, hub)
{
    public override async Task<IActionResult> Add([FromBody] HistoryValue item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Update([FromBody] HistoryValue item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> AddOrUpdate([FromBody] HistoryValue item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Action(Guid? id, [FromBody] JsonPatchDocument<HistoryValue> document) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Delete(Guid id) => Conflict(Errors.NOT_SUPPORT);
}