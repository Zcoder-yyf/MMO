using System;
using System.Globalization;
using System.Security.Cryptography;

/// <summary>服务端密码散列；旧明文账号只在密码验证成功后迁移，不重建玩家存档。</summary>
public static class PlayerPassword
{
    private const string Prefix = "PBKDF2-SHA256";
    private const int Iterations = 120000;
    private const int SaltLength = 16;
    private const int HashLength = 32;
    public static string Hash(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("密码不能为空。", nameof(password));
        byte[] salt = new byte[SaltLength];
        using (RandomNumberGenerator random = RandomNumberGenerator.Create())
            random.GetBytes(salt);
        using (var derive = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            return Prefix + "$" + Iterations.ToString(CultureInfo.InvariantCulture) + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(derive.GetBytes(HashLength));
    }

    public static bool Verify(string password, string stored, out bool needsUpgrade)
    {
        needsUpgrade = false;
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(stored))
            return false;
        if (!stored.StartsWith(Prefix + "$", StringComparison.Ordinal))
        {
            needsUpgrade = string.Equals(password, stored, StringComparison.Ordinal);
            return needsUpgrade;
        }

        string[] parts = stored.Split('$');
        if (parts.Length != 4 || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int rounds) || rounds < 10000 || rounds > 1000000)
            return false;
        try
        {
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expected = Convert.FromBase64String(parts[3]);
            if (salt.Length != SaltLength || expected.Length != HashLength)
                return false;
            using (var derive = new Rfc2898DeriveBytes(password, salt, rounds, HashAlgorithmName.SHA256))
            {
                byte[] actual = derive.GetBytes(HashLength);
                int difference = 0;
                for (int i = 0; i < actual.Length; i++)
                    difference |= actual[i] ^ expected[i];
                if (difference != 0)
                    return false;
            }

            needsUpgrade = rounds < Iterations;
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
