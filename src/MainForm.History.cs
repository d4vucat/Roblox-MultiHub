using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    // Session history: what ran, for how long, and why it ended.
    public partial class MainForm
    {
        readonly SessionTracker tracker = new SessionTracker();
        List<SessionRecord> history;                  // loaded when first needed
        ComboBox cbRange;
        ListView lvStats, lvSessions;
        Panel chartUptime, chartUnplanned;
        List<AccountStats> shownStats = new List<AccountStats>();
        int[] shownUnplanned = new int[0];

        static string HistoryPath { get { return Path.Combine(Store.Dir, "history.jsonl"); } }

        List<SessionRecord> HistoryRecords()
        {
            if (history == null) history = History.Load(HistoryPath);
            return history;
        }

        void Keep(IEnumerable<SessionRecord> ended)
        {
            foreach (SessionRecord r in ended)
            {
                History.Append(HistoryPath, r);
                if (history != null) history.Add(r);
            }
        }

        void HistoryTick()
        {
            Keep(tracker.Tick(Launcher.Instances, Launcher.IsAlive,
                delegate(int pid) { UsageSample s; return UsageMonitor.Samples.TryGetValue(pid, out s) ? s.Ram : 0; }, DateTime.Now));
        }

        void BuildHistoryPage()
        {
            Panel page = NewPage("History");
            PageBuilder p = new PageBuilder(page, PageW);
            p.Title("History", "Uptime, restarts and memory per account. Kept on this PC only.");
            cbRange = Ui.Cmb(160, new string[] { "Today", "Last 7 days", "Last 30 days", "Everything" });
            cbRange.SelectedIndex = 1;
            cbRange.SelectedIndexChanged += delegate { RefreshHistory(); };
            p.Row(Ui.Fld("Show", 50), cbRange, Ui.Btn("Export CSV...", 110, delegate { ExportHistory(); }, ""),
                  Ui.Btn("Clear history", 110, delegate { ClearHistory(); }, "danger"));

            p.Section("Per account");
            lvStats = HistoryList(150, new string[] { "Account", "Uptime", "Unplanned", "Restarts", "Peak RAM" },
                new int[] { 130, 85, 70, 62, 70 }, 0);
            p.Add(lvStats);

            p.Section("Uptime");
            chartUptime = new BufferedPanel();
            chartUptime.Size = new Size(PageW - PageBuilder.PadX * 2, 170);
            chartUptime.Paint += delegate(object s, PaintEventArgs e) { PaintUptime(e.Graphics, chartUptime.ClientSize); };
            p.Add(chartUptime);

            p.Section("Unplanned ends per day");
            chartUnplanned = new BufferedPanel();
            chartUnplanned.Size = new Size(PageW - PageBuilder.PadX * 2, 120);
            chartUnplanned.Paint += delegate(object s, PaintEventArgs e) { PaintUnplanned(e.Graphics, chartUnplanned.ClientSize); };
            p.Add(chartUnplanned);

            p.Section("Recent sessions");
            lvSessions = HistoryList(200, new string[] { "Started", "Account", "Length", "Ended" }, new int[] { 85, 90, 65, 200 }, 3);
            p.Add(lvSessions);
        }

        // "grow" is the column that takes the spare width, and gives way first when the pane is narrow.
        ListView HistoryList(int height, string[] names, int[] widths, int grow)
        {
            ListView lv = new BufferedListView();
            lv.Size = new Size(PageW - PageBuilder.PadX * 2, height);
            for (int i = 0; i < names.Length; i++) lv.Columns.Add(names[i], widths[i]);
            ListStyle.Attach(lv);
            lv.ClientSizeChanged += delegate { FitColumns(lv, widths, grow); };
            return lv;
        }

        // No sideways scrolling: first the growing column shrinks, then the rest in proportion, none below a floor.
        static void FitColumns(ListView lv, int[] design, int grow)
        {
            int room = lv.ClientSize.Width - 4;
            if (room < 100) return;
            int n = design.Length;
            int[] width = new int[n], floor = new int[n];
            int total = 0;
            for (int i = 0; i < n; i++)
            {
                width[i] = (int)(design[i] * PageBuilder.Dpi);
                floor[i] = Math.Min(width[i], (int)(56 * PageBuilder.Dpi));
                total += width[i];
            }
            int excess = total - room;
            if (excess <= 0) width[grow] -= excess;
            else
            {
                int take = Math.Min(excess, width[grow] - floor[grow]);
                width[grow] -= take;
                excess -= take;
                int slack = 0;
                for (int i = 0; i < n; i++) slack += width[i] - floor[i];
                if (excess > 0 && slack > 0)
                {
                    double share = Math.Min(1.0, (double)excess / slack);
                    for (int i = 0; i < n; i++) width[i] -= (int)Math.Ceiling((width[i] - floor[i]) * share);
                }
            }
            for (int i = 0; i < n; i++) lv.Columns[i].Width = width[i];
        }

        static string Span(TimeSpan t)
        {
            return t.TotalHours >= 1 ? (int)t.TotalHours + " h " + t.Minutes + " min" : Math.Max(0, (int)t.TotalMinutes) + " min";
        }

        DateTime RangeStart()
        {
            int i = cbRange == null ? 1 : cbRange.SelectedIndex;
            return i == 0 ? DateTime.Today : i == 1 ? DateTime.Today.AddDays(-6) : i == 2 ? DateTime.Today.AddDays(-29) : DateTime.MinValue;
        }

        void RefreshHistory()
        {
            if (lvStats == null || lvStats.IsDisposed) return;
            DateTime now = DateTime.Now, from = RangeStart();
            List<SessionRecord> all = HistoryRecords().Concat(tracker.Open).ToList();
            shownStats = History.Summarize(all, from, now);
            shownUnplanned = History.UnplannedPerDay(all, now, cbRange.SelectedIndex == 0 ? 1 : cbRange.SelectedIndex == 1 ? 7 : 30);

            lvStats.BeginUpdate();
            lvStats.Items.Clear();
            foreach (AccountStats a in shownStats)
                lvStats.Items.Add(new ListViewItem(new string[] { a.Name, Span(a.Uptime), a.Unplanned.ToString(),
                    a.Relaunches.ToString(), a.PeakRam > 0 ? (a.PeakRam / (1024 * 1024)) + " MB" : "-" }));
            lvStats.EndUpdate();

            lvSessions.BeginUpdate();
            lvSessions.Items.Clear();
            List<KeyValuePair<DateTime, SessionRecord>> recent = new List<KeyValuePair<DateTime, SessionRecord>>();
            foreach (SessionRecord r in all)
            {
                DateTime start;
                if (History.TryTime(r.Start, out start) && start >= from) recent.Add(new KeyValuePair<DateTime, SessionRecord>(start, r));
            }
            foreach (KeyValuePair<DateTime, SessionRecord> pair in recent.OrderByDescending(x => x.Key).Take(200))
            {
                SessionRecord r = pair.Value;
                DateTime end;
                if (!History.TryTime(r.End, out end)) end = now;
                lvSessions.Items.Add(new ListViewItem(new string[] { pair.Key.ToString("MM-dd HH:mm"), r.Name, Span(end - pair.Key),
                    string.IsNullOrEmpty(r.End) ? "still running" : r.Ended }));
            }
            lvSessions.EndUpdate();
            chartUptime.Invalidate();
            chartUnplanned.Invalidate();
        }

        // Horizontal bars, the eight accounts with the most uptime.
        void PaintUptime(Graphics g, Size size)
        {
            g.Clear(Theme.Panel);
            if (shownStats.Count == 0) { TextRenderer.DrawText(g, "No sessions in this period yet.", Theme.Small, new Point(4, 8), Theme.Muted); return; }
            double most = Math.Max(1, shownStats.Max(a => a.Uptime.TotalMinutes));
            int rows = Math.Min(8, shownStats.Count), row = size.Height / Math.Max(rows, 6);
            int left = (int)(120 * PageBuilder.Dpi), right = (int)(90 * PageBuilder.Dpi);
            using (SolidBrush bar = new SolidBrush(Theme.Accent))
                for (int i = 0; i < rows; i++)
                {
                    AccountStats a = shownStats[i];
                    int y = i * row, width = (int)Math.Max(2, (size.Width - left - right) * a.Uptime.TotalMinutes / most);
                    TextRenderer.DrawText(g, a.Name, Theme.Small, new Rectangle(0, y, left - 6, row), Theme.Muted,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    g.FillRectangle(bar, left, y + row / 5, width, row * 3 / 5);
                    TextRenderer.DrawText(g, Span(a.Uptime), Theme.Small, new Rectangle(left + width + 6, y, right, row), Theme.Muted,
                        TextFormatFlags.VerticalCenter);
                }
        }

        void PaintUnplanned(Graphics g, Size size)
        {
            g.Clear(Theme.Panel);
            int days = shownUnplanned.Length;
            if (days == 0) return;
            int most = Math.Max(1, shownUnplanned.Max()), bottom = (int)(18 * PageBuilder.Dpi), top = bottom;
            float slot = (float)size.Width / days;
            using (SolidBrush bar = new SolidBrush(Theme.Bad))
                for (int i = 0; i < days; i++)
                {
                    float height = (size.Height - top - bottom) * (float)shownUnplanned[i] / most;
                    float x = i * slot + slot * 0.2f, w = Math.Max(2f, Math.Min(40f, slot * 0.6f));
                    g.FillRectangle(bar, x, size.Height - bottom - height, w, height);
                    if (shownUnplanned[i] > 0)
                        TextRenderer.DrawText(g, shownUnplanned[i].ToString(), Theme.Small, new Point((int)x, (int)(size.Height - bottom - height) - top), Theme.Muted);
                    if (days <= 7 || (days - 1 - i) % 7 == 0)
                        TextRenderer.DrawText(g, DateTime.Today.AddDays(i - days + 1).ToString("MM-dd"), Theme.Small, new Point((int)x, size.Height - bottom), Theme.Muted);
                }
        }

        void ExportHistory()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "CSV (*.csv)|*.csv";
                d.FileName = "multihub-history.csv";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    DateTime from = RangeStart();
                    IEnumerable<SessionRecord> chosen = HistoryRecords().Concat(tracker.Open)
                        .Where(r => { DateTime t; return History.TryTime(r.Start, out t) && t >= from; });
                    File.WriteAllText(d.FileName, History.Csv(chosen, DateTime.Now), new UTF8Encoding(true));
                    AddLog("History exported to " + d.FileName);
                }
                catch (Exception ex) { MessageBox.Show(this, "Could not write the file:\r\n" + ex.Message, "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        void ClearHistory()
        {
            if (MessageBox.Show(this, "Delete the whole session history? This cannot be undone.", "Clear history",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try { File.Delete(HistoryPath); history = new List<SessionRecord>(); }
            catch (Exception ex) { AddLog("Could not clear the history: " + ex.Message); }
            RefreshHistory();
        }
    }
}
