using Front.Services;
using Microsoft.AspNetCore.Mvc;

namespace Front;

public static class MinimalApi
{
    public static IEndpointRouteBuilder MapCmdbEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/photo/{userId}", (Guid userId, HttpContext context, [FromServices] UserService users, bool dark = false) =>
        {
            var user = users.GetUser(userId);
            var lastModified = new DateTimeOffset(user.WhenChanged).ToUniversalTime();
            context.Response.Headers.CacheControl = "public, max-age=0, must-revalidate";
            if (user.Photo.Length == 0)
                return Results.File(dark ? "img/avatar_dark.png" : "img/avatar_light.png", "image/png", lastModified: lastModified);
            return Results.File(user.Photo, "image/jpeg", lastModified: lastModified);
        });
        return app;
    }
}
