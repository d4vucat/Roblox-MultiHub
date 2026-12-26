using System.Drawing;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    public enum UpdateChoice { Later, Install, Page, Skip }

    // "A new version is available": what is new, and what to do about it.
    public static class UpdateDialog
    {
        public static UpdateChoice Ask(IWin32Window owner, UpdateInfo u, int running)
        {
            UpdateChoice choice = UpdateChoice.Later;
            using (Form f = Dialogs.Make("Update available", 600, 470))
            {
                Dialogs.Put(f, Ui.Lbl("Version " + u.Latest + (u.PreRelease ? " (pre-release)" : "") + " is available", "section"), 16, 14);
                Dialogs.Put(f, Ui.Lbl("You have " + u.Current + ". What is new:", "muted"), 16, 40);

                TextBox notes = new TextBox();
                notes.Multiline = true;
                notes.ReadOnly = true;
                notes.ScrollBars = ScrollBars.Vertical;
                notes.Text = u.Notes.Length > 0 ? u.Notes : "This release has no notes.";
                notes.Size = new Size(568, 290);
                Dialogs.Put(f, notes, 16, 64);

                Label info = Ui.Lbl(u.CanSelfUpdate
                    ? "Update now downloads the program, checks its SHA-256 and restarts. Restarting closes every Roblox window"
                        + (running > 0 ? " (" + running + " running now)." : ".")
                    : u.MissingSignature ? "This release is not signed (yet), so it cannot be installed from here. Use the download page."
                    : "This release has no files that can be installed from here. Use the download page.", "muted");
                info.AutoSize = false;
                info.Size = new Size(568, 40);
                Dialogs.Put(f, info, 16, 364);

                int x = f.ClientSize.Width - 16;
                Button later = AddButton(f, "Not now", "", ref x, delegate { choice = UpdateChoice.Later; });
                AddButton(f, "Skip this version", "", ref x, delegate { choice = UpdateChoice.Skip; });
                AddButton(f, "Download page", u.CanSelfUpdate ? "" : "primary", ref x, delegate { choice = UpdateChoice.Page; });
                if (u.CanSelfUpdate) AddButton(f, "Update now", "primary", ref x, delegate { choice = UpdateChoice.Install; });
                f.CancelButton = later;
                Theme.Apply(f);
                f.ActiveControl = later;          // Enter must not start an install by accident
                notes.SelectionLength = 0;
                f.ShowDialog(owner);
            }
            return choice;
        }

        // Buttons are laid out from the right edge; clicking one closes the dialog.
        static Button AddButton(Form f, string text, string kind, ref int right, System.EventHandler click)
        {
            Button b = Ui.Btn(text, 90, click, kind);
            b.DialogResult = DialogResult.OK;
            right -= b.Width;
            Dialogs.Put(f, b, right, f.ClientSize.Height - 46);
            right -= 10;
            return b;
        }
    }
}
