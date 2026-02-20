using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Win32;

namespace QuickFormat;

/// <summary>
/// Where the "Convert to" item appears.
/// </summary>
public enum ContextMenuTarget
{
    /// <summary>Item appears under "Show more options" (classic menu).</summary>
    ClassicOnly,
    /// <summary>Item appears in the new Windows 11 context menu.</summary>
    NewWindows11
}

static class ContextMenuInstaller
{
    private const string MenuName = "Quick Format";
    private const string PackageName = "QuickFormat";
    private const string IdentityMsixName = "QuickFormat.Identity.msix";

    private static readonly (string Label, string Ext)[] Formats =
    {
        ("PNG", ".png"),
        ("JPEG", ".jpg"),
        ("WebP", ".webp"),
        ("BMP", ".bmp"),
        ("GIF", ".gif"),
        ("TIFF", ".tiff"),
    };

    private static readonly string[] Extensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tif", ".tiff", ".webp" };

    public static (bool Success, string Message) Install(ContextMenuTarget target)
    {
        string exe = Environment.ProcessPath ?? AppContext.BaseDirectory + "QuickFormat.exe";
        exe = Path.GetFullPath(exe);
        string dir = Path.GetDirectoryName(exe) ?? "";

        if (!File.Exists(exe))
            return (false, "Could not locate QuickFormat.exe.");

        if (target == ContextMenuTarget.NewWindows11)
            return InstallNewMenu(dir, exe);

        return InstallClassic(dir, exe);
    }

    private static (bool Success, string Message) InstallClassic(string dir, string exe)
    {
        try
        {
            using var classesKey = Registry.CurrentUser.CreateSubKey(@"Software\Classes", true);
            if (classesKey == null)
                return (false, "Registry access denied.");

            foreach (string ext in Extensions)
            {
                string keyPath = $@"SystemFileAssociations\{ext}\shell\{MenuName}";
                using var menuKey = classesKey.CreateSubKey(keyPath, true);
                menuKey?.SetValue("SubCommands", "");
                menuKey?.SetValue("MUIVerb", MenuName);

                foreach (var (label, targetExt) in Formats)
                {
                    string cmdPath = $@"SystemFileAssociations\{ext}\shell\{MenuName}\shell\{label}\command";
                    using var cmdKey = classesKey.CreateSubKey(cmdPath, true);
                    string cmd = $"\"{exe}\" \"%1\" --format {targetExt.TrimStart('.')}";
                    cmdKey?.SetValue("", cmd);
                }
            }

            return (true, "Classic context menu installed.\nRight-click an image → \"Show more options\" → \"Quick Format\".");
        }
        catch (UnauthorizedAccessException)
        {
            return (false, "Registry access denied.");
        }
    }

    private static (bool Success, string Message) InstallNewMenu(string dir, string exe)
    {
        string dllPath = Path.Combine(dir, "QuickFormatShell.dll");
        string msixPath = Path.Combine(dir, IdentityMsixName);

        if (!File.Exists(dllPath))
            return (false, "QuickFormatShell.dll not found next to the exe.\nBuild the QuickFormatShell project (Release|x64) and copy the DLL to this folder, or see README.");

        if (!File.Exists(msixPath))
            return (false, $"QuickFormat.Identity.msix not found.\nPlace the signed identity package next to the exe and try again.\nSee README for how to build the package.");

        string certPath = Path.Combine(dir, "QuickFormatCert.pfx");
        if (!File.Exists(certPath))
            return (false, "QuickFormatCert.pfx not found next to the exe.\nThe signing certificate must be in the same folder so Windows can trust the package.");

        try
        {
            // Ensure the signing cert is trusted (required for self-signed MSIX).
            EnsurePackageCertificateTrusted(certPath);

            string addPkgScript = $"Add-AppxPackage -Path '{Path.GetFullPath(msixPath).Replace("'", "''")}' -ExternalLocation '{dir.Replace("'", "''")}' -ErrorAction Stop";
            string args = $"-NoProfile -ExecutionPolicy Bypass -Command \"{addPkgScript}\"";
            var psi = new ProcessStartInfo("powershell.exe")
            {
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi);
            if (p == null)
                return (false, "Failed to start PowerShell.");
            string stdout = p.StandardOutput.ReadToEnd();
            string stderr = p.StandardError.ReadToEnd();
            p.WaitForExit(15000);
            if (p.ExitCode != 0)
            {
                string details = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
                if (details.Contains("0x800B0109", StringComparison.OrdinalIgnoreCase))
                {
                    bool isAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
                    string adminHint = isAdmin
                        ? "Run the install again now that this process is elevated."
                        : "Run once as Administrator so the certificate can be trusted in LocalMachine stores.";
                    return (false, "Package registration failed.\n" + details + "\n\nMSIX trust is still missing for this machine.\n" + adminHint);
                }

                return (false, "Package registration failed.\n" + details);
            }
            return (true, "New Windows 11 context menu installed.\nRight-click an image to see \"Quick Format\" in the main menu.");
        }
        catch (Exception ex)
        {
            return (false, "Package registration failed: " + ex.Message);
        }
    }

