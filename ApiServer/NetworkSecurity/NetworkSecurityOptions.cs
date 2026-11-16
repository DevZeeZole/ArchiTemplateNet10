namespace ApiServer.NetworkSecurity;

// appsettings "NetworkSecurity" (Documentation/NetworkSecurity.md, section 3).
// The frontend declares the same values in src/assets/config/app-base-config.json; both sides must match.
public sealed class NetworkSecurityOptions
{
    public const string SectionName = "NetworkSecurity";

    // AES-256 key: Base64 of 32 bytes. Must equal payloadKey in the frontend app-base-config.json.
    public string PayloadKey { get; set; } = string.Empty;

    // true: plain JSON request bodies are refused (400 "Encrypted payload required").
    // false: plain bodies are accepted. Encrypted bodies (X-Payload-Enc: 1) are always accepted.
    public bool UseEncryptedRequest { get; set; } = true;

    // true: every JSON response under /api is sent encrypted. Non-JSON responses are never encrypted.
    public bool UseEncryptedResponse { get; set; } = true;
}
