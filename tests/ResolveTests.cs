using System;
using System.IO;

namespace RobloxMultiHub.Tests
{
    // Roblox location (Settings > Launching > Roblox location): which path forms are accepted, how the custom
    // location wins over auto-detect, and how settings and accounts survive a save and an old file.
    static class ResolveTests
    {
        public static void Run()
        {
            T.Section("Roblox location");
            string root = T.NewTempDir("rmh_resolve_");
            string rob = Path.Combine(root, "MyRoblox");
            string v1 = Path.Combine(rob, "Versions", "version-aaa");
            string v2 = Path.Combine(rob, "Versions", "version-bbb");
            string e1 = T.Touch(Path.Combine(v1, "RobloxPlayerBeta.exe"), DateTime.Now.AddDays(-5));
            string e2 = T.Touch(Path.Combine(v2, "RobloxPlayerBeta.exe"), DateTime.Now.AddDays(-1));
            string other = T.Touch(Path.Combine(root, "notepad.exe"), DateTime.Now);
            string flat = Path.Combine(root, "Flat");
            T.Touch(Path.Combine(flat, "RobloxPlayerBeta.exe"), DateTime.Now);
            string empty = Path.Combine(root, "Empty");
            Directory.CreateDirectory(empty);
            string why;

            T.Check("exe file", Launcher.ResolveRobloxPath(e1, out why) == e1);
            T.Check("folder holding the exe", Launcher.ResolveRobloxPath(v1, out why) == e1);
            T.Check("flat folder", Launcher.ResolveRobloxPath(flat, out why) == Path.Combine(flat, "RobloxPlayerBeta.exe"));
            T.Check("Versions folder picks the newest", Launcher.ResolveRobloxPath(Path.Combine(rob, "Versions"), out why) == e2);
            T.Check("Roblox root picks the newest", Launcher.ResolveRobloxPath(rob, out why) == e2);
            T.Check("quotes and spaces around the path", Launcher.ResolveRobloxPath("  \"" + e1 + "\"  ", out why) == e1);
            T.Check("another exe is rejected", Launcher.ResolveRobloxPath(other, out why) == null && why.Contains("RobloxPlayerBeta.exe"));
            T.Check("missing path", Launcher.ResolveRobloxPath(Path.Combine(root, "nope"), out why) == null && why.Contains("does not exist"));
            T.Check("empty folder", Launcher.ResolveRobloxPath(empty, out why) == null && why.Contains("no RobloxPlayerBeta.exe"));
            T.Check("empty string and null", Launcher.ResolveRobloxPath("", out why) == null && Launcher.ResolveRobloxPath(null, out why) == null);

            string dataDir = Path.Combine(root, "data");
            Store.Init(dataDir);
            Store.Settings.CustomRobloxPath = rob;
            T.Check("FindRobloxExe uses the custom folder", Launcher.FindRobloxExe() == e2);
            Store.Settings.CustomRobloxPath = e1;
            T.Check("FindRobloxExe uses the exact exe", Launcher.FindRobloxExe() == e1);
            Store.Settings.CustomRobloxPath = Path.Combine(root, "nope");
            string fallback = null;
            bool threw = false;
            try { fallback = Launcher.FindRobloxExe(); } catch (Exception) { threw = true; }
            T.Check("a bad custom path falls back to auto-detect without throwing", !threw && fallback == Launcher.FindRobloxExeAuto());
            Store.Settings.CustomRobloxPath = "";

            T.Section("Settings and accounts files");
            T.Check("custom Roblox path is saved and loaded", SaveAndReload(dataDir, "CustomRobloxPath", @"D:\Games\Roblox"));
            string oldDir = T.NewTempDir("rmh_oldcfg_");
            File.WriteAllText(Path.Combine(oldDir, "settings.json"), "{\"WinW\":1300,\"WinH\":780}");
            Store.Init(oldDir);
            T.Check("an old narrow window width is raised once", Store.Settings.WinW == 1440 && Store.Settings.WideLayoutV2);
            T.Check("an old settings file has no custom Roblox path", Store.Settings.CustomRobloxPath == "");
            File.WriteAllText(Path.Combine(oldDir, "settings.json"), "{\"WinW\":1700,\"WinH\":900}");
            Store.Init(oldDir);
            T.Check("a larger saved width is kept", Store.Settings.WinW == 1700);
            File.WriteAllText(Path.Combine(oldDir, "settings.json"), "{\"WinW\":1250,\"WideLayoutV2\":true}");
            Store.Init(oldDir);
            T.Check("an already migrated width is left alone", Store.Settings.WinW == 1250);

            Account fresh = Json.From<Account>("{\"Username\":\"x\"}");
            T.Check("an old account has no own Roblox location", fresh.RobloxPath == "");
            fresh.RobloxPath = @"D:\Games\Roblox";
            T.Check("an account's Roblox location survives a save and load", Json.From<Account>(Json.To(fresh)).RobloxPath == @"D:\Games\Roblox");

            T.DeleteQuietly(oldDir);
            T.DeleteQuietly(root);
        }

        static bool SaveAndReload(string dir, string field, string value)
        {
            Store.Init(dir);
            Store.Settings.CustomRobloxPath = value;
            Store.SaveSettings();
            Store.Settings.CustomRobloxPath = "";
            Store.Init(dir);
            return Store.Settings.CustomRobloxPath == value;
        }
    }
}