    private static void EnsurePackageCertificateTrusted(string certPath)
    {
        using var cert = new X509Certificate2(certPath, (string?)null);
        TrustCertificateInCurrentUserStore(cert, StoreName.TrustedPeople);
        TrustCertificateInCurrentUserStore(cert, StoreName.Root);
        TrustCertificateInCurrentUserStore(cert, StoreName.TrustedPublisher);

        // Some Windows setups require package signing trust in LocalMachine stores for MSIX deployment.
        try
        {
            TrustCertificateInLocalMachineStore(cert, StoreName.TrustedPeople);
            TrustCertificateInLocalMachineStore(cert, StoreName.Root);
            TrustCertificateInLocalMachineStore(cert, StoreName.TrustedPublisher);
        }
        catch (UnauthorizedAccessException)
        {
            // Not elevated: we'll surface a focused message if Add-AppxPackage reports trust failure.
        }
        catch (CryptographicException)
        {
            // Store might be unavailable due to policy; Add-AppxPackage error handling covers guidance.
        }
    }

    private static void TrustCertificateInCurrentUserStore(X509Certificate2 cert, StoreName storeName)
    {
        using var store = new X509Store(storeName, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadWrite);
        bool alreadyTrusted = store.Certificates.Find(X509FindType.FindByThumbprint, cert.Thumbprint, validOnly: false).Count > 0;
        if (!alreadyTrusted)
            store.Add(cert);
    }

    private static void TrustCertificateInLocalMachineStore(X509Certificate2 cert, StoreName storeName)
    {
        using var store = new X509Store(storeName, StoreLocation.LocalMachine);
        store.Open(OpenFlags.ReadWrite);
        bool alreadyTrusted = store.Certificates.Find(X509FindType.FindByThumbprint, cert.Thumbprint, validOnly: false).Count > 0;
        if (!alreadyTrusted)
            store.Add(cert);
    }

    public static (bool Success, string Message) Uninstall()
    {
        try
        {
            using var classesKey = Registry.CurrentUser.OpenSubKey(@"Software\Classes", true);
            if (classesKey != null)
            {
                foreach (string ext in Extensions)
                {
                    string keyPath = $@"SystemFileAssociations\{ext}\shell\{MenuName}";
                    classesKey.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
                }
            }

            try
            {
                var psi = new ProcessStartInfo("powershell.exe")
                {
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Get-AppxPackage -Name " + PackageName + " | Remove-AppxPackage\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true
                };
                using var p = Process.Start(psi);
                p?.WaitForExit(5000);
            }
            catch { /* ignore package removal failure */ }

            return (true, "Context menu removed.");
        }
        catch (UnauthorizedAccessException)
        {
            return (false, "Registry access denied.");
        }
    }

    public static bool IsNewMenuAvailable()
    {
        string exe = Environment.ProcessPath ?? AppContext.BaseDirectory + "QuickFormat.exe";
        string dir = Path.GetDirectoryName(Path.GetFullPath(exe)) ?? "";
        return File.Exists(Path.Combine(dir, "QuickFormatShell.dll")) && File.Exists(Path.Combine(dir, IdentityMsixName));
    }

    public static bool IsClassicInstalled()
    {
        using var classesKey = Registry.CurrentUser.OpenSubKey(@"Software\Classes", writable: false);
        if (classesKey == null)
            return false;

        foreach (string ext in Extensions)
        {
            string keyPath = $@"SystemFileAssociations\{ext}\shell\{MenuName}";
            using var menuKey = classesKey.OpenSubKey(keyPath, writable: false);
            if (menuKey == null)
                return false;
        }

        return true;
    }

    public static bool IsNewMenuInstalled()
    {
        try
        {
            var psi = new ProcessStartInfo("powershell.exe")
            {
                Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"if (Get-AppxPackage -Name QuickFormat -ErrorAction SilentlyContinue) { exit 0 } else { exit 1 }\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p == null)
                return false;
            p.WaitForExit(5000);
            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
