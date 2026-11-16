using System.Reflection;
using System.Text;
using System.Text.Json;
using ApiServer.Core;
using Domain.Core;

namespace ApiServer.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ApiLogSectionSettings _logSections;

    public RequestLoggingMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _logSections = configuration
            .GetSection("Logging:ApiLogSections")
            .Get<ApiLogSectionSettings>() ?? new ApiLogSectionSettings();
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        var startTime = DateTime.UtcNow;

        // ---------- API REQUEST START ----------
        context.Request.EnableBuffering();
        string body = "";
        if (context.Request.HasFormContentType &&
            context.Request.ContentType!.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            body = $"[multipart/form-data, {context.Request.ContentLength ?? 0} bytes, content not logged]";
        }
        else if (context.Request.ContentLength > 0)
        {
            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
            body = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;
        }

        // Never write credentials into the activity log.
        if (context.Request.Path.StartsWithSegments("/api/v1/auth"))
        {
            body = "[auth payload, content not logged]";
        }

        var queryString = context.Request.QueryString.HasValue ? context.Request.QueryString.Value! : "";

        try
        {
            await AppLogContext.Current.LogHeaderAsync("API REQUEST START");
            if (_logSections.IdentityData)
            {
                await AppLogContext.Current.LogSectionAsync("API_IDENTITY_DATA");
                await AppLogContext.Current.LogStartAsync(GetCurrentUserId(context) ?? -1);
                await AppLogContext.Current.LogMessageAsync("ApiVersion", GetApiVersion());
                await AppLogContext.Current.LogLineBreakAsync();
            }

            if (_logSections.MetaData)
            {
                await AppLogContext.Current.LogSectionAsync("API_META_DATA");
                await AppLogContext.Current.LogMessageAsync("ApiEndPoint", context.Request.Path);
                await AppLogContext.Current.LogMessageAsync("HTTP Method", context.Request.Method);
                await AppLogContext.Current.LogMessageAsync("HTTP Headers", GetHeaders(context));
            }

            if (_logSections.ProcessData)
            {
                await AppLogContext.Current.LogSectionAsync("API_PROCESS_DATA");
                await AppLogContext.Current.LogMessageAsync("QueryString", queryString);
                await AppLogContext.Current.LogMessageAsync("Payload", body);
                await AppLogContext.Current.LogLineBreakAsync();
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[LoggingFailure] {ex.GetType().Name}: {ex.Message}");
        }

        var originalBodyStream = context.Response.Body;
        try
        {
            await using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            // ---------- API REQUEST PROCESS ----------
            await _next(context);

            responseBody.Seek(0, SeekOrigin.Begin);
            var responseText = await new StreamReader(responseBody).ReadToEndAsync();
            responseBody.Seek(0, SeekOrigin.Begin);
            await responseBody.CopyToAsync(originalBodyStream);

            if (_logSections.ResponseData)
            {
                await AppLogContext.Current.LogSectionAsync("API_RESPONSE_DATA");
                await AppLogContext.Current.LogMessageAsync("HTTP Status", context.Response.StatusCode.ToString());
                await AppLogContext.Current.LogMessageAsync("ResponseHeaders", FormatHeaders(context.Response.Headers));
                await AppLogContext.Current.LogMessageAsync("Response", FormatJsonResponse(responseText));
                await AppLogContext.Current.LogLineBreakAsync();
            }
        }
        finally
        {
            context.Response.Body = originalBodyStream;

            // ---------- API REQUEST END ----------
            try
            {
                if (_logSections.End)
                {
                    await AppLogContext.Current.LogSectionAsync("API_END");
                    await AppLogContext.Current.LogMessageAsync("DurationMs", (DateTime.UtcNow - startTime).TotalMilliseconds.ToString());
                    await AppLogContext.Current.LogLineBreakAsync();
                }

                await AppLogContext.Current.LogHeaderAsync("API REQUEST END");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[LoggingFailure] {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    private static int? GetCurrentUserId(HttpContext context)
    {
        var user = context.User;
        if (user?.Identity?.IsAuthenticated != true)
            return null;

        var claim = user.FindFirst("userId");
        if (claim != null && int.TryParse(claim.Value, out var id))
            return id;

        return null;
    }

    private static string FormatHeaders(IHeaderDictionary headers)
        => string.Join(Environment.NewLine, headers.Select(h => $"{h.Key}: {h.Value}"));

    private static string FormatJsonResponse(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return responseText;

        try
        {
            using var doc = JsonDocument.Parse(responseText);
            return JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
        }
        catch
        {
            // Not valid JSON, return as is
            return responseText;
        }
    }

    private static string GetHeaders(HttpContext context)
    {
        var sb = new StringBuilder();

        foreach (var header in context.Request.Headers)
        {
            // Mask sensitive headers
            if (header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine($"{header.Key}: ***MASKED***");
            else
                sb.AppendLine($"{header.Key}: {header.Value}");
        }

        return sb.ToString();
    }

    private static string GetApiVersion()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var assemblyVersion = assembly.GetName().Version?.ToString() ?? "unknown";
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        return informationalVersion is not null
            ? $"{assemblyVersion} ({informationalVersion})"
            : assemblyVersion;
    }
}
