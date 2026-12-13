<div align="center">

# Roblox MultiHub

**A free Roblox account manager and multi-instance launcher for Windows.**
Launch many accounts at once, tile their windows, trim performance, and keep everything in one place.

[![Build](https://github.com/d4vucat/Roblox-MultiHub/actions/workflows/build.yml/badge.svg)](https://github.com/d4vucat/Roblox-MultiHub/actions/workflows/build.yml)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4?style=for-the-badge)
![Built with](https://img.shields.io/badge/built%20with-C%23%20%2F%20.NET%20Framework%204-5865F2?style=for-the-badge)
[![License](https://img.shields.io/badge/license-GPL--3.0-blue?style=for-the-badge)](LICENSE)

</div>

---

## Overview

Add your accounts once, then launch as many as you like at the same time and arrange their windows over your screen. On top of that you get FPS and graphics tweaks, a RAM cleaner, presets, anti-AFK and a macro recorder.

This repository is a fork of [Roblox-MultiHub/Roblox-MultiHub](https://github.com/Roblox-MultiHub/Roblox-MultiHub). There is nothing to download or install to build it: the app is compiled with the C# compiler that already ships with Windows 10 and 11. The full source is in `src\`, so you can read exactly what it does.

## What's new in this fork

- **Custom Roblox location.** *Settings → Launching → Roblox location* lets you point the app at a Roblox install that is not in the usual place (custom or portable installs, another drive, a bootstrapper's own folder). Leave it empty to keep the automatic detection. See [Using a custom Roblox install](#using-a-custom-roblox-install).
- **Wider window.** The default window is 1440 px wide (smallest allowed: 1240 px), and the right-hand pane always has room for a whole page, so buttons at the right edge are no longer cut off.

The full history is in [CHANGELOG.md](CHANGELOG.md).

## Features

**Accounts**
- Log in with a browser, add several with `username:password`, or paste / import / drag-drop cookies in bulk
- Groups, aliases, notes, saved passwords, profile pictures
- A game per account, search, sorting, your own order
- Edit or inspect many accounts at once (age, Robux, Premium)
- Live status: in game / online / offline, plus a startup check that tells you which accounts got signed out
- List view and Cards view

**Launching**
- Join a game, a specific server (Job ID), a private server, or follow a player
- Search a game by name, pick a server by players / ping / FPS, or join a random one
- Launches like Roblox Account Manager, so accounts are not asked for human verification on join
- Delay between accounts, max-windows limit, auto-close the previous window
- Server browser: put many accounts into the **same** server
- Auto-relaunch watcher, Launch all / Stop all

**Multi-instance and window layout**
- Many Roblox windows at once
- Automatic grid, custom rows and columns, or a fixed size
- Scale, gaps, margins, borderless, always-on-top, multi-monitor
- Pin a window to an exact spot, rename windows to account names
- Live preview, auto-capture, global hotkeys

**Performance**
- FPS cap and graphics presets (quality, textures, anti-aliasing, grass, sky, API and more)
- CPU priority and minimize all
- RAM cleaner: clean now, or auto-clean over a limit

**Presets**
- Save your whole setup (accounts, games, window layout, settings) and restore it in one click, or at startup

**Extras**
- Anti-AFK that does not interrupt auto-hatch or auto-farm
- Macro recorder: record and replay mouse and keyboard
- Dark and light theme, start with Windows

## Quick start

You need Windows 10 or 11.

### Get the source

```bat
git clone https://github.com/d4vucat/Roblox-MultiHub.git
```

Or open the repository page, click **Code → Download ZIP**, and extract the whole folder (right-click the ZIP → Properties → tick **Unblock** first if Windows shows a "protected your PC" warning).

Or grab the ready-made package: **[download/RobloxMultiHub.zip](https://github.com/d4vucat/Roblox-MultiHub/raw/main/download/RobloxMultiHub.zip)**. It has all the changes listed above but no prebuilt `RobloxMultiHub.exe`: the first run of `START HERE - Build and Run.bat` compiles it, so there is nothing to install first.

Want a ready-to-run exe instead? Download **`RobloxMultiHub.exe`** from the [latest release](https://github.com/d4vucat/Roblox-MultiHub/releases/latest). Every new version is built and published there automatically by GitHub Actions, together with its SHA-256. The exe is not code-signed, so Windows SmartScreen may warn. A link that always points to the newest exe: `https://github.com/d4vucat/Roblox-MultiHub/releases/latest/download/RobloxMultiHub.exe`.

### Option A: build and run in place

Double-click **`START HERE - Build and Run.bat`**. If `RobloxMultiHub.exe` is missing it is compiled first (a few seconds), then the app starts. Afterwards you can just run `RobloxMultiHub.exe`.

After editing the source, run **`Rebuild (only needed after editing the source).bat`**. Close the app first, otherwise Windows reports that the exe is in use.

### Option B: install for your user account

Double-click **`Install RobloxMultiHub.bat`**. It builds the exe if needed, installs into your user profile (no admin rights), adds a Desktop and Start menu shortcut, and registers the app under *Add or remove programs*. Your saved accounts are kept when you uninstall, unless you choose to delete them.

### Option C: make a `Setup.exe` with Inno Setup

1. Build the exe first (Option A).
2. Install [Inno Setup](https://jrsoftware.org/isdl.php) 6 or newer.
3. Compile the script:

   ```bat
   "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\RobloxMultiHub.iss
   ```

   (or open `installer\RobloxMultiHub.iss` in Inno Setup and press **Ctrl+F9**).
4. The installer is written to `installer\Output\RobloxMultiHub-Setup.exe`. The version number comes from `#define AppVersion` in the `.iss` file, so keep it in step with `VERSION`.

### Option D: let GitHub build the exe (GitHub Actions)

The workflow `.github\workflows\build.yml` compiles the exe on a clean `windows-latest` runner with the same `csc` command as `Build.bat`, prints its SHA-256 and uploads it as an artifact. On `main` it also publishes a GitHub Release when the version is new, see [Publishing a release](#publishing-a-release).

1. Push your changes to `main`. The workflow also runs on pull requests, and by hand from **Actions → Build → Run workflow**.
2. Open the finished run on the [Actions page](https://github.com/d4vucat/Roblox-MultiHub/actions), scroll to **Artifacts** and download **RobloxMultiHub**. It is a ZIP that contains `RobloxMultiHub.exe`, kept for 90 days by default, and you must be signed in to GitHub to download it.
3. Optional check: `Get-FileHash RobloxMultiHub.exe` should match the SHA-256 printed in the run's log.

A red run means the compile failed; open the **Compile RobloxMultiHub.exe** step to see the compiler errors. On a fork, GitHub keeps Actions switched off until you click **I understand my workflows, go ahead and enable them** on the Actions tab. The exe it produces is not code-signed.

### Build by hand

`Build.bat` runs the .NET Framework 4 compiler that is part of Windows:

```bat
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /debug- /warn:1 ^
 /nowarn:0168,0219,0414,0649,0169,0067 /out:RobloxMultiHub.exe /win32icon:app.ico /win32manifest:app.manifest ^
 /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
 /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:System.Security.dll /r:System.Management.dll ^
 /recurse:src\*.cs
```

If a build fails, copy all the text above `BUILD FAILED`. If the message says the file is in use, close the app and try again.

## Using a custom Roblox install

By default the app finds Roblox on its own: first through the `roblox-player:` link that Windows has registered, then in the `Versions` folders under `%LocalAppData%\Roblox` and Program Files.

If your Roblox lives somewhere else:

1. Open **Settings → Launching → Roblox location**.
2. Click **Choose RobloxPlayerBeta.exe...** or **Choose folder...**, or paste a path. You can give the exe itself, the folder it is in, a `Versions` folder, or a Roblox root folder (the newest version inside is used).
3. Read the status line under the field. It shows which Roblox is really used, and explains why when a path cannot be used. A bad path never breaks launching: the app falls back to auto-detect.

The custom location is used for **Direct** launches, for writing the graphics settings (`ClientAppSettings.json`) and for Roblox-update detection.

**Know the trade-off.** With the default **roblox-player link** launch method, Windows decides which Roblox opens, so the custom location is not used to start it. That is fine when your custom install is also the one Windows has registered for `roblox-player:` links. If it is not, you need the **Direct** method, and Roblox can ask accounts started that way to prove they are human. Keep the delay between accounts at 6 seconds or more.

The app only recognizes a client named `RobloxPlayerBeta.exe`.

## Where your data lives

Everything is stored on your PC in `%AppData%\RobloxMultiHub`:

| File | What it is |
|---|---|
| `accounts.dat` | Your accounts, encrypted (with Windows, or with your own password). Never share it. |
| `settings.json` | App settings, including the custom Roblox location. |
| `Backups\` | Automatic backups. |

Nothing is uploaded anywhere. The app only talks to Roblox.

## Project layout

| Path | Purpose |
|---|---|
| `src\` | The whole C# source (Windows Forms). `Launcher.cs` finds and starts Roblox, `Models.cs` holds the settings, `MainForm*.cs` is the UI. |
| `installer\` | Inno Setup script plus `install.ps1` / `uninstall.ps1`. |
| `Build.bat`, `START HERE - Build and Run.bat`, `Rebuild ...bat` | Build and run helpers. |
| `app.ico`, `app.manifest` | Icon and manifest embedded in the exe. |
| `site\` | The project's web page. |
| `.github\workflows\build.yml` | CI: builds the exe on `windows-latest` with the same `csc` command and uploads it as the `RobloxMultiHub` artifact, and publishes a GitHub Release when `VERSION` is new (see Option D). |
| `CHANGELOG.md`, `VERSION` | History and current version. |

### Developing

- The built-in compiler is C# 5. Do not use `$"..."`, `?.`, `=>` members, `nameof` or `out var`.
- To add a setting: add a field to `AppSettings` in `src\Models.cs` (old settings files simply get the default), add its control in `src\MainForm.Settings.cs`, and wire it in `SyncSettingsControls` and `OnSettingChanged`.

### Publishing a release

Releases are automatic. To ship a new version:

1. Change the version in three places: `VERSION`, `src\AssemblyInfo.cs` (the `AssemblyInformationalVersion` line, plus the two `...Version("x.y.z.0")` lines) and `installer\RobloxMultiHub.iss` (`#define AppVersion`).
2. Add a `## [vX.Y.Z](...)` section at the top of `CHANGELOG.md`. Its text becomes the release notes.
3. Push to `main`. The **Build** workflow compiles the exe and, because `v<VERSION>` does not exist yet, creates the release with `RobloxMultiHub.exe` and `RobloxMultiHub.exe.sha256` attached.

Pushes that do not change `VERSION` only build and upload the artifact; an existing release is never overwritten. The workflow stops with a clear error if `AssemblyInfo.cs` or `CHANGELOG.md` do not match `VERSION`. To redo a release, delete that release and its tag on GitHub, then re-run the workflow from the Actions tab.

## ⚠️ Warning: use at your own risk

Running several Roblox clients and automating input (multi-instance, anti-AFK, macros) is against Roblox's rules and **can get accounts moderated**. Roblox can also change its client at any time and break this.

- Use **your own accounts** and accept the risk.
- A cookie is a login. Never share your cookies or your `accounts.dat`.
- Add a **verified email and 2-step verification** to every account. Roblox can lock accounts that are used a lot from one PC, and with an email you can always recover them.

## FAQ

**Is it free and open source?**
Yes. Every feature is free and the full source is included.

**Will I get banned?**
It is always at your own risk, see the warning above.

**Are my accounts safe?**
They are encrypted and stored only on your PC, optionally behind your own password.

**Roblox asks for human verification when I join.**
Use the **roblox-player link** launch method (*Settings → Launching*) and keep at least 6 seconds between accounts. The **Direct** method can trigger the check.

**My Roblox is installed in a custom folder.**
See [Using a custom Roblox install](#using-a-custom-roblox-install).

**Why does the RAM cleaner ask for admin?**
Clearing Windows' memory needs administrator rights, which is a Windows rule. Only a tiny helper runs as admin. If you say no, it still trims the Roblox windows.

**My antivirus flagged it.**
The app automates windows and input, which some antivirus programs flag as a false positive. The source is included so you can check it. Add an exclusion if needed. An exe you build yourself is not code-signed, so SmartScreen may also warn.

## Credits and license

Roblox MultiHub was created by the [Roblox-MultiHub project](https://github.com/Roblox-MultiHub/Roblox-MultiHub), whose Discord and donation links are on its page. This fork ([d4vucat/Roblox-MultiHub](https://github.com/d4vucat/Roblox-MultiHub)) adds the custom Roblox location setting and the wider layout described above. The signed Windows builds come from the original project's own release pipeline, not from an exe you compile yourself.

Not affiliated with Roblox Corporation, Roblox Account Manager or OpenMultiBoxing.

Released under the **GNU GPL-3.0** license. See [LICENSE](LICENSE).
