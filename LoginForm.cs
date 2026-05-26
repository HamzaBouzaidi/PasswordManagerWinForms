namespace PasswordManagerWinForms;

public sealed class LoginForm : Form
{
    private readonly UserStore _userStore = new();
    private readonly TextBox _usernameBox = new();
    private readonly TextBox _passwordBox = new();
    private readonly Label _statusLabel = new();

    public LoginForm()
    {
        Text = "Password Manager - Login";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(420, 320);
        Font = new Font("Segoe UI", 10F);

        var title = new Label
        {
            Text = "Password Manager",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 18)
        };

        _usernameBox.PlaceholderText = "Username";
        _passwordBox.PlaceholderText = "Master password";
        _passwordBox.UseSystemPasswordChar = true;

        var loginButton = new Button { Text = "Login", Height = 38, Dock = DockStyle.Fill };
        var registerButton = new Button { Text = "Register", Height = 38, Dock = DockStyle.Fill };
        loginButton.Click += (_, _) => Login();
        registerButton.Click += (_, _) => Register();
        _passwordBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                Login();
            }
        };

        _statusLabel.ForeColor = Color.DarkSlateGray;
        _statusLabel.AutoSize = false;
        _statusLabel.Height = 48;

        var buttons = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Top,
            Height = 44,
            Margin = new Padding(0, 8, 0, 0)
        };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttons.Controls.Add(loginButton, 0, 0);
        buttons.Controls.Add(registerButton, 1, 0);

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(36),
            RowCount = 6,
            ColumnCount = 1
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(title);
        panel.Controls.Add(_usernameBox);
        panel.Controls.Add(_passwordBox);
        panel.Controls.Add(buttons);
        panel.Controls.Add(_statusLabel);

        Controls.Add(panel);
    }

    private void Register()
    {
        if (_userStore.Register(_usernameBox.Text, _passwordBox.Text, out var message))
        {
            _statusLabel.ForeColor = Color.DarkGreen;
        }
        else
        {
            _statusLabel.ForeColor = Color.DarkRed;
        }

        _statusLabel.Text = message;
    }

    private void Login()
    {
        if (!_userStore.TryLogin(_usernameBox.Text, _passwordBox.Text, out var session, out var message) || session is null)
        {
            _statusLabel.ForeColor = Color.DarkRed;
            _statusLabel.Text = message;
            return;
        }

        Hide();
        using var mainForm = new MainForm(_userStore, session);
        mainForm.ShowDialog(this);
        _passwordBox.Clear();
        Show();
    }
}
