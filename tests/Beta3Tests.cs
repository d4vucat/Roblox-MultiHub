using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace RobloxMultiHub.Tests
{
    // 1.4.9-beta3: signed updates, multi-step schedule, Windows tasks, history.
    static class Beta3Tests
    {
        public static void Run()
        {
            Signing();
            Jobs();
            Tasks();
            Sessions();
            Easing();
        }

        static void Signing()
        {
            T.Section("Signed updates");
            string secret, open;
            UpdateSignature.NewKey(out secret, out open);
            byte[] exe = new byte[120000];
            new Random(5).NextBytes(exe);
            exe[0] = (byte)'M'; exe[1] = (byte)'Z';
            string hash;
            using (SHA256 sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(exe)).Replace("-", "").ToLowerInvariant();
            string sig = UpdateSignature.Sign(secret, "1.5.0", hash);
            T.Check("a signature verifies", UpdateSignature.Verify(open, "1.5.0", hash, sig + "\n"));
            T.Check("not for another version or another file", !UpdateSignature.Verify(open, "1.5.1", hash, sig)
                && !UpdateSignature.Verify(open, "1.5.0", new string('0', 64), sig) && !UpdateSignature.Verify(open, "1.5.0", hash, "junk"));

            string prefix = Updater.AllowedDownloadPrefix, dir = T.NewTempDir("rmh_sig_"), target = Path.Combine(dir, "new.exe");
            using (TinyServer srv = new TinyServer())
            {
                srv.Files["/a/exe"] = exe;
                srv.Files["/a/hash"] = Encoding.ASCII.GetBytes(hash + "  RobloxMultiHub.exe\n");
                srv.Files["/a/sig"] = Encoding.ASCII.GetBytes(sig);
                try
                {
                    Updater.AllowedDownloadPrefix = srv.Prefix;
                    Updater.PublicKey = open;
                    UpdateInfo u = new UpdateInfo();
                    u.Latest = "1.5.0";
                    u.ExeUrl = srv.Prefix + "a/exe";
                    u.HashUrl = srv.Prefix + "a/hash";
                    T.Check("a build with a key will not install an unsigned release", !u.CanSelfUpdate && u.MissingSignature);
                    u.SigUrl = srv.Prefix + "a/sig";
                    string err = Updater.DownloadVerified(u, target, null, null).Result;
                    T.Check("a signed download is accepted", err == null && File.Exists(target), err);
                    File.Delete(target);
                    u.Latest = "1.6.0";         // an old signed exe offered as a newer version
                    err = Updater.DownloadVerified(u, target, null, null).Result;
                    T.Check("an old signed exe under a new version number is refused", err != null && err.Contains("signature") && !File.Exists(target), err);
                }
                finally { Updater.AllowedDownloadPrefix = prefix; Updater.PublicKey = ""; }
            }
            T.DeleteQuietly(dir);
        }

        static JobStep Step(string action, int minutes) { return new JobStep { Action = action, Minutes = minutes }; }

        static void Jobs()
        {
            T.Section("Repeating and multi-step jobs");
            DateTime now = new DateTime(2026, 12, 23, 12, 2, 0);
            ScheduleItem every = new ScheduleItem { Action = "Restart", EveryMinutes = 240, Anchor = "2026-12-23 08:00", Time = "08:00" };
            T.Check("an interval job is due on its grid", Scheduler.DueKey(every, now) == "2026-12-23 12:00");
            T.Check("but not between runs or before the first", Scheduler.DueKey(every, now.AddHours(1)) == null && Scheduler.DueKey(every, now.AddHours(-8)) == null);
            T.Check("next run", Scheduler.NextRun(every, now) == new DateTime(2026, 12, 23, 16, 0, 0));
            every.LastRun = "2026-12-23 12:00";
            T.Check("once per occurrence", Scheduler.DueKey(every, now) == null);
            T.Check("described", Scheduler.When(every) == "every 4 h from 08:00" && Scheduler.What(every) == "Restart open windows", Scheduler.When(every));

            ScheduleItem chain = new ScheduleItem { Action = "Chain" };
            chain.Steps.Add(Step("StopAll", 0));
            chain.Steps.Add(Step("Wait", 2));
            chain.Steps.Add(new JobStep { Action = "Preset", Target = "farm" });
            T.Check("steps are described in order", Scheduler.What(chain) == "Stop all windows, then wait 2 min, then run preset 'farm'", Scheduler.What(chain));
            JobRun run = new JobRun(chain.Steps);
            JobStep first = run.Advance(now, true);
            T.Check("a leading stop-all runs even during a launch", first != null && first.Action == "StopAll");
            T.Check("the wait does not start while busy", run.Advance(now, true) == null);
            T.Check("the wait holds the next step back", run.Advance(now, false) == null && run.Advance(now.AddMinutes(1), false) == null && !run.Finished);
            JobStep last = run.Advance(now.AddMinutes(2), false);
            T.Check("then the last step runs and the job is finished", last != null && last.Action == "Preset" && run.Finished);

            ScheduleItem soon = new ScheduleItem { Action = "All", Time = "12:05" };
            T.Check("logins are tested shortly before", Scheduler.PreflightKey(soon, now, 5) == "2026-12-23 12:05");
            T.Check("not earlier, and not with the check off", Scheduler.PreflightKey(soon, now.AddMinutes(-10), 5) == null && Scheduler.PreflightKey(soon, now, 0) == null);
            soon.CheckedFor = "2026-12-23 12:05";
            T.Check("and only once", Scheduler.PreflightKey(soon, now, 5) == null);

            List<Account> accounts = new List<Account>();
            foreach (string n in new string[] { "a", "b", "c" }) accounts.Add(new Account { Username = n, Group = n == "c" ? "Alt" : "Main" });
            Preset preset = new Preset { Name = "farm" };
            preset.Entries.Add(new PresetEntry { AccountId = accounts[2].Id });
            List<Account> used = Scheduler.AccountsFor(chain, accounts, new List<Preset>(new Preset[] { preset }));
            T.Check("a preset's accounts are the ones tested", used.Count == 1 && used[0] == accounts[2]);
            T.Check("a group job tests that group", Scheduler.AccountsFor(new ScheduleItem { Action = "Group", Target = "main" }, accounts, new List<Preset>()).Count == 2);
        }

        static void Tasks()
        {
            T.Section("Windows Task Scheduler");
            DateTime now = new DateTime(2026, 12, 23, 12, 0, 0);
            ScheduleItem s = new ScheduleItem { Time = "00:03", Days = 1 };      // Mondays, just after midnight
            string xml = WindowsTasks.Xml(s, "C:\\A & B\\RobloxMultiHub.exe", "--scheduled", 7, now);
            T.Check("a lead over midnight starts the day before", xml.Contains("<Sunday />") && !xml.Contains("<Monday />") && xml.Contains("T23:56:00"), xml);
            T.Check("no time limit and normal priority", xml.Contains("<ExecutionTimeLimit>PT0S</ExecutionTimeLimit>") && xml.Contains("<Priority>5</Priority>"));
            T.Check("the path is escaped", xml.Contains("C:\\A &amp; B\\RobloxMultiHub.exe"));
            ScheduleItem every = new ScheduleItem { Time = "08:00", EveryMinutes = 240, Anchor = "2026-12-23 08:00", WakePc = true };
            string repeating = WindowsTasks.Xml(every, "C:\\x.exe", "--scheduled", 7, now);
            T.Check("an interval repeats", repeating.Contains("<Interval>PT240M</Interval>") && repeating.Contains("T07:53:00") && repeating.Contains("<WakeToRun>true</WakeToRun>"));
            ScheduleItem past = new ScheduleItem { Time = "09:00", Days = 0, Date = "2026-12-01" };
            T.Check("a one-time job that is over gets no task", WindowsTasks.Xml(past, "C:\\x.exe", "", 7, now) == null);

            if (Path.DirectorySeparatorChar != '\\') { T.Skip("Windows accepts the task definitions", "not Windows"); return; }
            ScheduleItem once = new ScheduleItem { Time = "23:59", Days = 0, Date = Scheduler.DateText(DateTime.Today.AddDays(30)) };
            foreach (ScheduleItem job in new ScheduleItem[] { s, every, once })
            {
                string name = WindowsTasks.Name("test-" + job.Id);
                string err = WindowsTasks.Register(name, WindowsTasks.Xml(job, "C:\\Windows\\System32\\cmd.exe", "/c exit", 7, DateTime.Now));
                T.Check("Windows accepts the task definition (" + Scheduler.When(job) + ")", err == null, err);
                if (err == null) T.Check("and it can be removed", WindowsTasks.Remove(name) == null);
            }
        }

        static void Easing()
        {
            T.Section("Button colour easing");
            System.Drawing.Color from = System.Drawing.Color.FromArgb(99, 102, 241), to = System.Drawing.Color.FromArgb(32, 34, 40), c = from;
            int steps = 0;
            while (c.ToArgb() != to.ToArgb() && steps < 100) { c = RoundButton.Lerp(c, to, 0.28f); steps++; }
            for (; c.ToArgb() != from.ToArgb() && steps < 200; steps++) c = RoundButton.Lerp(c, from, 0.28f);
            T.Check("a colour reaches its target in both directions, so animations end", c.ToArgb() == from.ToArgb() && steps < 60, steps + " steps");
        }

        static void Sessions()
        {
            T.Section("Session history");
            Account a = new Account { Username = "=cmd", UserId = 5 };
            Instance i = new Instance { Account = a, Pid = 10 };
            List<Instance> running = new List<Instance>();
            running.Add(i);
            SessionTracker t = new SessionTracker();
            DateTime start = new DateTime(2026, 12, 23, 10, 0, 0);
            t.Tick(running, p => true, p => 500L * 1024 * 1024, start);
            T.Check("a running window opens a session", t.Open.Count() == 1);
            i.LeftGame = true;
            List<SessionRecord> ended = t.Tick(running, p => false, p => 0, start.AddMinutes(30));
            T.Check("a window that left the game ends it with the reason", ended.Count == 1 && ended[0].Dropped && ended[0].Ended == "left the game" && ended[0].PeakRam == 500L * 1024 * 1024);
            i.LeftGame = false;
            i.Relaunched = true;
            t.Tick(running, p => true, p => 0, start.AddMinutes(31));
            i.UserClosed = true;
            running.Clear();
            List<SessionRecord> second = t.Tick(running, p => false, p => 0, start.AddMinutes(41));
            T.Check("a relaunch opens a new one; closing it yourself is planned", second.Count == 1 && !second[0].Dropped && second[0].Relaunch);

            ended.AddRange(second);
            List<AccountStats> stats = History.Summarize(ended, start, start.AddHours(1));
            T.Check("totals per account", stats.Count == 1 && stats[0].Uptime == TimeSpan.FromMinutes(40) && stats[0].Unplanned == 1
                && stats[0].Relaunches == 1 && stats[0].Sessions == 2);
            T.Check("only the part inside the period counts", History.Summarize(ended, start.AddMinutes(20), start.AddHours(1))[0].Uptime == TimeSpan.FromMinutes(20));
            int[] days = History.UnplannedPerDay(ended, start.AddDays(1), 7);
            T.Check("unplanned ends per day", days[5] == 1 && days.Sum() == 1);
            string csv = History.Csv(ended, start);
            T.Check("a name cannot become a spreadsheet formula", csv.Contains("'=cmd,"), csv);

            string file = Path.Combine(T.NewTempDir("rmh_hist_"), "history.jsonl");
            History.Append(file, ended[0]);
            File.AppendAllText(file, "{cut off\n");
            History.Append(file, ended[1]);
            List<SessionRecord> loaded = History.Load(file);
            T.Check("the file keeps sessions and survives a broken line", loaded.Count == 2 && loaded[0].Ended == "left the game");
            T.DeleteQuietly(Path.GetDirectoryName(file));
        }
    }
}
