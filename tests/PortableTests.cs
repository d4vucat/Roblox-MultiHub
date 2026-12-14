using System;
using System.IO;

namespace RobloxMultiHub.Tests
{
    // Portable mode: --datadir and portable.txt decide where accounts and settings live.
    static class PortableTests
    {
        public static void Run()
        {
            T.Section("Portable mode");
            string root = T.NewTempDir("rmh_port_");
            string exeDir = Path.Combine(root, "app");
            Directory.CreateDirectory(exeDir);
            string mode;
            string[] none = new string[0];

            T.Check("no argument and no portable.txt means the normal data folder", Store.ResolveDataDir(none, exeDir, out mode) == null && mode == "default");
            T.Check("a null argument list is fine", Store.ResolveDataDir(null, exeDir, out mode) == null && mode == "default");

            string marker = Path.Combine(exeDir, "portable.txt");
            File.WriteAllText(marker, "");
            T.Check("an empty portable.txt means a Data folder beside the exe", Store.ResolveDataDir(none, exeDir, out mode) == Path.Combine(exeDir, "Data") && mode == "portable.txt");
            File.WriteAllText(marker, "# my portable copy\r\n\r\n  \"" + Path.Combine("..", "MyData") + "\"  \r\nignored second line\r\n");
            T.Check("a folder in portable.txt is used (comments skipped, quotes trimmed, relative to the exe)",
                Store.ResolveDataDir(none, exeDir, out mode) == Path.Combine(root, "MyData") && mode == "portable.txt", Store.ResolveDataDir(none, exeDir, out mode));
            File.WriteAllText(marker, Path.Combine(root, "elsewhere"));
            T.Check("an absolute folder in portable.txt is used as written", Store.ResolveDataDir(none, exeDir, out mode) == Path.Combine(root, "elsewhere"));
            Environment.SetEnvironmentVariable("RMH_TEST_DIR", Path.Combine(root, "fromenv"));
            File.WriteAllText(marker, "%RMH_TEST_DIR%");
            T.Check("environment variables in portable.txt are expanded", Store.ResolveDataDir(none, exeDir, out mode) == Path.Combine(root, "fromenv"));

            File.WriteAllText(marker, "");
            string viaArg = Path.Combine(root, "viaarg");
            T.Check("--datadir wins over portable.txt", Store.ResolveDataDir(new string[] { "--datadir", viaArg }, exeDir, out mode) == viaArg && mode == "--datadir");
            T.Check("--datadir=<folder> works too", Store.ResolveDataDir(new string[] { "--datadir=" + viaArg }, exeDir, out mode) == viaArg && mode == "--datadir");
            T.Check("quotes around the --datadir value are trimmed", Store.ResolveDataDir(new string[] { "--datadir", "\"" + viaArg + "\"" }, exeDir, out mode) == viaArg);
            T.Check("a relative --datadir is relative to the exe", Store.ResolveDataDir(new string[] { "--datadir", "mydata" }, exeDir, out mode) == Path.Combine(exeDir, "mydata"));
            T.Check("an empty --datadir is ignored (portable.txt applies)", Store.ResolveDataDir(new string[] { "--datadir", "" }, exeDir, out mode) == Path.Combine(exeDir, "Data") && mode == "portable.txt");
            T.Check("--datadir with no value is ignored", Store.ResolveDataDir(new string[] { "--minimized", "--datadir" }, exeDir, out mode) == Path.Combine(exeDir, "Data"));
            File.Delete(marker);
            T.Check("other arguments do not change the data folder", Store.ResolveDataDir(new string[] { "--minimized", "--updated", "123" }, exeDir, out mode) == null);

            string why;
            string usable = Path.Combine(root, "new", "deeper");
            T.Check("a folder that can be created is usable", Store.CanUseDir(usable, out why) && Directory.Exists(usable), why);
            T.Check("the write test leaves nothing behind", Directory.GetFileSystemEntries(usable).Length == 0);
            string aFile = Path.Combine(root, "afile.txt");
            File.WriteAllText(aFile, "x");
            T.Check("a folder below a file is not usable, with a reason", !Store.CanUseDir(Path.Combine(aFile, "sub"), out why) && !string.IsNullOrEmpty(why));

            string portable = Path.Combine(root, "portable-data");
            Store.Init(portable);
            T.Check("Store.Init creates and uses that folder", Store.Dir == portable && Directory.Exists(portable));
            Store.Settings.WinW = 1777;
            Store.SaveSettings();
            T.Check("settings are written inside it", File.Exists(Path.Combine(portable, "settings.json")));
            Store.Settings.WinW = 1;
            Store.Init(portable);
            T.Check("and read back from it", Store.Settings.WinW == 1777);
            T.DeleteQuietly(root);
            MakePortableButton();
        }

