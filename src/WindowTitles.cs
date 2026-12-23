using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace RobloxMultiHub
{
    // Builds the title a Roblox window gets: the account's own pattern, or the global one.
    public static class WindowTitles
    {
        public const string DefaultTemplate = "Roblox - {name}";
        public const string Placeholders = "{name} {username} {alias} {display} {group} {index}";
        const int MaxLength = 120;
        static readonly Regex Token = new Regex(@"\{(name|username|alias|display|group|index)\}", RegexOptions.IgnoreCase);

        public static string Format(string template, Account a, int index)
        {
            if (string.IsNullOrEmpty(template) || template.Trim().Length == 0) template = DefaultTemplate;
            bool missing = false;
            string text = Token.Replace(template, delegate(Match m)
            {
                string v;
                switch (m.Groups[1].Value.ToLowerInvariant())
                {
                    case "name": v = AppState.Name(a); break;
                    case "username": v = a.Username; break;
                    case "alias": v = a.Alias; break;
                    case "display": v = a.DisplayName; break;
                    case "group": v = a.Group; break;
                    default: v = index.ToString(CultureInfo.InvariantCulture); break;
                }
                if (string.IsNullOrEmpty(v)) { missing = true; return ""; }
                return v;
            });

            StringBuilder sb = new StringBuilder();
            foreach (char c in text) sb.Append(char.IsControl(c) ? ' ' : c);
            text = sb.ToString();
            if (missing)
            {
                // tidy what an empty placeholder leaves behind: "()", "[]", doubled or dangling separators
                text = Regex.Replace(text, @"\(\s*\)|\[\s*\]", "");
                text = Regex.Replace(text, @"([-|:])(\s*[-|:])+", "$1");
                text = text.Trim().Trim('-', '|', ':');
            }
            text = Regex.Replace(text, @"\s{2,}", " ").Trim();
            if (text.Length == 0) text = "Roblox";
            return text.Length > MaxLength ? text.Substring(0, MaxLength) : text;
        }

        public static string For(Account a, Prefs prefs, int index)
        {
            string own = prefs.AccountTitle(a.Id);
            return Format(own.Trim().Length > 0 ? own : prefs.TitleTemplate, a, index);
        }
    }
}
