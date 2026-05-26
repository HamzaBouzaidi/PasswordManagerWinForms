using System.Security.Cryptography;
using System.Text;

namespace PasswordManagerWinForms;

public sealed class MainForm : Form
{
    private readonly VaultStore _vaultStore;
    private readonly BindingSource _bindingSource = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _titleBox = new();
    private readonly TextBox _passwordBox = new();
    private readonly TextBox _urlBox = new();
    private readonly TextBox _notesBox = new();
    private readonly TextBox _searchBox = new();
    private readonly Label _statusLabel = new();
    private readonly List<PasswordEntry> _entries;
    private bool _locked;

    public MainForm(UserStore userStore, SessionContext session)
    {
        _vaultStore = new VaultStore(userStore, session);
        _entries = _vaultStore.LoadEntries();

        Text = $"Password Manager - {session.User.Username}";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(980, 620);
        Font = new Font("Segoe UI", 10F);
        FormClosing += (_, _) => LockVaultOnce();

        ConfigureGrid();
        BuildLayout();
        RefreshGrid(_entries);
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoGenerateColumns = false;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Title", DataPropertyName = nameof(PasswordEntry.Title), Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "URL / App", DataPropertyName = nameof(PasswordEntry.Url), Width = 220 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Notes", DataPropertyName = nameof(PasswordEntry.Notes), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _grid.SelectionChanged += (_, _) => LoadSelectedEntry();
    }

