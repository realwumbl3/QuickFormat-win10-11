using System.Diagnostics;
using System.Runtime.Versioning;
using Microsoft.Win32;

[assembly: SupportedOSPlatform("windows")]

namespace QuickFormat;

static class Program
{
    private const string ManagerArg = "--manager";

    [STAThread]
    static int Main(string[] args)
    {
        // Called from Explorer or CLI with args: handle and exit (no window)
        if (args.Length == 1 && args[0].Equals("--install", StringComparison.OrdinalIgnoreCase))
        {
            var (ok, message) = ContextMenuInstaller.Install(ContextMenuTarget.ClassicOnly);
            MessageBox.Show(message, "QuickFormat", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            return ok ? 0 : 1;
        }

        if (args.Length == 1 && (args[0].Equals("--install-new-menu", StringComparison.OrdinalIgnoreCase) || args[0].Equals("--install-new", StringComparison.OrdinalIgnoreCase)))
        {
            var (ok, message) = ContextMenuInstaller.Install(ContextMenuTarget.NewWindows11);
            MessageBox.Show(message, "QuickFormat", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            return ok ? 0 : 1;
        }

        if (args.Length == 1 && args[0].Equals("--uninstall", StringComparison.OrdinalIgnoreCase))
        {
            var (ok, message) = ContextMenuInstaller.Uninstall();
            MessageBox.Show(message, "QuickFormat", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            return ok ? 0 : 1;
        }

        // Start-menu manager entry: elevate once, then show UI.
        if (args.Length == 1 && args[0].Equals(ManagerArg, StringComparison.OrdinalIgnoreCase))
            return RunManagerWindow();

        // Convert: "QuickFormat.exe" "file.jpg" --format png
        string? format = null;
        var files = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("--format", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                format = args[++i].TrimStart('.').ToLowerInvariant();
                continue;
            }

            string path = args[i].Trim('"');
            if (path.Length > 0 && path[0] != '-')
                files.Add(path);
        }

        if (format != null && files.Count > 0)
        {
            int ok = 0, fail = 0;
            foreach (string path in files)
            {
                if (!File.Exists(path) || !ImageConverter.IsSupportedPath(path))
                { fail++; continue; }
                string? result = ImageConverter.ConvertTo(path, "." + format);
                if (result != null) ok++; else fail++;
            }
            return fail > 0 ? 1 : 0;
        }

        // No args: relaunch manager elevated so install/uninstall actions work seamlessly.
        if (!IsAdministrator())
        {
            try
            {
                string exe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "QuickFormat.exe");
                var psi = new ProcessStartInfo(exe, ManagerArg)
                {
                    UseShellExecute = true,
                    Verb = "runas",
                    WorkingDirectory = AppContext.BaseDirectory
                };
                Process.Start(psi);
                return 0;
            }
            catch
            {
                MessageBox.Show("Administrator access is required to open QuickFormat Manager.", "QuickFormat", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
        }

        return RunManagerWindow();
    }

    private static int RunManagerWindow()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
        return 0;
    }

    private static bool IsAdministrator()
    {
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
}
