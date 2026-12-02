using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Back.Services;

internal sealed class DirectorySyncFilter<T>(IDbContextFactory<DataContext> factory) : IAsyncActionFilter
{
    // У каждого справочника своя отметка последней синхронизации.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (!await CanSynchronizeAsync(http))
        {
            context.Result = new ForbidResult();
            return;
        }

        if (!await Gate.WaitAsync(0, http.RequestAborted))
        {
            context.Result = new ConflictObjectResult("Синхронизация этого справочника уже выполняется.");
            return;
        }
        try { await next(); }
        finally { Gate.Release(); }
    }

    private async Task<bool> CanSynchronizeAsync(HttpContext http)
    {
        var principal = http.User;
        var service = principal.HasClaim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_SERVICE);
        if (service && http.Items[ClaimsTransformer.TrustedServiceUserKey] is Guid userId)
        {
            // Front передаёт пользователя, для Worker ClaimsTransformer подставляет системную учётную запись.
            if (userId == Guid.Empty) return false;
            using var db = await factory.CreateDbContextAsync(http.RequestAborted);
            var admin = EnumRole.Administrator.ToGuid();
            var sync = EnumRole.DirectorySyncOperator.ToGuid();
            return await UserRoleAccess.Roles(db, userId).AnyAsync(role => role.Id == admin || role.Id == sync, http.RequestAborted);
        }

        return (service || principal.HasClaim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_USER)) &&
            (principal.HasClaim(Configure.ROLE_TYPE, nameof(EnumRole.DirectorySyncOperator)) ||
             principal.HasClaim(Configure.ROLE_TYPE, DefaultService.ADMINISTRATOR));
    }
}
