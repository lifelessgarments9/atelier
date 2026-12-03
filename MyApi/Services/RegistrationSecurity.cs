using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MyApi.Services;

public static class RegistrationSecurity
{
    public const int MaxAttempts = 5;

    public static string NormalizeUsername(string value) => value.TrimStart('@').ToLowerInvariant();

    public static string HashChallenge(string challenge) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(challenge)));

    public static string CodeFor(string challengeHash, string secret)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes("atelier-registration:" + challengeHash));
        return (BinaryPrimitives.ReadUInt32BigEndian(hash) % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    public static bool Matches(string actual, string expected) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(actual), Encoding.UTF8.GetBytes(expected));
}
