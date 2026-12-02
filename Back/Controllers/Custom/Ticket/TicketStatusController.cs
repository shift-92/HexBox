using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom.Ticket;

[Route("api/" + TicketStatus.OBJECT_TYPE)]
public class TicketStatusController(IDbContextFactory<DataContext> dataContextFactory, ConnectionHub hub) : CmdbControllerBase<TicketStatus>(dataContextFactory, hub)
{
    public override async Task<IActionResult> Add([FromBody] TicketStatus item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Update([FromBody] TicketStatus item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> AddOrUpdate([FromBody] TicketStatus item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Action(Guid? id, [FromBody] JsonPatchDocument<TicketStatus> document) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Delete(Guid id) => Conflict(Errors.NOT_SUPPORT);
}
