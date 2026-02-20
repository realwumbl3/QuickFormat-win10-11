namespace QuickFormat;

partial class MainForm : Form
{
    private RadioButton _radioClassic = null!;
    private RadioButton _radioNewMenu = null!;
    private Label _lblClassicState = null!;
    private Label _lblNewState = null!;

    public MainForm()
    {
        InitializeComponent();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _radioNewMenu.Enabled = ContextMenuInstaller.IsNewMenuAvailable();
        if (!_radioNewMenu.Enabled)
            _radioNewMenu.Text += " (requires QuickFormatShell.dll + QuickFormat.Identity.msix — see README)";
        RefreshInstallState();
    }

    void InstallContextMenu(object? sender, EventArgs e)
    {
        var target = _radioNewMenu.Checked ? ContextMenuTarget.NewWindows11 : ContextMenuTarget.ClassicOnly;
        var (ok, message) = ContextMenuInstaller.Install(target);
        MessageBox.Show(message, "QuickFormat", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        RefreshInstallState();
    }

    void UninstallContextMenu(object? sender, EventArgs e)
    {
        var (ok, message) = ContextMenuInstaller.Uninstall();
        MessageBox.Show(message, "QuickFormat", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        RefreshInstallState();
    }

    void RefreshInstallState(object? sender, EventArgs e) => RefreshInstallState();

    private void RefreshInstallState()
    {
        _lblClassicState.Text = $"Classic menu installed: {(ContextMenuInstaller.IsClassicInstalled() ? "Yes" : "No")}";
        _lblNewState.Text = $"New Windows 11 menu installed: {(ContextMenuInstaller.IsNewMenuInstalled() ? "Yes" : "No")}";
    }
}