    private void BuildLayout()
    {
        var topBar = new TableLayoutPanel { Dock = DockStyle.Top, Height = 48, ColumnCount = 5, Padding = new Padding(8) };
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));

        _searchBox.PlaceholderText = "Search by title";
        var searchButton = new Button { Text = "Search" };
        var clearButton = new Button { Text = "Clear" };
        var logoutButton = new Button { Text = "Logout" };
        searchButton.Click += (_, _) => Search();
        clearButton.Click += (_, _) => { _searchBox.Clear(); RefreshGrid(_entries); };
        logoutButton.Click += (_, _) => Close();
        topBar.Controls.Add(new Label { Text = "Search", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        topBar.Controls.Add(_searchBox, 1, 0);
        topBar.Controls.Add(searchButton, 2, 0);
        topBar.Controls.Add(clearButton, 3, 0);
        topBar.Controls.Add(logoutButton, 4, 0);

        var editor = new TableLayoutPanel { Dock = DockStyle.Right, Width = 360, Padding = new Padding(12), RowCount = 13, ColumnCount = 1 };
        for (var i = 0; i < 13; i++)
        {
            editor.RowStyles.Add(new RowStyle(i is 4 ? SizeType.Percent : SizeType.AutoSize, i is 4 ? 100 : 0));
        }

        _titleBox.PlaceholderText = "Title";
        _passwordBox.PlaceholderText = "Password";
        _passwordBox.UseSystemPasswordChar = true;
        _urlBox.PlaceholderText = "URL or application name";
        _notesBox.PlaceholderText = "Additional notes";
        _notesBox.Multiline = true;
        _notesBox.Height = 120;

        var addButton = new Button { Text = "Add", Height = 34 };
        var updateButton = new Button { Text = "Update", Height = 34 };
        var deleteButton = new Button { Text = "Delete", Height = 34 };
        var generateButton = new Button { Text = "Generate Password", Height = 34 };
        var revealButton = new Button { Text = "Reveal / Hide", Height = 34 };
        var copyButton = new Button { Text = "Copy Password", Height = 34 };
        addButton.Click += (_, _) => AddEntry();
        updateButton.Click += (_, _) => UpdateEntry();
        deleteButton.Click += (_, _) => DeleteEntry();
        generateButton.Click += (_, _) => GeneratePassword();
        revealButton.Click += (_, _) => ToggleReveal();
        copyButton.Click += (_, _) => CopyPassword();

        editor.Controls.Add(new Label { Text = "Entry editor", Font = new Font("Segoe UI", 13F, FontStyle.Bold), AutoSize = true });
        editor.Controls.Add(_titleBox);
        editor.Controls.Add(_passwordBox);
        editor.Controls.Add(_urlBox);
        editor.Controls.Add(_notesBox);
        editor.Controls.Add(addButton);
        editor.Controls.Add(updateButton);
        editor.Controls.Add(deleteButton);
        editor.Controls.Add(generateButton);
        editor.Controls.Add(revealButton);
        editor.Controls.Add(copyButton);
        editor.Controls.Add(_statusLabel);

        Controls.Add(_grid);
        Controls.Add(editor);
        Controls.Add(topBar);
    }

    private void AddEntry()
    {
        var title = _titleBox.Text.Trim();
        if (!ValidateEntry(title, _passwordBox.Text))
        {
            return;
        }

        if (_entries.Any(e => e.Title.Equals(title, StringComparison.OrdinalIgnoreCase)))
        {
            SetStatus("An entry with that title already exists.", true);
            return;
        }

        _entries.Add(new PasswordEntry
        {
            Title = title,
            EncryptedPassword = _vaultStore.EncryptPassword(_passwordBox.Text),
            Url = _urlBox.Text.Trim(),
            Notes = _notesBox.Text.Trim()
        });
        PersistAndRefresh("Entry added.");
    }

    private void UpdateEntry()
    {
        var title = _titleBox.Text.Trim();
        var entry = _entries.FirstOrDefault(e => e.Title.Equals(title, StringComparison.OrdinalIgnoreCase));
        if (entry is null)
        {
            SetStatus("Select or enter an existing title to update.", true);
            return;
        }

        if (!ValidateEntry(title, _passwordBox.Text))
        {
            return;
        }

        entry.EncryptedPassword = _vaultStore.EncryptPassword(_passwordBox.Text);
        entry.Url = _urlBox.Text.Trim();
        entry.Notes = _notesBox.Text.Trim();
        PersistAndRefresh("Entry updated.");
    }

    private void DeleteEntry()
    {
        var title = _titleBox.Text.Trim();
        var entry = _entries.FirstOrDefault(e => e.Title.Equals(title, StringComparison.OrdinalIgnoreCase));
        if (entry is null)
        {
            SetStatus("Select or enter an existing title to delete.", true);
            return;
        }

        _entries.Remove(entry);
        ClearEditor();
        PersistAndRefresh("Entry deleted.");
    }

    private void Search()
    {
        var search = _searchBox.Text.Trim();
        RefreshGrid(string.IsNullOrWhiteSpace(search)
            ? _entries
            : _entries.Where(e => e.Title.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList());
        SetStatus("Search complete. Passwords stay hidden until revealed or copied.");
    }

    private void GeneratePassword()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@$%&*?";
        var bytes = RandomNumberGenerator.GetBytes(18);
        var builder = new StringBuilder(18);
        foreach (var value in bytes)
        {
            builder.Append(alphabet[value % alphabet.Length]);
        }

        _passwordBox.Text = builder.ToString();
        _passwordBox.UseSystemPasswordChar = true;
        SetStatus("Random password generated.");
    }

    private void ToggleReveal()
    {
        if (_passwordBox.Text.Length == 0)
        {
            var selected = SelectedEntry();
            if (selected is null)
            {
                SetStatus("Select an entry first.", true);
                return;
            }

            _passwordBox.Text = _vaultStore.DecryptPassword(selected.EncryptedPassword);
        }

        _passwordBox.UseSystemPasswordChar = !_passwordBox.UseSystemPasswordChar;
        SetStatus(_passwordBox.UseSystemPasswordChar ? "Password hidden." : "Password revealed.");
    }

    private void CopyPassword()
    {
        var selected = SelectedEntry();
        if (selected is null)
        {
            SetStatus("Select an entry to copy its password.", true);
            return;
        }

        Clipboard.SetText(_vaultStore.DecryptPassword(selected.EncryptedPassword));
        SetStatus("Password copied to clipboard without showing it in the table.");
    }

    private void LoadSelectedEntry()
    {
        var selected = SelectedEntry();
        if (selected is null)
        {
            return;
        }

        _titleBox.Text = selected.Title;
        _passwordBox.Clear();
        _passwordBox.UseSystemPasswordChar = true;
        _urlBox.Text = selected.Url;
        _notesBox.Text = selected.Notes;
        SetStatus("Entry selected. Password is hidden until reveal or copy.");
    }

    private PasswordEntry? SelectedEntry()
    {
        return _grid.CurrentRow?.DataBoundItem as PasswordEntry;
    }

    private bool ValidateEntry(string title, string password)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            SetStatus("Title is required.", true);
            return false;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            SetStatus("Password is required.", true);
            return false;
        }

        return true;
    }

    private void PersistAndRefresh(string message)
    {
        _vaultStore.SaveEntries(_entries);
        RefreshGrid(_entries);
        SetStatus(message);
    }

    private void RefreshGrid(IEnumerable<PasswordEntry> entries)
    {
        _bindingSource.DataSource = entries.ToList();
        _grid.DataSource = _bindingSource;
    }

    private void ClearEditor()
    {
        _titleBox.Clear();
        _passwordBox.Clear();
        _passwordBox.UseSystemPasswordChar = true;
        _urlBox.Clear();
        _notesBox.Clear();
    }

    private void SetStatus(string message, bool error = false)
    {
        _statusLabel.ForeColor = error ? Color.DarkRed : Color.DarkGreen;
        _statusLabel.Text = message;
    }

    private void LockVaultOnce()
    {
        if (_locked)
        {
            return;
        }

        _vaultStore.SaveEntries(_entries);
        _vaultStore.LockVault();
        _locked = true;
    }
}
