using System;
using System.Threading;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    static class Program
    {
        static Mutex single;
        const string MutexName = "RobloxMultiHub_SingleInstance_v1";
        const string ShowSignalName = "RobloxMultiHub_Show_v1";

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { OnCrash(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { OnCrash(e.ExceptionObject as Exception); };

            // The RAM cleaner runs as a separate administrator copy of this exe without any window.
            int helper = Array.IndexOf(args, "--memhelper");
            if (helper >= 0 || Array.IndexOf(args, "--memclean") >= 0)
            {
                try
                {
                    int dd = Array.IndexOf(args, "--datadir");
                    Store.Init(dd >= 0 && dd + 1 < args.Length ? args[dd + 1] : null);
                    int parent;
                    if (helper >= 0 && helper + 1 < args.Length && int.TryParse(args[helper + 1], out parent)) MemClean.RunHelper(parent);
                    else if (helper < 0) MemClean.RunOnce();
                }
                catch (Exception ex) { Log.Error("memory cleaner", ex); }
                return;
            }

            // For a new version that does not start: swap the kept previous exe back in, before anything else runs.
            if (Array.IndexOf(args, "--rollback") >= 0) { RollBackFromCommandLine(); return; }

            // After "Update now" the new copy is started while the old one is still closing: wait for it first.
            Updater.WaitForPreviousCopy(args);

            // Two copies of this app would fight over the Roblox lock, so only allow one.
            bool created;
            single = new Mutex(true, MutexName, out created);
            // "--scheduled": opened by Windows Task Scheduler for a job. A copy that already runs needs no help.
            bool scheduled = Array.IndexOf(args, "--scheduled") >= 0;
            if (!created)
            {
                if (scheduled) return;
                if (ShowRunningCopy()) return;
                MessageBox.Show("Roblox MultiHub is already running. Look for it in your taskbar or tray.", "Roblox MultiHub", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Where the data lives: --datadir, or a portable.txt next to the exe, or the normal %AppData% folder
            string mode;
            string dataDir = Store.ResolveDataDir(args, System.IO.Path.GetDirectoryName(Application.ExecutablePath), out mode);
            if (dataDir != null)
            {
                string why;
                if (!Store.CanUseDir(dataDir, out why))
                {
                    MessageBox.Show("The data folder chosen by " + mode + " cannot be used:\r\n\r\n" + dataDir + "\r\n\r\n" + why
                        + "\r\n\r\nMultiHub starts with the normal data folder (%AppData%\\RobloxMultiHub) instead.",
                        "Roblox MultiHub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    dataDir = null;
                    mode = "default";
                }
            }
            Store.DataMode = mode;
            Store.Init(dataDir);
            Updater.CleanupAfterUpdate();
            Lang.Init();
            Theme.Set(Store.Settings.Theme != "Light");
            if (!Unlock()) return;

            bool minimized = scheduled || Array.IndexOf(args, "--minimized") >= 0;
            MainForm main = new MainForm(minimized);
            ListenForShow(main);
            Application.Run(main);
            MultiInstance.Stop();
            GC.KeepAlive(single);
        }

        // Starting the program again brings the running window back, also from the tray.
        static bool ShowRunningCopy()
        {
            try
            {
                using (EventWaitHandle signal = EventWaitHandle.OpenExisting(ShowSignalName)) signal.Set();
                return true;
            }
            catch (Exception) { return false; }
        }

        static void ListenForShow(MainForm main)
        {
            try
            {
                EventWaitHandle signal = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignalName);
                ThreadPool.RegisterWaitForSingleObject(signal, delegate
                {
                    try { if (main.IsHandleCreated) main.BeginInvoke(new Action(main.ShowFromTray)); }
                    catch (Exception ex) { Log.Error("show signal", ex); }
                }, null, -1, false);
            }
            catch (Exception ex) { Log.Error("show signal", ex); }
        }

        static void RollBackFromCommandLine()
        {
            bool created;
            single = new Mutex(true, MutexName, out created);
            string err = created ? Updater.RollBack(Application.ExecutablePath) : "Close Roblox MultiHub first.";
            if (err == null) err = Updater.StartNew(Application.ExecutablePath);
            if (err != null) MessageBox.Show(err, "Roblox MultiHub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        static bool Unlock()
        {
            try
            {
                if (Store.AccountsFileIsPasswordProtected())
                {
                    while (true)
                    {
                        string pw = Dialogs.AskPassword(null, "Roblox MultiHub - unlock", "Enter the password of your accounts file:", false);
                        if (pw == null) return false;
                        string err = Store.LoadAccounts(pw);
                        if (err == null) return true;
                        MessageBox.Show(err, "Roblox MultiHub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                string problem = Store.LoadAccounts(null);
                if (problem == null) return true;
                DialogResult r = MessageBox.Show(problem + "\r\n\r\nYES = start with an empty account list (the old file is kept as accounts.dat.old)\r\nNO = quit",
                    "Roblox MultiHub", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r == DialogResult.Yes) { Store.StartFresh(); return true; }
                return false;
            }
            catch (Exception ex)
            {
                OnCrash(ex);
                return false;
            }
        }

        static void OnCrash(Exception ex)
        {
            try
            {
                if (ex != null) Log.Error("UNHANDLED", ex);
                MessageBox.Show("Something went wrong:\r\n\r\n" + (ex == null ? "unknown error" : ex.Message)
                    + "\r\n\r\nDetails are in log.txt (Settings > Open data folder). The app keeps running if it can.",
                    "Roblox MultiHub", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception) { }
        }
    }
}
