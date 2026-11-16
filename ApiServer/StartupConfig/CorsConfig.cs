using ApiServer.NetworkSecurity;

namespace ApiServer.StartupConfig;

// CORS origins come from configuration (Cors:AllowedOrigins), set per environment.
// No origins configured = no CORS headers = browsers block cross-origin calls.
public static class CorsConfig
{
    public const string PolicyName = "ZeeZoleCors";

    public static IServiceCollection AddCorsConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        allowedOrigins = allowedOrigins.Where(o => !string.IsNullOrWhiteSpace(o)).ToArray();

        services.AddCors(options =>
        {
            options.AddPolicy(PolicyName, policy =>
            {
                if (allowedOrigins.Length == 0)
                    return;

                policy.WithOrigins(allowedOrigins)
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    // X-Payload-Enc must be readable by the Angular payload interceptor (NetworkSecurity.md).
                    .WithExposedHeaders("X-Correlation-Id", NetworkSecurityMiddleware.EncryptedHeader);
            });
        });

        Console.WriteLine(allowedOrigins.Length == 0
            ? "[Startup] CORS: no allowed origins configured."
            : $"[Startup] CORS allowed origins: {string.Join(", ", allowedOrigins)}");

        return services;
    }
}
