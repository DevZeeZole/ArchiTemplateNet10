using System.Security.Cryptography;
using System.Text;

namespace ApiServer.NetworkSecurity;

// AES-256-GCM for API request / response bodies (Documentation/NetworkSecurity.md).
// Wire form, identical in the backend, the Angular app and ArchiTemplateNet10/tools/payload.mjs:
//   base64( [1-byte format version][12-byte random nonce][ciphertext][16-byte tag] )
// The key is NetworkSecurity:PayloadKey in appsettings and must equal payloadKey in the frontend app-base-config.json.
public sealed class HttpNetworkSecurity
{
    public const byte FormatVersion = 1;

    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int PrefixSize = 1 + NonceSize;

    private readonly byte[] _key;

    public HttpNetworkSecurity(string base64Key)
    {
        if (!IsValidKey(base64Key, out var error))
            throw new InvalidOperationException(error);

        _key = Convert.FromBase64String(base64Key.Trim());
    }

    // Every call uses a fresh random nonce.
    public string Encrypt(ReadOnlySpan<byte> plaintext)
    {
        var blob = new byte[PrefixSize + plaintext.Length + TagSize];
        blob[0] = FormatVersion;
        RandomNumberGenerator.Fill(blob.AsSpan(1, NonceSize));

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(
            blob.AsSpan(1, NonceSize),
            plaintext,
            blob.AsSpan(PrefixSize, plaintext.Length),
            blob.AsSpan(PrefixSize + plaintext.Length, TagSize));
        return Convert.ToBase64String(blob);
    }

    // False for anything that is not a well-formed payload under this key: bad base64, unknown version,
    // too short, or a tag that does not verify (tampered, or encrypted with another key).
    public bool TryDecrypt(string? payload, out byte[] plaintext)
    {
        plaintext = [];
        if (string.IsNullOrEmpty(payload))
            return false;

        byte[] blob;
        try
        {
            blob = Convert.FromBase64String(payload);
        }
        catch (FormatException)
        {
            return false;
        }

        if (blob.Length < PrefixSize + TagSize || blob[0] != FormatVersion)
            return false;

        var cipherLength = blob.Length - PrefixSize - TagSize;
        var plain = new byte[cipherLength];
        try
        {
            using var aes = new AesGcm(_key, TagSize);
            aes.Decrypt(
                blob.AsSpan(1, NonceSize),
                blob.AsSpan(PrefixSize, cipherLength),
                blob.AsSpan(PrefixSize + cipherLength, TagSize),
                plain);
        }
        catch (CryptographicException)
        {
            return false;
        }

        plaintext = plain;
        return true;
    }

    public static bool IsValidKey(string? base64Key, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(base64Key))
        {
            error = "NetworkSecurity:PayloadKey is missing.";
            return false;
        }

        try
        {
            if (Convert.FromBase64String(base64Key.Trim()).Length == KeySize)
                return true;
        }
        catch (FormatException)
        {
        }

        error = "NetworkSecurity:PayloadKey must be Base64 of exactly 32 bytes (44 characters).";
        return false;
    }

    // Startup check with the configured key: a round trip must return the original bytes, each call must use a
    // fresh nonce, and a tampered payload must be rejected. Throws so a broken cipher can never be deployed.
    public void SelfTest()
    {
        var plain = Encoding.UTF8.GetBytes("{\"check\":\"ZeeZole AI network security\",\"text\":\"Héllo ✓ 你好\"}");

        var first = Encrypt(plain);
        var second = Encrypt(plain);
        var tampered = Convert.FromBase64String(first);
        tampered[^1] ^= 0x01;

        if (first == second
            || !TryDecrypt(first, out var roundTrip)
            || !roundTrip.AsSpan().SequenceEqual(plain)
            || TryDecrypt(Convert.ToBase64String(tampered), out _))
        {
            throw new InvalidOperationException(
                "[Startup] NetworkSecurity self-test failed: AES-256-GCM round trip with the configured key did not verify.");
        }
    }
}
