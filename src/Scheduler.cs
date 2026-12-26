using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RobloxMultiHub
{
    // When is a scheduled job due? Pure time arithmetic, no UI, so it can be tested with any clock.
    public static class Scheduler
    {
        // A job that could not start on time (app closed, PC asleep, another launch running) is still started
        // up to this many minutes late. Later than that it is skipped.
        public const int GraceMinutes = 10;
        public const string NewerOnly = "(needs 1.4.9-beta3)";      // see where a job is saved

        public static readonly string[] Actions = new string[] { "Preset", "Group", "All", "StopAll", "Restart", "Wait" };
        public static readonly string[] ActionNames = new string[] { "Run a preset", "Launch a group", "Launch all accounts", "Stop all windows",
            "Restart open windows", "Wait (minutes)" };
        static readonly string[] DayNames = new string[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static bool TryParseTime(string text, out TimeSpan time)
        {
            DateTime d;
            bool ok = DateTime.TryParseExact((text ?? "").Trim(), new string[] { "H:mm", "HH:mm" }, Inv, DateTimeStyles.None, out d);
            time = ok ? d.TimeOfDay : TimeSpan.Zero;
            return ok;
        }

        public static int DayBit(DayOfWeek day) { return 1 << (((int)day + 6) % 7); }

        public static string DateText(DateTime d) { return d.ToString("yyyy-MM-dd", Inv); }

        static string Key(DateTime at) { return at.ToString("yyyy-MM-dd HH:mm", Inv); }

        static bool RunsOn(ScheduleItem s, DateTime day)
        {
            if (s.Days == 0) return s.Date == DateText(day);
            return (s.Days & DayBit(day.DayOfWeek)) != 0;
        }

        // The occurrence that is due now and has not been handled yet, or null.
        public static string DueKey(ScheduleItem s, DateTime now)
        {
            TimeSpan t;
            if (s == null || !s.Enabled) return null;
            if (s.EveryMinutes > 0)
            {
                DateTime anchor;
                if (!TryParseStamp(s.Anchor, out anchor) || now < anchor) return null;
                DateTime at = anchor.AddMinutes(Math.Floor((now - anchor).TotalMinutes / s.EveryMinutes) * s.EveryMinutes);
                return (now - at).TotalMinutes > GraceMinutes || Key(at) == s.LastRun ? null : Key(at);
            }
            if (!TryParseTime(s.Time, out t)) return null;
            for (int back = 0; back <= 1; back++)       // yesterday covers a grace period that crosses midnight
            {
                DateTime at = now.Date.AddDays(-back) + t;
                if (at > now || (now - at).TotalMinutes > GraceMinutes || !RunsOn(s, at.Date)) continue;
                string key = Key(at);
                return key == s.LastRun ? null : key;
            }
            return null;
        }

        // Called after a job is added or changed: a time that passed minutes ago must not fire the moment you save it.
        public static void SkipPast(ScheduleItem s, DateTime now)
        {
            DateTime minute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
            string key = DueKey(s, now);
            if (key != null && key != Key(minute)) s.LastRun = key;
        }

        public static DateTime? NextRun(ScheduleItem s, DateTime now)
        {
            TimeSpan t;
            if (s == null || !s.Enabled) return null;
            if (s.EveryMinutes > 0)
            {
                DateTime anchor;
                if (!TryParseStamp(s.Anchor, out anchor)) return null;
                return now < anchor ? anchor : anchor.AddMinutes((Math.Floor((now - anchor).TotalMinutes / s.EveryMinutes) + 1) * s.EveryMinutes);
            }
            if (!TryParseTime(s.Time, out t)) return null;
            if (s.Days == 0)
            {
                DateTime date;
                if (!DateTime.TryParseExact(s.Date, "yyyy-MM-dd", Inv, DateTimeStyles.None, out date)) return null;
                DateTime once = date + t;
                return once > now ? (DateTime?)once : null;
            }
            for (int i = 0; i <= 7; i++)
            {
                DateTime at = now.Date.AddDays(i) + t;
                if (at > now && RunsOn(s, at.Date)) return at;
            }
            return null;
        }

        public static string When(ScheduleItem s)
        {
            if (s.EveryMinutes > 0) return "every " + (s.EveryMinutes / 60.0).ToString("0.#", Inv) + " h from " + s.Time;
            if (s.Days == 0) return s.Time + " once, " + s.Date;
            if ((s.Days & 127) == 127) return s.Time + " every day";
            if ((s.Days & 127) == 31) return s.Time + " Mon-Fri";
            if ((s.Days & 127) == 96) return s.Time + " weekends";
            List<string> days = new List<string>();
            for (int i = 0; i < 7; i++) if ((s.Days & (1 << i)) != 0) days.Add(DayNames[i]);
            return s.Time + " " + string.Join(" ", days.ToArray());
        }

        public static bool TryParseStamp(string text, out DateTime at)
        {
            return DateTime.TryParseExact(text ?? "", "yyyy-MM-dd HH:mm", Inv, DateTimeStyles.None, out at);
        }

        public static string StampText(DateTime at) { return Key(at); }

        // A job saved by beta2 (or a one-step job) has no step list: its action is the step.
        public static List<JobStep> StepsOf(ScheduleItem s)
        {
            if (s.Steps != null && s.Steps.Count > 0) return s.Steps;
            List<JobStep> one = new List<JobStep>();
            one.Add(new JobStep { Action = s.Action, Target = s.Target });
            return one;
        }

        public static string StepText(JobStep s)
        {
            if (s.Action == "Preset") return "run preset '" + s.Target + "'";
            if (s.Action == "Group") return "launch group '" + s.Target + "'";
            if (s.Action == "All") return "launch all accounts";
            if (s.Action == "StopAll") return "stop all windows";
            if (s.Action == "Restart") return "restart open windows";
            if (s.Action == "Wait") return "wait " + s.Minutes + " min";
            return "unknown action '" + s.Action + "'";
        }

        public static string What(ScheduleItem s)
        {
            string text = string.Join(", then ", StepsOf(s).Select(x => StepText(x)).ToArray());
            return text.Length == 0 ? "" : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        // The accounts a job is going to launch (restart and stop need no login check beforehand).
        public static List<Account> AccountsFor(ScheduleItem s, IList<Account> all, IList<Preset> presets)
        {
            List<Account> result = new List<Account>();
            foreach (JobStep step in StepsOf(s))
            {
                IEnumerable<Account> add = Enumerable.Empty<Account>();
                if (step.Action == "All") add = all;
                else if (step.Action == "Group") add = all.Where(a => string.Equals(a.Group, step.Target, StringComparison.OrdinalIgnoreCase));
                else if (step.Action == "Preset")
                {
                    Preset preset = presets.FirstOrDefault(p => string.Equals(p.Name, step.Target, StringComparison.OrdinalIgnoreCase));
                    if (preset != null) add = all.Where(a => preset.Entries.Any(e => e.AccountId == a.Id));
                }
                foreach (Account a in add) if (!result.Contains(a)) result.Add(a);
            }
            return result;
        }

        // The key of an upcoming run whose logins should be tested now, or null.
        public static string PreflightKey(ScheduleItem s, DateTime now, int leadMinutes)
        {
            if (leadMinutes <= 0) return null;
            DateTime? next = NextRun(s, now);
            if (next == null || (next.Value - now).TotalMinutes > leadMinutes) return null;
            string key = Key(next.Value);
            return key == s.CheckedFor ? null : key;
        }
    }

    // A job being carried out: one step at a time, and never while an earlier launch is still busy.
    public class JobRun
    {
        public readonly List<JobStep> Steps;
        int next;
        DateTime notBefore;

        public JobRun(IEnumerable<JobStep> steps) { Steps = steps.ToList(); }

        public bool Finished { get { return next >= Steps.Count; } }

        // The step to carry out now, or null when there is nothing to do yet.
        public JobStep Advance(DateTime now, bool busy)
        {
            while (next < Steps.Count)
            {
                JobStep step = Steps[next];
                if (now < notBefore) return null;
                // a job that starts with "stop all" stops a running launch too; everything else waits for it
                if (busy && !(next == 0 && step.Action == "StopAll")) return null;
                next++;
                if (step.Action == "Wait") { notBefore = now.AddMinutes(Math.Max(0, step.Minutes)); continue; }
                return step;
            }
            return null;
        }
    }
}
