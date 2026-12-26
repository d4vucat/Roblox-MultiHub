using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;

namespace RobloxMultiHub
{
    // Windows Task Scheduler entries that start MultiHub shortly before a job, in case it is closed.
    // MultiHub itself then runs the job; the task only opens the program.
    public static class WindowsTasks
    {
        public static string Name(string jobId) { return "RobloxMultiHub\\job-" + jobId; }

        static string Iso(DateTime t) { return t.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture); }

        // The task definition, or null when the job has no future start.
        public static string Xml(ScheduleItem s, string exe, string arguments, int leadMinutes, DateTime now)
        {
            TimeSpan t;
            if (!Scheduler.TryParseTime(s.Time, out t)) return null;
            string trigger;
            if (s.EveryMinutes > 0)
            {
                DateTime anchor;
                if (!Scheduler.TryParseStamp(s.Anchor, out anchor)) return null;
                trigger = "<TimeTrigger><Repetition><Interval>PT" + s.EveryMinutes + "M</Interval><StopAtDurationEnd>false</StopAtDurationEnd></Repetition>"
                    + "<StartBoundary>" + Iso(anchor.AddMinutes(-leadMinutes)) + "</StartBoundary><Enabled>true</Enabled></TimeTrigger>";
            }
            else if (s.Days == 0)
            {
                DateTime? next = Scheduler.NextRun(s, now);
                if (next == null) return null;
                trigger = "<TimeTrigger><StartBoundary>" + Iso(next.Value.AddMinutes(-leadMinutes)) + "</StartBoundary><Enabled>true</Enabled></TimeTrigger>";
            }
            else
            {
                DateTime job = now.Date + t, start = job.AddMinutes(-leadMinutes);
                int shift = (job.Date - start.Date).Days;          // a lead that crosses midnight starts the day before
                string[] names = new string[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
                StringBuilder days = new StringBuilder();
                for (int i = 0; i < 7; i++)
                    if ((s.Days & (1 << i)) != 0) days.Append('<').Append(names[(i - shift + 7) % 7]).Append(" />");
                trigger = "<CalendarTrigger><StartBoundary>" + Iso(start) + "</StartBoundary><Enabled>true</Enabled><ScheduleByWeek><DaysOfWeek>"
                    + days + "</DaysOfWeek><WeeksInterval>1</WeeksInterval></ScheduleByWeek></CalendarTrigger>";
            }
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n"
                + "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"
                + "<RegistrationInfo><Description>Starts Roblox MultiHub for a scheduled job.</Description></RegistrationInfo>"
                + "<Triggers>" + trigger + "</Triggers>"
                + "<Principals><Principal id=\"Author\"><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>"
                + "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>"
                + "<DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>"
                + "<StartWhenAvailable>false</StartWhenAvailable><WakeToRun>" + (s.WakePc ? "true" : "false") + "</WakeToRun>"
                + "<ExecutionTimeLimit>PT0S</ExecutionTimeLimit>"       // the default would end MultiHub after 72 hours
                + "<Priority>5</Priority></Settings>"                   // the default is below normal, which Roblox would inherit
                + "<Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(exe) + "</Command><Arguments>"
                + SecurityElement.Escape(arguments) + "</Arguments></Exec></Actions></Task>";
        }

        // Both return null on success, otherwise what schtasks said.
        public static string Register(string name, string xml)
        {
            string file = Path.GetTempFileName();
            try
            {
                File.WriteAllText(file, xml, Encoding.Unicode);
                return Schtasks("/Create /TN \"" + name + "\" /XML \"" + file + "\" /F");
            }
            catch (Exception ex) { return ex.Message; }
            finally { try { File.Delete(file); } catch (Exception) { } }
        }

        public static string Remove(string name) { return Schtasks("/Delete /TN \"" + name + "\" /F"); }

        static string Schtasks(string arguments)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguments);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardError = true;
                psi.RedirectStandardOutput = true;
                using (Process p = Process.Start(psi))
                {
                    string error = p.StandardError.ReadToEnd();
                    p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(30000)) { p.Kill(); return "Task Scheduler did not answer."; }
                    return p.ExitCode == 0 ? null : error.Trim();
                }
            }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
