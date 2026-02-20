using System.Drawing;

namespace QuickFormat;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        var lbl = new Label
        {
            Text = "Add \"Convert to\" to the right-click menu for image files (PNG, JPEG, WebP, etc.).",
            AutoSize = true,
            Location = new Point(20, 12),
            MaximumSize = new Size(420, 0)
        };

        _radioClassic = new RadioButton
        {
            Text = "Classic menu — \"Convert to\" under \"Show more options\"",
            AutoSize = true,
            Location = new Point(24, 42),
            MaximumSize = new Size(420, 0),
            Checked = true,
            TabIndex = 0
        };

        _radioNewMenu = new RadioButton
        {
            Text = "New Win11 menu — \"Convert to\" on main right-click",
            AutoSize = true,
            Location = new Point(24, 66),
            MaximumSize = new Size(420, 0),
            TabIndex = 1
        };

        var btnInstall = new Button
        {
            Text = "Install",
            Location = new Point(20, 100),
            Size = new Size(100, 28),
            TabIndex = 2
        };
        btnInstall.Click += InstallContextMenu;

        var btnUninstall = new Button
        {
            Text = "Uninstall",
            Location = new Point(130, 100),
            Size = new Size(100, 28),
            TabIndex = 3
        };
        btnUninstall.Click += UninstallContextMenu;

        var btnRefresh = new Button
        {
            Text = "Refresh status",
            Location = new Point(240, 100),
            Size = new Size(100, 28),
            TabIndex = 4
        };
        btnRefresh.Click += RefreshInstallState;

        _lblClassicState = new Label
        {
            Text = "Classic menu installed: No",
            AutoSize = true,
            Location = new Point(24, 136),
            TabIndex = 5
        };

        _lblNewState = new Label
        {
            Text = "New Windows 11 menu installed: No",
            AutoSize = true,
            Location = new Point(24, 156),
            TabIndex = 6
        };

        SuspendLayout();
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(460, 200);
        Controls.Add(lbl);
        Controls.Add(_radioClassic);
        Controls.Add(_radioNewMenu);
        Controls.Add(btnInstall);
        Controls.Add(btnUninstall);
        Controls.Add(btnRefresh);
        Controls.Add(_lblClassicState);
        Controls.Add(_lblNewState);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "QuickFormat";
        ResumeLayout(false);
        PerformLayout();
    }
}
