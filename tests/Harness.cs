using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace RobloxMultiHub.Tests
{
    // A very small test harness: Check() prints PASS / FAIL, the exit code of the test program is the number of failures.
    static class T
    {
        public static int Passed;
        public static int Failed;
        public static int Skipped;

        public static void Section(string name)
        {
            Console.WriteLine();
            Console.WriteLine("== " + name + " ==");
        }

        public static void Check(string name, bool ok) { Check(name, ok, ""); }

        public static void Check(string name, bool ok, string detail)
        {
            if (ok) { Passed++; Console.WriteLine("PASS " + name); }
            else { Failed++; Console.WriteLine("FAIL " + name + (detail.Length > 0 ? "   <-- " + detail : "")); }
        }

        public static void Skip(string name, string why)
        {
            Skipped++;
            Console.WriteLine("SKIP " + name + " (" + why + ")");
        }

        public static string NewTempDir(string prefix)
        {
            string d = Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            return d;
        }

        public static void DeleteQuietly(string dir)
        {
            try { Directory.Delete(dir, true); } catch (Exception) { }
        }

        // Creates a small file (and its folders) and gives it a last-write time.
        public static string Touch(string path, DateTime time)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "x");
            File.SetLastWriteTime(path, time);
            return path;
        }

        public static string Rel(string root, string path) { return path.Replace(root, "<root>"); }

        // A directory link that the drive search must not follow: a junction on Windows (no admin rights needed),
        // a symbolic link elsewhere. Returns false when it could not be made.
        public static bool TryMakeLink(string link, string target)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo psi = Path.DirectorySeparatorChar == '\\'
                    ? new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c mklink /J \"" + link + "\" \"" + target + "\"")
                    : new System.Diagnostics.ProcessStartInfo("ln", "-s \"" + target + "\" \"" + link + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
                {
                    p.StandardOutput.ReadToEnd();
                    p.StandardError.ReadToEnd();
                    p.WaitForExit();
                }
                return Directory.Exists(link);
            }
            catch (Exception) { return false; }
        }
    }

    // A tiny HTTP server on a free local port, so the downloader can be tested without the internet.
    // Files maps a path ("/ok/RobloxMultiHub.exe") to its bytes; anything else is a 404.
    class TinyServer : IDisposable
    {
        readonly TcpListener listener;
        readonly Thread thread;
        volatile bool stop;
        public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
        readonly Dictionary<string, int> hits = new Dictionary<string, int>();
        public int ChunkDelayMs;            // slows the body down, for the cancel test
        public readonly int Port;

        public TinyServer()
        {
            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Start();
        }

        public string Prefix { get { return "http://127.0.0.1:" + Port + "/"; } }

        public int Hits(string path)
        {
            lock (hits) { int n; return hits.TryGetValue(path, out n) ? n : 0; }
        }

        void Loop()
        {
            while (!stop)
            {
                TcpClient c;
                try { c = listener.AcceptTcpClient(); }
                catch (Exception) { break; }
                ThreadPool.QueueUserWorkItem(delegate { Handle(c); });
            }
        }

        void Handle(TcpClient c)
        {
            try
            {
                using (c)
                {
                    NetworkStream ns = c.GetStream();
                    StringBuilder head = new StringBuilder();
                    byte[] one = new byte[1];
                    while (head.Length < 8192 && ns.Read(one, 0, 1) == 1)
                    {
                        head.Append((char)one[0]);
                        if (head.Length >= 4 && head.ToString(head.Length - 4, 4) == "\r\n\r\n") break;
                    }
                    string[] first = head.ToString().Split('\n')[0].Trim().Split(' ');
                    string path = first.Length > 1 ? first[1] : "/";
                    lock (hits) { int n; hits.TryGetValue(path, out n); hits[path] = n + 1; }
                    byte[] body;
                    bool found = Files.TryGetValue(path, out body);
                    if (!found) body = Encoding.ASCII.GetBytes("not found");
                    byte[] header = Encoding.ASCII.GetBytes((found ? "HTTP/1.1 200 OK" : "HTTP/1.1 404 Not Found")
                        + "\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
                    ns.Write(header, 0, header.Length);
                    for (int off = 0; off < body.Length; off += 16384)
                    {
                        ns.Write(body, off, Math.Min(16384, body.Length - off));
                        if (ChunkDelayMs > 0) Thread.Sleep(ChunkDelayMs);
                    }
                    ns.Flush();
                }
            }
            catch (Exception) { }
        }

        public void Dispose()
        {
            stop = true;
            try { listener.Stop(); } catch (Exception) { }
        }
    }
}
