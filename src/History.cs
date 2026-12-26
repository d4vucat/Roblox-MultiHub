using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace RobloxMultiHub
{
    // One stretch of an account's window being open.
    public class SessionRecord
    {
        public string AccountId = "";
        public string Name = "";
        public long PlaceId;
        public string Start = "";     // local time, yyyy-MM-dd HH:mm:ss
        public string End = "";       // empty while it is still going
        public string Ended = "";     // why it ended
        public bool Dropped;          // ended without being asked to
        public bool Relaunch;         // started by the watcher or a scheduled restart
        public long PeakRam;          // bytes
    }

    public class AccountStats
    {
        public string Name = "";
        public int Sessions, Unplanned, Relaunches;
        public TimeSpan Uptime;
        public long PeakRam;
    }

    // history.jsonl in the data folder: one session per line.
    public static class History
    {
        const int Keep = 5000;
        const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

        public static string Stamp(DateTime t) { return t.ToString(TimeFormat, CultureInfo.InvariantCulture); }

        public static bool TryTime(string text, out DateTime t)
        {
            return DateTime.TryParseExact(text ?? "", TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out t);
        }

        public static void Append(string path, SessionRecord r)
        {
            try { File.AppendAllText(path, Json.To(r) + "\n", new UTF8Encoding(false)); }
            catch (Exception ex) { Log.Error("History.Append", ex); }
        }

        public static List<SessionRecord> Load(string path)
        {
            List<SessionRecord> list = new List<SessionRecord>();
            try
            {
                if (!File.Exists(path)) return list;
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (line.Length == 0) continue;
                    try { SessionRecord r = Json.From<SessionRecord>(line); if (r != null) list.Add(r); }
                    catch (Exception) { }         // a line cut off by a crash
                }
                if (list.Count > Keep + 1000)
                {
                    list.RemoveRange(0, list.Count - Keep);
                    File.WriteAllLines(path, list.Select(r => Json.To(r)).ToArray(), new UTF8Encoding(false));
                }
            }
            catch (Exception ex) { Log.Error("History.Load", ex); }
            return list;
        }

        static bool Span(SessionRecord r, DateTime now, out DateTime start, out DateTime end)
        {
            end = now;
            if (!TryTime(r.Start, out start)) return false;
            if (!string.IsNullOrEmpty(r.End) && !TryTime(r.End, out end)) return false;
            return true;
        }

        // Per account, for the part of each session that lies after "from".
        public static List<AccountStats> Summarize(IEnumerable<SessionRecord> records, DateTime from, DateTime now)
        {
            Dictionary<string, AccountStats> byId = new Dictionary<string, AccountStats>();
            foreach (SessionRecord r in records)
            {
                DateTime start, end;
                if (!Span(r, now, out start, out end) || end < from) continue;
                AccountStats a;
                if (!byId.TryGetValue(r.AccountId, out a)) byId[r.AccountId] = a = new AccountStats();
                a.Name = r.Name;
                a.Sessions++;
                if (end > start) a.Uptime += end - (start > from ? start : from);
                if (r.Dropped) a.Unplanned++;
                if (r.Relaunch && start >= from) a.Relaunches++;
                a.PeakRam = Math.Max(a.PeakRam, r.PeakRam);
            }
            return byId.Values.OrderByDescending(a => a.Uptime).ToList();
        }

        // Unplanned ends on each of the last "days" days, oldest first.
        public static int[] UnplannedPerDay(IEnumerable<SessionRecord> records, DateTime today, int days)
        {
            int[] count = new int[days];
            foreach (SessionRecord r in records)
            {
                DateTime end;
                if (!r.Dropped || !TryTime(r.End, out end)) continue;
                int ago = (today.Date - end.Date).Days;
                if (ago >= 0 && ago < days) count[days - 1 - ago]++;
            }
            return count;
        }

        static string Cell(string s)
        {
            s = s ?? "";
            if (s.Length > 0 && "=+-@\t\r".IndexOf(s[0]) >= 0) s = "'" + s;      // never a spreadsheet formula
            return s.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }

        public static string Csv(IEnumerable<SessionRecord> records, DateTime now)
        {
            StringBuilder sb = new StringBuilder("Account,Started,Ended,Minutes,Ended because,Unplanned,Relaunch,Place id,Peak RAM (MB)\r\n");
            foreach (SessionRecord r in records)
            {
                DateTime start, end;
                if (!Span(r, now, out start, out end)) continue;
                sb.Append(string.Join(",", new string[] {
                    Cell(r.Name), r.Start, r.End, ((int)(end - start).TotalMinutes).ToString(CultureInfo.InvariantCulture), Cell(r.Ended),
                    r.Dropped ? "yes" : "no", r.Relaunch ? "yes" : "no", r.PlaceId.ToString(CultureInfo.InvariantCulture),
                    (r.PeakRam / (1024 * 1024)).ToString(CultureInfo.InvariantCulture) })).Append("\r\n");
            }
            return sb.ToString();
        }
    }

    // Watches the list of windows and turns it into sessions.
    public class SessionTracker
    {
        readonly Dictionary<Instance, SessionRecord> open = new Dictionary<Instance, SessionRecord>();

        public IEnumerable<SessionRecord> Open { get { return open.Values; } }

        // A session lasts as long as the window's process. Returns what ended.
        public List<SessionRecord> Tick(IList<Instance> running, Func<int, bool> alive, Func<int, long> ram, DateTime now)
        {
            List<SessionRecord> ended = new List<SessionRecord>();
            HashSet<Instance> connected = new HashSet<Instance>(running.Where(i => !i.UserClosed && alive(i.Pid)));
            foreach (Instance i in open.Keys.ToList())
                if (!connected.Contains(i)) ended.Add(Close(i, now, null));
            foreach (Instance i in connected)
            {
                SessionRecord r;
                if (!open.TryGetValue(i, out r))
                {
                    r = new SessionRecord();
                    r.AccountId = i.Account.Id;
                    r.Name = AppState.Name(i.Account);
                    r.Start = History.Stamp(now);
                    open[i] = r;
                }
                r.PlaceId = i.Spec == null ? 0 : i.Spec.PlaceId;
                r.Relaunch = i.Relaunched;
                r.PeakRam = Math.Max(r.PeakRam, ram(i.Pid));
            }
            return ended;
        }

        SessionRecord Close(Instance i, DateTime now, string why)
        {
            SessionRecord r = open[i];
            open.Remove(i);
            r.End = History.Stamp(now);
            if (why != null) r.Ended = why;
            else if (i.LeftGame) { r.Ended = "left the game"; r.Dropped = true; }
            else if (i.UserClosed) r.Ended = "closed from MultiHub";
            else { r.Ended = "crashed or closed by hand"; r.Dropped = true; }
            return r;
        }

        public List<SessionRecord> CloseAll(DateTime now, string why)
        {
            return open.Keys.ToList().Select(i => Close(i, now, why)).ToList();
        }
    }
}
