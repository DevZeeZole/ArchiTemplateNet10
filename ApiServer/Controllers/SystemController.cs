using System.Reflection;
using ApiServer.Common;
using Domain.Dto.SystemInfo;
using Microsoft.AspNetCore.Mvc;

namespace ApiServer.Controllers;

// Initial call from the frontend: proves the API is reachable (through payload encryption) and reports its version.
// No token required (TokenValidationMiddleware.PermittedRoutes). Returns no secrets or configuration values.
[Route(ApplicationRoute.SystemRoutes.SystemRouteRoot)]
[ApiController]
public class SystemController : Controller
{
    // <Version> in ApiServer.csproj, kept as written (e.g. 1.0.0.001).
    private static readonly string ApiVersion =
        typeof(SystemController).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version ?? "unknown";

    private readonly IWebHostEnvironment _environment;

    public SystemController(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    [HttpPost]
    [Route(ApplicationRoute.SystemRoutes.Version)]
    public ApiResponseDto<object> GetVersion([FromBody] SystemVersionRequestDto request)
    {
        return new ApiResponseDto<object>
        {
            Data = new SystemVersionDto
            {
                Application = "ZeeZole AI API",
                Version = ApiVersion,
                Environment = _environment.EnvironmentName,
                ClientVersion = request.ClientVersion,
                ServerTimeUtc = DateTime.UtcNow
            },
            IsSuccessful = true,
            ErrorCode = 200,
            Message = "API is running"
        };
    }
}
