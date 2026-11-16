using Microsoft.AspNetCore.Http;

namespace Domain.Core;

public interface IUserContextService
{
    int? GetCurrentUserId();
}

public class UserContextService : IUserContextService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserContextService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? GetCurrentUserId()
    {
        // HttpContext is null outside of an HTTP request (e.g. startup seeding).
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null) return null;

        var user = httpContext.User;
        if (!user.Identity?.IsAuthenticated ?? true) return null;

        // The userId claim is written into the token by JwtService.
        var idClaim = user.FindFirst("userId");
        if (idClaim == null) return null;

        if (int.TryParse(idClaim.Value, out var id))
            return id;

        return null;
    }
}
