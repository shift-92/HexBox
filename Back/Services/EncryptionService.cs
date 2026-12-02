using System.Security.Cryptography;
using System.Text;

namespace Back.Services;

public class EncryptionService
{
    public static string Encrypt(string text, string key, string salt, int iterations = 1000)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var bytes = Encoding.Unicode.GetBytes(text);
        using var aes = Aes.Create();
        aes.Key = Rfc2898DeriveBytes.Pbkdf2(key, Encoding.Unicode.GetBytes(salt), iterations, HashAlgorithmName.SHA512, 32);
        aes.IV = Rfc2898DeriveBytes.Pbkdf2(key, Encoding.Unicode.GetBytes(salt), iterations, HashAlgorithmName.SHA512, 16);
        using var ms = new MemoryStream();
        using var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write);
        cs.Write(bytes, 0, bytes.Length);
        cs.Close();
        return Convert.ToBase64String(ms.ToArray());
    }

    public static string Decrypt(string text, string key, string salt, int iterations = 1000)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var bytes = Convert.FromBase64String(text);
        using var aes = Aes.Create();
        aes.Key = Rfc2898DeriveBytes.Pbkdf2(key, Encoding.Unicode.GetBytes(salt), iterations, HashAlgorithmName.SHA512, 32);
        aes.IV = Rfc2898DeriveBytes.Pbkdf2(key, Encoding.Unicode.GetBytes(salt), iterations, HashAlgorithmName.SHA512, 16);
        using var ms = new MemoryStream();
        using var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write);
        cs.Write(bytes, 0, bytes.Length);
        cs.Close();
        return Encoding.Unicode.GetString(ms.ToArray());
    }
}