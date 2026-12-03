# EyeGuardian

An eye-break reminder for Windows that follows the 20-20-20 rule.

<p align="center"><img src="docs/screenshot.png" alt="EyeGuardian" width="440"></p>

## Features

- Short breaks with guided eye exercises and longer rest breaks, all on adjustable timers.
- A countdown pop-up before each break, with **Start Now** and **Postpone**.
- Full-screen breaks on every monitor; **strict mode** removes Skip and blocks shortcuts.
- Pauses when you are away or a full-screen app is running.
- Selectable sound sets with preview.

## Download

Get the latest version from **[Releases](https://github.com/mostakim99m/EyeGuardian/releases/latest)**:

| File | Description |
|---|---|
| `EyeGuardian-Setup-x.y.z.exe` | Installer — per-user, no admin rights needed |
| `EyeGuardian-Portable-x.y.z.zip` | Portable — unzip anywhere and run `EyeGuardian.exe` |

Requires Windows 10 or 11 (uses the built-in .NET Framework 4.8). Settings are stored in `%APPDATA%\EyeGuardian`.

> Windows SmartScreen may warn on first run because the app is not code-signed: choose **More info › Run anyway**.

## Getting started

1. Install and start EyeGuardian — it begins counting immediately.
2. Adjust timers, strict mode and sounds in **Settings**, then **Save Settings**.
3. Enable **Run at Windows startup**; closing the window keeps it running in the tray.

## Building

Run **Actions › Build Windows › Run workflow** to build the installer and portable zip and publish a release (version from `EyeGuardian/EyeGuardian.csproj`). To build locally, install the .NET SDK and run `build.bat`.

You can also upload a `.zip` of the updated source to the repo root (**Add file › Upload files**): it is unpacked into the repo, built and released automatically. Bump the version first.

---

Developed by **Mostakim Alam**
