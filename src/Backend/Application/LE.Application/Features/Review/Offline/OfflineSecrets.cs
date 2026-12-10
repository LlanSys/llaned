using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace LE.Application.Features.Review.Offline;

/// <summary>Device tokens and one-time codes: 32 random bytes, base64url. Only their SHA-256 is stored.</summary>
internal static class OfflineSecrets
{
    public static string Create()
    {
        return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
    }

    public static string Hash(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
