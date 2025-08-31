using System.Security.Claims;

namespace Middleware;

public class AuthMiddleware(RequestDelegate next)
{
    private readonly RequestDelegate _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.User.Identity?.IsAuthenticated == true)
        {
            await _next(context);
            return;
        }

        var userIdClaim = context.User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out _))
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsync("Invalid or missing user ID in token");
            return;
        }

        await _next(context);
    }
}