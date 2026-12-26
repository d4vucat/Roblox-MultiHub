using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    // The Schedule page and what runs it: multi-step jobs, pre-flight login checks and Windows tasks.
    public partial class MainForm
    {
        ComboBox cbJobAction, cbJobTarget, cbJobRepeat;
        NumericUpDown numStepWait, numJobHours, numPreflight;
        RoundTextBox tbJobTime;
        readonly CheckBox[] chkJobDays = new CheckBox[7];
        CheckBox chkJobOnce, chkStartClosed, chkWakePc;
        DateTimePicker dtJobDate;
        ListView lvJobs, lvSteps;
        List<JobStep> draft = new List<JobStep>();      // steps of the job being edited
        readonly List<JobRun> jobRuns = new List<JobRun>();
        bool refreshingJobs, preflighting;

        void BuildSchedulePage()
        {
            Panel page = NewPage("Schedule");
            PageBuilder p = new PageBuilder(page, PageW);
            p.Title("Schedule", "Start presets or accounts, restart or stop windows, at set times. MultiHub has to be running (the tray counts).");

            p.Section("Steps");
            cbJobAction = Ui.Cmb(190, Scheduler.ActionNames);
            cbJobTarget = Ui.Cmb(190);
            numStepWait = Ui.Num(1, 1440, 5, 60);
            cbJobAction.SelectedIndexChanged += delegate { FillJobTargets(); };
            p.Row(Ui.Fld("Step", 40), cbJobAction, cbJobTarget, numStepWait);
            p.Opt("", "A one-step job needs no list: the step chosen above is used. For several steps, add them one by one in order; "
                + "each waits for the launch before it to finish. 'Wait' pauses for that many minutes.",
                Ui.Btn("Add step", 90, delegate { AddStep(); }, ""),
                Ui.Btn("Remove step", 110, delegate { RemoveStep(); }, ""),
                Ui.Btn("Clear steps", 100, delegate { draft.Clear(); RefreshSteps(); }, ""));
            lvSteps = HistoryList(90, new string[] { "#", "Step" }, new int[] { 40, 300 }, 1);
            p.Add(lvSteps);

            p.Section("When");
            cbJobRepeat = Ui.Cmb(170, new string[] { "At a set time", "Every N hours" });
            tbJobTime = Ui.Txt(80, "20:00");
            numJobHours = Ui.Num(1, 168, 4, 70);
            numJobHours.DecimalPlaces = 1;
            numJobHours.Increment = 0.5m;
            numJobHours.Minimum = 0.5m;
            p.Row(Ui.Fld("Repeat", 60), cbJobRepeat);
            p.Opt("", "Local time on a 24-hour clock, for example 07:30. For 'Every N hours' this is the first run of the day the job is saved; "
                + "it then repeats from there. A job that cannot start on time is still started up to " + Scheduler.GraceMinutes + " minutes late.",
                Ui.Fld("Time", 60), tbJobTime);
            p.Row(Ui.Fld("Every", 60), numJobHours, Ui.Lbl("hours", "muted"));
            Control[] days = new Control[7];
            string[] names = new string[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
            for (int i = 0; i < 7; i++) days[i] = chkJobDays[i] = Ui.Chk(names[i], true, null);
            p.Row(days);
            chkJobOnce = Ui.Chk("Only once, on", false, null);
            dtJobDate = new DateTimePicker();
            dtJobDate.Format = DateTimePickerFormat.Custom;
            dtJobDate.CustomFormat = "yyyy-MM-dd";
            dtJobDate.Width = 120;
            p.Row(chkJobOnce, dtJobDate);
            EventHandler modes = delegate
            {
                bool interval = cbJobRepeat.SelectedIndex == 1;
                numJobHours.Enabled = interval;
                chkJobOnce.Enabled = !interval;
                dtJobDate.Enabled = !interval && chkJobOnce.Checked;
                foreach (CheckBox c in chkJobDays) c.Enabled = !interval && !chkJobOnce.Checked;
            };
            cbJobRepeat.SelectedIndexChanged += modes;
            chkJobOnce.CheckedChanged += modes;
            cbJobRepeat.SelectedIndex = 0;
            modes(null, EventArgs.Empty);
            chkStartClosed = Ui.Chk("Start MultiHub for this job if it is closed", false, null);
            chkWakePc = Ui.Chk("Wake the PC for it", false, null);
            p.Opt("", "Adds an entry in Windows Task Scheduler that opens MultiHub a few minutes before the job. You have to be signed in to Windows. "
                + "With a password on your accounts file MultiHub waits at the password window, so the job cannot run unattended.",
                chkStartClosed, chkWakePc);
            p.Row(Ui.Btn("Add job", 110, delegate { SaveJob(false); }, "primary"),
                  Ui.Btn("Replace selected", 140, delegate { SaveJob(true); }, ""));

            p.Section("Jobs");
            lvJobs = HistoryList(170, new string[] { "When", "What", "Next run" }, new int[] { 110, 200, 100 }, 1);
            lvJobs.MultiSelect = false;
            lvJobs.SelectedIndexChanged += delegate { if (!refreshingJobs) LoadJobIntoEditor(SelectedJob()); };
            p.Add(lvJobs);
            p.Row(Ui.Btn("Run now", 90, delegate { ScheduleItem s = SelectedJob(); if (s != null) RunJob(s); }, ""),
                  Ui.Btn("Enable / disable", 130, delegate { ToggleJob(); }, ""),
                  Ui.Btn("Delete", 80, delegate { DeleteJob(); }, "danger"));
            numPreflight = Ui.Num(0, 60, Math.Max(0, Math.Min(60, Store.Prefs.PreflightMinutes)), 60);
            numPreflight.ValueChanged += delegate
            {
                Store.Prefs.PreflightMinutes = (int)numPreflight.Value;
                Store.SavePrefs();
                SyncWindowsTasks();
            };
            p.Opt("", "Before a job that launches accounts, every one of its saved logins is tested. Dead ones are reported in the activity log, "
                + "the tray, the Jobs list and your Discord webhook. 0 turns the check off.",
                Ui.Fld("Test logins (minutes before)", 180), numPreflight);
            FillJobTargets();
            RefreshSteps();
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
            numStepWait.Enabled = action == "Wait";
            if (cbJobTarget.Items.Count > 0) cbJobTarget.SelectedIndex = Math.Max(0, cbJobTarget.Items.IndexOf(keep));
            cbJobTarget.Invalidate();
        }

        // The step shown in the editor, or null after saying what is missing.
        JobStep ReadStep()
        {
            JobStep step = new JobStep { Action = JobAction(), Minutes = (int)numStepWait.Value };
            if (step.Action != "Preset" && step.Action != "Group") return step;
            step.Target = cbJobTarget.SelectedItem as string ?? "";
            if (step.Target.Length > 0) return step;
            JobProblem(step.Action == "Preset" ? "Save a preset first (Presets page)." : "Give an account a group first (Edit account).");
            return null;
        }

        void AddStep()
        {
            JobStep step = ReadStep();
            if (step == null) return;
            draft.Add(step);
            RefreshSteps();
        }

        void RemoveStep()
        {
            int at = lvSteps.SelectedIndices.Count > 0 ? lvSteps.SelectedIndices[0] : draft.Count - 1;
            if (at >= 0 && at < draft.Count) draft.RemoveAt(at);
            RefreshSteps();
        }

        void RefreshSteps()
        {
            if (lvSteps == null) return;
            lvSteps.Items.Clear();
            for (int i = 0; i < draft.Count; i++) lvSteps.Items.Add(new ListViewItem(new string[] { (i + 1).ToString(), Scheduler.StepText(draft[i]) }));
        }

        ScheduleItem SelectedJob()
        {
            return lvJobs == null || lvJobs.SelectedItems.Count == 0 ? null : lvJobs.SelectedItems[0].Tag as ScheduleItem;
        }

        void LoadJobIntoEditor(ScheduleItem s)
        {
            if (s == null) return;
            List<JobStep> steps = Scheduler.StepsOf(s);
            draft = steps.Count > 1 ? steps.Select(x => new JobStep { Action = x.Action, Target = x.Target, Minutes = x.Minutes }).ToList() : new List<JobStep>();
            RefreshSteps();
            cbJobAction.SelectedIndex = Math.Max(0, Array.IndexOf(Scheduler.Actions, steps[0].Action));
            FillJobTargets();
            int target = cbJobTarget.Items.IndexOf(steps[0].Target);
            if (target >= 0) cbJobTarget.SelectedIndex = target;
            cbJobRepeat.SelectedIndex = s.EveryMinutes > 0 ? 1 : 0;
            if (s.EveryMinutes > 0) numJobHours.Value = Math.Max(numJobHours.Minimum, Math.Min(numJobHours.Maximum, s.EveryMinutes / 60m));
            tbJobTime.Text = s.Time;
            chkJobOnce.Checked = s.EveryMinutes == 0 && s.Days == 0;
            DateTime date;
            if (DateTime.TryParse(s.Date, out date) && date >= dtJobDate.MinDate) dtJobDate.Value = date;
            if (s.Days != 0) for (int i = 0; i < 7; i++) chkJobDays[i].Checked = (s.Days & (1 << i)) != 0;
            chkStartClosed.Checked = s.StartIfClosed;
            chkWakePc.Checked = s.WakePc;
        }

        // Builds the job from the editor, or returns null after saying what is missing.
        ScheduleItem ReadJob()
        {
            ScheduleItem s = new ScheduleItem();
            List<JobStep> steps = draft.ToList();
            if (steps.Count == 0)
            {
                JobStep only = ReadStep();
                if (only == null) return null;
                if (only.Action == "Wait") return JobProblem("A job that only waits does nothing. Add it as a step between two others.");
                steps.Add(only);
            }
            if (steps.All(x => x.Action == "Wait")) return JobProblem("Add at least one step that does something.");
            // beta2 reads only Action/Target and would take an action it does not know as "launch the group named
            // Target": give it a group no account has, so that after a rollback such a job does nothing
            s.Action = steps.Count == 1 ? steps[0].Action : "Chain";
            s.Target = steps.Count == 1 && s.Action != "Restart" ? steps[0].Target : Scheduler.NewerOnly;
            if (steps.Count > 1) s.Steps = steps;

            TimeSpan t;
            if (!Scheduler.TryParseTime(tbJobTime.Text, out t)) return JobProblem("Enter the time as HH:mm, for example 07:30.");
            s.Time = t.Hours.ToString("00") + ":" + t.Minutes.ToString("00");
            if (cbJobRepeat.SelectedIndex == 1)
            {
                s.EveryMinutes = Math.Max(30, (int)(numJobHours.Value * 60));
                s.Anchor = Scheduler.StampText(DateTime.Today + t);
            }
            else if (chkJobOnce.Checked)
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
            s.StartIfClosed = chkStartClosed.Checked;
            s.WakePc = chkStartClosed.Checked && chkWakePc.Checked;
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
            AddLog("Scheduled: " + Scheduler.What(s) + " - " + Scheduler.When(s) + ".");
            if (s.StartIfClosed && Store.AccountsFileIsPasswordProtected())
                AddLog("Note: your accounts file has a password, so a start by Windows stops at the password window.");
            SyncWindowsTasks();
        }

        void ToggleJob()
        {
            ScheduleItem s = SelectedJob();
            if (s == null) return;
            s.Enabled = !s.Enabled;
            if (s.Enabled) Scheduler.SkipPast(s, DateTime.Now);
            Store.SavePrefs();
            RefreshScheduleList();
            SyncWindowsTasks();
        }

        void DeleteJob()
        {
            ScheduleItem s = SelectedJob();
            if (s == null) return;
            Store.Prefs.Schedules.Remove(s);
            Store.SavePrefs();
            RefreshScheduleList();
            SyncWindowsTasks();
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
                string when = !s.Enabled ? "disabled" : next == null ? "done"
                    : next.Value.ToString(next.Value < DateTime.Now.AddDays(6) ? "ddd HH:mm" : "yyyy-MM-dd");
                if (s.Warning.Length > 0) when += " (" + s.Warning + ")";
                ListViewItem it = new ListViewItem(new string[] { Scheduler.When(s), Scheduler.What(s), when });
                it.Tag = s;
                lvJobs.Items.Add(it);
                if (s == keep) it.Selected = true;
            }
            lvJobs.EndUpdate();
            refreshingJobs = false;
        }

        // ---- running jobs ----
        void SchedulerTick()
        {
            DateTime now = DateTime.Now;
            foreach (ScheduleItem s in Store.Prefs.Schedules.ToArray())
            {
                string key = Scheduler.DueKey(s, now);
                if (key == null || updating) continue;
                s.LastRun = key;
                if (s.EveryMinutes == 0 && s.Days == 0) s.Enabled = false;
                Store.SavePrefs();
                RefreshScheduleList();
                RunJob(s);
            }
            PreflightTick(now);
        }

        void RunJob(ScheduleItem s)
        {
            AddLog("Schedule: " + Scheduler.What(s) + ".");
            TrayNotify("Scheduled job", Scheduler.What(s));
            jobRuns.Add(new JobRun(Scheduler.StepsOf(s)));
            AdvanceJobs();
        }

        void AdvanceJobs()
        {
            foreach (JobRun run in jobRuns.ToArray())
            {
                JobStep step = run.Advance(DateTime.Now, launching || updating);
                if (run.Finished) jobRuns.Remove(run);
                if (step == null) continue;
                if (step.Action == "StopAll") { StopLaunch(); CloseStartedWindows(); }
                else if (step.Action == "Restart") RestartWindows();
                else LaunchJob(step.Action, step.Target);
            }
        }

        // Stop buttons also end the remaining steps of running jobs.
        void CancelJobs()
        {
            if (jobRuns.Count == 0) return;
            jobRuns.Clear();
            AddLog("The remaining steps of the scheduled job are cancelled.");
        }

        // Closes the windows this app started and launches the same accounts into the same games again.
        async void RestartWindows()
        {
            if (launching) return;
            List<KeyValuePair<Account, LaunchSpec>> open = Launcher.Instances
                .Where(i => !i.UserClosed && i.Spec != null && Launcher.IsAlive(i.Pid))
                .Select(i => new KeyValuePair<Account, LaunchSpec>(i.Account, i.Spec.Copy())).ToList();
            if (open.Count == 0) { AddLog("Restart: no windows are open."); return; }
            SetLaunching(true);
            launchCts = new CancellationTokenSource();
            CancellationToken ct = launchCts.Token;
            try
            {
                CloseStartedWindows();
                await Task.Delay(3000, ct);
                int delay = Math.Max(0, Store.Settings.LaunchDelaySec);
                for (int n = 0; n < open.Count && !ct.IsCancellationRequested; n++)
                {
                    if (n > 0 && delay > 0) await Task.Delay(delay * 1000, ct);
                    Account account = open[n].Key;
                    await Launcher.LaunchAsync(account, open[n].Value, AddLog);
                    Instance fresh = Launcher.Instances.LastOrDefault(i => i.Account == account);
                    if (fresh != null) fresh.Relaunched = true;
                    UpdateStatusCells();
                }
            }
            catch (OperationCanceledException) { AddLog("Restart cancelled."); }
            catch (Exception ex) { Log.Error("RestartWindows", ex); AddLog("Restart failed: " + ex.Message); }
            finally { SetLaunching(false); }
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
                .Where(a => (action == "All" || (action == "Group" && string.Equals(a.Group, target, StringComparison.OrdinalIgnoreCase))) && !runningIds.Contains(a.Id))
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

        // ---- pre-flight ----
        void PreflightTick(DateTime now)
        {
            if (preflighting) return;
            foreach (ScheduleItem s in Store.Prefs.Schedules.ToArray())
            {
                string key = Scheduler.PreflightKey(s, now, Store.Prefs.PreflightMinutes);
                if (key == null) continue;
                s.CheckedFor = key;
                s.Warning = "";
                Store.SavePrefs();
                List<Account> accounts = Scheduler.AccountsFor(s, Store.Accounts, Store.Settings.Presets);
                if (accounts.Count == 0) continue;
                Preflight(s, accounts);
                return;                        // one job at a time, so Roblox is not flooded with checks
            }
        }

        async void Preflight(ScheduleItem s, List<Account> accounts)
        {
            preflighting = true;
            try
            {
                List<string> dead = new List<string>();
                int unreachable = 0;
                foreach (Account a in accounts)
                {
                    if (string.IsNullOrEmpty(a.Cookie)) { dead.Add(AppState.Name(a) + " (no login saved)"); continue; }
                    UserInfo u = await Api.Authenticated(a.Cookie);
                    if (!u.Valid && u.Error.Contains("429"))
                    {
                        await Task.Delay(8000);
                        u = await Api.Authenticated(a.Cookie);
                    }
                    LiveInfo live = AppState.Live(a);
                    if (u.Valid) { live.CookieBad = live.Locked = false; unreachable = 0; }
                    else if (u.Locked) { live.Locked = true; dead.Add(AppState.Name(a) + " (locked)"); }
                    else if (u.Error.StartsWith("Cookie expired")) { live.CookieBad = true; dead.Add(AppState.Name(a) + " (signed out)"); }
                    else if (++unreachable >= 3) { AddLog("Login check stopped: Roblox could not be reached."); break; }
                    await Task.Delay(350);
                }
                if (IsDisposed) return;
                if (dead.Count == 0) AddLog("Login check before '" + Scheduler.What(s) + "' is done: no dead logins found.");
                else
                {
                    s.Warning = dead.Count == 1 ? "1 dead login" : dead.Count + " dead logins";
                    string text = Scheduler.What(s) + " (" + Scheduler.When(s) + "): " + string.Join(", ", dead.ToArray());
                    AddLog("Problem before a scheduled job - " + text);
                    TrayNotify("Scheduled job at risk", text);
                    Webhook.Send("Scheduled job at risk", text, Webhook.Yellow);
                    RefreshAccountList();
                }
                Store.SavePrefs();
                RefreshScheduleList();
            }
            catch (Exception ex) { Log.Error("Preflight", ex); }
            finally { preflighting = false; }
        }

        // ---- Windows Task Scheduler ----
        bool syncingTasks, syncAgain;

        async void SyncWindowsTasks()
        {
            if (syncingTasks) { syncAgain = true; return; }
            syncingTasks = true;
            try
            {
                do
                {
                    syncAgain = false;
                    string args = "--scheduled" + (Store.DataMode == "--datadir" ? " --datadir \"" + Store.Dir + "\"" : "");
                    Dictionary<string, string> wanted = new Dictionary<string, string>();
                    foreach (ScheduleItem s in Store.Prefs.Schedules.Where(x => x.Enabled && x.StartIfClosed))
                    {
                        string xml = WindowsTasks.Xml(s, Application.ExecutablePath, args, Store.Prefs.PreflightMinutes + 2, DateTime.Now);
                        if (xml != null) wanted[s.Id] = xml;
                    }
                    List<string> stale = Store.Prefs.TaskIds.Where(id => !wanted.ContainsKey(id)).ToList();
                    if (wanted.Count == 0 && stale.Count == 0) break;
                    List<string> problems = new List<string>();
                    List<string> registered = new List<string>();
                    List<string> known = Store.Prefs.TaskIds.ToList();
                    await Task.Run(delegate
                    {
                        foreach (string id in stale) WindowsTasks.Remove(WindowsTasks.Name(id));      // already gone is fine
                        foreach (KeyValuePair<string, string> w in wanted)
                        {
                            string err = WindowsTasks.Register(WindowsTasks.Name(w.Key), w.Value);
                            if (err == null) registered.Add(w.Key);
                            else
                            {
                                problems.Add(err);
                                if (known.Contains(w.Key)) registered.Add(w.Key);      // the old task is still there
                            }
                        }
                    });
                    Store.Prefs.TaskIds = registered;
                    Store.SavePrefs();
                    if (problems.Count > 0 && !IsDisposed) AddLog("Windows Task Scheduler refused a task: " + problems[0]);
                }
                while (syncAgain);
            }
            catch (Exception ex) { Log.Error("SyncWindowsTasks", ex); }
            finally { syncingTasks = false; }
        }
    }
}
