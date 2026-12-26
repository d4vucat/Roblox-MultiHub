using System;
using System.Linq;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    // Update check, release notes, "Skip this version", "Update now" and going back to the previous version.
    public partial class MainForm
    {
        bool updating;
        UpdateInfo pendingUpdate;          // found while the window was hidden in the tray
        CheckBox chkPreReleases;
        RoundButton btnRollBack, btnUnskip;

        void BuildUpdateSettings(PageBuilder p, AppSettings S)
        {
            p.Section("Updates");
            chkCheckUpdates = Ui.Chk("Check for a new version when MultiHub starts", S.CheckUpdates, null);
            p.Opt("Tells you about updates; downloads only if you say so.",
                "When the app starts it asks GitHub for the newest release. If it is newer than yours you see what changed and can choose: Update now, Download page, Skip this version, or Not now. Update now downloads RobloxMultiHub.exe from the release, compares its SHA-256 with the release's .sha256 file, swaps the exe and restarts. The replaced exe is kept so you can go back. Restarting closes every Roblox window. The hash only catches a broken download, not a tampered release.",
                chkCheckUpdates);
            chkPreReleases = Ui.Chk("Also offer pre-releases", Store.Prefs.IncludePreReleases, null);
            p.Opt("Beta versions are offered too.",
                "OFF by default. With this ON the newest release by version number is offered, betas included. Betas are less tested; 'Go back to the previous version' below undoes an update.",
                chkPreReleases);
            chkPreReleases.CheckedChanged += delegate
            {
                Store.Prefs.IncludePreReleases = chkPreReleases.Checked;
                Store.SavePrefs();
            };
            btnUnskip = Ui.Btn("Stop skipping", 130, delegate
            {
                AddLog("v" + Store.Prefs.SkippedVersion + " is no longer skipped.");
                Store.Prefs.SkippedVersion = "";
                Store.SavePrefs();
                RefreshUpdateControls();
            }, "");
            p.Row(Ui.Btn("Check for updates now", 200, delegate { CheckUpdatesNow(); }, ""), btnUnskip);
            btnRollBack = Ui.Btn("Go back to the previous version", 300, delegate { RollBackNow(); }, "");
            p.Opt("Undo an update that misbehaves.",
                "The exe replaced by the last update is kept next to the program as RobloxMultiHub.exe.previous. This button swaps the two and restarts; pressing it again in the other version swaps them back (versions from 1.4.9-beta2 on). If a new version does not even start, run  RobloxMultiHub.exe --rollback  from a command prompt.",
                btnRollBack);
            RefreshUpdateControls();
        }

        void RefreshUpdateControls()
        {
            if (btnRollBack == null) return;
            string previous = Updater.PreviousVersion(Application.ExecutablePath);
            btnRollBack.Enabled = previous != null;
            btnRollBack.Text = previous == null ? "No previous version yet" : "Go back to the previous version (" + previous + ")";
            string skipped = Store.Prefs.SkippedVersion;
            btnUnskip.Enabled = skipped.Length > 0;
            btnUnskip.Text = skipped.Length > 0 ? "Stop skipping v" + skipped : "Nothing skipped";
            btnRollBack.FitText(300);
            btnUnskip.FitText(130);
        }

        // Quiet check at startup: only says something when a newer version exists and you did not skip it.
        async void CheckUpdatesOnStartup()
        {
            try
            {
                UpdateInfo u = await Updater.Check(Store.Prefs.IncludePreReleases);
                if (IsDisposed || !u.Available) return;
                if (Updater.IsSkipped(u, Store.Prefs.SkippedVersion))
                {
                    AddLog("v" + u.Latest + " is available; you chose to skip it.");
                    return;
                }
                if (!Visible)
                {
                    pendingUpdate = u;       // asked when the window is opened again
                    TrayNotify("Update available", "Version " + u.Latest + " is ready. Open MultiHub to see what is new.");
                }
                else OfferUpdate(u);
            }
            catch (Exception ex) { Log.Error("CheckUpdatesOnStartup", ex); }
        }

        // Manual check: always tells you the result, a skipped version included.
        async void CheckUpdatesNow()
        {
            AddLog("Checking GitHub for a new version...");
            UpdateInfo u = await Updater.Check(Store.Prefs.IncludePreReleases);
            if (IsDisposed) return;
            if (!string.IsNullOrEmpty(u.Error))
            {
                MessageBox.Show(this, "Could not check for updates right now:\r\n" + u.Error, "Check for updates", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (u.Available) OfferUpdate(u);
            else
            {
                AddLog("You are up to date (v" + u.Current + ").");
                MessageBox.Show(this, "You already have the latest version (v" + u.Current + ").", "Check for updates", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        void OfferUpdate(UpdateInfo u)
        {
            if (updating) return;
            AddLog("Update available: v" + u.Latest + " (you have v" + u.Current + ").");
            UpdateChoice choice = UpdateDialog.Ask(this, u, Launcher.RobloxPids().Count);
            if (choice == UpdateChoice.Install) UpdateNow(u);
            else if (choice == UpdateChoice.Page) OpenLink(u.Url, "download page");
            else if (choice == UpdateChoice.Skip)
            {
                Store.Prefs.SkippedVersion = u.Latest;
                Store.SavePrefs();
                AddLog("v" + u.Latest + " will not be offered at startup again. A newer one will.");
                RefreshUpdateControls();
            }
        }

        // --datadir has to be passed on to the next copy; portable.txt is found again by itself.
        string RestartArgs()
        {
            return Store.DataMode == "--datadir" ? "--datadir \"" + Store.Dir + "\"" : "";
        }

        // Download -> verify -> swap the exe -> start the new copy -> close this one, with a progress window.
        async void UpdateNow(UpdateInfo u)
        {
            if (updating) return;
            updating = true;
            UpdateProgress pw = null;
            try
            {
                string exe = Application.ExecutablePath;
                string newFile = exe + ".new";
                pw = new UpdateProgress(u.Latest);
                pw.Show(this);
                Enabled = false;
                AddLog("Downloading v" + u.Latest + " from GitHub...");
                UpdateProgress w = pw;
                string err = await Updater.DownloadVerified(u, newFile,
                    delegate(string stage) { w.SetStep(stage); },
                    delegate(long done, long total) { w.SetProgress(done, total); },
                    pw.Cts.Token);
                if (IsDisposed) return;
                if (err == Updater.Cancelled)
                {
                    AddLog("Update cancelled. Nothing was changed.");
                    return;
                }
                if (err == null)
                {
                    pw.LockCancel();
                    pw.SetStep("Installing the new version...");
                    pw.SetDetail("Download verified: its SHA-256 matches the release.");
                    AddLog("Download verified (its SHA-256 matches the release). Installing...");
                    err = Updater.SwapIn(exe, newFile);
                    if (err != null) Updater.Discard(newFile);
                }
                if (err != null)
                {
                    AddLog("Update failed: " + err);
                    pw.Close();
                    Enabled = true;
                    MessageBox.Show(this, "The update was not installed:\r\n\r\n" + err + "\r\n\r\nNothing was changed. You can download the new version by hand from the releases page.",
                        "Update", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                pw.Close();
                Enabled = true;
                AddLog("v" + u.Latest + " is installed. Restarting...");
                RestartApp();
            }
            catch (Exception ex)
            {
                AddLog("Update failed: " + ex.Message);
                Log.Error("UpdateNow", ex);
                if (pw != null) pw.Close();
            }
            finally
            {
                updating = false;
                if (!IsDisposed) Enabled = true;
                if (pw != null) pw.Dispose();
            }
        }

        void RollBackNow()
        {
            string exe = Application.ExecutablePath;
            string previous = Updater.PreviousVersion(exe);
            if (previous == null || updating) { RefreshUpdateControls(); return; }
            string current = Updater.CurrentVersion();
            int running = Launcher.RobloxPids().Count;
            string text = "Switch from " + current + " to " + previous + " and restart MultiHub?\r\n\r\n"
                + "Restarting closes every Roblox window" + (running > 0 ? " (" + running + " running now)" : "") + ". Accounts and settings are kept.";
            if (Updater.IsNewer("1.4.9-beta3", previous) && Store.Prefs.Schedules.Any(x => x.EveryMinutes > 0 || x.Steps.Count > 0))
                text += "\r\n\r\n" + previous + " does not know repeating or multi-step jobs: they will not run there, and saving in it loses their steps.";
            if (Updater.IsNewer("1.4.9-beta2", previous))
                text += "\r\n\r\n" + previous + " does not have schedules, the tray icon or window title patterns, and has no button to come back: to return, download " + current + " from the releases page.";
            if (Store.DataMode == "portable.txt" && Updater.IsNewer("1.4.9-beta1", previous))
                text += "\r\n\r\n" + previous + " does not know portable mode: it would use the data in %AppData%, not your Data folder.";
            if (MessageBox.Show(this, text, "Go back to the previous version", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Store.SaveSettings();
            Store.SaveAccounts();
            string err = Updater.RollBack(exe);
            if (err != null)
            {
                AddLog("Could not go back: " + err);
                MessageBox.Show(this, "Nothing was changed:\r\n\r\n" + err, "Go back to the previous version", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // do not offer the version you just left again the next time you are asked
            if (Updater.IsNewer(current, previous)) Store.Prefs.SkippedVersion = current;
            Store.SavePrefs();
            RestartApp();
        }

        // Starts a new copy of this exe (it waits for this one to finish closing) and closes this one.
        void RestartApp()
        {
            string err = Updater.StartNew(Application.ExecutablePath, RestartArgs());
            if (err != null)
            {
                AddLog("Could not restart: " + err);
                MessageBox.Show(this, "The change was made, but MultiHub could not restart itself:\r\n\r\n" + err + "\r\n\r\nClose MultiHub and open it again.", "Restart", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ExitApp();
        }
    }
}
