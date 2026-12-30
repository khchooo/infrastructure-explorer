using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace InfrastructureExplorer.Infrastructure;

/// <summary>
/// Protects integration bind credentials at rest using either explicit environment variable
/// references (env:VAR_NAME) or AES-256-GCM authenticated encryption. Never returns secrets
/// in API responses or logs.
/// </summary>
public sealed class SecretProtectionService
{
    private const string EnvPrefix = "env:";
    private const string EncPrefix = "enc:v1:";
    private readonly byte[] _key;

    public SecretProtectionService(IConfiguration configuration)
    {
        var configuredKey = configuration["Security:SecretEncryptionKey"];
        var seed = !string.IsNullOrWhiteSpace(configuredKey)
            ? configuredKey.Trim()
            : configuration.GetConnectionString("DefaultConnection") ?? "infrastructure-explorer-local-dev-key";
        _key = SHA256.HashData(Encoding.UTF8.GetBytes($"ie-secret-v1:{seed}"));
    }

    public bool IsEnvReference(string? stored) =>
        !string.IsNullOrWhiteSpace(stored) && stored.Trim().StartsWith(EnvPrefix, StringComparison.OrdinalIgnoreCase);

    public string Protect(string plaintextOrEnvRef)
    {
        var trimmed = plaintextOrEnvRef.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return string.Empty;
        }

        if (trimmed.StartsWith(EnvPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var varName = trimmed[EnvPrefix.Length..].Trim();
            if (string.IsNullOrWhiteSpace(varName))
            {
                throw new InvalidOperationException("Environment secret reference must specify a variable name (env:VAR_NAME).");
            }

            return $"{EnvPrefix}{varName}";
        }

        var nonce = RandomNumberGenerator.GetBytes(12);
        var plainBytes = Encoding.UTF8.GetBytes(trimmed);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(_key, 16);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        return $"{EncPrefix}{Convert.ToBase64String(nonce)}:{Convert.ToBase64String(tag)}:{Convert.ToBase64String(cipherBytes)}";
    }

    public string? Resolve(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return null;
        }

        var trimmed = stored.Trim();
        if (trimmed.StartsWith(EnvPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var varName = trimmed[EnvPrefix.Length..].Trim();
            return string.IsNullOrWhiteSpace(varName) ? null : Environment.GetEnvironmentVariable(varName);
        }

        if (!trimmed.StartsWith(EncPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var parts = trimmed[EncPrefix.Length..].Split(':');
        if (parts.Length != 3)
        {
            return null;
        }

        try
        {
            var nonce = Convert.FromBase64String(parts[0]);
            var tag = Convert.FromBase64String(parts[1]);
            var cipherBytes = Convert.FromBase64String(parts[2]);
            var plainBytes = new byte[cipherBytes.Length];

            using var aes = new AesGcm(_key, 16);
            aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public string DescribeRedacted(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return string.Empty;
        }

        var trimmed = stored.Trim();
        if (trimmed.StartsWith(EnvPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        return "******** (encrypted)";
    }
}
