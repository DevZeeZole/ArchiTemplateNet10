using System.Text.Json;
using ApiServer.Common;
using Microsoft.AspNetCore.Authentication;

namespace ApiServer.Middleware;

public class TokenValidationMiddleware
{
    private readonly RequestDelegate _next;

    // Routes that are permitted without a Bearer token. Everything else under /api requires one.
    // For a route with a {param} segment, add the prefix with a trailing "/" (e.g. ".../get-bank-by-id/").
    private static readonly string[] PermittedRoutes =
    {
        // Initial backend status / version check (SystemController).
        "/api/v1/system/version",

        // Demo / Notes reference module: open until the login module exists (then remove these lines).
        "/api/v1/demo/notes/create-notes",
        "/api/v1/demo/notes/get-all-notes",
        "/api/v1/demo/notes/get-notes-by-id/",
        "/api/v1/demo/notes/update-notes",
        "/api/v1/demo/notes/delete-notes",
    };

    public TokenValidationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        // Swagger UI and other non-API paths are not gated here.
        if (!path.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        bool isPermittedRoute = PermittedRoutes.Any(route =>
            path.StartsWith(route, StringComparison.OrdinalIgnoreCase));

        if (!isPermittedRoute)
        {
            var result = await context.AuthenticateAsync();
            if (result?.Principal?.Identity?.IsAuthenticated != true)
            {
                var response = new ApiResponseDto<object>
                {
                    Data = null,
                    IsSuccessful = false,
                    ErrorCode = StatusCodes.Status401Unauthorized,
                    ErrorMessage = "Unauthorized: Invalid User or Login Needed"
                };

                // Envelope convention: transport status is always 200, check isSuccessful / errorCode.
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
                return;
            }
        }

        await _next(context);
    }
}
