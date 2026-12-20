# Explorer context-menu extension

The extension reads the selected files and folders directly from Explorer,
writes their paths to a temporary NUL-delimited UTF-8 manifest, and starts
`text_renamer.py` with only the manifest path. This avoids passing all selected
paths on the process command line and works around command-line length limits
for large selections.

The menu item is added to the Explorer right-click menu for files and folders.
It is not added to the built-in **Send to** submenu.

## Build and register

64-bit Windows and .NET Framework 4.x with its C# compiler are required. Open
PowerShell in the repository root and run:

```powershell
.\shell\build.ps1
.\shell\register.ps1
```

Restart File Explorer. Select files or folders and choose
**テキストリネーマーで編集...** from the right-click menu. As with the batch
launcher, `python` must be available on `PATH`. If you move the repository, run
`register.ps1` again to update the COM registration.

To remove the extension, run:

```powershell
.\shell\unregister.ps1
```

Restart File Explorer after registering or unregistering. Registration is
per-user and does not require administrator privileges.

For the Japanese version, see [README.md](./README.md).
