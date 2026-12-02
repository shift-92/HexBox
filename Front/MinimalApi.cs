using Front.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Front;

public static class MinimalApi
{
    public static IEndpointRouteBuilder MapCmdbEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/photo/{userId}", async (Guid userId, HttpContext context, [FromServices] UserService users, [FromServices] LayoutService layout) =>
        {
            var user = users.GetUser(userId);
            var lastModified = new DateTimeOffset(user.WhenChanged).UtcDateTime;
            var lastModifiedRounded = new DateTime(lastModified.Year, lastModified.Month, lastModified.Day, lastModified.Hour, lastModified.Minute, lastModified.Second, DateTimeKind.Utc);
            if (context.Request.Headers.TryGetValue(HeaderNames.IfModifiedSince, out var ifModifiedSinceHeader) && DateTimeOffset.TryParse(ifModifiedSinceHeader, out var ifModifiedSince) && lastModifiedRounded == ifModifiedSince)
                return Results.StatusCode(StatusCodes.Status304NotModified);
            context.Response.Headers.CacheControl = "public, max-age=0, must-revalidate";
            if (user.Photo.Length == 0) return Results.File(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", layout.IsDarkMode ? "avatar_dark.png" : "avatar_light.png"), "image/jpeg", lastModified: lastModifiedRounded);
            return Results.File(user.Photo, "image/jpeg", lastModified: lastModifiedRounded);
        });
        return app;
    }
}