using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    public class UpdateInfo
    {
        public bool Available;
        public string Latest = "";
        public string Current = "";
        public string Url = "";
        public string Error = "";
        public string ExeUrl = "";          // the release's RobloxMultiHub.exe
        public string HashUrl = "";         // the release's RobloxMultiHub.exe.sha256
        public long ExeSize;
        public string SigUrl = "";           // the release's RobloxMultiHub.exe.sig
        public string Notes = "";            // the release description, as plain text
        public bool PreRelease;

        // True when the release carries both files, so "Update now" can download and check the exe.
        public bool CanSelfUpdate { get { return ExeUrl.Length > 0 && HashUrl.Length > 0 && !MissingSignature; } }
        // this build only installs signed releases, and this one has no signature
        public bool MissingSignature { get { return Updater.PublicKey.Length > 0 && SigUrl.Length == 0; } }
    }

    // Update check + "Update now". The check only READS the latest release from GitHub. Nothing is downloaded or
    // replaced unless you click "Update now": then the release's RobloxMultiHub.exe is downloaded, its SHA-256 is
    // compared with the release's .sha256 file, and only a matching file replaces the running exe (the old one
    // is kept as RobloxMultiHub.exe.previous, so you can go back to it). The hash comes from the same release, so it catches a
    // broken or cut-off download, not a tampered release: that would need a code signature.
    public static class Updater
    {
        public const string Repo = "d4vucat/Roblox-MultiHub";
        public const string LatestApi = "https://api.github.com/repos/" + Repo + "/releases/latest";
        public const string ReleaseListApi = "https://api.github.com/repos/" + Repo + "/releases?per_page=40";
        // 1.4.9-beta2 was made after 1.4.9 final and contains it. By version order the final is still "newer", so
        // without this rule beta2 would offer to replace itself with an older program.
        public const string ContainedRelease = "1.4.9";
        public const string FirstBuildContainingIt = "1.4.9-beta2";
        public const string ReleasesPage = "https://github.com/" + Repo + "/releases/latest";
        public const string ExeAsset = "RobloxMultiHub.exe";
        public const string HashAsset = "RobloxMultiHub.exe.sha256";

        public const string SigAsset = "RobloxMultiHub.exe.sig";
        public static string PublicKey = UpdateKey.PublicKey;     // a field so tests can use their own

        // Downloads are only accepted from this release area (a field so tests can point it at a local server).
        public static string AllowedDownloadPrefix = "https://github.com/" + Repo + "/releases/download/";
        const long MaxExeBytes = 80L * 1024 * 1024;

        // What DownloadVerified returns when the user cancelled (not an error).
        public const string Cancelled = "Cancelled.";

        static readonly HttpClient Http = new HttpClient();
        static Updater()
        {
            try
            {
                Http.Timeout = TimeSpan.FromSeconds(12);
                Http.DefaultRequestHeaders.UserAgent.ParseAdd("RobloxMultiHub");   // GitHub refuses requests with no User-Agent
            }
            catch (Exception) { }
        }

        public static string CurrentVersion()
        {
            try { return Application.ProductVersion; } catch (Exception) { return "0"; }
        }

        public static async Task<UpdateInfo> Check(bool includePreReleases)
        {
            UpdateInfo info = new UpdateInfo();
            info.Current = CurrentVersion();
            info.Url = ReleasesPage;
            try
            {
                string json = await Http.GetStringAsync(includePreReleases ? ReleaseListApi : LatestApi);
                info = includePreReleases ? ParseReleaseList(json, info.Current) : ParseRelease(json, info.Current);
            }
            catch (Exception ex)
            {
                info.Error = ex.Message;
                Log.Error("Updater", ex);
            }
            return info;
        }

        // Reads GitHub's "latest release" JSON: version, page, and the exe + hash assets.
        public static UpdateInfo ParseRelease(string json, string current)
        {
            return FromRelease(Json.Parse(json), current);
        }

        // The releases list (pre-releases included), drafts ignored: the newest version that can be offered. A release
        // that is not an offer (1.4.9 to beta2) must not hide one that is (a later 1.4.9 beta).
        public static UpdateInfo ParseReleaseList(string json, string current)
        {
            UpdateInfo best = null;
            foreach (object o in Json.Arr(Json.Parse(json)))
            {
                if (Json.Bool(o, "draft")) continue;
                UpdateInfo u = FromRelease(o, current);
                if (u.Latest.Length == 0 || !char.IsDigit(u.Latest[0])) continue;
                if (best == null || (u.Available && !best.Available)
                    || (u.Available == best.Available && IsNewer(u.Latest, best.Latest))) best = u;
            }
            if (best != null) return best;
            UpdateInfo none = new UpdateInfo();
            none.Current = current;
            none.Url = ReleasesPage;
            return none;
        }

        static UpdateInfo FromRelease(object o, string current)
        {
            UpdateInfo info = new UpdateInfo();
            info.Current = current;
            info.Url = ReleasesPage;
            string tag = Json.Str(o, "tag_name");
            string url = Json.Str(o, "html_url");
            info.Latest = (tag ?? "").TrimStart('v', 'V').Trim();
            if (!string.IsNullOrEmpty(url)) info.Url = url;
            info.Available = IsOffer(info.Latest, info.Current);
            info.Notes = PlainNotes(Json.Str(o, "body"));
            info.PreRelease = Json.Bool(o, "prerelease") || info.Latest.IndexOf('-') >= 0;
            foreach (object asset in Json.Arr(Json.Get(o, "assets")))
            {
                string name = Json.Str(asset, "name");
                string dl = Json.Str(asset, "browser_download_url");
                if (name == ExeAsset)
                {
                    info.ExeUrl = dl;
                    long size;
                    if (long.TryParse(Json.Str(asset, "size"), out size)) info.ExeSize = size;
                }
                else if (name == HashAsset) info.HashUrl = dl;
                else if (name == SigAsset) info.SigUrl = dl;
            }
            return info;
        }

        // "1.4.9-beta1+build5" -> numbers 1.4.9.0, pre-release "beta1" (build metadata after + is ignored)
        static int[] ParseCore(string v, out string pre)
        {
            pre = "";
            string t = (v ?? "").Trim();
            int plus = t.IndexOf('+');
            if (plus >= 0) t = t.Substring(0, plus);
            int dash = t.IndexOf('-');
            if (dash >= 0) { pre = t.Substring(dash + 1); t = t.Substring(0, dash); }
            List<int> parts = new List<int>();
            foreach (string part in t.Split('.'))
            {
                int n;
                string digits = "";
                foreach (char c in part) { if (c >= '0' && c <= '9') digits += c; else break; }
                int.TryParse(digits, out n);
                parts.Add(n);
            }
            while (parts.Count < 4) parts.Add(0);
            return parts.ToArray();
        }

        // Compares two pre-release labels such as "beta1" and "beta2" (letters first, then the number, "beta10" > "beta2").
        static int ComparePre(string a, string b)
        {
            string[] x = a.Split('.');
            string[] y = b.Split('.');
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
            {
                if (i >= x.Length) return -1;          // fewer fields = older
                if (i >= y.Length) return 1;
                int c = CompareField(x[i], y[i]);
                if (c != 0) return c;
            }
            return 0;
        }

        static int CompareField(string a, string b)
        {
            string ta = a.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            string tb = b.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            int c = string.Compare(ta, tb, StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
            int na, nb;
            int.TryParse(a.Substring(ta.Length), out na);
            int.TryParse(b.Substring(tb.Length), out nb);
            return na.CompareTo(nb);
        }

        // True if "latest" is a higher version than "current". A pre-release is older than its final version.
        public static bool IsNewer(string latest, string current)
        {
            if (string.IsNullOrEmpty(latest)) return false;
            string preA, preB;
            int[] a = ParseCore(latest, out preA);
            int[] b = ParseCore(current, out preB);
            for (int i = 0; i < 4; i++)
            {
                if (a[i] > b[i]) return true;
                if (a[i] < b[i]) return false;
            }
            if (preA.Length == 0 && preB.Length == 0) return false;
            if (preA.Length == 0) return true;      // final release vs. its beta
            if (preB.Length == 0) return false;     // beta vs. the final release
            return ComparePre(preA, preB) > 0;
        }

        // Should "latest" be offered to someone running "current"?
        public static bool IsOffer(string latest, string current)
        {
            if (!IsNewer(latest, current)) return false;
            bool contained = !IsNewer(latest, ContainedRelease) && !IsNewer(ContainedRelease, latest)
                && !IsNewer(FirstBuildContainingIt, current) && IsNewer(ContainedRelease, current);
            return !contained;
        }

        public static bool IsSkipped(UpdateInfo u, string skippedVersion)
        {
            return !string.IsNullOrEmpty(skippedVersion) && string.Equals(u.Latest, skippedVersion, StringComparison.OrdinalIgnoreCase);
        }

        // GitHub's markdown, reduced to text a plain text box can show. The footer with the hashes is left out.
        public static string PlainNotes(string markdown)
        {
            if (string.IsNullOrEmpty(markdown)) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (string raw in markdown.Replace("\r\n", "\n").Split('\n'))
            {
                string line = raw.TrimEnd();
                if (line == "---") break;
                line = Regex.Replace(line, @"^\s*#{1,6}\s*", "");
                line = Regex.Replace(line, @"^(\s*)[-*]\s+", "$1\u2022 ");
                line = Regex.Replace(line, @"\[([^\]]*)\]\([^)]*\)", "$1");
                line = line.Replace("**", "").Replace("`", "").Replace("\\\\", "\\");
                sb.Append(line).Append("\r\n");
                if (sb.Length > 8000) { sb.Append("...\r\n"); break; }
            }
            return sb.ToString().Trim();
        }

        // The hash out of a "sha256sum" style file ("<64 hex>  RobloxMultiHub.exe"), lower case, or null.
        public static string ParseSha256(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 4096) return null;
            string[] parts = text.Split(new char[] { ' ', '\t', '\r', '\n', '*' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return null;
            string first = parts[0];
            if (first.Length != 64) return null;
            foreach (char c in first) if (!Uri.IsHexDigit(c)) return null;
            return first.ToLowerInvariant();
        }

        static HttpClient NewDownloadClient()
        {
            HttpClient c = new HttpClient();
            c.Timeout = TimeSpan.FromMinutes(5);
            try { c.DefaultRequestHeaders.UserAgent.ParseAdd("RobloxMultiHub"); } catch (Exception) { }
            return c;
        }

        public static void Discard(string file)
        {
            try { if (File.Exists(file)) File.Delete(file); } catch (Exception) { }
        }

        static bool LooksLikeExe(string file)
        {
            try
            {
                using (FileStream fs = File.OpenRead(file))
                    return fs.ReadByte() == 'M' && fs.ReadByte() == 'Z';
            }
            catch (Exception) { return false; }
        }

        public static Task<string> DownloadVerified(UpdateInfo u, string newFile, Action<string> stage, Action<long, long> progress)
        {
            return DownloadVerified(u, newFile, stage, progress, CancellationToken.None);
        }

        // Downloads the release exe to 'newFile' and checks it against the release's .sha256 file.
        // stage(text) says what is happening, progress(done, total) reports the bytes (total 0 = unknown).
        // Returns null when the file is good, Cancelled when the token was cancelled, otherwise a message.
        // A failed or cancelled download leaves nothing behind.
        public static async Task<string> DownloadVerified(UpdateInfo u, string newFile, Action<string> stage, Action<long, long> progress, CancellationToken ct)
        {
            if (u != null && u.MissingSignature) return "This release is not signed, so it is not installed from here.";
            if (u == null || !u.CanSelfUpdate) return "This release does not have an exe and a .sha256 file to download.";
            if (!u.ExeUrl.StartsWith(AllowedDownloadPrefix, StringComparison.OrdinalIgnoreCase)
                || !u.HashUrl.StartsWith(AllowedDownloadPrefix, StringComparison.OrdinalIgnoreCase))
                return "The download address is not on the " + Repo + " releases page, so it was not used.";
            bool good = false;
            try
            {
                using (HttpClient http = NewDownloadClient())
                {
                    if (stage != null) stage("Getting the release's SHA-256...");
                    string hashText;
                    using (HttpResponseMessage hr = await http.GetAsync(u.HashUrl, ct))
                    {
                        hr.EnsureSuccessStatusCode();
                        hashText = await hr.Content.ReadAsStringAsync();
                    }
                    string expected = ParseSha256(hashText);
                    if (expected == null) return "The release's .sha256 file does not contain a valid SHA-256 hash.";
                    Discard(newFile);

                    if (stage != null) stage("Downloading " + ExeAsset + "...");
                    long total = u.ExeSize;
                    long done = 0;
                    string actual;
                    using (HttpResponseMessage resp = await http.GetAsync(u.ExeUrl, HttpCompletionOption.ResponseHeadersRead, ct))
                    {
                        resp.EnsureSuccessStatusCode();
                        if (resp.Content.Headers.ContentLength.HasValue) total = resp.Content.Headers.ContentLength.Value;
                        if (total > MaxExeBytes) return "The download is larger than expected, so it was not used.";
                        using (Stream src = await resp.Content.ReadAsStreamAsync())
                        using (FileStream dst = new FileStream(newFile, FileMode.Create, FileAccess.Write, FileShare.None))
                        using (SHA256 sha = SHA256.Create())
                        {
                            byte[] buf = new byte[81920];
                            int n;
                            if (progress != null) progress(0, total);
                            while ((n = await src.ReadAsync(buf, 0, buf.Length, ct)) > 0)
                            {
                                done += n;
                                if (done > MaxExeBytes) return "The download is larger than expected, so it was not used.";
                                sha.TransformBlock(buf, 0, n, null, 0);
                                await dst.WriteAsync(buf, 0, n, ct);
                                if (progress != null) progress(done, total);
                            }
                            sha.TransformFinalBlock(buf, 0, 0);
                            actual = BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant();
                        }
                    }

                    if (stage != null) stage("Checking the SHA-256...");
                    if (actual != expected)
                        return "The downloaded file does not match the release's SHA-256 (expected " + expected.Substring(0, 12) + "..., got " + actual.Substring(0, 12) + "...).";
                    if (u.ExeSize > 0 && done != u.ExeSize)
                        return "The downloaded file has the wrong size (" + done + " bytes, the release says " + u.ExeSize + ").";
                    if (done < 50 * 1024 || !LooksLikeExe(newFile))
                        return "The downloaded file is not a Windows program.";
                    if (PublicKey.Length > 0)
                    {
                        if (stage != null) stage("Checking the signature...");
                        if (!u.SigUrl.StartsWith(AllowedDownloadPrefix, StringComparison.OrdinalIgnoreCase))
                            return "The signature address is not on the " + Repo + " releases page, so it was not used.";
                        string signature;
                        using (HttpResponseMessage sr = await http.GetAsync(u.SigUrl, ct))
                        {
                            sr.EnsureSuccessStatusCode();
                            signature = await sr.Content.ReadAsStringAsync();
                        }
                        if (!UpdateSignature.Verify(PublicKey, u.Latest, actual, signature))
                            return "The signature does not match: this file was not signed for version " + u.Latest + " with the project's key.";
                    }
                    good = true;
                    return null;
                }
            }
            catch (OperationCanceledException)
            {
                // a timeout is also reported as a cancelled task: only a cancelled token means the user said Cancel
                return ct.IsCancellationRequested ? Cancelled : "Download failed: the connection timed out.";
            }
            catch (Exception ex)
            {
                Log.Error("Updater download", ex);
                return "Download failed: " + ex.Message;
            }
            finally
            {
                if (!good) Discard(newFile);
            }
        }

        public static string PreviousPath(string exe) { return exe + ".previous"; }

        // Puts the downloaded file in place of the running exe. Windows lets a running exe be RENAMED (not
        // overwritten), so: exe -> exe.previous, then new -> exe. Returns null on success, otherwise a message;
        // on a failure the exe and the earlier rollback copy are back where they were.
        public static string SwapIn(string currentExe, string newFile)
        {
            if (!File.Exists(newFile)) return "Could not put the new exe in place: the downloaded file is missing.";
            string previous = PreviousPath(currentExe);
            string older = previous + ".older";
            try
            {
                Discard(older);
                if (File.Exists(previous)) File.Move(previous, older);
            }
            catch (Exception ex) { return "Could not move the earlier rollback copy (" + previous + "): " + ex.Message; }
            try { File.Move(currentExe, previous); }
            catch (Exception ex)
            {
                TryMove(older, previous);
                return "Could not rename the running exe (is its folder read-only?): " + ex.Message;
            }
            try { File.Move(newFile, currentExe); }
            catch (Exception ex)
            {
                TryMove(previous, currentExe);
                TryMove(older, previous);
                return "Could not put the new exe in place: " + ex.Message;
            }
            Discard(older);
            return null;
        }

        // The version of the kept exe, or null when there is nothing to go back to.
        public static string PreviousVersion(string exe)
        {
            try
            {
                string previous = PreviousPath(exe);
                if (!File.Exists(previous) || !LooksLikeExe(previous)) return null;
                string v = FileVersionInfo.GetVersionInfo(previous).ProductVersion;
                return string.IsNullOrEmpty(v) ? "unknown" : v.Trim();
            }
            catch (Exception ex) { Log.Error("PreviousVersion", ex); return null; }
        }

        // Exchanges the running exe and the kept one, so going back can itself be undone.
        public static string RollBack(string exe)
        {
            string previous = PreviousPath(exe);
            if (!File.Exists(previous)) return "There is no previous version next to the exe.";
            if (!LooksLikeExe(previous)) return previous + " is not a Windows program, so it was not used.";
            string hold = exe + ".rollback";
            try { Discard(hold); File.Move(exe, hold); }
            catch (Exception ex) { return "Could not rename the running exe (is its folder read-only?): " + ex.Message; }
            try { File.Move(previous, exe); }
            catch (Exception ex)
            {
                TryMove(hold, exe);
                return "Could not put the previous version in place: " + ex.Message;
            }
            TryMove(hold, previous);
            return null;
        }

        static void TryMove(string from, string to)
        {
            try { if (File.Exists(from) && !File.Exists(to)) File.Move(from, to); }
            catch (Exception ex) { Log.Error("Updater move", ex); }
        }

        public static string StartNew(string exe) { return StartNew(exe, ""); }

        // Starts the (new) exe and tells it which process to wait for; extraArgs are passed on (for example --datadir).
        // Returns null on success, otherwise a message.
        public static string StartNew(string exe, string extraArgs)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, ("--updated " + Process.GetCurrentProcess().Id + " " + (extraArgs ?? "")).Trim());
                psi.UseShellExecute = false;
                psi.WorkingDirectory = Path.GetDirectoryName(exe);
                using (Process p = Process.Start(psi)) { }
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        // First thing at startup: a copy started by "Update now" waits until the old copy has finished closing.
        public static void WaitForPreviousCopy(string[] args)
        {
            int i = Array.IndexOf(args, "--updated");
            int pid;
            if (i < 0 || i + 1 >= args.Length || !int.TryParse(args[i + 1], out pid)) return;
            try { using (Process p = Process.GetProcessById(pid)) p.WaitForExit(45000); }
            catch (Exception) { }
        }

        public static void CleanupAfterUpdate() { CleanupAfterUpdate(Application.ExecutablePath); }

        // Tidies up after an update. An update done by 1.4.9 or older left the replaced exe as .old: that one
        // becomes the rollback copy. A downloaded file that was never used is deleted.
        public static void CleanupAfterUpdate(string exe)
        {
            Discard(exe + ".new");
            string previous = PreviousPath(exe);
            if (File.Exists(exe + ".old"))
            {
                Discard(previous);
                TryMove(exe + ".old", previous);
            }
            TryMove(exe + ".rollback", previous);
        }
    }
}
