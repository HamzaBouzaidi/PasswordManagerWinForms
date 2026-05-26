namespace PasswordManagerWinForms;

public sealed class UserAccount
{
    public required string Username { get; init; }
    public required byte[] AuthSalt { get; init; }
    public required byte[] AuthHash { get; init; }
    public required byte[] VaultSalt { get; init; }
}

public sealed class PasswordEntry
{
    public required string Title { get; set; }
    public required string EncryptedPassword { get; set; }
    public string Url { get; set; } = "";
    public string Notes { get; set; } = "";
}

public sealed class SessionContext
{
    public required UserAccount User { get; init; }
    public required byte[] VaultKey { get; init; }
}
