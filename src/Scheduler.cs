using System;
using System.Collections.Generic;
using System.Globalization;

namespace RobloxMultiHub
{
    // When is a scheduled job due? Pure time arithmetic, no UI, so it can be tested with any clock.
    public static class Scheduler
    {
        // A job that could not start on time (app closed, PC asleep, another launch running) is still started
        // up to this many minutes late. Later than that it is skipped.
        public const int GraceMinutes = 10;

        public static readonly string[] Actions = new string[] { "Preset", "Group", "All", "StopAll" };
        public static readonly string[] ActionNames = new string[] { "Run a preset", "Launch a group", "Launch all accounts", "Stop all windows" };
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
            if (s == null || !s.Enabled || !TryParseTime(s.Time, out t)) return null;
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
            if (s == null || !s.Enabled || !TryParseTime(s.Time, out t)) return null;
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
            if (s.Days == 0) return s.Time + " once, " + s.Date;
            if ((s.Days & 127) == 127) return s.Time + " every day";
            if ((s.Days & 127) == 31) return s.Time + " Mon-Fri";
            if ((s.Days & 127) == 96) return s.Time + " weekends";
            List<string> days = new List<string>();
            for (int i = 0; i < 7; i++) if ((s.Days & (1 << i)) != 0) days.Add(DayNames[i]);
            return s.Time + " " + string.Join(" ", days.ToArray());
        }

        public static string What(ScheduleItem s)
        {
            if (s.Action == "Preset") return "Run preset '" + s.Target + "'";
            if (s.Action == "Group") return "Launch group '" + s.Target + "'";
            if (s.Action == "All") return "Launch all accounts";
            if (s.Action == "StopAll") return "Stop all windows";
            return "Unknown action '" + s.Action + "'";
        }
    }
}
