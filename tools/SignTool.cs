using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace RobloxMultiHub.Tools
{
    // Runs on YOUR PC, never in CI:  keygen <key file> <src\UpdateKey.cs>  |  sign <key file> <exe>
    static class SignTool
    {
        static int Main(string[] args)
        {
            try
            {
                if (args.Length == 3 && args[0] == "keygen") return KeyGen(args[1], args[2]);
                if (args.Length == 3 && args[0] == "sign") return Sign(args[1], args[2]);
                Console.WriteLine("usage: SignTool keygen <key file> <UpdateKey.cs>\n       SignTool sign <key file> <exe>");
                return 2;
            }
            catch (Exception ex) { Console.WriteLine("Error: " + ex.Message); return 1; }
        }

        static string Ask(string prompt)
        {
            Console.Write(prompt);
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                ConsoleKeyInfo k = Console.ReadKey(true);
                if (k.Key == ConsoleKey.Enter) break;
                if (k.Key == ConsoleKey.Backspace) { if (sb.Length > 0) sb.Length--; }
                else if (!char.IsControl(k.KeyChar)) sb.Append(k.KeyChar);
            }
            Console.WriteLine();
            return sb.ToString();
        }

        static int KeyGen(string keyFile, string source)
        {
            if (File.Exists(keyFile))
            {
                // never replace a key: builds that carry its public half would refuse every later update
                Console.WriteLine("A key already exists at " + keyFile + ". Delete it yourself if you really want a new one.");
                return 1;
            }
            string code = File.ReadAllText(source);
            Regex slot = new Regex("PublicKey = \"[^\"]*\";");
            if (!slot.IsMatch(code)) { Console.WriteLine("No PublicKey line found in " + source); return 1; }
            string password = Ask("Choose a password for the key (8 characters or more): ");
            if (password.Length < 8 || Ask("Type it again: ") != password) { Console.WriteLine("Too short, or the two do not match."); return 1; }
            string secret, open;
            UpdateSignature.NewKey(out secret, out open);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(keyFile)));
            File.WriteAllBytes(keyFile, Store.Encrypt(Encoding.UTF8.GetBytes(secret), password));
            File.WriteAllText(source, slot.Replace(code, "PublicKey = \"" + open + "\";", 1));
            Console.WriteLine("\nPrivate key: " + keyFile + "\n  Keep a copy offline. Without it you cannot sign updates for builds that carry the public key.");
            Console.WriteLine("Public key written to " + source + " - commit that file.");
            return 0;
        }

        static int Sign(string keyFile, string exe)
        {
            string version = (FileVersionInfo.GetVersionInfo(exe).ProductVersion ?? "").Trim();
            if (version.Length == 0) { Console.WriteLine("The exe has no version."); return 1; }
            string secret = Store.Decrypt(File.ReadAllBytes(keyFile), Ask("Key password: "));
            string hash = Hash(exe);
            string signature = UpdateSignature.Sign(secret, version, hash);
            if (UpdateKey.PublicKey.Length == 0 || !UpdateSignature.Verify(UpdateKey.PublicKey, version, hash, signature))
            {
                Console.WriteLine("This key does not match the public key in src\\UpdateKey.cs, so the app would refuse the signature.");
                return 1;
            }
            File.WriteAllText(exe + ".sha256", hash + "  " + Path.GetFileName(exe) + "\n", Encoding.ASCII);
            File.WriteAllText(exe + ".sig", signature + "\n", Encoding.ASCII);
            Console.WriteLine("Signed version " + version);
            return 0;
        }

        static string Hash(string file)
        {
            using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            using (FileStream fs = File.OpenRead(file))
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }
    }
}
