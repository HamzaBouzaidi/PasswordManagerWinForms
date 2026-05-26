namespace PasswordManagerWinForms;

public sealed class VaultStore
{
    public const string HeaderLine = "Title,EncryptedPassword,URL,Notes";

    private readonly string _plainPath;
    private readonly string _encryptedPath;
    private readonly byte[] _vaultKey;

    public VaultStore(UserStore userStore, SessionContext session)
    {
        _plainPath = userStore.GetPlainVaultPath(session.User.Username);
        _encryptedPath = userStore.GetEncryptedVaultPath(session.User.Username);
        _vaultKey = session.VaultKey;
    }

    public List<PasswordEntry> LoadEntries()
    {
        EnsurePlainFile();
        var entries = new List<PasswordEntry>();
        foreach (var line in File.ReadLines(_plainPath).Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var values = CsvUtil.ParseRow(line);
            if (values.Length < 4)
            {
                continue;
            }

            entries.Add(new PasswordEntry
            {
                Title = values[0],
                EncryptedPassword = values[1],
                Url = values[2],
                Notes = values[3]
            });
        }

        return entries;
    }

    public void SaveEntries(IEnumerable<PasswordEntry> entries)
    {
        EnsurePlainFile();
        var lines = new List<string> { HeaderLine };
        lines.AddRange(entries.Select(entry => CsvUtil.ToCsvRow(
            entry.Title,
            entry.EncryptedPassword,
            entry.Url,
            entry.Notes)));
        File.WriteAllLines(_plainPath, lines);
    }

    public string EncryptPassword(string password) => CryptoService.EncryptText(password, _vaultKey);

    public string DecryptPassword(string encryptedPassword) => CryptoService.DecryptText(encryptedPassword, _vaultKey);

    public void LockVault()
    {
        CryptoService.EncryptFile(_plainPath, _encryptedPath, _vaultKey);
        Array.Clear(_vaultKey);
    }

    private void EnsurePlainFile()
    {
        if (!File.Exists(_plainPath))
        {
            File.WriteAllText(_plainPath, HeaderLine + Environment.NewLine);
        }
    }
}
