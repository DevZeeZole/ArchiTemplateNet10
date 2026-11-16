namespace ApiServer.NetworkSecurity;

public static class NetworkSecurityExtensions
{
    // Binds appsettings "NetworkSecurity", runs the cipher self-test and registers the cipher.
    // The key itself is validated earlier by RequiredConfigurationValidator.
    public static IServiceCollection AddNetworkSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        var options = new NetworkSecurityOptions();
        configuration.GetSection(NetworkSecurityOptions.SectionName).Bind(options);

        var security = new HttpNetworkSecurity(options.PayloadKey);
        security.SelfTest();

        services.AddSingleton(options);
        services.AddSingleton(security);

        Console.WriteLine(
            $"[Startup] NetworkSecurity: AES-256-GCM self-test passed. Request encryption: {OnOff(options.UseEncryptedRequest)}, " +
            $"response encryption: {OnOff(options.UseEncryptedResponse)}.");

        if (!options.UseEncryptedRequest || !options.UseEncryptedResponse)
        {
            Console.WriteLine("[Startup] WARNING: payload encryption is OFF for requests and/or responses. " +
                              "Bodies are readable in the browser. The frontend app-base-config.json must match.");
        }

        return services;
    }

    // Place right after UseCors (so a 400 refusal still carries CORS headers) and before the request logging
    // middleware (so the activity log sees decrypted bodies).
    public static IApplicationBuilder UseNetworkSecurity(this IApplicationBuilder app) =>
        app.UseMiddleware<NetworkSecurityMiddleware>();

    private static string OnOff(bool value) => value ? "ON" : "OFF";
}
