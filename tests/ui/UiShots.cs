using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace RobloxMultiHub.Tests
{
    // CI screen test: opens every page at the smallest window size, saves a picture of each and fails when
    // something sticks out of its page, two menu buttons overlap or an error was logged.
    // usage: UiShots.exe [output folder]
    static class UiShots
    {
        static MainForm form;
        static int failures;
        static string output;

        static object Field(string name) { return typeof(MainForm).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(form); }
        static void Call(string name, params object[] a) { typeof(MainForm).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(form, a); }

        static void Fail(string text) { failures++; Console.WriteLine("FAIL " + text); }

        [STAThread]
        static int Main(string[] args)
        {
            output = Path.GetFullPath(args.Length > 0 ? args[0] : "ui-screenshots");
            Directory.CreateDirectory(output);
            Thread watchdog = new Thread(delegate() { Thread.Sleep(180000); Console.WriteLine("FAIL timed out (a dialog is probably open)"); Environment.Exit(3); });
            watchdog.IsBackground = true;
            watchdog.Start();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Fail("unhandled: " + e.Exception); };

            string data = T_NewDir();
            Seed(data);
            form = new MainForm(false);
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(0, 0);
            form.Shown += delegate { RunSteps(); };
            Application.Run(form);

            foreach (string line in File.ReadAllLines(Path.Combine(data, "log.txt")))
                if (line.IndexOf("ERROR", StringComparison.Ordinal) >= 0) Fail("logged: " + line);
            try { Directory.Delete(data, true); } catch (Exception) { }
            Console.WriteLine(failures == 0 ? "UI test passed. Screenshots: " + output : failures + " UI problem(s).");
            return failures;
        }

        static string T_NewDir()
        {
            string d = Path.Combine(Path.GetTempPath(), "rmh_ui_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            return d;
        }

        // Made-up accounts, jobs and history, so lists and charts are not empty. Nothing talks to Roblox.
        static void Seed(string data)
        {
            Store.Init(data);
            AppSettings S = Store.Settings;
            S.FirstRunDone = true; S.CheckUpdates = false; S.ShowPresence = false; S.Animations = false;
            S.CheckLoginsAtStartup = false; S.DiscordRpc = false;
            Store.Loaded = true;
            Store.Prefs.PreflightMinutes = 0;
            foreach (string n in new string[] { "farm_alpha", "farm_bravo", "trader99" })
                Store.Accounts.Add(new Account { Username = n, Group = n.StartsWith("farm") ? "Farm" : "Trade" });
            Store.Prefs.Schedules.Add(new ScheduleItem { Action = "Group", Target = "Farm", Time = "07:30", Days = 31 });
            Store.Prefs.Schedules.Add(new ScheduleItem { Action = "Restart", Time = "08:00", EveryMinutes = 240, Anchor = "2030-01-01 08:00" });
            for (int i = 0; i < 9; i++)
            {
                DateTime start = DateTime.Now.AddDays(-(i % 5)).AddHours(-3);
                SessionRecord r = new SessionRecord { AccountId = Store.Accounts[i % 3].Id, Name = Store.Accounts[i % 3].Username,
                    Start = History.Stamp(start), End = History.Stamp(start.AddMinutes(40 + i * 17)), Ended = i % 3 == 0 ? "crashed or closed by hand" : "closed from MultiHub",
                    Dropped = i % 3 == 0, PeakRam = (600L + i * 40) * 1024 * 1024 };
                History.Append(Path.Combine(data, "history.jsonl"), r);
            }
            Lang.Init();
            Theme.Set(true);
        }

        // One step per timer tick: the page shown in the previous step has had time to lay out, animate and paint.
        static void RunSteps()
        {
            form.Size = form.MinimumSize;
            Dictionary<string, Panel> pages = (Dictionary<string, Panel>)Field("pages");
            List<string> names = new List<string>(pages.Keys);
            Console.WriteLine("Window " + form.Width + " x " + form.Height + ", " + names.Count + " pages");
            int next = 0;
            System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
            timer.Interval = 1000;
            timer.Tick += delegate
            {
                timer.Stop();
                try
                {
                    if (next > 0) Inspect(names[next - 1], pages[names[next - 1]]);
                    if (next < names.Count) { Console.WriteLine("  showing " + names[next]); Call("ShowPage", names[next]); next++; timer.Start(); return; }
                    CheckMenu();
                }
                catch (Exception ex) { Fail(ex.ToString()); }
                Call("ExitApp");
            };
            timer.Start();
        }

        static void Inspect(string name, Panel page)
        {
            foreach (Control c in page.Controls)
                if (c.Visible && c.Right > page.ClientSize.Width + 2)
                    Fail(name + ": " + c.GetType().Name + " '" + Short(c.Text) + "' sticks out (" + c.Right + " > " + page.ClientSize.Width + ")");
            Save(name);
            Console.WriteLine("  checked " + name);
        }

        static void CheckMenu()
        {
            List<KeyValuePair<string, Rectangle>> buttons = new List<KeyValuePair<string, Rectangle>>();
            System.Collections.IDictionary nav = (System.Collections.IDictionary)Field("navButtons");
            foreach (System.Collections.DictionaryEntry e in nav)
            {
                Control b = (Control)e.Value;
                buttons.Add(new KeyValuePair<string, Rectangle>((string)e.Key, b.RectangleToScreen(b.ClientRectangle)));
                if (b.Bottom > b.Parent.ClientSize.Height + 2) Fail("menu button " + e.Key + " is cut off");
            }
            for (int i = 0; i < buttons.Count; i++)
                for (int j = i + 1; j < buttons.Count; j++)
                    if (buttons[i].Value.IntersectsWith(buttons[j].Value)) Fail("menu buttons " + buttons[i].Key + " and " + buttons[j].Key + " overlap");
        }

        static string Short(string text)
        {
            text = (text ?? "").Replace("\r", " ").Replace("\n", " ");
            return text.Length > 40 ? text.Substring(0, 40) : text;
        }

        static void Save(string name)
        {
            form.Refresh();
            using (Bitmap picture = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(picture, new Rectangle(Point.Empty, picture.Size));
                if (Blank(picture)) Console.WriteLine("WARN the picture of " + name + " is blank");
                picture.Save(Path.Combine(output, name + ".png"), ImageFormat.Png);
            }
        }

        static bool Blank(Bitmap b)
        {
            int first = b.GetPixel(0, 0).ToArgb();
            for (int x = 3; x < b.Width; x += 23)
                for (int y = 3; y < b.Height; y += 17)
                    if (b.GetPixel(x, y).ToArgb() != first) return false;
            return true;
        }
    }
}
