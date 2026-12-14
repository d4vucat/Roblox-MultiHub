using System;
using System.IO;

namespace RobloxMultiHub
{
    // Settings > "Make portable...": turns portable mode on (and off) without creating files by hand.
    // Portable mode itself is decided at startup by Store.ResolveDataDir (--datadir, or a portable.txt next to the exe).
    public static class Portable
    {
        public static string MarkerPath(string exeDir) { return Path.Combine(exeDir, "portable.txt"); }

        // Copies the current data folder into <exeDir>\Data (a file that is already there is never overwritten) and
        // creates portable.txt next to the exe. The log file is not copied because it is in use.
        // Returns null on success, otherwise a message. The original data is left where it was.
        public static string Enable(string exeDir, string currentDir, out string dataDir)
        {
            dataDir = Path.Combine(exeDir, "Data");
            string why;
            if (!Store.CanUseDir(dataDir, out why)) return "The folder " + dataDir + " cannot be used: " + why;
            try
            {
                if (Directory.Exists(currentDir)) CopyTree(currentDir, dataDir);
                string marker = MarkerPath(exeDir);
                if (!File.Exists(marker))
                    File.WriteAllText(marker,
                        "# Portable mode: MultiHub keeps its data in the Data folder next to the exe.\r\n" +
                        "# Delete this file to go back to %AppData%\\RobloxMultiHub.\r\n" +
                        "# To use another folder, write its path on a line of its own below.\r\n");
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        // Deletes portable.txt so the next start uses %AppData%\RobloxMultiHub again. The Data folder is left alone.
        // Returns null on success, otherwise a message.
        public static string Disable(string exeDir)
        {
            try
            {
                string marker = MarkerPath(exeDir);
                if (File.Exists(marker)) File.Delete(marker);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from))
            {
                string name = Path.GetFileName(f);
                if (string.Equals(name, "log.txt", StringComparison.OrdinalIgnoreCase)) continue;
                string dest = Path.Combine(to, name);
                if (!File.Exists(dest)) File.Copy(f, dest);
            }
            foreach (string d in Directory.GetDirectories(from))
            {
                if (IsSameOrParent(d, to)) continue;       // never copy a folder into itself
                CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
            }
        }

        // True when 'path' is 'folder' or lies somewhere below it.
        static bool IsSameOrParent(string folder, string path)
        {
            char sep = Path.DirectorySeparatorChar;
            string f = Path.GetFullPath(folder).TrimEnd(sep, Path.AltDirectorySeparatorChar);
            string p = Path.GetFullPath(path).TrimEnd(sep, Path.AltDirectorySeparatorChar);
            return string.Equals(f, p, StringComparison.OrdinalIgnoreCase) || p.StartsWith(f + sep, StringComparison.OrdinalIgnoreCase);
        }
    }
}
