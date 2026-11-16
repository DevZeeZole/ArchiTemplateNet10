using ApiServer.NetworkSecurity;

namespace ApiServer.StartupConfig;

// Fails startup when required configuration is missing or invalid, instead of failing later on the first request.
// Values come from appsettings.json, overridden by User Secrets or environment variables when set.
public static class RequiredConfigurationValidator
{
    private const int MinJwtKeyLength = 32; // HMAC-SHA256 needs a key of at least 256 bits

    public static void Validate(IConfiguration configuration)
    {
        var problems = new List<string>();

        RequireValue(configuration, "ConnectionStrings:DefaultConnectionV2", problems);
        RequireValue(configuration, "JwtConfig:Issuer", problems);
        RequireValue(configuration, "JwtConfig:Audience", problems);

        var jwtKey = configuration["JwtConfig:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey))
            problems.Add("JwtConfig:Key is missing.");
        else if (jwtKey.Length < MinJwtKeyLength)
            problems.Add($"JwtConfig:Key must be at least {MinJwtKeyLength} characters.");

        // Payload encryption key (appsettings NetworkSecurity:PayloadKey, not a secret; see NetworkSecurity.md).
        if (!HttpNetworkSecurity.IsValidKey(configuration["NetworkSecurity:PayloadKey"], out var payloadKeyError))
            problems.Add(payloadKeyError);

        if (problems.Count == 0)
            return;

        throw new InvalidOperationException(
            "[Startup] Required configuration is missing or invalid:" + Environment.NewLine +
            string.Join(Environment.NewLine, problems.Select(p => "  - " + p)) + Environment.NewLine +
            "Set them in ApiServer/appsettings.json, or override with environment variables, e.g. ConnectionStrings__DefaultConnectionV2, JwtConfig__Key");
    }

    private static void RequireValue(IConfiguration configuration, string key, List<string> problems)
    {
        if (string.IsNullOrWhiteSpace(configuration[key]))
            problems.Add($"{key} is missing.");
    }
}
