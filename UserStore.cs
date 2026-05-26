using System.Security.Cryptography;

namespace PasswordManagerWinForms;

public sealed class UserStore
{
    private readonly string _dataDirectory;
    private readonly string _usersPath;

    public UserStore()
    {
        _dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
        _usersPath = Path.Combine(_dataDirectory, "users.csv");
        Directory.CreateDirectory(_dataDirectory);

        if (!File.Exists(_usersPath))
        {
            File.WriteAllText(_usersPath, "Username,AuthSalt,AuthHash,VaultSalt" + Environment.NewLine);
        }
    }

    public string GetPlainVaultPath(string username) => Path.Combine(_dataDirectory, $"{SafeFileName(username)}.csv");

    public string GetEncryptedVaultPath(string username) => Path.Combine(_dataDirectory, $"{SafeFileName(username)}.csv.aes");

    public bool Register(string username, string password, out string message)
    {
        username = username.Trim();
        if (username.Length < 3)
        {
            message = "Username must be at least 3 characters.";
            return false;
        }

        if (password.Length < 8)
        {
            message = "Master password must be at least 8 characters.";
            return false;
        }

        if (FindUser(username) is not null)
        {
            message = "That username already exists.";
            return false;
        }

        var authSalt = CryptoService.RandomBytes(CryptoService.SaltSize);
        var vaultSalt = CryptoService.RandomBytes(CryptoService.SaltSize);
        var authHash = CryptoService.HashPassword(password, authSalt);

        File.AppendAllText(_usersPath, CsvUtil.ToCsvRow(
            username,
            Convert.ToBase64String(authSalt),
            Convert.ToBase64String(authHash),
            Convert.ToBase64String(vaultSalt)) + Environment.NewLine);

        var plainPath = GetPlainVaultPath(username);
        File.WriteAllText(plainPath, VaultStore.HeaderLine + Environment.NewLine);
        var key = CryptoService.DeriveKey(password, vaultSalt);
        CryptoService.EncryptFile(plainPath, GetEncryptedVaultPath(username), key);

        message = "Registration complete. You can log in now.";
        return true;
    }

    public bool TryLogin(string username, string password, out SessionContext? session, out string message)
    {
        session = null;
        var user = FindUser(username.Trim());
        if (user is null || !CryptoService.VerifyPassword(password, user.AuthSalt, user.AuthHash))
        {
            message = "Invalid username or master password.";
            return false;
        }

        var key = CryptoService.DeriveKey(password, user.VaultSalt);
        try
        {
            CryptoService.DecryptFile(GetEncryptedVaultPath(user.Username), GetPlainVaultPath(user.Username), key);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            message = "The vault file could not be decrypted. Check the password or file integrity.";
            return false;
        }

        session = new SessionContext { User = user, VaultKey = key };
        message = "Login successful.";
        return true;
    }

    private UserAccount? FindUser(string username)
    {
        foreach (var line in File.ReadLines(_usersPath).Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var values = CsvUtil.ParseRow(line);
            if (values.Length < 4 || !values[0].Equals(username, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return new UserAccount
            {
                Username = values[0],
                AuthSalt = Convert.FromBase64String(values[1]),
                AuthHash = Convert.FromBase64String(values[2]),
                VaultSalt = Convert.FromBase64String(values[3])
            };
        }

        return null;
    }

    private static string SafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(value.Select(ch => invalid.Contains(ch) ? '_' : ch));
    }
}
