using Domain.Core;

namespace ApiServer.Middleware;

// Makes the scoped activity logger reachable through AppLogContext.Current for the whole request.
public class AppLoggingContextMiddleware
{
    private readonly RequestDelegate _next;

    public AppLoggingContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IAppActivityLogger logger)
    {
        AppLogContext.Current = logger;

        try
        {
            await _next(context);
        }
        finally
        {
            AppLogContext.Current = null!;
        }
    }
}
