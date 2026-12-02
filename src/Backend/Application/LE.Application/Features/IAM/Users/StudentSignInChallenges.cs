using System.Security.Cryptography;
using System.Text;

namespace LE.Application.Features.IAM.Users;

/// <summary>
/// Opaque student sign-in challenges. A real challenge and a decoy (for a registration number that cannot sign in)
/// look the same; only the server-side cache knows which account, if any, a challenge names.
/// </summary>
public static class StudentSignInChallenges
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    public const string Instructions = "If this registration number is on a class list with an email address, a six-digit code is on its way "
        + "to that address. It expires in 5 minutes. No email? Ask your lecturer to add your email to the class list.";

    public const string InvalidCode = "The code is wrong or has expired. Request a new code.";

    public static string NewToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static string Hash(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
