using System.Text;
using System.Text.Json;
using ApiServer.Common;
using Microsoft.Net.Http.Headers;

namespace ApiServer.NetworkSecurity;

// Decrypts {"request":"..."} bodies on the way in and encrypts JSON responses as {"response":"..."} on the way out,
// for every path under /api (Documentation/NetworkSecurity.md, section 4). Controllers, UOWs and DTOs never see it.
//
//   X-Payload-Enc: 1   on a request or response whose body is encrypted.
//
// Refusals are HTTP 400 with a PLAIN ApiResponseDto: the client may not hold the right key, and the message carries
// nothing sensitive. The key and the payload are never logged.
public sealed class NetworkSecurityMiddleware
{
    public const string EncryptedHeader = "X-Payload-Enc";
    public const string RequestProperty = "request";
    public const string ResponseProperty = "response";

    public const string InvalidPayloadMessage = "Invalid payload";
    public const string EncryptedPayloadRequiredMessage = "Encrypted payload required";

    // Paths under /api that this middleware leaves untouched. The SSE chat stream route is added here in Stage 6;
    // it encrypts each event itself, because buffering the response would break streaming.
    private static readonly string[] ExcludedPaths = [];

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly NetworkSecurityOptions _options;
    private readonly HttpNetworkSecurity _security;
    private readonly ILogger<NetworkSecurityMiddleware> _logger;

    public NetworkSecurityMiddleware(
        RequestDelegate next,
        NetworkSecurityOptions options,
        HttpNetworkSecurity security,
        ILogger<NetworkSecurityMiddleware> logger)
    {
        _next = next;
        _options = options;
        _security = security;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        if (HttpMethods.IsOptions(request.Method)
            || !request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || ExcludedPaths.Any(p => request.Path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        if (request.Headers[EncryptedHeader] == "1")
        {
            if (!await TryDecryptRequestAsync(context))
            {
                await RejectAsync(context, InvalidPayloadMessage);
                return;
            }
        }
        else if (_options.UseEncryptedRequest && HasJsonBody(request))
        {
            _logger.LogWarning("Rejected a plain request body on {Method} {Path}: NetworkSecurity:UseEncryptedRequest is on",
                request.Method, request.Path);
            await RejectAsync(context, EncryptedPayloadRequiredMessage);
            return;
        }

        if (!_options.UseEncryptedResponse)
        {
            await _next(context);
            return;
        }

        var response = context.Response;
        var originalBody = response.Body;
        using var buffer = new MemoryStream();
        response.Body = buffer;
        try
        {
            await _next(context);
        }
        finally
        {
            response.Body = originalBody;
        }

        await WriteResponseAsync(context, buffer);
    }

    private async Task<bool> TryDecryptRequestAsync(HttpContext context)
    {
        var request = context.Request;
        string? payload = null;
        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body, cancellationToken: context.RequestAborted);
            if (document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(RequestProperty, out var value)
                && value.ValueKind == JsonValueKind.String)
            {
                payload = value.GetString();
            }
        }
        catch (JsonException)
        {
            // Falls through to the rejection below.
        }

        if (payload is null)
        {
            _logger.LogWarning("Rejected an encrypted request on {Method} {Path}: body is not a {{\"request\":\"...\"}} envelope",
                request.Method, request.Path);
            return false;
        }

        if (!_security.TryDecrypt(payload, out var plaintext))
        {
            _logger.LogWarning("Rejected an encrypted request on {Method} {Path}: payload did not decrypt (wrong key or tampered)",
                request.Method, request.Path);
            return false;
        }

        // A seekable stream, so the request logging middleware can read it and rewind it for the endpoint.
        request.Body = new MemoryStream(plaintext, writable: false);
        request.ContentLength = plaintext.Length;
        request.ContentType = "application/json; charset=utf-8";
        request.Headers.Remove(EncryptedHeader);
        return true;
    }

    private async Task WriteResponseAsync(HttpContext context, MemoryStream buffer)
    {
        var response = context.Response;
        if (buffer.Length == 0 || !IsJson(response.ContentType))
        {
            buffer.Position = 0;
            await buffer.CopyToAsync(response.Body, context.RequestAborted);
            return;
        }

        var payload = _security.Encrypt(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        var body = Encoding.UTF8.GetBytes($"{{\"{ResponseProperty}\":\"{payload}\"}}");
        response.Headers[EncryptedHeader] = "1";
        response.ContentType = "application/json; charset=utf-8";
        response.ContentLength = body.Length;
        await response.Body.WriteAsync(body, context.RequestAborted);
    }

    private static async Task RejectAsync(HttpContext context, string message)
    {
        var envelope = new ApiResponseDto<object>
        {
            Data = null,
            IsSuccessful = false,
            ErrorCode = StatusCodes.Status400BadRequest,
            ErrorMessage = message
        };

        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(JsonSerializer.Serialize(envelope, JsonOptions), context.RequestAborted);
    }

    private static bool HasJsonBody(HttpRequest request) =>
        (request.ContentLength > 0 || request.Headers.ContainsKey(HeaderNames.TransferEncoding))
        && IsJson(request.ContentType);

    private static bool IsJson(string? contentType) =>
        contentType is not null && contentType.Contains("json", StringComparison.OrdinalIgnoreCase);
}
