# Changelog

All notable changes to Roblox MultiHub. Newest first. Versions link to their release.

## [v1.4.9-beta3](https://github.com/d4vucat/Roblox-MultiHub/releases/tag/v1.4.9-beta3)

- **Login check before scheduled launches** (5 minutes ahead by default). Dead logins are reported in the log, the tray, the job list and Discord.

- **Scheduler:** repeat every N hours, several steps per job (stop, wait, run a preset), restart open windows, and an optional Windows Task Scheduler entry that opens MultiHub for a job (and can wake the PC).

- **History page:** uptime, unplanned ends, restarts and peak RAM per account, two charts and CSV export.

- **Signed updates.** After `tools\make-update-key.bat` has been run once, the app only installs a release signed with that key. Until then updates are checked by hash, as before.

- **Fixed:** after a page switch or hover, button animations never finished and kept using CPU while the window was idle.

- **Fixed:** on Windows a long check box could run past the edge of a narrow page. Long texts now wrap, and wide drop-downs shrink to fit.

- **CI screen test:** every page is opened at the smallest window size; clipped controls, overlapping menu buttons and logged errors fail the build.

## [v1.4.9-beta2](https://github.com/d4vucat/Roblox-MultiHub/releases/tag/v1.4.9-beta2)

- **Pre-release.** It is offered in the app only to people who turned on **Also offer pre-releases**.

- **Go back to the previous version.** The exe replaced by an update is kept as `RobloxMultiHub.exe.previous`. **Settings > Updates** swaps the two and restarts; `RobloxMultiHub.exe --rollback` does the same when a new version does not start.

- **Also offer pre-releases** (Settings > Updates, off by default). The check then reads the release list and picks the newest version number, drafts ignored.

- **What is new, and Skip this version.** The update question shows the release notes and can skip that one version. A newer one is offered again.

- **Schedule page.** Run a preset, launch a group or every account, or stop all windows, daily, on chosen weekdays or once. A job more than 10 minutes late is skipped.

- **Tray icon**, with optional minimize to tray and close to tray. Starting the program again brings the running window back.

- **Pages reflow.** Rows wrap, wide controls stretch and the window can be 1040 px wide (was 1240).

- **Settings search** (Ctrl+F, Esc clears).

- **Window titles per account.** A global pattern on the Layout page (`{name} {username} {alias} {display} {group} {index}`) and an optional one per account, re-applied when Roblox changes the title.

- **Export and import settings.** Accounts and cookies are never included, the webhook and bot token only if you ask, and an imported webhook or bot is used only after you confirm it.

- The new options are stored in `prefs.json`, so going back to an older version does not erase them.

- 1.4.9-beta2 already contains 1.4.9 and therefore does not offer it as an update.

## [v1.4.9-beta1](https://github.com/d4vucat/Roblox-MultiHub/releases/tag/v1.4.9-beta1)

- **Pre-release.** This is a beta: it is published as a GitHub pre-release, so the in-app update check never offers it. Download it from the release page. Note that a version label like `-beta1` sorts *below* the same version without it, so `1.4.9-beta1` counts as older than the final `1.4.9`.

- **Portable mode.** Put a `portable.txt` next to `RobloxMultiHub.exe` (empty = a `Data` folder beside the exe, or write a folder path in it), or start the app with `--datadir "<folder>"`, and accounts, settings, backups and the log live there instead of in `%AppData%`. **Settings > Make portable...** does it for you: it copies your data into the `Data` folder, creates `portable.txt` and restarts (and **Turn portable mode off...** reverses it without deleting anything). Settings shows which data folder is in use. If that folder cannot be written the app says so and falls back to `%AppData%`. See the README.

- **Progress window for Update now.** A window now shows each step (getting the hash, downloading, checking the SHA-256, installing, restarting), a progress bar with the megabytes done, and a **Cancel** button that stops the download and changes nothing. The activity log lines are still written.

