using System.Security.Cryptography;
using System.Text;

namespace Marketplace.API.Services;

public static class PasswordService
{
    private const int Iterations = 100_000;

    public static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            32);

        return $"PBKDF2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string password, string storedValue, out bool needsRehash)
    {
        needsRehash = false;

        // Поддержка старого тестового пользователя из SQL-скрипта.
        // После первого успешного входа пароль будет заменён на хеш PBKDF2.
        if (!storedValue.StartsWith("PBKDF2$", StringComparison.Ordinal))
        {
            bool legacyMatch = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(password),
                Encoding.UTF8.GetBytes(storedValue));

            needsRehash = legacyMatch;
            return legacyMatch;
        }

        string[] parts = storedValue.Split('$');
        if (parts.Length != 4 || !int.TryParse(parts[1], out int iterations))
            return false;

        try
        {
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expectedHash = Convert.FromBase64String(parts[3]);
            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
