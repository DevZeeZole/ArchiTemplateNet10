using Microsoft.AspNetCore.Http;

namespace Domain.Core;

public interface IRequestContextService
{
    string GetCorrelationId();
}

public class RequestContextService : IRequestContextService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public RequestContextService(IHttpContextAccessor accessor)
    {
        _httpContextAccessor = accessor;
    }

    public string GetCorrelationId()
    {
        return _httpContextAccessor.HttpContext?
            .Items["CorrelationId"]?.ToString() ?? "N/A";
    }
}