        // Settings > Make portable... / Turn portable mode off...
        static void MakePortableButton()
        {
            T.Section("Make portable (Settings button)");
            string root = T.NewTempDir("rmh_mkport_");
            string exeDir = Path.Combine(root, "app");
            string current = Path.Combine(root, "appdata", "RobloxMultiHub");
            Directory.CreateDirectory(exeDir);
            Directory.CreateDirectory(Path.Combine(current, "Backups"));
            File.WriteAllText(Path.Combine(current, "settings.json"), "{\"WinW\":1555}");
            File.WriteAllText(Path.Combine(current, "accounts.dat"), "ACCOUNTS");
            File.WriteAllText(Path.Combine(current, "log.txt"), "in use");
            File.WriteAllText(Path.Combine(current, "Backups", "b1.bak"), "BACKUP");
            string dataDir;
            string mode;

            string err = Portable.Enable(exeDir, current, out dataDir);
            T.Check("Enable succeeds and uses a Data folder beside the exe", err == null && dataDir == Path.Combine(exeDir, "Data"), err);
            T.Check("accounts, settings and backups are copied", File.ReadAllText(Path.Combine(dataDir, "accounts.dat")) == "ACCOUNTS"
                && File.ReadAllText(Path.Combine(dataDir, "settings.json")) == "{\"WinW\":1555}" && File.ReadAllText(Path.Combine(dataDir, "Backups", "b1.bak")) == "BACKUP");
            T.Check("the log file is not copied", !File.Exists(Path.Combine(dataDir, "log.txt")));
            T.Check("the original data is untouched", File.ReadAllText(Path.Combine(current, "accounts.dat")) == "ACCOUNTS" && File.Exists(Path.Combine(current, "log.txt")));
            T.Check("portable.txt exists and the next start resolves to the Data folder",
                File.Exists(Path.Combine(exeDir, "portable.txt")) && Store.ResolveDataDir(new string[0], exeDir, out mode) == dataDir && mode == "portable.txt");

            File.WriteAllText(Path.Combine(dataDir, "settings.json"), "KEEP");
            File.WriteAllText(Path.Combine(current, "settings.json"), "NEWER IN APPDATA");
            err = Portable.Enable(exeDir, current, out dataDir);
            T.Check("running it again never overwrites files already in Data", err == null && File.ReadAllText(Path.Combine(dataDir, "settings.json")) == "KEEP", err);

            string inside = Path.Combine(root, "inside");
            Directory.CreateDirectory(Path.Combine(inside, "app"));
            File.WriteAllText(Path.Combine(inside, "settings.json"), "S");
            err = Portable.Enable(Path.Combine(inside, "app"), inside, out dataDir);
            T.Check("data that contains the exe folder is copied without copying Data into itself",
                err == null && File.Exists(Path.Combine(dataDir, "settings.json")) && !Directory.Exists(Path.Combine(dataDir, "app")) && !Directory.Exists(Path.Combine(dataDir, "Data")), err);

            err = Portable.Disable(exeDir);
            T.Check("Disable removes portable.txt and the next start uses the normal folder", err == null && !File.Exists(Path.Combine(exeDir, "portable.txt"))
                && Store.ResolveDataDir(new string[0], exeDir, out mode) == null && mode == "default", err);
            T.Check("Disable leaves the Data folder and its files", File.Exists(Path.Combine(exeDir, "Data", "accounts.dat")));
            T.Check("Disable when there is no portable.txt is fine", Portable.Disable(exeDir) == null);

            string aFile = Path.Combine(root, "afile.txt");
            File.WriteAllText(aFile, "x");
            err = Portable.Enable(Path.Combine(aFile, "app"), current, out dataDir);
            T.Check("an exe folder that cannot hold a Data folder gives a message", err != null && err.Contains("cannot be used"), err);
            T.DeleteQuietly(root);
        }
    }
}
