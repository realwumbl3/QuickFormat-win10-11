# New Windows 11 context menu — exact steps

Follow this in order. No shortcuts.

---

## 1. Install Visual Studio (with C++)

1. Download **Visual Studio 2022 Community** (free): https://visualstudio.microsoft.com/downloads/
2. Run the installer.
3. On the **Workloads** tab, check **"Desktop development with C++"**.
4. Click **Install** (or **Modify** if VS is already installed). Wait for it to finish.

---

## 2. Install Windows SDK (for MakeAppx + SignTool)

1. In the same Visual Studio Installer, go to the **Individual components** tab.
2. Search for **"Windows SDK"**.
3. Check **"Windows 10 SDK"** or **"Windows 11 SDK"** (any recent version, e.g. 10.0.22621.0).
4. Click **Install** or **Modify**. Wait for it to finish.

---

## 3. Build the C# app (QuickFormat.exe)

Open **PowerShell** in the repo folder (`C:\Users\wumbl\Documents\DEV\PowerToy\Convert`):

```powershell
dotnet publish QuickFormat\QuickFormat.csproj -c Release -r win-x64
```

The exe will be at:

`QuickFormat\bin\Release\net8.0-windows\win-x64\publish\QuickFormat.exe`

---

## 4. Build the shell extension DLL (QuickFormatShell.dll)

In **PowerShell** (same repo folder):

```powershell
.\build-shell.ps1
```

That script finds MSBuild for you and builds the C++ project. The DLL is created at:

`QuickFormat\bin\Release\net8.0-windows\win-x64\QuickFormatShell.dll`

If you prefer not to use the script: open **Developer Command Prompt for VS 2022** from the Start menu, `cd` to the repo folder, then run:
`msbuild QuickFormatShell\QuickFormatShell.vcxproj /p:Configuration=Release /p:Platform=x64`

---

## 5. Build the identity package (QuickFormat.Identity.msix)

1. In **PowerShell** (normal PowerShell is fine), in the repo folder:

```powershell
cd C:\Users\wumbl\Documents\DEV\PowerToy\Convert
.\build-identity-package.ps1
```

2. If you get "MakeAppx.exe not found", the Windows SDK is not installed or not on PATH. Go back to step 2 and install the SDK, then try again.

3. The script creates:

`QuickFormat\bin\Release\net8.0-windows\win-x64\QuickFormat.Identity.msix`

---

## 6. Put everything in one folder

Copy these three files into **one folder** (e.g. `C:\Tools\QuickFormat` or your Desktop):

- `QuickFormat\bin\Release\net8.0-windows\win-x64\publish\QuickFormat.exe`
- `QuickFormat\bin\Release\net8.0-windows\win-x64\QuickFormatShell.dll`
- `QuickFormat\bin\Release\net8.0-windows\win-x64\QuickFormat.Identity.msix`

All three must be in the **same** folder. Do not move them later or the context menu will break.

---

## 7. Install the new context menu

1. Double-click **QuickFormat.exe** (the one in the folder you just made).
2. Select **"New Windows 11 menu — Quick Format in the main right-click menu"**.
3. Click **Install**.
4. If it says "Package registration failed" (e.g. certificate not trusted), trust the signing cert once. In PowerShell (Admin optional):
   ```powershell
   $pfx = "C:\Users\wumbl\Documents\DEV\PowerToy\Convert\QuickFormat\bin\Release\net8.0-windows\win-x64\QuickFormatCert.pfx"
   Import-Certificate -FilePath $pfx -CertStoreLocation Cert:\CurrentUser\Root
   ```
   Then run QuickFormat.exe again and click Install.

5. Right-click any **image file** (.jpg, .png, .webp, etc.) in Explorer. You should see **"Quick Format"** in the main menu (not under "Show more options") with a submenu: PNG, JPEG, WebP, etc.

---

## Summary checklist

| Step | What | Where to get it |
|------|------|-----------------|
| 1 | Visual Studio 2022 with "Desktop development with C++" | https://visualstudio.microsoft.com/downloads/ |
| 2 | Windows 10/11 SDK (Individual components) | Same installer, Individual components tab |
| 3 | QuickFormat.exe | `dotnet publish ...` → `publish\QuickFormat.exe` |
| 4 | QuickFormatShell.dll | `.\build-shell.ps1` → same bin folder as below |
| 5 | QuickFormat.Identity.msix | `.\build-identity-package.ps1` → same bin folder |
| 6 | Copy all three into one folder | e.g. C:\Tools\QuickFormat |
| 7 | Run QuickFormat.exe → New Windows 11 menu → Install | Right-click image to test |

---

## Uninstall

1. Run **QuickFormat.exe** from that same folder.
2. Click **Uninstall**.
3. Optionally delete the folder.

---

## If something fails

- **"MakeAppx.exe not found"** → Windows SDK not installed. Do step 2 again.
- **"The imported file ... Microsoft.Cpp.Default.props does not exist"** → You ran `dotnet build` on the C++ project. Use **msbuild** from Developer Command Prompt for VS (step 4).
- **"Package registration failed"** / certificate error → Import the .pfx as trusted (step 7.4) or run the app as Administrator once.
- **"Quick Format" not in the menu** → Make sure you right-click an **image** (.jpg, .png, .webp, etc.). It does not appear for other file types.
