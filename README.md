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

- **1.4.9-beta3:** a login check before scheduled launches, repeating and multi-step jobs with optional Windows tasks, a History page, and signed updates (see below). See the [changelog](CHANGELOG.md).
- **1.4.9-beta2:** a schedule, a tray icon, reflowing pages, Settings search, per-account window titles, settings export / import, release notes with *Skip this version*, an opt-in pre-release channel and *Go back to the previous version*. See the [changelog](CHANGELOG.md).
- **Custom Roblox location.** *Settings → Launching → Roblox location* lets you point the app at a Roblox install that is not in the usual place (custom or portable installs, another drive, a bootstrapper's own folder). Leave it empty to keep the automatic detection. See [Using a custom Roblox install](#using-a-custom-roblox-install).
- **Portable mode.** A `portable.txt` next to the exe (or `--datadir "<folder>"`) keeps accounts and settings beside the program. See [Portable mode](#portable-mode).
- **Progress window for Update now**, with a progress bar and a Cancel button.
- **Permanent tests** in `tests\`, run on every push by CI. See [Running the tests](#running-the-tests).
- **Update now.** When a newer version exists you can update inside the app: it downloads `RobloxMultiHub.exe` from the GitHub release, checks its SHA-256 against the release's `.sha256` file, swaps the exe and restarts. Nothing is downloaded unless you say Yes. See [Updating](#updating).
- **Updater points at this repository** instead of the original project.
- **Scan for Roblox installs** and a **Roblox location per account**. See [Using a custom Roblox install](#using-a-custom-roblox-install).
- **Installer in every release.** CI builds `RobloxMultiHub-Setup.exe` and attaches it to each release next to `RobloxMultiHub.exe`.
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

Want a ready-to-run file instead? Download **`RobloxMultiHub.exe`** (portable, no install) or **`RobloxMultiHub-Setup.exe`** (the installer) from the [latest release](https://github.com/d4vucat/Roblox-MultiHub/releases/latest). Every new version is built and published there automatically by GitHub Actions, each file with its SHA-256. The files are not code-signed, so Windows SmartScreen may warn. Links that always point to the newest files: `https://github.com/d4vucat/Roblox-MultiHub/releases/latest/download/RobloxMultiHub.exe` and `.../RobloxMultiHub-Setup.exe`.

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

The workflow `.github\workflows\build.yml` compiles the exe on a clean `windows-latest` runner with the same `csc` command as `Build.bat`, prints its SHA-256 and uploads it as an artifact. On pushes it also builds the installer (installing Inno Setup on the runner first if it is missing) and uploads it as the `RobloxMultiHub-Setup` artifact. On `main` it also publishes a GitHub Release when the version is new, see [Publishing a release](#publishing-a-release).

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
2. Click **Choose exe...**, **Choose folder...** or **Scan for installs...**, or paste a path. You can give the exe itself, the folder it is in, a `Versions` folder, or a Roblox root folder (the newest version inside is used).
3. Read the status line under the field. It shows which Roblox is really used, and explains why when a path cannot be used. A bad path never breaks launching: the app falls back to auto-detect.

The custom location is used for **Direct** launches, for writing the graphics settings (`ClientAppSettings.json`) and for Roblox-update detection.

**Know the trade-off.** With the default **roblox-player link** launch method, Windows decides which Roblox opens, so the custom location is not used to start it. That is fine when your custom install is also the one Windows has registered for `roblox-player:` links. If it is not, you need the **Direct** method, and Roblox can ask accounts started that way to prove they are human. Keep the delay between accounts at 6 seconds or more.

**Scan for installs.** The button lists the Roblox installs it finds on this PC and fills in the one you pick. The quick scan, which takes well under a second, looks at:

- a Roblox that is **running right now** (start your Roblox first: this finds a custom install wherever it lives),
- the one Windows has registered for `roblox-player:` links, and the folder of the bootstrapper that registered it,
- copies made by bootstrappers such as Bloxstrap or Fishstrap, installs in `%LocalAppData%` and Program Files,
- the Desktop, Downloads and Documents folders (two levels deep), and Roblox-like folders on your other drives.

Only the newest version of each install is listed. If that finds nothing, click **Search all drives...** in the scan window: it searches every fixed drive for `RobloxPlayerBeta.exe` (skipping system folders and links, up to 8 levels deep). It stops by itself after about a minute, and **Cancel** keeps what it found so far.

**A different Roblox for one account.** *Edit account → Roblox location* (with Scan, File and Folder buttons) gives that account its own Roblox install; you can set it for several accounts at once. An account with its own location is always started with **Direct**, whatever the global launch method is, because a `roblox-player:` link cannot choose which install opens. That means the same human-verification risk as above. Leave the field empty to use the normal Roblox. A path that cannot be used is reported in the activity log and the account falls back to the normal Roblox.

The app only recognizes a client named `RobloxPlayerBeta.exe`.

## Updating

MultiHub asks GitHub once at startup (you can turn that off in Settings) whether a newer release exists. If it does you see its release notes and choose:

- **Update now:** a progress window shows each step and the megabytes downloaded, and **Cancel** stops the download and changes nothing. The app downloads `RobloxMultiHub.exe` from that release, compares its SHA-256 with the release's `RobloxMultiHub.exe.sha256`, and only if they match swaps it in: the running exe is renamed to `RobloxMultiHub.exe.previous`, the new one takes its place, and MultiHub restarts. The kept file is what **Go back to the previous version** uses; `RobloxMultiHub.exe --rollback` does the same from a command prompt. A mismatch, a wrong size, a non-exe file or a failed download changes nothing.
- **Download page:** open the release page instead. **Skip this version:** do not ask about this version at startup again (a newer one is offered; *Stop skipping* in Settings undoes it). **Not now:** ask next time.

**Also offer pre-releases** (Settings > Updates, off by default) includes beta versions.

Things to know:

- Restarting closes every Roblox window, like closing MultiHub does. If your accounts file has a password you are asked for it again.
- The hash comes from the same release as the exe, so it catches a broken or cut-off download, not a tampered release. Only a code signature would do that; the files are not signed.
- Updating in place needs a folder you can write to (an install from `RobloxMultiHub-Setup.exe` goes to your user profile, so it works). If renaming fails you get a message and nothing is changed.
- An updater that downloads and replaces an exe is the kind of behaviour some antivirus programs dislike. It only runs when you click Update now.

## Portable mode

By default MultiHub keeps its data in `%AppData%\RobloxMultiHub`. Portable mode keeps it somewhere else, for example next to the exe on a USB stick, in a second copy, or in a throwaway test profile.

| How | Where the data goes |
|---|---|
| **Settings → Make portable...** (does the next row for you, and copies your data) | a `Data` folder beside the exe |
| a `portable.txt` next to `RobloxMultiHub.exe`, empty | a `Data` folder beside the exe |
| the same file with a folder on its first line (relative to the exe, or a full path; `%ENVVARS%` work; lines starting with `#` are comments) | that folder |
| start with `--datadir "D:\MultiHubData"` (or `--datadir=D:\MultiHubData`) | that folder; wins over `portable.txt` |
| neither | `%AppData%\RobloxMultiHub` as before |

Things to know:

- **The button does everything.** *Settings → Security → Make portable...* (below "Back up now" and "Open data folder") copies your accounts, settings and backups into the `Data` folder (it never overwrites a file that is already there), creates `portable.txt` and restarts MultiHub. Your normal data stays where it was. With portable mode on, the same place shows **Turn portable mode off...**, which only deletes `portable.txt` and restarts; the `Data` folder is kept.
- **By hand: start empty, or bring your data.** Creating `portable.txt` yourself starts with a new, empty data folder. To keep your accounts, close MultiHub first and copy everything from `%AppData%\RobloxMultiHub` into it.
- **Moving between PCs needs a password.** By default the accounts file is encrypted with your Windows account, so it only opens for you on this PC. For a folder you carry around, set a password first (*Settings → Protect your accounts with your own password*).
- **Do not share the data folder.** Normally accounts live outside the program folder so you can share the exe safely. In portable mode they sit beside it.
- **Settings shows the data folder** and which rule chose it. If the chosen folder cannot be written, MultiHub tells you and uses `%AppData%` instead.
- **Update now, the RAM cleaner helper and the restart after an update keep using the same folder.** *Start with Windows* is not portable: it stores the exe's path in the registry.

## Where your data lives

Normally everything is stored on your PC in `%AppData%\RobloxMultiHub` (or in your [portable data folder](#portable-mode)):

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
| `tests\` | The tests (`run-tests.bat` runs them) and their small harness. |
| `site\` | The project's web page. |
| `.github\workflows\build.yml` | CI: builds the exe on `windows-latest` with the same `csc` command and uploads it as the `RobloxMultiHub` artifact, and publishes a GitHub Release when `VERSION` is new (see Option D). |
| `CHANGELOG.md`, `VERSION` | History and current version. |

### Developing

- The built-in compiler is C# 5. Do not use `$"..."`, `?.`, `=>` members, `nameof` or `out var`.
- To add a setting: add a field to `AppSettings` in `src\Models.cs` (old settings files simply get the default), add its control in `src\MainForm.Settings.cs`, and wire it in `SyncSettingsControls` and `OnSettingChanged`.

### Running the tests

`tests\run-tests.bat` compiles the app as a library and the tests next to it with the same Windows compiler as `Build.bat`, then runs them. It prints PASS / FAIL for each check and the number of failures is the exit code. CI runs the same thing on every push and pull request, before it uploads the exe, so a failing test means no artifact and no release.

The tests cover the Roblox location and the settings files, scanning for installs, the Roblox each account starts with, version order (betas included), the verified download (against a tiny web server started by the tests, including Cancel), the exe swap, and portable mode, the pre-release channel, rollback, the schedule, window titles and settings export / import. To add a test, put a `T.Check("what it proves", condition)` in the matching file in `tests\` (or add a new file and call it from `tests\Program.cs`). Like the app, the tests must compile as C# 5.

### Publishing a release

Releases are automatic. To ship a new version:

1. Change the version in three places: `VERSION`, `src\AssemblyInfo.cs` (the `AssemblyInformationalVersion` line, plus the two `...Version("x.y.z.0")` lines) and `installer\RobloxMultiHub.iss` (`#define AppVersion`).
2. Add a `## [vX.Y.Z](...)` section at the top of `CHANGELOG.md`. Its text becomes the release notes.
3. Push to `main`. The **Build** workflow compiles the exe and, because `v<VERSION>` does not exist yet, creates the release with `RobloxMultiHub.exe`, `RobloxMultiHub-Setup.exe` and a `.sha256` file for each attached. Keep the names `RobloxMultiHub.exe` and `RobloxMultiHub.exe.sha256`: the in-app **Update now** downloads exactly those two.

A version with a dash, like `1.4.9-beta1`, is published as a **pre-release**: GitHub never calls it "latest", so the in-app update check offers it only to people who turned on *Also offer pre-releases*. A `-beta1` label sorts below the same version without it, so pick the next number for a beta of new work (`1.4.10-beta1`). Pushes that do not change `VERSION` only build and upload the artifact; an existing release is never overwritten. The workflow stops with a clear error if `AssemblyInfo.cs`, the installer script or `CHANGELOG.md` do not match `VERSION`. To redo a release, delete that release and its tag on GitHub, then re-run the workflow from the Actions tab.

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
The app automates windows and input, which some antivirus programs flag as a false positive. The source is included so you can check it. Add an exclusion if needed. An exe you build yourself is not code-signed, so SmartScreen may also warn. The in-app **Update now** downloads and replaces the exe, which some antivirus programs also dislike; it only runs when you click Update now, and you can always update by downloading the release yourself.

## Credits and license

Roblox MultiHub was created by the [Roblox-MultiHub project](https://github.com/Roblox-MultiHub/Roblox-MultiHub), whose Discord and donation links are on its page. This fork ([d4vucat/Roblox-MultiHub](https://github.com/d4vucat/Roblox-MultiHub)) adds the custom Roblox location setting and the wider layout described above. The signed Windows builds come from the original project's own release pipeline, not from an exe you compile yourself.

Not affiliated with Roblox Corporation, Roblox Account Manager or OpenMultiBoxing.

Released under the **GNU GPL-3.0** license. See [LICENSE](LICENSE).

## Signing releases

The `.sha256` next to a release only catches a broken download: whoever can edit the release can change both files. A signature fixes that, because the private key is only on your PC.

1. Once: run `tools\make-update-key.bat`. It asks for a password, stores the private key in `%USERPROFILE%\.roblox-multihub\` and writes the public key into `src\UpdateKey.cs`. Commit that file and keep a copy of the private key offline.
2. For every release after that: push as usual, wait for CI to publish it, then run `tools\sign-release.bat`. It builds the exe from your checkout, signs it and uploads exe, `.sha256` and `.sig` (with the `gh` tool; without it, it tells you which three files to upload).

Builds that carry the key refuse to install an unsigned release, so between publishing and signing they point to the download page instead.
