using System.Security.Cryptography;
using System.Text;

namespace Rdg.Bl;

public static class PasswordService
{
    public static string GenerateSalt()
    {
        byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(saltBytes);
    }

    public static string GetHash(string password, string salt)
    {
        if (password is null)
        {
            throw new ArgumentNullException(nameof(password));
        }
        if (salt is null)
        {
            throw new ArgumentNullException(nameof(salt));
        }

        var combined = password + salt;
        using var sha1 = SHA1.Create();
        byte[] hashBytes = sha1.ComputeHash(Encoding.UTF8.GetBytes(combined));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public static bool IsPasswordValid(string password, string salt, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(salt) || string.IsNullOrEmpty(storedHash))
        {
            return false;
        }

        var calculatedHash = GetHash(password, salt);
        return string.Equals(calculatedHash, storedHash, StringComparison.OrdinalIgnoreCase);
    }
}
