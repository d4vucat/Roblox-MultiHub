using System;
using System.Collections.Generic;

namespace RobloxMultiHub
{
    // Settings > Export / Import. A settings file holds settings.json and prefs.json, never accounts or cookies.
    // An imported file may come from someone else, so it is not trusted: see Read().
    public static class SettingsTransfer
    {
        const string Marker = "RobloxMultiHub";
        const int Format = 1;

        // describe this PC, or say what was written to Roblox's files here: never taken from a file
        static readonly string[] MachineFields = new string[] { "FirstRunDone", "CustomRobloxPath", "WinW", "WinH", "SplitW",
            "WideLayoutV2", "LaunchDefaultsV2", "WroteClientFile", "WroteFpsCap", "WebhookStatusMsgId" };
        static readonly string[] SecretFields = new string[] { "WebhookUrl", "DiscordBotToken" };
        // whoever owns these receives screenshots or can control the accounts
        static readonly string[] RemoteFields = new string[] { "Webhook", "WebhookUrl", "WebhookStatus", "WebhookShots",
            "DiscordBot", "DiscordBotToken", "DiscordBotChannel", "DiscordBotCmd" };
        static readonly string[] RemoteTargets = new string[] { "WebhookUrl", "DiscordBotToken", "DiscordBotChannel" };

        public class Result
        {
            public AppSettings Settings;
            public Prefs Prefs;
            public string Error;
            public bool HasForeignRemote;                       // the file points alerts or the bot somewhere new
            public List<string> Notes = new List<string>();     // what was deliberately not imported
        }

        public static string Export(AppSettings settings, Prefs prefs, bool includeSecrets, string version)
        {
            Dictionary<string, object> s = ToMap(settings);
            if (!includeSecrets) foreach (string f in SecretFields) s[f] = "";
            Dictionary<string, object> root = new Dictionary<string, object>();
            root["app"] = Marker;
            root["format"] = Format;
            root["version"] = version;
            root["settings"] = s;
            root["prefs"] = ToMap(prefs);
            return Json.To(root);
        }

        // Lays the file over the current settings: a field the file does not have keeps its current value.
        // acceptRemote = false keeps your own webhook and bot setup.
        public static Result Read(string json, AppSettings current, Prefs currentPrefs, bool acceptRemote)
        {
            Result r = new Result();
            try
            {
                if (json == null || json.Length > 2 * 1024 * 1024) { r.Error = "The file is empty or too large."; return r; }
                object root = Json.Parse(json);
                IDictionary<string, object> file = Json.Obj(Json.Get(root, "settings"));
                if (Json.Str(root, "app") != Marker || file == null) { r.Error = "This is not a Roblox MultiHub settings file."; return r; }
                if (Json.Long(root, "format") > Format) { r.Error = "This file was made by a newer MultiHub. Update first."; return r; }

                Dictionary<string, object> mine = ToMap(current);
                foreach (string key in RemoteTargets)
                {
                    string theirs = Json.Str(file, key);
                    if (!string.IsNullOrEmpty(theirs) && theirs != Json.Str(mine, key)) r.HasForeignRemote = true;
                }

                foreach (KeyValuePair<string, object> kv in file)
                {
                    if (!mine.ContainsKey(kv.Key) || Array.IndexOf(MachineFields, kv.Key) >= 0) continue;
                    if (r.HasForeignRemote && !acceptRemote && Array.IndexOf(RemoteFields, kv.Key) >= 0) continue;
                    if (Array.IndexOf(SecretFields, kv.Key) >= 0 && string.IsNullOrEmpty(kv.Value as string)) continue;
                    if (kv.Key == "PlaceLauncherUrl" && !IsRobloxUrl(kv.Value as string))
                    {
                        r.Notes.Add("The place launcher URL in the file is not a roblox.com address, so yours was kept.");
                        continue;
                    }
                    mine[kv.Key] = kv.Value;
                }
                r.Settings = Json.From<AppSettings>(Json.To(mine));
                if (r.Settings.Layout == null) r.Settings.Layout = new LayoutSettings();
                r.Settings.Layout.Monitor = current.Layout.Monitor;       // screens differ from PC to PC
                r.Settings.Layout.MinW = current.Layout.MinW;
                r.Settings.Layout.MinH = current.Layout.MinH;
                if (r.Settings.Groups == null) r.Settings.Groups = new List<string>();
                if (r.Settings.Recent == null) r.Settings.Recent = new List<GameEntry>();
                if (r.Settings.Pinned == null) r.Settings.Pinned = new List<PinnedRect>();
                if (r.Settings.Presets == null) r.Settings.Presets = new List<Preset>();
                if (r.Settings.Gfx == null) r.Settings.Gfx = new GfxSettings();
                if (r.Settings.Macro == null) r.Settings.Macro = new MacroSettings();
                if (r.Settings.Mem == null) r.Settings.Mem = new MemSettings();

                Dictionary<string, object> prefs = ToMap(currentPrefs);
                IDictionary<string, object> theirPrefs = Json.Obj(Json.Get(root, "prefs"));
                if (theirPrefs != null)
                    foreach (KeyValuePair<string, object> kv in theirPrefs)
                        if (prefs.ContainsKey(kv.Key) && kv.Key != "SkippedVersion" && kv.Key != "TrayHintShown" && kv.Key != "TaskIds") prefs[kv.Key] = kv.Value;
                r.Prefs = Json.From<Prefs>(Json.To(prefs));
                r.Prefs.Normalize();
                if (theirPrefs != null && theirPrefs.ContainsKey("Schedules"))
                    foreach (ScheduleItem job in r.Prefs.Schedules)
                        if (job.StartIfClosed || job.WakePc)
                        {
                            job.StartIfClosed = job.WakePc = false;
                            if (r.Notes.Count == 0 || !r.Notes[r.Notes.Count - 1].StartsWith("Imported jobs"))
                                r.Notes.Add("Imported jobs do not create Windows tasks. Tick 'Start MultiHub for this job' again if you want that.");
                        }
            }
            catch (Exception ex) { r.Error = "The file could not be read: " + ex.Message; }
            return r;
        }

        static Dictionary<string, object> ToMap(object o)
        {
            return new Dictionary<string, object>(Json.Obj(Json.Parse(Json.To(o))));
        }

        static bool IsRobloxUrl(string url)
        {
            Uri u;
            return Uri.TryCreate(url, UriKind.Absolute, out u) && u.Scheme == "https"
                && u.Host.EndsWith(".roblox.com", StringComparison.OrdinalIgnoreCase);
        }
    }
}
