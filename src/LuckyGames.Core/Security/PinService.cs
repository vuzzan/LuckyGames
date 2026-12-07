using System.Security.Cryptography;

namespace LuckyGames.Core.Security;

public static class PinService
{
    public const int MinLength = 4;
    public const int MaxLength = 8;
    private const int Iterations = 100_000;

    public static bool IsValidFormat(string? pin)
    {
        if (string.IsNullOrEmpty(pin) || pin.Length < MinLength || pin.Length > MaxLength)
            return false;

        foreach (var character in pin)
        {
            if (!char.IsDigit(character))
                return false;
        }

        return true;
    }

    public static (string Hash, string Salt) Create(string pin)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Hash(pin, salt);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public static bool Verify(string? pin, string? hash, string? salt)
    {
        if (string.IsNullOrEmpty(pin) || string.IsNullOrEmpty(hash) || string.IsNullOrEmpty(salt))
            return false;

        try
        {
            var saltBytes = Convert.FromBase64String(salt);
            var expected = Convert.FromBase64String(hash);
            var actual = Hash(pin, saltBytes);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] Hash(string pin, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(pin, salt, Iterations, HashAlgorithmName.SHA256, 32);
}