- **Permanent tests.** The checks written for the earlier versions now live in `tests\` (123 of them: Roblox location, scanning, per-account Roblox, version order, the verified download with cancel, the exe swap, portable mode). `tests\run-tests.bat` runs them locally and CI runs them on every push: a failing test stops the build, so nothing gets released.

- **Version order understands betas.** `1.4.9-beta2` is newer than `1.4.9-beta1`, a final release is newer than its betas, and CI accepts versions like `1.4.9-beta1` and publishes them as pre-releases.

## [v1.4.9](https://github.com/d4vucat/Roblox-MultiHub/releases/tag/v1.4.9)

- **Update now.** When a newer version exists you can answer **Yes** to update inside the app: MultiHub downloads `RobloxMultiHub.exe` from the GitHub release, compares its SHA-256 with the release's `.sha256` file, swaps the exe (the old one is kept as `RobloxMultiHub.exe.old` until the next start) and restarts. Nothing is downloaded unless you say Yes. The hash comes from the same release, so it catches a broken download, not a tampered release. Restarting closes every Roblox window.

- **The updater now checks this repository** (`d4vucat/Roblox-MultiHub`) instead of the original project.

- **Scan for Roblox installs.** Settings > Launching > **Scan for installs...** lists the Roblox installs on this PC and lets you pick one. It finds a Roblox that is running right now (wherever it lives), the registered one and its bootstrapper folder, Bloxstrap/Fishstrap copies, Program Files, the Desktop, Downloads and Documents folders, and Roblox-like folders on other drives. **Search all drives...** looks for `RobloxPlayerBeta.exe` everywhere (skips system folders, stops after about a minute, can be cancelled).

- **Roblox location per account.** Edit account has a new **Roblox location** field (with Scan, File and Folder buttons), so an account can start with its own Roblox install. Such an account is always started with Direct, so Roblox may ask it for human verification.

- **Installer in every release.** CI now builds `installer\RobloxMultiHub.iss` and attaches `RobloxMultiHub-Setup.exe` to the release next to `RobloxMultiHub.exe`, each with its SHA-256 file.

## [v1.4.8](https://github.com/d4vucat/Roblox-MultiHub/releases/tag/v1.4.8)

- **Wider window, nothing cut off.** The default window is now 1440 px wide (it was 1300) and the smallest allowed width is 1240 px. The right-hand pane (Launch, Settings, ...) always gets enough room for a whole page, so buttons such as "Search game..." and "Random" are no longer clipped at the edge. A saved smaller window width is raised to the new default once; after that your own size is remembered as before.

- **New: custom Roblox location.** Settings > Launching has a new **Roblox location** option for Roblox installs that are not in the usual place (custom or portable installs, another drive, a bootstrapper's own folder). Choose `RobloxPlayerBeta.exe`, the folder it is in, or a Roblox / `Versions` folder (the newest version inside is used). Leave it empty to keep the automatic detection. A status line shows which Roblox is actually used, and a path that cannot be used falls back to auto-detect with a message instead of failing. The custom location is used by the Direct launch method, the graphics settings and Roblox-update detection; the roblox-player link method still opens whichever Roblox Windows has registered.

- **README rewritten.** It now covers building and installing (including the Inno Setup installer and the GitHub Actions build), the custom Roblox location, where your data lives, and the project layout.

- **Automatic releases.** Pushing a new `VERSION` to `main` now makes GitHub Actions build the exe and publish the GitHub Release by itself, with the exe, its SHA-256 and these notes attached.

## [v1.4.7](https://github.com/Roblox-MultiHub/Roblox-MultiHub/releases/tag/v1.4.7)

- **Lower CPU use while idle.** The GPU usage meter used to keep a background sampler polling Windows' performance counters every few seconds for as long as MultiHub was open — even with no Roblox running — which showed up as steady CPU use when the app was just sitting in the tray. It now runs only while you actually have Roblox clients open and shuts down when the last one closes, so an idle MultiHub drops back to near-zero CPU. No change to the numbers shown while accounts are running.

## [v1.4.6](https://github.com/Roblox-MultiHub/Roblox-MultiHub/releases/tag/v1.4.6)

- **New: control your whole farm from Discord — even from your phone.** The Discord bot is now a full remote-control console, not just screenshots. Type `!status` (who's running), `!launch <name|all>`, `!stop <name|all>`, `!relaunch <name|all>`, `!cap <MB|off>`, `!shot` or `!help` in the channel the bot watches, and MultiHub does it and replies. Unlike other tools' remote control, it drives MultiHub itself (nothing is injected into Roblox) and never exposes your cookies. Use a **private** channel — anyone who can post there can launch/stop your accounts. Settings → Discord bot (remote control).

## [v1.4.5](https://github.com/Roblox-MultiHub/Roblox-MultiHub/releases/tag/v1.4.5)

- **Much better behaviour when Roblox auto-updates.** When Roblox installs an update it closes the old clients and has no window for a while, which used to look like a crash: the watcher relaunched into the half-installed update, launches "failed" after 60s, and the crash breaker gave up. Now MultiHub detects an update in progress and (1) pauses the watcher until it finishes, then brings your accounts back, (2) keeps waiting for a launching client instead of failing at 60s, and (3) holds the next account in a batch until the update is done — so one update no longer takes your whole farm down.
- **New (Beta): set the in-game volume on every launch.** Works like the FPS cap — MultiHub writes Roblox's master volume into its settings file right before each account starts, so every window opens at the volume you pick (0 = muted, great for a wall of alts). Find it under Beta → In-game volume.

## [v1.4.4](https://github.com/Roblox-MultiHub/Roblox-MultiHub/releases/tag/v1.4.4)

- **Fixed per-account private servers with new Roblox share links.** Roblox now hands out new-style share links (`roblox.com/share?code=...&type=Server`) that contain no place ID. A share link saved on an account is now resolved with that account's own login at launch, converted to the classic link and saved, so the account joins its own private server instead of silently falling back to the Launch page's game.
- If an account's share link can't be opened (the account isn't the owner and wasn't invited), that account is now skipped with a clear reason in the log instead of being sent to the wrong game.
- An account's own saved game / private server now always takes priority over the Launch page choice (when "use saved game per account" is on), including when the page is set to Private server or Follow player.
- The account card no longer warns "No Place ID found" for a valid share link.

## [v1.4.3](https://github.com/Roblox-MultiHub/Roblox-MultiHub/releases/tag/v1.4.3)

- Updated the "Buy us a coffee" / donate link to the project's new Buy Me a Coffee page.

## [v1.4.2](https://github.com/Roblox-MultiHub/Roblox-MultiHub/releases/tag/v1.4.2)

- **Run lighter when minimized** — while minimized to the taskbar MultiHub lowers its own process priority, releases unused memory and skips on-screen refreshes. The watcher/auto-relaunch, Discord alerts, live status and screenshots keep running. On by default (Settings → Interface).
- **Account screenshots to Discord** — post a labelled grid of all running account windows:
  - **Every X minutes** (off by default), with a *Send one now* button.
  - **On demand via a Discord bot command** — type `!shot` (or `!screenshot` / `!accounts`) in a channel and the bot replies with the screenshot. Polls the REST API; no "Message Content" intent needed.
- **Privacy fix** — the support bundle now correctly masks the webhook URL (an old check never matched) and the new bot token.

## [v1.4.0](https://github.com/Roblox-MultiHub/Roblox-MultiHub/releases/tag/v1.4.2)

- Merged community features (PR #1 by curv3ball): **Beta tab**, **per-window RAM cap** with an auto-prober that measures the lowest safe cap, **GPU metering**, **live Discord status embed** with a CPU/RAM chart, **one-click support bundle**, layout sorting and a borderless draggable window.
- Clearer messages: the "could not start Roblox" error now hints to install Roblox; the multi-instance chip suggests restarting the PC.
- The support bundle reports the real app version.

## v1.3.8

- Simpler UI: vertical sidebar with Settings/Help pinned at the bottom, collapsible activity log. Fixed the accounts filter/footer clipping and Home card sizing.

## v1.3.7

- Anti-AFK moves the cursor to the window centre before the nudge, then restores it.

## v1.3.6

- Identify the Roblox client by its account tracker id (command line); added launch diagnostics.

## v1.3.5

- Re-attach to a reused background Roblox process, so a relaunch after you close a window manually registers correctly.

## v1.3.4

- Fixed an instance-tracking race (the new Roblox PID is now polled on the UI thread).

## v1.3.3

- Discord Rich Presence, a welcome Home tab, smooth button animations and a wrapping tab bar.

## v1.1.4

- Launch PID detection runs fully off the UI thread — fixes preset/launch stalls.

## v1.1.3

- Update check (notify-only), at startup and on demand.

## v1.1.2

- Presets no longer overwrite your settings. Fixed a launch pump stall, a wheel-scroll trap, the RAM-clean prompt and toolbar overflow.

## [v1.1.0](https://github.com/Roblox-MultiHub/Roblox-MultiHub/releases/tag/v1.1.0)

- First public release line: Discord alerts, Max alts, Monitor, crash breaker, installer, translations (i18n) and a CI build.
