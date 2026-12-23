using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    // The Schedule page and the timer side of it: presets, groups or "stop all" at set times.
    public partial class MainForm
    {
        ComboBox cbJobAction, cbJobTarget;
        RoundTextBox tbJobTime;
        readonly CheckBox[] chkJobDays = new CheckBox[7];
        CheckBox chkJobOnce;
        DateTimePicker dtJobDate;
        ListView lvJobs;
        bool refreshingJobs;       // rebuilding the list must not overwrite what is being typed in the editor

        void BuildSchedulePage()
        {
            Panel page = NewPage("Schedule");
            PageBuilder p = new PageBuilder(page, PageW);
            p.Title("Schedule", "Start presets or accounts, or stop everything, at set times. MultiHub has to be running (the tray counts).");

            p.Section("Job");
            cbJobAction = Ui.Cmb(200, Scheduler.ActionNames);
            cbJobTarget = Ui.Cmb(220);
            cbJobAction.SelectedIndexChanged += delegate { FillJobTargets(); };
            p.Row(Ui.Fld("Action", 60), cbJobAction, cbJobTarget);
            tbJobTime = Ui.Txt(80, "20:00");
            p.Opt("", "Local time on a 24-hour clock, for example 07:30 or 22:00. A job that cannot start on time is still started up to "
                + Scheduler.GraceMinutes + " minutes late, then skipped.", Ui.Fld("Time", 60), tbJobTime);
            Control[] days = new Control[7];
            string[] names = new string[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
            for (int i = 0; i < 7; i++) days[i] = chkJobDays[i] = Ui.Chk(names[i], true, null);
            p.Row(days);
            chkJobOnce = Ui.Chk("Only once, on", false, null);
            dtJobDate = new DateTimePicker();
            dtJobDate.Format = DateTimePickerFormat.Custom;
            dtJobDate.CustomFormat = "yyyy-MM-dd";
            dtJobDate.Width = 120;
            dtJobDate.Enabled = false;
            chkJobOnce.CheckedChanged += delegate
            {
                dtJobDate.Enabled = chkJobOnce.Checked;
                foreach (CheckBox c in chkJobDays) c.Enabled = !chkJobOnce.Checked;
            };
            p.Row(chkJobOnce, dtJobDate);
            p.Row(Ui.Btn("Add job", 110, delegate { SaveJob(false); }, "primary"),
                  Ui.Btn("Replace selected", 140, delegate { SaveJob(true); }, ""));

            p.Section("Jobs");
            lvJobs = new BufferedListView();
            lvJobs.Size = new Size(PageW - PageBuilder.PadX * 2, 210);
            lvJobs.Columns.Add("When", 130);
            lvJobs.Columns.Add("What", 150);
            lvJobs.Columns.Add("Next run", 110);
            lvJobs.MultiSelect = false;
            ListStyle.Attach(lvJobs);
            lvJobs.SelectedIndexChanged += delegate { if (!refreshingJobs) LoadJobIntoEditor(SelectedJob()); };
            p.Add(lvJobs);
            p.Row(Ui.Btn("Run now", 90, delegate { ScheduleItem s = SelectedJob(); if (s != null) RunJob(s); }, ""),
                  Ui.Btn("Enable / disable", 130, delegate { ToggleJob(); }, ""),
                  Ui.Btn("Delete", 80, delegate { DeleteJob(); }, "danger"));
            FillJobTargets();
            RefreshScheduleList();
        }

        string JobAction() { return Scheduler.Actions[Math.Max(0, cbJobAction.SelectedIndex)]; }

        void FillJobTargets()
        {
            if (cbJobTarget == null) return;
            string action = JobAction();
            string keep = cbJobTarget.SelectedItem as string;
            cbJobTarget.Items.Clear();
            if (action == "Preset") foreach (Preset pr in Store.Settings.Presets) cbJobTarget.Items.Add(pr.Name);
            else if (action == "Group") foreach (string g in Store.AllGroups()) cbJobTarget.Items.Add(g);
            cbJobTarget.Enabled = cbJobTarget.Items.Count > 0;
            if (cbJobTarget.Items.Count > 0) cbJobTarget.SelectedIndex = Math.Max(0, cbJobTarget.Items.IndexOf(keep));
            cbJobTarget.Invalidate();
        }

        ScheduleItem SelectedJob()
        {
            return lvJobs == null || lvJobs.SelectedItems.Count == 0 ? null : lvJobs.SelectedItems[0].Tag as ScheduleItem;
        }

        void LoadJobIntoEditor(ScheduleItem s)
        {
            if (s == null) return;
            cbJobAction.SelectedIndex = Math.Max(0, Array.IndexOf(Scheduler.Actions, s.Action));
            FillJobTargets();
            int target = cbJobTarget.Items.IndexOf(s.Target);
            if (target >= 0) cbJobTarget.SelectedIndex = target;
            tbJobTime.Text = s.Time;
            chkJobOnce.Checked = s.Days == 0;
            DateTime date;
            if (DateTime.TryParse(s.Date, out date) && date >= dtJobDate.MinDate) dtJobDate.Value = date;
            if (s.Days != 0) for (int i = 0; i < 7; i++) chkJobDays[i].Checked = (s.Days & (1 << i)) != 0;
        }

        // Builds the job from the editor, or returns null after saying what is missing.
        ScheduleItem ReadJob()
        {
            ScheduleItem s = new ScheduleItem();
            s.Action = JobAction();
            if (s.Action == "Preset" || s.Action == "Group")
            {
                s.Target = cbJobTarget.SelectedItem as string ?? "";
                if (s.Target.Length == 0) return JobProblem(s.Action == "Preset" ? "Save a preset first (Presets page)." : "Give an account a group first (Edit account).");
            }
            TimeSpan t;
            if (!Scheduler.TryParseTime(tbJobTime.Text, out t)) return JobProblem("Enter the time as HH:mm, for example 07:30.");
            s.Time = t.Hours.ToString("00") + ":" + t.Minutes.ToString("00");
            if (chkJobOnce.Checked)
            {
                s.Days = 0;
                s.Date = Scheduler.DateText(dtJobDate.Value);
                if (Scheduler.NextRun(s, DateTime.Now) == null) return JobProblem("That date and time are already over.");
            }
            else
            {
                s.Days = 0;
                for (int i = 0; i < 7; i++) if (chkJobDays[i].Checked) s.Days |= 1 << i;
                if (s.Days == 0) return JobProblem("Tick at least one day.");
            }
            Scheduler.SkipPast(s, DateTime.Now);
            return s;
        }

        ScheduleItem JobProblem(string text)
        {
            MessageBox.Show(this, text, "Schedule", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }

        void SaveJob(bool replace)
        {
            ScheduleItem old = replace ? SelectedJob() : null;
            if (replace && old == null) { JobProblem("Select the job to replace first."); return; }
            ScheduleItem s = ReadJob();
            if (s == null) return;
            if (old != null)
            {
                s.Id = old.Id;
                Store.Prefs.Schedules[Store.Prefs.Schedules.IndexOf(old)] = s;
            }
            else Store.Prefs.Schedules.Add(s);
            Store.SavePrefs();
            RefreshScheduleList();
            AddLog("Scheduled: " + Scheduler.What(s) + " at " + Scheduler.When(s) + ".");
        }

        void ToggleJob()
        {
            ScheduleItem s = SelectedJob();
            if (s == null) return;
            s.Enabled = !s.Enabled;
            if (s.Enabled) Scheduler.SkipPast(s, DateTime.Now);
            Store.SavePrefs();
            RefreshScheduleList();
        }

        void DeleteJob()
        {
            ScheduleItem s = SelectedJob();
            if (s == null) return;
            Store.Prefs.Schedules.Remove(s);
            Store.SavePrefs();
            RefreshScheduleList();
        }

        void RefreshScheduleList()
        {
            if (lvJobs == null || lvJobs.IsDisposed) return;
            ScheduleItem keep = SelectedJob();
            refreshingJobs = true;
            lvJobs.BeginUpdate();
            lvJobs.Items.Clear();
            foreach (ScheduleItem s in Store.Prefs.Schedules)
            {
                DateTime? next = Scheduler.NextRun(s, DateTime.Now);
                string when = !s.Enabled ? "disabled" : next == null ? "done" : next.Value.ToString(next.Value < DateTime.Now.AddDays(6) ? "ddd HH:mm" : "yyyy-MM-dd");
                ListViewItem it = new ListViewItem(new string[] { Scheduler.When(s), Scheduler.What(s), when });
                it.Tag = s;
                lvJobs.Items.Add(it);
                if (s == keep) it.Selected = true;
            }
            lvJobs.EndUpdate();
            refreshingJobs = false;
        }

        // Called from the main timer. A job waits (within its grace period) while another launch or an update runs.
        void SchedulerTick()
        {
            DateTime now = DateTime.Now;
            foreach (ScheduleItem s in Store.Prefs.Schedules.ToArray())
            {
                string key = Scheduler.DueKey(s, now);
                if (key == null || updating || (launching && s.Action != "StopAll")) continue;
                s.LastRun = key;
                if (s.Days == 0) s.Enabled = false;
                Store.SavePrefs();
                RefreshScheduleList();
                RunJob(s);
            }
        }

        void RunJob(ScheduleItem s)
        {
            AddLog("Schedule: " + Scheduler.What(s) + ".");
            TrayNotify("Scheduled job", Scheduler.What(s));
            if (s.Action == "StopAll") StopAll();
            else LaunchJob(s.Action, s.Target);
        }

        // Launching without questions, for the scheduler and the tray menu.
        void LaunchJob(string action, string target)
        {
            if (launching) { AddLog("A launch is already running. Press Stop to cancel it."); return; }
            if (action == "Preset")
            {
                Preset preset = FindPreset(target);
                if (preset == null) AddLog("The preset '" + target + "' no longer exists.");
                else RunPreset(preset);
                return;
            }
            RebuildRunningIds();
            List<Account> accounts = Store.Accounts
                .Where(a => (action == "All" || string.Equals(a.Group, target, StringComparison.OrdinalIgnoreCase)) && !runningIds.Contains(a.Id))
                .ToList();
            if (accounts.Count == 0) { AddLog("Nothing to launch: no matching account that is not already running."); return; }
            if (accounts.Count + runningIds.Count > 1 && !Store.Settings.MultiInstance)
            {
                Store.Settings.MultiInstance = true;
                Store.SaveSettings();
                SyncSettingsControls();
                AddLog("Multi-instance turned ON to run several accounts.");
            }
            StartLaunch(accounts);
        }
    }
}
