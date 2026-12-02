# DCS Chat Assistant installer

Requirements: Windows x64, .NET 10 SDK, Inno Setup 7 (preferred) or 6.4+.
Run `BuildInstaller.bat` from Explorer or a command prompt. Set the environment variable `ISCC` to the full compiler path if installed outside the default directories. The script publishes Release / win-x64 / framework-dependent and compiles the installer. Output: `Output/DCSChatAssistant_Setup_0.2.15.exe` for version 0.2.15. The installer version comes from the published executable's version metadata. Increment the patch version for each implemented change or fix.

The setup checks the x64 dotnet executable in Program Files using --list-runtimes for a stable Microsoft.WindowsDesktop.App 10.0.x entry and offers the Microsoft download page if missing. It does not install the runtime. Setup logging is enabled by default and records runtime detection output; the log is in the user temporary folder. The batch searches Inno Setup 7 before 6. Start Menu and desktop shortcuts are independent optional tasks. The default destination is Program Files. Setup requires administrator privileges.

After installation, manually copy the installed `Scripts` folder into `Saved Games\DCS` and restart DCS. Remove older duplicate translator hooks before copying. Setup never accesses the DCS directory. Uninstall removes installed files, not the manually copied scripts, settings, API usage or logs.

Place all manual PDFs in the solution-level `Manuals/` folder before building (see `../Manuals/README.md` for filenames). The project copies all PDFs into `Publish/Manuals/`; Setup installs them into `{app}/Manuals/`. No PDFs are supplied in this archive. Setup does not offer to launch the application on completion.

Validation pending on Windows: build, ISCC compilation, runtime detection with and without .NET 10 Desktop Runtime, shortcuts, upgrade, uninstall, and application launch. No executable installer is supplied in this source archive.

The batch displays each build stage and pauses on both success and failure. If a stage fails, retain the console output for troubleshooting. The .NET 10 SDK is needed to build; the Desktop Runtime alone is not sufficient.
