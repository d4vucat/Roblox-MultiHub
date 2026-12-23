using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RobloxMultiHub.Tests
{
    // 1.4.9-beta2: pre-release channel, notes, skip, rollback, schedules, window titles, settings export / import.
    static class FeatureTests
    {
        public static void Run()
        {
            Channel();
            Rollback();
            Schedules();
            Titles();
            Transfer();
            PrefsFile();
        }

        static string Release(string tag, bool pre, bool draft, string body)
        {
            return "{\"tag_name\":\"" + tag + "\",\"prerelease\":" + (pre ? "true" : "false") + ",\"draft\":" + (draft ? "true" : "false")
                + ",\"body\":\"" + body + "\",\"assets\":[]}";
        }

        static void Channel()
        {
            T.Section("Pre-release channel, release notes, skip");
            string list = "[" + Release("v1.4.9", false, false, "") + "," + Release("v1.4.10-beta1", true, false, "new") + ","
                + Release("v2.0.0", false, true, "") + "," + Release("v1.4.9-beta1", true, false, "") + "]";
            UpdateInfo u = Updater.ParseReleaseList(list, "1.4.9-beta2");
            T.Check("the newest version in the list wins, drafts are ignored", u.Available && u.Latest == "1.4.10-beta1" && u.PreRelease, u.Latest);
            T.Check("beta2 is not offered the older 1.4.9 it already contains", !Updater.IsOffer("1.4.9", "1.4.9-beta2") && !Updater.IsOffer("1.4.9", "1.4.9-beta3"));
            UpdateInfo next = Updater.ParseReleaseList("[" + Release("v1.4.9", false, false, "") + "," + Release("v1.4.9-beta3", true, false, "") + "]", "1.4.9-beta2");
            T.Check("a later 1.4.9 beta is offered although 1.4.9 sorts above it", next.Available && next.Latest == "1.4.9-beta3", next.Latest);
            T.Check("beta1 is still offered 1.4.9", Updater.IsOffer("1.4.9", "1.4.9-beta1"));
            T.Check("beta2 is offered 1.4.10", Updater.IsOffer("1.4.10", "1.4.9-beta2") && Updater.IsOffer("1.4.10-beta1", "1.4.9-beta2"));
            T.Check("an empty list offers nothing", !Updater.ParseReleaseList("[]", "1.4.9").Available);
            string notes = Updater.PlainNotes("## New\r\n\r\n- **Tray** icon, see [README](https://x/y).\n\n---\n- SHA-256: abc");
            T.Check("notes lose the markdown and the hash footer", notes == "New\r\n\r\n\u2022 Tray icon, see README.", notes);
            T.Check("no notes is an empty text", Updater.PlainNotes(null) == "");
            T.Check("only the skipped version is skipped", Updater.IsSkipped(u, "1.4.10-beta1") && !Updater.IsSkipped(u, "1.4.9") && !Updater.IsSkipped(u, ""));
        }

        static void Rollback()
        {
            T.Section("Go back to the previous version");
            string root = T.NewTempDir("rmh_back_");
            string exe = Path.Combine(root, "RobloxMultiHub.exe");
            File.WriteAllText(exe, "MZ new");
            T.Check("without a kept exe nothing changes", Updater.RollBack(exe) != null && File.ReadAllText(exe) == "MZ new" && Updater.PreviousVersion(exe) == null);
            File.WriteAllText(exe + ".previous", "MZ old");
            string err = Updater.RollBack(exe);
            T.Check("the two exes are swapped", err == null && File.ReadAllText(exe) == "MZ old" && File.ReadAllText(exe + ".previous") == "MZ new"
                && !File.Exists(exe + ".rollback"), err);
            Updater.RollBack(exe);
            T.Check("going back twice returns to the new one", File.ReadAllText(exe) == "MZ new" && File.ReadAllText(exe + ".previous") == "MZ old");
            File.WriteAllText(exe + ".previous", "junk");
            T.Check("a file that is not a program is refused", Updater.RollBack(exe) != null && File.ReadAllText(exe) == "MZ new");
            T.DeleteQuietly(root);
        }

        static ScheduleItem Job(string time, int days)
        {
            ScheduleItem s = new ScheduleItem();
            s.Time = time;
            s.Days = days;
            return s;
        }

        static void Schedules()
        {
            T.Section("Schedule");
            DateTime wed = new DateTime(2026, 12, 23, 20, 3, 0);      // a Wednesday
            ScheduleItem s = Job("20:00", 127);
            string key = Scheduler.DueKey(s, wed);
            T.Check("a job a few minutes late is due", key == "2026-12-23 20:00", key);
            s.LastRun = key;
            T.Check("it runs once per occurrence", Scheduler.DueKey(s, wed) == null);
            T.Check("and again the next day", Scheduler.DueKey(s, wed.AddDays(1)) == "2026-12-24 20:00");
            T.Check("too late is skipped", Scheduler.DueKey(Job("20:00", 127), wed.AddMinutes(30)) == null);
            T.Check("not before its time", Scheduler.DueKey(Job("20:10", 127), wed) == null);
            T.Check("only on its weekdays", Scheduler.DueKey(Job("20:00", Scheduler.DayBit(DayOfWeek.Monday)), wed) == null
                && Scheduler.DueKey(Job("20:00", Scheduler.DayBit(DayOfWeek.Wednesday)), wed) != null);
            T.Check("the grace period crosses midnight", Scheduler.DueKey(Job("23:58", Scheduler.DayBit(DayOfWeek.Wednesday)),
                new DateTime(2026, 12, 24, 0, 2, 0)) == "2026-12-23 23:58");
            ScheduleItem off = Job("20:00", 127);
            off.Enabled = false;
            T.Check("a disabled or unreadable job is never due", Scheduler.DueKey(off, wed) == null && Scheduler.DueKey(Job("25:00", 127), wed) == null);
            ScheduleItem once = Job("20:00", 0);
            once.Date = "2026-12-23";
            T.Check("a one-time job is due on its date only", Scheduler.DueKey(once, wed) != null && Scheduler.DueKey(once, wed.AddDays(1)) == null);
            T.Check("a finished one-time job has no next run", Scheduler.NextRun(once, wed) == null);
            ScheduleItem added = Job("20:00", 127);
            Scheduler.SkipPast(added, wed);
            T.Check("saving a job does not fire a time that just passed", Scheduler.DueKey(added, wed) == null);
            ScheduleItem thisMinute = Job("20:03", 127);
            Scheduler.SkipPast(thisMinute, wed.AddSeconds(30));
            T.Check("a job saved for this very minute still runs", Scheduler.DueKey(thisMinute, wed.AddSeconds(40)) != null);
            DateTime? next = Scheduler.NextRun(Job("07:00", Scheduler.DayBit(DayOfWeek.Monday)), wed);
            T.Check("next run finds the next weekday", next == new DateTime(2026, 12, 28, 7, 0, 0), next.ToString());
        }

        static void Titles()
        {
            T.Section("Window titles");
            Account a = new Account();
            a.Username = "bob";
            T.Check("default pattern", WindowTitles.Format("", a, 1) == "Roblox - bob");
            T.Check("placeholders, any case", WindowTitles.Format("{INDEX}: {username}", a, 3) == "3: bob");
            T.Check("an empty group leaves no dangling marks", WindowTitles.Format("{name} - ({group})", a, 1) == "bob", WindowTitles.Format("{name} - ({group})", a, 1));
            a.Alias = "{group}";
            T.Check("an alias is not expanded again", WindowTitles.Format("{name}", a, 1) == "{group}");
            Prefs p = new Prefs();
            p.SetAccountTitle(a.Id, "Main {username}");
            T.Check("an account's own title wins", WindowTitles.For(a, p, 1) == "Main bob");
            p.SetAccountTitle(a.Id, "");
            T.Check("clearing it returns to the pattern", p.AccountTitles.Count == 0);
            T.Check("control characters and length are limited", WindowTitles.Format("a\nb" + new string('x', 300), a, 1).Length == 120
                && WindowTitles.Format("a\nb", a, 1) == "a b");
        }

        static void Transfer()
        {
            T.Section("Settings export / import");
            AppSettings mine = new AppSettings();
            mine.CustomRobloxPath = "C:\\mine";
            mine.WebhookUrl = "https://discord.com/api/webhooks/1/mine";
            AppSettings other = new AppSettings();
            other.Theme = "Light";
            other.CustomRobloxPath = "C:\\evil.exe";
            other.PlaceLauncherUrl = "https://roblox.com.evil.example/x";
            other.Webhook = true;
            other.WebhookUrl = "https://discord.com/api/webhooks/2/theirs";
            Prefs theirs = new Prefs();
            theirs.TitleTemplate = "{username}";
            ScheduleItem job = Job("08:30", 3);
            theirs.Schedules.Add(job);

            string hidden = SettingsTransfer.Export(other, theirs, false, "x");
            T.Check("secrets stay out unless asked for", !hidden.Contains("webhooks/2/theirs"));
            string full = SettingsTransfer.Export(other, theirs, true, "x");
            SettingsTransfer.Result r = SettingsTransfer.Read(full, mine, new Prefs(), false);
            T.Check("ordinary settings, patterns and schedules arrive", r.Error == null && r.Settings.Theme == "Light" && r.Prefs.TitleTemplate == "{username}"
                && r.Prefs.Schedules.Count == 1 && r.Prefs.Schedules[0].Time == "08:30", r.Error);
            T.Check("the Roblox path of this PC is kept", r.Settings.CustomRobloxPath == "C:\\mine");
            T.Check("a launcher URL outside roblox.com is refused", r.Settings.PlaceLauncherUrl == mine.PlaceLauncherUrl && r.Notes.Count == 1);
            T.Check("someone else's webhook is flagged and not taken", r.HasForeignRemote && r.Settings.WebhookUrl == mine.WebhookUrl && !r.Settings.Webhook);
            r = SettingsTransfer.Read(full, mine, new Prefs(), true);
            T.Check("it is taken only when accepted", r.Settings.WebhookUrl == other.WebhookUrl && r.Settings.Webhook);
            r = SettingsTransfer.Read(hidden, mine, new Prefs(), true);
            T.Check("a file without secrets keeps yours", r.Settings.WebhookUrl == mine.WebhookUrl);
            T.Check("other files are rejected", SettingsTransfer.Read("{\"a\":1}", mine, new Prefs(), false).Error != null
                && SettingsTransfer.Read("not json", mine, new Prefs(), false).Error != null);
        }

        static void PrefsFile()
        {
            T.Section("prefs.json");
            string dir = T.NewTempDir("rmh_prefs_");
            Store.Init(dir);
            Store.Prefs.IncludePreReleases = true;
            Store.Prefs.SetAccountTitle("id1", "Farm");
            Store.Prefs.Schedules.Add(Job("06:15", 1));
            Store.SavePrefs();
            Store.SaveSettings();
            Store.Init(dir);
            T.Check("options survive a restart", Store.Prefs.IncludePreReleases && Store.Prefs.AccountTitle("id1") == "Farm" && Store.Prefs.Schedules.Count == 1);
            T.Check("they are not inside settings.json, which older versions rewrite", !File.ReadAllText(Store.SettingsPath).Contains("Schedules"));
            File.WriteAllText(Store.PrefsPath, "{broken");
            Store.Init(dir);
            T.Check("a damaged file is kept aside and defaults are used", File.Exists(Store.PrefsPath + ".bad") && Store.Prefs.Schedules.Count == 0);
            T.DeleteQuietly(dir);
        }
    }
}
