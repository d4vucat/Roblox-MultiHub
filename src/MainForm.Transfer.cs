using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    // Settings export / import and the window titles of running accounts.
    public partial class MainForm
    {
        readonly System.Collections.Generic.HashSet<IntPtr> titled = new System.Collections.Generic.HashSet<IntPtr>();
        const string SettingsFilter = "MultiHub settings (*.json)|*.json|All files (*.*)|*.*";

        void BuildTransferSettings(PageBuilder p)
        {
            p.Section("Export and import settings");
            p.Opt("Move your setup to another PC.",
                "Saves settings, presets, schedules and window title patterns to one file. Accounts, cookies and passwords are never included. Import first keeps a copy of your current settings in the Backups folder.",
                Ui.Btn("Export settings...", 160, delegate { ExportSettings(); }, ""),
                Ui.Btn("Import settings...", 160, delegate { ImportSettings(); }, ""));
        }

        void ExportSettings()
        {
            // a running preset swaps its own settings in for a while: those are not yours
            if (launching) { AddLog("Wait until the launch is finished, then export."); return; }
            bool secrets = false;
            if (Store.Settings.WebhookUrl.Length > 0 || Store.Settings.DiscordBotToken.Length > 0)
            {
                DialogResult r = MessageBox.Show(this, "Include the Discord webhook URL and bot token?\r\n\r\nAnyone who gets the file can use them. NO leaves them out.",
                    "Export settings", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (r == DialogResult.Cancel) return;
                secrets = r == DialogResult.Yes;
            }
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = SettingsFilter;
                d.FileName = "multihub-settings.json";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, SettingsTransfer.Export(Store.Settings, Store.Prefs, secrets, Updater.CurrentVersion()), Encoding.UTF8);
                    AddLog("Settings exported to " + d.FileName);
                }
                catch (Exception ex) { MessageBox.Show(this, "Could not write the file:\r\n" + ex.Message, "Export settings", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        void ImportSettings()
        {
            if (launching) { AddLog("Wait until the launch is finished, then import."); return; }
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = SettingsFilter;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (new FileInfo(d.FileName).Length > 2 * 1024 * 1024) throw new IOException("The file is too large to be a settings file.");
                    string json = File.ReadAllText(d.FileName, Encoding.UTF8);
                    SettingsTransfer.Result r = SettingsTransfer.Read(json, Store.Settings, Store.Prefs, false);
                    if (r.Error != null) { MessageBox.Show(this, r.Error, "Import settings", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (r.HasForeignRemote && MessageBox.Show(this,
                        "This file sends Discord alerts or remote control somewhere else than your current setup.\r\n\r\n"
                        + "Whoever owns that webhook or bot can receive screenshots and control your accounts. Use it only if the file is yours.\r\n\r\nUse the file's Discord setup?",
                        "Import settings", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                        r = SettingsTransfer.Read(json, Store.Settings, Store.Prefs, true);

                    Directory.CreateDirectory(Store.BackupDir);
                    string backup = Path.Combine(Store.BackupDir, "settings_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json");
                    File.WriteAllText(backup, SettingsTransfer.Export(Store.Settings, Store.Prefs, true, Updater.CurrentVersion()), Encoding.UTF8);

                    // applied after this click has finished: the page (and the button) are rebuilt
                    BeginInvoke(new Action(delegate
                    {
                        ApplyImported(r);
                        foreach (string note in r.Notes) AddLog(note);
                        AddLog("Settings imported. Your earlier settings are in " + backup);
                    }));
                }
                catch (Exception ex)
                {
                    Log.Error("ImportSettings", ex);
                    MessageBox.Show(this, "The import failed:\r\n" + ex.Message, "Import settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // Puts the imported settings into effect without a restart, so running Roblox windows stay open.
        void ApplyImported(SettingsTransfer.Result r)
        {
            Store.Settings = r.Settings;
            Store.Prefs = r.Prefs;
            Store.SaveSettings();
            Store.SavePrefs();
            Lang.Load(Store.Settings.Language);
            Theme.Set(Store.Settings.Theme != "Light");
            string code = Store.Settings.Language;
            RightToLeft = (code == "ar" || code == "he") ? RightToLeft.Yes : RightToLeft.No;
            currentPage = "Settings";
            BuildUi();
            FitSplit();
            SyncSettingsControls();
            RegisterHotkeys();
            SetStartup(Store.Settings.StartWithWindows);
            if (!Store.Settings.MultiInstance) MultiInstance.Stop();
            if (!Store.Settings.DiscordRpc) DiscordRpc.Stop();
            DiscordBot.Apply();
            SyncWindowsTasks();
        }

        // Roblox sets its own title again when it joins a game, so this runs on the timer.
        void ApplyWindowTitles()
        {
            if (!Store.Settings.Layout.LabelTitles)
            {
                foreach (IntPtr h in titled) if (Native.IsWindow(h)) WindowLayout.SetTitle(h, "Roblox");
                titled.Clear();
                return;
            }
            if (Launcher.Instances.Count == 0) { titled.Clear(); return; }
            foreach (WinInfo w in WindowLayout.FindRobloxWindows())
            {
                Instance inst = w.HasWindow ? Launcher.FindInstance(w.Pid) : null;
                if (inst == null) continue;
                string wanted = WindowTitles.For(inst.Account, Store.Prefs, Store.Accounts.IndexOf(inst.Account) + 1);
                if (w.Title != wanted) WindowLayout.SetTitle(w.Hwnd, wanted);
                titled.Add(w.Hwnd);
            }
        }
    }
}
