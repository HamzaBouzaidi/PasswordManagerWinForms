using System.Security.Cryptography;
using System.Text;

namespace PasswordManagerWinForms;

public static class CryptoService
{
    public const int SaltSize = 16;
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int Pbkdf2Iterations = 210_000;

    public static byte[] RandomBytes(int count)
    {
        var bytes = new byte[count];
        RandomNumberGenerator.Fill(bytes);
        return bytes;
    }

    public static byte[] DeriveKey(string password, byte[] salt)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Pbkdf2Iterations,
            HashAlgorithmName.SHA256,
            KeySize);
    }

    public static byte[] HashPassword(string password, byte[] salt)
    {
        return DeriveKey(password, salt);
    }

    public static bool VerifyPassword(string password, byte[] salt, byte[] expectedHash)
    {
        var actual = HashPassword(password, salt);
        return CryptographicOperations.FixedTimeEquals(actual, expectedHash);
    }

    public static string EncryptText(string plainText, byte[] key)
    {
        var nonce = RandomBytes(NonceSize);
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        return Convert.ToBase64String(Combine(nonce, tag, cipherBytes));
    }

    public static string DecryptText(string protectedText, byte[] key)
    {
        var payload = Convert.FromBase64String(protectedText);
        var nonce = payload[..NonceSize];
        var tag = payload[NonceSize..(NonceSize + TagSize)];
        var cipherBytes = payload[(NonceSize + TagSize)..];
        var plainBytes = new byte[cipherBytes.Length];

        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, cipherBytes, tag, plainBytes);

        return Encoding.UTF8.GetString(plainBytes);
    }

    public static void EncryptFile(string plainPath, string encryptedPath, byte[] key)
    {
        if (!File.Exists(plainPath))
        {
            File.WriteAllText(plainPath, VaultStore.HeaderLine + Environment.NewLine);
        }

        var protectedText = EncryptText(File.ReadAllText(plainPath), key);
        File.WriteAllText(encryptedPath, protectedText);
        File.Delete(plainPath);
    }

    public static void DecryptFile(string encryptedPath, string plainPath, byte[] key)
    {
        if (!File.Exists(encryptedPath))
        {
            File.WriteAllText(plainPath, VaultStore.HeaderLine + Environment.NewLine);
            return;
        }

        var plainText = DecryptText(File.ReadAllText(encryptedPath), key);
        File.WriteAllText(plainPath, plainText);
    }

    private static byte[] Combine(params byte[][] arrays)
    {
        var result = new byte[arrays.Sum(a => a.Length)];
        var offset = 0;
        foreach (var array in arrays)
        {
            Buffer.BlockCopy(array, 0, result, offset, array.Length);
            offset += array.Length;
        }

        return result;
    }
}
