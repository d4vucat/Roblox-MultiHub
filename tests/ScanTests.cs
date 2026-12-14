using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace RobloxMultiHub.Tests
{
    // "Scan for installs": the quick scan, the whole-drive search, and the Roblox an account starts with.
    static class ScanTests
    {
        public static void Run()
        {
            QuickScan();
            DeepScan();
            PerAccount();
        }

        static void QuickScan()
        {
            T.Section("Scan for installs (quick)");
            string root = T.NewTempDir("rmh_scan_");
            DateTime now = DateTime.Now;
            string local = Path.Combine(root, "LocalAppData"), pf = Path.Combine(root, "ProgramFiles");
            string desktop = Path.Combine(root, "Desktop"), downloads = Path.Combine(root, "Downloads");
            string drive = Path.Combine(root, "D"), tools = Path.Combine(root, "Tools");

            T.Touch(Path.Combine(local, "Roblox", "Versions", "version-old", "RobloxPlayerBeta.exe"), now.AddDays(-9));
            string officialNew = T.Touch(Path.Combine(local, "Roblox", "Versions", "version-new", "RobloxPlayerBeta.exe"), now.AddDays(-2));
            string strap = T.Touch(Path.Combine(local, "Bloxstrap", "Versions", "version-abc", "RobloxPlayerBeta.exe"), now.AddDays(-1));
            T.Touch(Path.Combine(local, "SomeApp", "app.exe"), now);
            string flat = T.Touch(Path.Combine(pf, "MyRoblox", "RobloxPlayerBeta.exe"), now.AddDays(-30));
            string deep = T.Touch(Path.Combine(drive, "Games", "Roblox", "Versions", "version-zzz", "RobloxPlayerBeta.exe"), now.AddDays(-5));
            string driveTop = T.Touch(Path.Combine(drive, "RobloxPortable", "RobloxPlayerBeta.exe"), now.AddDays(-6));
            T.Touch(Path.Combine(drive, "Photos", "Versions", "v1", "RobloxPlayerBeta.exe"), now);

            List<RobloxInstall> found = Launcher.ScanRobloxInstalls(new string[] { local, pf, Path.Combine(root, "missing") },
                new string[] { drive, Path.Combine(root, "no-drive") }, officialNew);
            T.Check("the registered install is first and listed once", found.Count > 0 && found[0].Exe == officialNew
                && found[0].Label.StartsWith("Registered") && found.FindAll(x => x.Exe == officialNew).Count == 1);
            T.Check("a bootstrapper copy is found", found.Exists(x => x.Exe == strap && x.Label.Contains("Bloxstrap")));
            T.Check("an install in Program Files is found", found.Exists(x => x.Exe == flat));
            T.Check("Games\\Roblox on another drive is found", found.Exists(x => x.Exe == deep));
            T.Check("RobloxPortable on a drive root is found", found.Exists(x => x.Exe == driveTop));
            T.Check("only the newest version of an install", !found.Exists(x => x.Exe.Contains("version-old")));
            T.Check("unrelated folders are ignored", !found.Exists(x => x.Exe.Contains("Photos") || x.Exe.Contains("SomeApp")));
            T.Check("the others are sorted newest first", found.Count == 5 && found[1].Exe == strap && found[2].Exe == deep);
            T.Check("nothing found on empty roots", Launcher.ScanRobloxInstalls(new string[0], new string[0], null).Count == 0);

            string running = T.Touch(Path.Combine(root, "weird", "place", "RobloxPlayerBeta.exe"), now.AddDays(-3));
            string registered = T.Touch(Path.Combine(root, "Reg", "Versions", "v1", "RobloxPlayerBeta.exe"), now.AddDays(-1));
            string onDesktop = T.Touch(Path.Combine(desktop, "MyStuff", "Roblox", "Versions", "v1", "RobloxPlayerBeta.exe"), now.AddDays(-4));
            string inDownloads = T.Touch(Path.Combine(downloads, "RobloxPortable", "RobloxPlayerBeta.exe"), now.AddDays(-5));
            string tooDeep = T.Touch(Path.Combine(desktop, "a", "b", "Roblox", "RobloxPlayerBeta.exe"), now);
            string strapExe = T.Touch(Path.Combine(tools, "Strap", "Versions", "v1", "RobloxPlayerBeta.exe"), now.AddDays(-2));
            T.Touch(Path.Combine(root, "Tools2", "Strap2", "Versions", "v7", "RobloxPlayerBeta.exe"), now.AddDays(-6));
            string strap2 = Path.Combine(root, "Tools2", "Strap2", "Versions", "v7", "RobloxPlayerBeta.exe");
            Directory.CreateDirectory(Path.Combine(root, "Tools2", "Strap2", "bin"));

            List<RobloxInstall> more = Launcher.ScanRobloxInstalls(new string[0], new string[0],
                new string[] { desktop, downloads },
                new string[] { Path.Combine(tools, "Strap"), Path.Combine(root, "Tools2", "Strap2", "bin") },
                new string[] { running, running, Path.Combine(root, "gone", "RobloxPlayerBeta.exe") }, registered);
            T.Check("registered first, a running Roblox second (listed once, missing files ignored)", more.Count > 1 && more[0].Exe == registered
                && more[1].Exe == running && more[1].Label.StartsWith("Running now") && more.FindAll(x => x.Exe == running).Count == 1);
            T.Check("Desktop is searched two levels deep", more.Exists(x => x.Exe == onDesktop));
            T.Check("Downloads\\RobloxPortable is found", more.Exists(x => x.Exe == inDownloads));
            T.Check("three levels deep is left to the drive search", !more.Exists(x => x.Exe == tooDeep));
            T.Check("the folder of the registered bootstrapper is searched", more.Exists(x => x.Exe == strapExe));
            T.Check("a handler in ...\\bin finds Versions in its parent folder", more.Exists(x => x.Exe == strap2));
            T.Check("six installs in total", more.Count == 6, more.Count.ToString());
            T.Check("looking for running Roblox processes does not throw", Launcher.RunningRobloxExes() != null);
            T.DeleteQuietly(root);
        }

        static void DeepScan()
        {
            T.Section("Scan for installs (search all drives)");
            string root = T.NewTempDir("rmh_deep_");
            DateTime now = DateTime.Now;
            string drive = Path.Combine(root, "E");
            string v1 = T.Touch(Path.Combine(drive, "Stuff", "a", "b", "c", "RobloxCustom", "Versions", "version-1", "RobloxPlayerBeta.exe"), now.AddDays(-8));
            string v2 = T.Touch(Path.Combine(drive, "Stuff", "a", "b", "c", "RobloxCustom", "Versions", "version-2", "RobloxPlayerBeta.exe"), now.AddDays(-1));
            string direct = T.Touch(Path.Combine(drive, "Games", "Deep", "RobloxPlayerBeta.exe"), now.AddDays(-2));
            T.Touch(Path.Combine(drive, "Windows", "x", "RobloxPlayerBeta.exe"), now);
            T.Touch(Path.Combine(drive, "node_modules", "p", "RobloxPlayerBeta.exe"), now);
            T.Touch(Path.Combine(drive, "$Recycle.Bin", "S-1", "RobloxPlayerBeta.exe"), now);
            string d9 = drive;
            for (int i = 0; i < 9; i++) d9 = Path.Combine(d9, "n" + i);
            T.Touch(Path.Combine(d9, "RobloxPlayerBeta.exe"), now);
            bool linked = T.TryMakeLink(Path.Combine(drive, "loop"), drive);

            List<RobloxInstall> deep = Launcher.DeepScanRobloxInstalls(new string[] { drive }, CancellationToken.None, 30, 8);
            T.Check("finds a custom install six levels down, newest version only", deep.Exists(x => x.Exe == v2) && !deep.Exists(x => x.Exe == v1));
            T.Check("the label names the install and its version", deep.Exists(x => x.Exe == v2 && x.Label.StartsWith("RobloxCustom - version-2")));
            T.Check("finds a plain folder with the exe", deep.Exists(x => x.Exe == direct));
            T.Check("skips Windows, node_modules and the recycle bin", !deep.Exists(x => x.Exe.Contains(Path.DirectorySeparatorChar + "Windows" + Path.DirectorySeparatorChar)
                || x.Exe.Contains("node_modules") || x.Exe.Contains("Recycle")));
            T.Check("respects the depth limit", !deep.Exists(x => x.Exe.Contains("n8")));
            if (linked) T.Check("a link back to the drive does not cause duplicates or a loop", deep.Count == 2, deep.Count.ToString());
            else T.Skip("link loop", "could not create a directory link here");
            T.Check("newest first", deep.Count >= 2 && deep[0].Exe == v2);

            CancellationTokenSource cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            T.Check("an already cancelled search returns at once with nothing",
                Launcher.DeepScanRobloxInstalls(new string[] { drive }, cancelled.Token, 30, 8).Count == 0 && sw.ElapsedMilliseconds < 1000);
            sw.Restart();
            Launcher.DeepScanRobloxInstalls(new string[] { drive }, CancellationToken.None, 0, 8);
            T.Check("a zero-second budget stops at once", sw.ElapsedMilliseconds < 1000, sw.ElapsedMilliseconds + " ms");
            T.Check("a missing drive is harmless", Launcher.DeepScanRobloxInstalls(new string[] { Path.Combine(root, "nope") }, CancellationToken.None, 5, 8).Count == 0);

            for (int i = 0; i < 300; i++) Directory.CreateDirectory(Path.Combine(root, "Big", "d" + i, "x"));
            CancellationTokenSource mid = new CancellationTokenSource();
            Thread t = new Thread(delegate() { Thread.Sleep(30); mid.Cancel(); });
            t.Start();
            sw.Restart();
            Launcher.DeepScanRobloxInstalls(new string[] { Path.Combine(root, "Big") }, mid.Token, 30, 8);
            t.Join();
            T.Check("cancelling a running search stops it", sw.ElapsedMilliseconds < 5000, sw.ElapsedMilliseconds + " ms");
            T.DeleteQuietly(root);
        }

        static void PerAccount()
        {
            T.Section("The Roblox an account starts with");
            string root = T.NewTempDir("rmh_acct_");
            string strap = T.Touch(Path.Combine(root, "Bloxstrap", "Versions", "version-abc", "RobloxPlayerBeta.exe"), DateTime.Now);
            List<string> logs = new List<string>();
            Action<string> log = delegate(string s) { logs.Add(s); };
            Account a = new Account();
            bool own;
            a.RobloxPath = Path.Combine(root, "Bloxstrap");
            string exe = Launcher.ExeForAccount(a, log, "[a] ", out own);
            T.Check("an account's own Roblox folder is used", own && exe == Path.GetFullPath(strap), exe);
            a.RobloxPath = Path.Combine(root, "nope");
            Launcher.ExeForAccount(a, log, "[a] ", out own);
            T.Check("a bad path means the normal Roblox, with one warning", !own && logs.Count == 1 && logs[0].Contains("cannot be used"));
            Launcher.ExeForAccount(a, log, "[a] ", out own);
            T.Check("the same bad path does not repeat the warning", logs.Count == 1);
            a.RobloxPath = "";
            Launcher.ExeForAccount(a, log, "[a] ", out own);
            T.Check("no own location means the normal Roblox", !own);
            T.DeleteQuietly(root);
        }
    }
}
