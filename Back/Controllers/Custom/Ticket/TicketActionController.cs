using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom.Ticket;

[Route("api/" + TicketAction.OBJECT_TYPE)]
public class TicketActionController(IDbContextFactory<DataContext> dataContextFactory, ConnectionHub hub) : CmdbControllerBase<TicketAction>(dataContextFactory, hub)
{
    public override async Task<IActionResult> Add([FromBody] TicketAction item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Update([FromBody] TicketAction item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> AddOrUpdate([FromBody] TicketAction item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Action(Guid? id, [FromBody] JsonPatchDocument<TicketAction> document) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Delete(Guid id) => Conflict(Errors.NOT_SUPPORT);
}