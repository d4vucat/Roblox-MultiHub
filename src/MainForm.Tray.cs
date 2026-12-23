using System;
using System.Drawing;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    // The notification area icon, "minimize to tray" and "close to tray".
    public partial class MainForm
    {
        NotifyIcon tray;
        bool exiting;            // the app really has to close: tray Exit, an update or a restart
        CheckBox chkTrayMinimize, chkTrayClose, chkTrayNotices;
        bool restoring;          // showing the window again must not count as "minimized" and hide it at once

        void BuildTray()
        {
            try
            {
                ContextMenuStrip menu = Ui.Menu();
                FillTrayMenu(menu);                            // an empty menu would not open at all
                menu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e) { FillTrayMenu(menu); e.Cancel = false; };
                tray = new NotifyIcon();
                tray.Icon = Icon ?? SystemIcons.Application;
                tray.Text = "Roblox MultiHub";
                tray.ContextMenuStrip = menu;
                tray.DoubleClick += delegate { ShowFromTray(); };
                tray.BalloonTipClicked += delegate { ShowFromTray(); };
                tray.Visible = true;
            }
            catch (Exception ex) { Log.Error("tray", ex); tray = null; }
        }

        void FillTrayMenu(ContextMenuStrip menu)
        {
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkColors());
            menu.BackColor = Theme.Panel;
            menu.Items.Clear();
            menu.Items.Add(Ui.Item("Open MultiHub", delegate { ShowFromTray(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Ui.Item("Launch all accounts", delegate { LaunchJob("All", ""); }));
            menu.Items.Add(Ui.Item("Stop all windows", delegate { StopAll(); }));
            if (Store.Settings.Presets.Count > 0)
            {
                ToolStripMenuItem presets = Ui.Item("Run preset", null);
                foreach (Preset preset in Store.Settings.Presets)
                {
                    string name = preset.Name;
                    presets.DropDownItems.Add(Ui.Item(name.Replace("&", "&&"), delegate { LaunchJob("Preset", name); }));
                }
                menu.Items.Add(presets);
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Ui.Item("Exit", delegate { ExitApp(); }));
        }

        void HideToTray()
        {
            if (tray == null) return;
            Hide();
            if (!Store.Prefs.TrayHintShown)
            {
                Store.Prefs.TrayHintShown = true;
                Store.SavePrefs();
                TrayNotify("Still running", "MultiHub is here in the notification area. Right-click the icon to exit.");
            }
        }

        public void ShowFromTray()
        {
            if (IsDisposed) return;
            restoring = true;
            try
            {
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                Show();
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            }
            finally { restoring = false; }
            Activate();
            UpdateStatusCells();
            if (pendingUpdate != null)
            {
                UpdateInfo u = pendingUpdate;
                pendingUpdate = null;
                BeginInvoke(new Action<UpdateInfo>(OfferUpdate), u);
            }
        }

        void TrayNotify(string title, string text)
        {
            if (tray == null || !Store.Prefs.TrayNotices) return;
            try { tray.ShowBalloonTip(5000, title, text, ToolTipIcon.Info); }
            catch (Exception ex) { Log.Error("tray notice", ex); }
        }

        void ExitApp()
        {
            exiting = true;
            Close();
        }

        void DisposeTray()
        {
            if (tray == null) return;
            tray.Visible = false;          // otherwise a dead icon stays until the mouse moves over it
            tray.Dispose();
            tray = null;
        }

        void BuildTraySettings(PageBuilder p)
        {
            p.Section("Tray");
            chkTrayMinimize = Ui.Chk("Minimize to the tray", Store.Prefs.MinimizeToTray, null);
            p.Opt("Hides the taskbar button when minimized.",
                "The minimize button hides MultiHub from the taskbar. Double-click the tray icon to bring it back. Schedules, the watcher and alerts keep running.",
                chkTrayMinimize);
            chkTrayClose = Ui.Chk("The close button keeps MultiHub running in the tray", Store.Prefs.CloseToTray, null);
            p.Opt("Closing does not stop your accounts.",
                "OFF by default: closing MultiHub also closes every Roblox window. With this ON the close button only hides the window. Use Exit in the tray icon's menu to really quit.",
                chkTrayClose);
            chkTrayNotices = Ui.Chk("Show tray notifications", Store.Prefs.TrayNotices, null);
            p.Opt("Short messages for scheduled jobs and updates.", "Messages shown by the tray icon when a scheduled job runs or an update is found while the window is hidden.", chkTrayNotices);
            EventHandler save = delegate
            {
                Store.Prefs.MinimizeToTray = chkTrayMinimize.Checked;
                Store.Prefs.CloseToTray = chkTrayClose.Checked;
                Store.Prefs.TrayNotices = chkTrayNotices.Checked;
                Store.SavePrefs();
            };
            chkTrayMinimize.CheckedChanged += save;
            chkTrayClose.CheckedChanged += save;
            chkTrayNotices.CheckedChanged += save;
        }
    }
}
