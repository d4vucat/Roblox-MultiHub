using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace RobloxMultiHub.Tests
{
    // Update check and "Update now": version order (including betas), release parsing, the verified download with
    // its progress / stage / cancel reporting, and the exe swap. The download tests use a tiny local web server.
    static class UpdaterTests
    {
        static byte[] RandomBytes(int n, string head)
        {
            byte[] b = new byte[n];
            new Random(n).NextBytes(b);
            byte[] h = Encoding.ASCII.GetBytes(head);
            Array.Copy(h, b, h.Length);
            return b;
        }

        static string Sha(byte[] data)
        {
            using (SHA256 s = SHA256.Create()) return BitConverter.ToString(s.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        static void Publish(TinyServer srv, string dir, byte[] exe, string hashLine)
        {
            srv.Files["/" + dir + "/RobloxMultiHub.exe"] = exe;
            srv.Files["/" + dir + "/RobloxMultiHub.exe.sha256"] = Encoding.ASCII.GetBytes(hashLine);
        }

        public static void Run()
        {
            Versions();
            Parsing();
            Download();
            Swap();
        }

        static void Versions()
        {
            T.Section("Version order");
            T.Check("1.4.10 is newer than 1.4.9 (numbers, not text)", Updater.IsNewer("1.4.10", "1.4.9"));
            T.Check("the same version is not newer", !Updater.IsNewer("1.4.9", "1.4.9"));
            T.Check("an older version is not newer", !Updater.IsNewer("1.4.8", "1.4.9"));
            T.Check("a final release is newer than its beta", Updater.IsNewer("1.4.9", "1.4.9-beta1"));
            T.Check("a beta is not newer than its final release", !Updater.IsNewer("1.4.9-beta1", "1.4.9"));
            T.Check("beta2 is newer than beta1", Updater.IsNewer("1.4.9-beta2", "1.4.9-beta1"));
            T.Check("beta10 is newer than beta2", Updater.IsNewer("1.4.9-beta10", "1.4.9-beta2"));
            T.Check("the same beta is not newer", !Updater.IsNewer("1.4.9-beta1", "1.4.9-beta1"));
            T.Check("a beta of the next version is newer than the current final", Updater.IsNewer("1.4.10-beta1", "1.4.9"));
            T.Check("rc is newer than beta", Updater.IsNewer("1.4.9-rc1", "1.4.9-beta3"));
            T.Check("build metadata is ignored", !Updater.IsNewer("1.4.9+abc", "1.4.9"));
            T.Check("an empty latest version is never newer", !Updater.IsNewer("", "1.4.9") && !Updater.IsNewer(null, "1.4.9"));
        }

        static void Parsing()
        {
            T.Section("Release data and the .sha256 file");
            T.Check("sha256sum line", Updater.ParseSha256("0123456789abcdef0123456789abcdef0123456789abcdef0123456789ABCDEF  RobloxMultiHub.exe\n")
                == "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef");
            T.Check("binary-mode star", Updater.ParseSha256("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef *RobloxMultiHub.exe") != null);
            T.Check("short, non-hex, empty and null are rejected", Updater.ParseSha256("abc") == null
                && Updater.ParseSha256("zz23456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef  x") == null
                && Updater.ParseSha256("") == null && Updater.ParseSha256(null) == null && Updater.ParseSha256(" * ") == null);
            string json = "{\"tag_name\":\"v1.4.10\",\"html_url\":\"https://github.com/d4vucat/Roblox-MultiHub/releases/tag/v1.4.10\",\"assets\":["
                + "{\"name\":\"RobloxMultiHub.exe\",\"size\":967168,\"browser_download_url\":\"https://github.com/d4vucat/Roblox-MultiHub/releases/download/v1.4.10/RobloxMultiHub.exe\"},"
                + "{\"name\":\"RobloxMultiHub.exe.sha256\",\"size\":84,\"browser_download_url\":\"https://github.com/d4vucat/Roblox-MultiHub/releases/download/v1.4.10/RobloxMultiHub.exe.sha256\"},"
                + "{\"name\":\"RobloxMultiHub-Setup.exe\",\"size\":5,\"browser_download_url\":\"https://x/setup\"}]}";
            UpdateInfo ui = Updater.ParseRelease(json, "1.4.9");
            T.Check("a newer release is detected", ui.Available && ui.Latest == "1.4.10");
            T.Check("the exe and its hash are found, the installer is ignored", ui.CanSelfUpdate && ui.ExeUrl.EndsWith("/RobloxMultiHub.exe")
                && ui.HashUrl.EndsWith(".exe.sha256") && ui.ExeSize == 967168);
            T.Check("the same version is not an update", !Updater.ParseRelease(json, "1.4.10").Available);
            T.Check("a beta build is offered the newer final release", Updater.ParseRelease("{\"tag_name\":\"v1.4.9\",\"assets\":[]}", "1.4.9-beta1").Available);
            T.Check("a release without files cannot update in place", !Updater.ParseRelease("{\"tag_name\":\"v2.0.0\",\"assets\":[]}", "1.4.9").CanSelfUpdate);
            T.Check("the updater points at this repository", Updater.LatestApi == "https://api.github.com/repos/d4vucat/Roblox-MultiHub/releases/latest"
                && Updater.ReleasesPage.Contains("d4vucat/Roblox-MultiHub"));
        }

        static UpdateInfo Info(TinyServer srv, string dir, long size)
        {
            UpdateInfo u = new UpdateInfo();
            u.ExeUrl = srv.Prefix + dir + "/RobloxMultiHub.exe";
            u.HashUrl = srv.Prefix + dir + "/RobloxMultiHub.exe.sha256";
            u.ExeSize = size;
            return u;
        }

        static void Download()
        {
            T.Section("Update now: verified download");
            string root = T.NewTempDir("rmh_dl_");
            string target = Path.Combine(root, "RobloxMultiHub.exe.new");
            string realPrefix = Updater.AllowedDownloadPrefix;
            using (TinyServer srv = new TinyServer())
            {
                byte[] good = RandomBytes(300002, "MZ");
                Publish(srv, "ok", good, Sha(good) + "  RobloxMultiHub.exe\n");
                byte[] tampered = RandomBytes(300003, "MZ");
                Publish(srv, "tamper", tampered, Sha(good) + "  RobloxMultiHub.exe\n");
                byte[] notExe = RandomBytes(300004, "PK");
                Publish(srv, "notexe", notExe, Sha(notExe) + "  RobloxMultiHub.exe\n");
                byte[] tiny = RandomBytes(1000, "MZ");
                Publish(srv, "tiny", tiny, Sha(tiny) + "  RobloxMultiHub.exe\n");
                Publish(srv, "badhash", good, "this is not a hash\n");
                byte[] big = RandomBytes(1500000, "MZ");
                Publish(srv, "big", big, Sha(big) + "  RobloxMultiHub.exe\n");

                Updater.AllowedDownloadPrefix = srv.Prefix;
                try
                {
                    List<string> stages = new List<string>();
                    long lastDone = -1;
                    long lastTotal = -1;
                    bool monotonic = true;
                    string err = Updater.DownloadVerified(Info(srv, "ok", good.Length), target,
                        delegate(string s) { stages.Add(s); },
                        delegate(long done, long total) { if (done < lastDone) monotonic = false; lastDone = done; lastTotal = total; }).Result;
                    T.Check("a good file passes and is written", err == null && File.Exists(target) && new FileInfo(target).Length == good.Length, err);
                    T.Check("progress ends with every byte of the total", lastDone == good.Length && lastTotal == good.Length && monotonic, lastDone + "/" + lastTotal);
                    T.Check("the stages are reported in order (hash, download, check)", stages.Count == 3 && stages[0].Contains("SHA-256")
                        && stages[1].StartsWith("Downloading") && stages[2].StartsWith("Checking"), string.Join(" | ", stages.ToArray()));
                    File.Delete(target);

                    err = Updater.DownloadVerified(Info(srv, "tamper", 0), target, null, null).Result;
                    T.Check("a tampered file is rejected and deleted", err != null && err.Contains("does not match") && !File.Exists(target), err);
                    err = Updater.DownloadVerified(Info(srv, "notexe", 0), target, null, null).Result;
                    T.Check("a file that is not an exe is rejected and deleted", err != null && err.Contains("not a Windows program") && !File.Exists(target), err);
                    err = Updater.DownloadVerified(Info(srv, "tiny", 0), target, null, null).Result;
                    T.Check("a tiny file is rejected", err != null && err.Contains("not a Windows program") && !File.Exists(target), err);
                    int exeHitsBefore = srv.Hits("/badhash/RobloxMultiHub.exe");
                    err = Updater.DownloadVerified(Info(srv, "badhash", 0), target, null, null).Result;
                    T.Check("a broken .sha256 is rejected before the exe is downloaded", err != null && err.Contains("valid SHA-256")
                        && srv.Hits("/badhash/RobloxMultiHub.exe") == exeHitsBefore && !File.Exists(target), err);
                    err = Updater.DownloadVerified(Info(srv, "ok", good.Length + 7), target, null, null).Result;
                    T.Check("a size different from the release is rejected", err != null && err.Contains("wrong size") && !File.Exists(target), err);
                    err = Updater.DownloadVerified(Info(srv, "missing", 0), target, null, null).Result;
                    T.Check("a 404 is reported and leaves nothing", err != null && err.Contains("Download failed") && !File.Exists(target), err);

                    UpdateInfo evil = new UpdateInfo();
                    evil.ExeUrl = "http://evil.example/RobloxMultiHub.exe";
                    evil.HashUrl = "http://evil.example/RobloxMultiHub.exe.sha256";
                    err = Updater.DownloadVerified(evil, target, null, null).Result;
                    T.Check("an address outside the releases page is refused", err != null && err.Contains("not on the") && !File.Exists(target), err);
                    err = Updater.DownloadVerified(new UpdateInfo(), target, null, null).Result;
                    T.Check("a release without files is refused", err != null && err.Contains("does not have"), err);

                    // Cancel in the middle of a slow download
                    srv.ChunkDelayMs = 15;
                    CancellationTokenSource cts = new CancellationTokenSource();
                    long seen = 0;
                    err = Updater.DownloadVerified(Info(srv, "big", big.Length), target, null,
                        delegate(long done, long total) { seen = done; if (done > 150000) cts.Cancel(); }, cts.Token).Result;
                    T.Check("Cancel stops the download and reports Cancelled", err == Updater.Cancelled && seen > 0 && seen < big.Length, err + " seen=" + seen);
                    T.Check("a cancelled download leaves no file", !File.Exists(target));
                    srv.ChunkDelayMs = 0;
                    CancellationTokenSource before = new CancellationTokenSource();
                    before.Cancel();
                    err = Updater.DownloadVerified(Info(srv, "ok", good.Length), target, null, null, before.Token).Result;
                    T.Check("a token that is already cancelled stops before downloading", err == Updater.Cancelled && !File.Exists(target), err);

                    Updater.AllowedDownloadPrefix = realPrefix;
                    err = Updater.DownloadVerified(Info(srv, "ok", good.Length), target, null, null).Result;
                    T.Check("with the real release address a local server is refused", err != null && err.Contains("not on the"), err);
                }
                finally { Updater.AllowedDownloadPrefix = realPrefix; }
            }
            T.DeleteQuietly(root);
        }

        static void Swap()
        {
            T.Section("Update now: swapping the exe");
            string root = T.NewTempDir("rmh_swap_");
            string cur = Path.Combine(root, "app", "RobloxMultiHub.exe");
            string nw = cur + ".new";
            Directory.CreateDirectory(Path.GetDirectoryName(cur));
            File.WriteAllText(cur, "OLD");
            File.WriteAllText(nw, "NEW");
            string err = Updater.SwapIn(cur, nw);
            T.Check("the new exe is in place and the old one is kept as .previous", err == null && File.ReadAllText(cur) == "NEW"
                && File.ReadAllText(cur + ".previous") == "OLD" && !File.Exists(nw), err);
            File.WriteAllText(nw, "NEWER");
            err = Updater.SwapIn(cur, nw);
            T.Check("an earlier .previous is replaced", err == null && File.ReadAllText(cur) == "NEWER" && File.ReadAllText(cur + ".previous") == "NEW"
                && !File.Exists(cur + ".previous.older"), err);
            File.WriteAllText(cur, "KEEP");
            err = Updater.SwapIn(cur, Path.Combine(root, "app", "does-not-exist.new"));
            T.Check("a missing new file gives an error, keeps the exe and the rollback copy", err != null && File.ReadAllText(cur) == "KEEP"
                && File.ReadAllText(cur + ".previous") == "NEW", err);
            File.WriteAllText(cur + ".old", "o");
            File.WriteAllText(cur + ".new", "n");
            Updater.CleanupAfterUpdate(cur);
            T.Check("cleanup removes .new and keeps the exe", !File.Exists(cur + ".new") && File.Exists(cur));
            T.Check("an .old left by an older updater becomes the rollback copy", !File.Exists(cur + ".old") && File.ReadAllText(cur + ".previous") == "o");
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            Updater.WaitForPreviousCopy(new string[0]);
            Updater.WaitForPreviousCopy(new string[] { "--updated", "999999" });
            T.Check("waiting for a previous copy returns at once when there is none", sw.ElapsedMilliseconds < 2000, sw.ElapsedMilliseconds + " ms");
            T.DeleteQuietly(root);
        }
    }
}
