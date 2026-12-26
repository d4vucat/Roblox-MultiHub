using System;
using System.Collections.Generic;

namespace RobloxMultiHub
{
    // One scheduled job. Only plain public fields so the JSON serializer can round-trip it.
    public class ScheduleItem
    {
        public string Id = Guid.NewGuid().ToString("N");
        public bool Enabled = true;
        public string Action = "Preset";     // Preset | Group | All | StopAll
        public string Target = "";           // preset name or group name
        public string Time = "20:00";        // local time, HH:mm
        public int Days = 127;               // bit 0 = Monday ... bit 6 = Sunday; 0 = runs once, on Date
        public string Date = "";             // yyyy-MM-dd for a job that runs once
        public string LastRun = "";          // the occurrence that was already handled (yyyy-MM-dd HH:mm)
        public List<JobStep> Steps = new List<JobStep>();   // more than one step; empty = Action / Target above
        public int EveryMinutes;             // above 0 = repeats at this interval, counted from Anchor
        public string Anchor = "";           // yyyy-MM-dd HH:mm
        public bool StartIfClosed;           // also register a Windows task that opens MultiHub for this job
        public bool WakePc;
        public string CheckedFor = "";       // the run whose logins were already tested
        public string Warning = "";          // what that test found
    }

    public class JobStep
    {
        public string Action = "StopAll";
        public string Target = "";
        public int Minutes = 5;              // for Wait
    }

    // Options added in 1.4.9-beta2. They live in prefs.json and not in settings.json on purpose: an older version
    // rewrites settings.json with only the fields it knows, so going back to it would erase schedules and titles.
    public class Prefs
    {
        public bool IncludePreReleases;
        public string SkippedVersion = "";
        public bool MinimizeToTray;
        public bool CloseToTray;
        public bool TrayNotices = true;
        public bool TrayHintShown;
        public string TitleTemplate = WindowTitles.DefaultTemplate;
        public Dictionary<string, string> AccountTitles = new Dictionary<string, string>();    // account id -> own title
        public List<ScheduleItem> Schedules = new List<ScheduleItem>();
        public int PreflightMinutes = 5;              // test logins this long before a launch job, 0 = off
        public List<string> TaskIds = new List<string>();     // jobs that have a Windows task on this PC

        // A hand-edited or older file may contain nulls.
        public void Normalize()
        {
            if (SkippedVersion == null) SkippedVersion = "";
            if (string.IsNullOrEmpty(TitleTemplate)) TitleTemplate = WindowTitles.DefaultTemplate;
            if (AccountTitles == null) AccountTitles = new Dictionary<string, string>();
            if (Schedules == null) Schedules = new List<ScheduleItem>();
            if (TaskIds == null) TaskIds = new List<string>();
            Schedules.RemoveAll(s => s == null);
            foreach (ScheduleItem s in Schedules)
            {
                if (s.Target == null) s.Target = "";
                if (s.Date == null) s.Date = "";
                if (s.LastRun == null) s.LastRun = "";
                if (s.Steps == null) s.Steps = new List<JobStep>();
                s.Steps.RemoveAll(x => x == null);
                if (s.Anchor == null) s.Anchor = "";
                if (s.CheckedFor == null) s.CheckedFor = "";
                if (s.Warning == null) s.Warning = "";
            }
        }

        public string AccountTitle(string accountId)
        {
            string t;
            return AccountTitles.TryGetValue(accountId, out t) && t != null ? t : "";
        }

        public void SetAccountTitle(string accountId, string title)
        {
            if (string.IsNullOrEmpty(title)) AccountTitles.Remove(accountId);
            else AccountTitles[accountId] = title;
        }
    }
}
