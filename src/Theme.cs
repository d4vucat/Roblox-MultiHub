using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    public static class Theme
    {
        public static bool Dark = true;
        public static Color Bg, Panel, Panel2, Border, Text, Muted, Sel;
        public static Color Accent = Color.FromArgb(99, 102, 241);
        public static Color Good = Color.FromArgb(52, 168, 100);
        public static Color Bad = Color.FromArgb(226, 70, 70);
        public static Color Warn = Color.FromArgb(235, 160, 30);
        public static Color Info = Color.FromArgb(70, 150, 235);
        public static Color Purple = Color.FromArgb(165, 105, 230);

        public static readonly Font Base = new Font("Segoe UI", 9F);
        public static readonly Font Bold = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static readonly Font Small = new Font("Segoe UI", 8.25F);
        public static readonly Font Big = new Font("Segoe UI Semibold", 15F);
        public static readonly Font Mono = new Font("Consolas", 8.5F);
        public static readonly Font Stat = new Font("Segoe UI Semibold", 13F);
        public static readonly Font CardName = new Font("Segoe UI Semibold", 10.5F);

        static Theme() { Set(true); }

        public static void Set(bool dark)
        {
            Dark = dark;
            if (dark)
            {
                Bg = Color.FromArgb(21, 23, 28);
                Panel = Color.FromArgb(30, 33, 40);
                Panel2 = Color.FromArgb(40, 44, 53);
                Border = Color.FromArgb(60, 65, 78);
                Text = Color.FromArgb(232, 235, 240);
                Muted = Color.FromArgb(146, 153, 168);
                Sel = Color.FromArgb(54, 62, 98);
            }
            else
            {
                Bg = Color.FromArgb(238, 240, 245);
                Panel = Color.White;
                Panel2 = Color.FromArgb(246, 247, 250);
                Border = Color.FromArgb(205, 210, 220);
                Text = Color.FromArgb(28, 31, 38);
                Muted = Color.FromArgb(98, 106, 124);
                Sel = Color.FromArgb(212, 221, 255);
            }
        }

        // Recursively paints a control tree. Controls carry a role in Tag: "card", "muted", "section", "inset", "rows" ...
        public static void Apply(Control c)
        {
            string tag = c.Tag as string;
            if (tag == null) tag = "";
            NativeTheme.Apply(c);

            if (c is Form)
            {
                c.BackColor = Bg;
                c.ForeColor = Text;
            }
            else if (c is RoundButton || c is GradientButton || c is InfoIcon || c is DarkCombo)
            {
                if (c is DarkCombo)
                {
                    // the typing area of an editable combo (Group, Place ID) is drawn by Windows from these colours
                    c.BackColor = Panel2;
                    c.ForeColor = Text;
                }
                c.Invalidate();                       // these paint themselves from the theme colours
            }
            else if (c is RoundTextBox)
            {
                ((RoundTextBox)c).ApplyColors();
                return;                               // do not restyle the inner text box
            }
            else if (c is ListView)
            {
                c.BackColor = tag == "rows" ? Panel : Panel2;
                c.ForeColor = Text;
                ((ListView)c).BorderStyle = BorderStyle.None;
                c.Invalidate();
            }
            else if (c is TextBox)
            {
                c.BackColor = tag == "log" ? Panel : Panel2;
                c.ForeColor = Text;
                if (!(c.Parent is NumericUpDown)) ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
            }
            else if (c is ComboBox)
            {
                c.BackColor = Panel2;
                c.ForeColor = Text;
                ((ComboBox)c).FlatStyle = FlatStyle.Flat;
            }
            else if (c is NumericUpDown)
            {
                c.BackColor = Panel2;
                c.ForeColor = Text;
            }
            else if (c is Button)
            {
                Button b = (Button)c;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 1;
                b.BackColor = Panel2;
                b.ForeColor = Text;
                b.FlatAppearance.BorderColor = Border;
            }
            else if (c is CheckBox || c is RadioButton)
            {
                c.ForeColor = tag == "muted" ? Muted : Text;
                c.BackColor = Color.Transparent;
            }
            else if (c is Label)
            {
                Color fc = Text;
                if (tag == "muted") fc = Muted;
                else if (tag == "section") fc = Accent;
                else if (tag == "good") fc = Good;
                else if (tag == "bad") fc = Bad;
                else if (tag == "warn") fc = Warn;
                c.ForeColor = fc;
                c.BackColor = Color.Transparent;
            }
            else if (c is SplitContainer)
            {
                c.BackColor = Bg;
            }
            else if (c is Panel || c is TableLayoutPanel || c is FlowLayoutPanel)
            {
                if (tag == "card") c.BackColor = Panel;
                else if (tag == "card2") c.BackColor = Panel2;
                else if (tag == "panel2") c.BackColor = Panel2;
                else if (tag == "line") c.BackColor = Border;
                else if (tag == "accent") c.BackColor = Accent;
                else if (tag == "preview") c.BackColor = Bg;
                else c.BackColor = Bg;
                c.ForeColor = Text;
            }

            foreach (Control child in c.Controls) Apply(child);
        }
    }

    public class BufferedListView : ListView
    {
        public BufferedListView()
        {
            DoubleBuffered = true;
        }
    }

    public class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    public class DarkColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.Panel; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.Accent; } }
        public override Color MenuItemSelected { get { return Theme.Sel; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.Sel; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.Sel; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Panel; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Panel; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Panel; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
    }

    // Generic owner-drawn look for the simple lists on the pages.
    public static class ListStyle
    {
        public static void Attach(ListView lv)
        {
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.OwnerDraw = true;
            lv.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            lv.DrawColumnHeader += DrawHeader;
            lv.DrawItem += delegate(object s, DrawListViewItemEventArgs e) { };
            lv.DrawSubItem += DrawSub;
            lv.ClientSizeChanged += delegate { FitLast(lv); };
            lv.HandleCreated += delegate { FitLast(lv); };
        }

        // The last column takes the remaining width, so no light header strip is left on the right.
        static void FitLast(ListView lv)
        {
            if (lv.Columns.Count == 0) return;
            int used = 0;
            for (int i = 0; i < lv.Columns.Count - 1; i++) used += lv.Columns[i].Width;
            int w = lv.ClientSize.Width - used;
            if (w < 40) w = 40;
            ColumnHeader last = lv.Columns[lv.Columns.Count - 1];
            if (last.Width != w) last.Width = w;
        }

        static void DrawHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Theme.Panel)) e.Graphics.FillRectangle(b, e.Bounds);
            using (Pen p = new Pen(Theme.Border)) e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Theme.Bold, Rectangle.Inflate(e.Bounds, -6, 0), Theme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        static void DrawSub(object sender, DrawListViewSubItemEventArgs e)
        {
            Color bg = e.Item.Selected ? Theme.Sel : (e.ItemIndex % 2 == 0 ? Theme.Panel2 : Theme.Panel);
            using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Theme.Base, Rectangle.Inflate(e.Bounds, -6, 0), e.Item.ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // Small factory helpers so the page code stays readable.
    public static class Ui
    {
        public static readonly ToolTip Tips = MakeTips();

        static ToolTip MakeTips()
        {
            ToolTip t = new ToolTip();
            t.OwnerDraw = true;
            t.InitialDelay = 250;
            t.ReshowDelay = 100;
            t.AutoPopDelay = 30000;
            t.ShowAlways = true;
            t.Popup += TipPopup;
            t.Draw += TipDraw;
            return t;
        }

        static void TipPopup(object sender, PopupEventArgs e)
        {
            ToolTip t = (ToolTip)sender;
            string text = e.AssociatedControl == null ? "" : t.GetToolTip(e.AssociatedControl);
            Size sz = TextRenderer.MeasureText(text, Theme.Base, new Size(360, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            e.ToolTipSize = new Size(sz.Width + 26, sz.Height + 20);
        }

        static void TipDraw(object sender, DrawToolTipEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Theme.Panel2)) e.Graphics.FillRectangle(b, e.Bounds);
            using (Pen p = new Pen(Theme.Accent)) e.Graphics.DrawRectangle(p, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
            TextRenderer.DrawText(e.Graphics, e.ToolTipText, Theme.Base, new Rectangle(13, 10, e.Bounds.Width - 26, e.Bounds.Height - 20), Theme.Text,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }

        public static Label Lbl(string text, string tag)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Tag = tag;
            l.Font = tag == "section" ? Theme.Bold : (tag == "muted" ? Theme.Small : (tag == "title" ? Theme.Big : Theme.Base));
            return l;
        }

        // Fixed-width caption in front of a control, so inputs line up.
        public static Label Fld(string text, int width)
        {
            Label l = Lbl(text, "");
            l.AutoSize = false;
            l.Width = width;
            l.Height = 22;
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        public static RoundButton Btn(string text, int width, EventHandler click, string kind)
        {
            RoundButton b = new RoundButton();
            b.Kind = kind ?? "";
            b.Tag = kind ?? "";
            b.Text = Lang.T(text);        // every button is translatable without touching call sites
            b.FitText(width);
            if (click != null) b.Click += click;
            return b;
        }

        public static RoundTextBox Txt(int width, string text)
        {
            RoundTextBox t = new RoundTextBox();
            t.Width = width;
            t.Text = text ?? "";
            return t;
        }

        public static NumericUpDown Num(int min, int max, int value, int width)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = min;
            n.Maximum = max;
            n.Value = Math.Max(min, Math.Min(max, value));
            n.Width = width;
            n.Font = Theme.Base;
            return n;
        }

        public static CheckBox Chk(string text, bool value, string tip)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.Checked = value;
            c.Font = Theme.Base;
            if (!string.IsNullOrEmpty(tip)) Tips.SetToolTip(c, tip);
            return c;
        }

        public static RadioButton Rad(string text, bool value, string tip)
        {
            RadioButton r = new RadioButton();
            r.Text = text;
            r.AutoSize = true;
            r.Checked = value;
            r.Font = Theme.Base;
            if (!string.IsNullOrEmpty(tip)) Tips.SetToolTip(r, tip);
            return r;
        }

        public static DarkCombo Cmb(int width, params string[] items)
        {
            DarkCombo c = new DarkCombo();
            c.Width = width;
            foreach (string s in items) c.Items.Add(s);
            if (c.Items.Count > 0) c.SelectedIndex = 0;
            return c;
        }

        public static ContextMenuStrip Menu()
        {
            ContextMenuStrip m = new ContextMenuStrip();
            m.Renderer = new ToolStripProfessionalRenderer(new DarkColors());
            m.BackColor = Theme.Panel;
            m.ForeColor = Theme.Text;
            m.Font = Theme.Base;
            return m;
        }

        public static ToolStripMenuItem Item(string text, EventHandler click)
        {
            ToolStripMenuItem i = new ToolStripMenuItem(text);
            i.BackColor = Theme.Panel;
            i.ForeColor = Theme.Text;
            if (click != null) i.Click += click;
            return i;
        }
    }

    // Sequential top-to-bottom layout inside a scrolling panel.
    // Every call adds one "item" that knows how to place itself for a given width, so a page can be laid out
    // again when the pane changes size (rows wrap, wide controls stretch) or when a search hides rows.
    public class PageBuilder
    {
        public readonly Panel Host;
        public int Y = 16;
        public const int PadX = 22;
        public int Width;                       // the design width the page is first built for
        public static float Dpi = 1f;           // set once the window has been DPI scaled

        const int MaxContent = 900;             // wider than this, lines get hard to follow

        class Item
        {
            public List<Control> Controls = new List<Control>();
            public Func<int, int, int> Place;   // (y, content width) -> y of the next item
            public string Text = "";            // what the search looks through
            public int Section;                 // 0 = the page header
            public bool IsHeading, Sticky;
        }

        readonly List<Item> items = new List<Item>();
        readonly Dictionary<int, string> sectionNames = new Dictionary<int, string>();
        int section;
        string query = "";
        int laidOutWidth = -1;
        float laidOutDpi = -1f;
        bool busy;

        public PageBuilder(Panel host, int width)
        {
            Host = host;
            Width = width;
            host.AutoScroll = true;
            host.ClientSizeChanged += delegate { Reflow(false); };
            host.VisibleChanged += delegate { if (host.Visible) Reflow(false); };
        }

        static int S(int v) { return (int)Math.Round(v * Dpi); }

        // Children of a scrolled panel are positioned relative to the scroll offset.
        void Put(Control c, int x, int y)
        {
            Point o = Host.AutoScrollPosition;
            c.Location = new Point(x + o.X, y + o.Y);
        }

        Item Add(Item it, params Control[] cs)
        {
            it.Section = section;
            foreach (Control c in cs)
            {
                it.Controls.Add(c);
                Host.Controls.Add(c);
                it.Text += " " + TextOf(c);
            }
            items.Add(it);
            Y = it.Place(Y, Width - PadX * 2);
            return it;
        }

        static string TextOf(Control c)
        {
            if (c is RoundTextBox || c is NumericUpDown) return "";     // the user's values are not option names
            string t = c is ComboBox ? "" : c.Text;
            ComboBox cb = c as ComboBox;
            if (cb != null) foreach (object o in cb.Items) t += " " + o;
            foreach (Control child in c.Controls) t += " " + TextOf(child);
            return t;
        }

        static int WrappedHeight(string text, int width)
        {
            return TextRenderer.MeasureText(text, Theme.Small, new Size(width, 10000),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height + 6;
        }

        public void Title(string title, string subtitle)
        {
            Label t = Ui.Lbl(Lang.T(title), "title");
            Item it = new Item();
            it.Sticky = true;
            it.Place = delegate(int y, int w) { Put(t, S(PadX), y); return y + S(38); };
            Add(it, t);
            if (!string.IsNullOrEmpty(subtitle)) Note(subtitle);
        }

        public void Section(string text)
        {
            section++;
            sectionNames[section] = Lang.T(text) + " " + text;
            Panel bar = new Panel();          // small accent tab in front of the heading, for a bit of colour
            bar.Tag = "accent";
            bar.Size = new Size(4, 16);
            Label l = Ui.Lbl(Lang.T(text), "section");
            Panel line = new Panel();
            line.Tag = "line";
            line.Height = 1;
            line.Width = Width - PadX * 2;
            Item it = new Item();
            it.IsHeading = true;
            it.Place = delegate(int y, int w)
            {
                y += S(14);
                Put(bar, S(PadX), y + S(2));
                Put(l, S(PadX + 12), y);
                y += Math.Max(S(24), l.Height + S(4));
                line.Width = w;
                Put(line, S(PadX), y);
                return y + S(12);
            };
            Add(it, bar, l, line);
        }

        // Plain wrapped paragraph (page subtitles and the rare free text).
        public Label Note(string text)
        {
            Label l = Ui.Lbl(text, "muted");
            l.AutoSize = false;
            Item it = new Item();
            it.Sticky = section == 0;
            it.Place = delegate(int y, int w)
            {
                l.Size = new Size(w, WrappedHeight(l.Text, w));
                Put(l, S(PadX), y);
                return y + l.Height + S(4);
            };
            Add(it, l);
            return l;
        }

        // Places controls left to right and starts a new line when the next one would not fit. A text box gives
        // up width (or takes some) first. Returns the y below the last line.
        int PlaceRow(Control[] cs, int[] design, InfoIcon icon, int y, int width)
        {
            List<Control> all = new List<Control>(cs);
            if (icon != null) all.Add(icon);
            int fixedWidth = 0, flexible = -1;
            for (int i = 0; i < all.Count; i++)
            {
                if (i < cs.Length && all[i] is RoundTextBox && flexible < 0) flexible = i;
                else fixedWidth += all[i].Width;
                if (i > 0) fixedWidth += S(10);
            }
            if (flexible >= 0)
            {
                int wanted = S(design[flexible]);
                int low = Math.Min(wanted, S(170)), high = wanted * 3 / 2;
                all[flexible].Width = Math.Max(low, Math.Min(high, width - fixedWidth));
            }

            int left = S(PadX), x = left;
            List<Control> line = new List<Control>();
            foreach (Control c in all)
            {
                Fit(c, width);
                int gap = c == icon ? S(8) : S(10);
                if (line.Count > 0 && x + c.Width > left + width)
                {
                    y = FlushLine(line, y) + S(6);
                    x = left;
                }
                line.Add(c);
                Put(c, x, y);
                x += c.Width + gap;
            }
            return FlushLine(line, y);
        }

        // the size a control had before it was first narrowed, to give it back when the pane widens
        readonly Dictionary<Control, Size> fullSize = new Dictionary<Control, Size>();

        // Nothing may be wider than the page: long texts wrap, wide drop-downs and buttons narrow.
        void Fit(Control c, int width)
        {
            if (c is CheckBox || c is RadioButton)
            {
                ButtonBase toggle = (ButtonBase)c;
                Size natural = toggle.GetPreferredSize(Size.Empty);
                toggle.AutoSize = false;
                if (natural.Width > width)
                {
                    int text = TextRenderer.MeasureText(toggle.Text, toggle.Font, new Size(width - S(24), 10000), TextFormatFlags.WordBreak).Height;
                    toggle.Size = new Size(width, Math.Max(natural.Height, text + S(6)));
                }
                else
                {
                    toggle.Size = natural;
                    toggle.AutoSize = true;
                }
                return;
            }
            Label label = c as Label;
            if (label != null && label.AutoSize) { label.MaximumSize = new Size(width, 0); return; }

            Size full;
            if (!fullSize.TryGetValue(c, out full))
            {
                if (c.Width <= width) return;
                fullSize[c] = full = c.Size;
            }
            if (full.Width <= width) c.Size = full;
            else
            {
                c.Width = width;
                if (label != null) c.Height = Math.Max(full.Height, WrappedHeight(label.Text, width));
            }
        }

        // Centres the controls of one line vertically and returns the line's bottom.
        int FlushLine(List<Control> line, int y)
        {
            int h = 0;
            foreach (Control c in line) h = Math.Max(h, c.Height);
            foreach (Control c in line) c.Top = y + Host.AutoScrollPosition.Y + (h - c.Height) / 2;
            line.Clear();
            return y + h;
        }

        Item AddRow(Control[] cs, string tip, int after, string caption)
        {
            InfoIcon icon = string.IsNullOrEmpty(tip) ? null : new InfoIcon(tip);
            Label cap = null;
            if (icon == null && !string.IsNullOrEmpty(caption))
            {
                cap = Ui.Lbl(Lang.T(caption), "muted");
                cap.AutoSize = false;
                cap.AutoEllipsis = true;
                cap.Height = TextRenderer.MeasureText(" Agypj", Theme.Small, new Size(1000, 100),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Height + 2;
            }
            int[] design = new int[cs.Length];
            for (int i = 0; i < cs.Length; i++) design[i] = cs[i].Width;
            Item it = new Item();
            it.Text = " " + caption + " " + tip;
            it.Place = delegate(int y, int w)
            {
                y = PlaceRow(cs, design, icon, y, w) + S(after);
                if (cap != null)
                {
                    cap.Width = w;
                    Put(cap, S(PadX + 2), y);
                    y += cap.Height + S(9);
                }
                return y;
            };
            List<Control> own = new List<Control>(cs);
            if (icon != null) own.Add(icon);
            if (cap != null) own.Add(cap);
            return Add(it, own.ToArray());
        }

        // Controls on one line, no description.
        public void Row(params Control[] cs) { AddRow(cs, null, 8, null); }

        // Controls on one line with an (i) hover explanation. The label underneath is GONE: the
        // tooltip already explains the option, a second line under every control was pure clutter.
        // shortText is only shown when there is no tooltip to carry the meaning.
        public void Opt(string shortText, string tip, params Control[] cs) { AddRow(cs, tip, 12, shortText); }

        // A row with an (i) but no description line.
        public void RowTip(string tip, params Control[] cs) { AddRow(cs, tip, 8, null); }

        // A short line of text with an (i) at its end.
        public void Hint(string shortText, string tip)
        {
            AddRow(new Control[] { Ui.Lbl(shortText, "muted") }, tip, 8, null);
        }

        // A block of its own (list, preview, status line). One that filled the design width keeps filling the pane.
        public void Add(Control c)
        {
            bool fill = c.Width >= Width - PadX * 2 - 4;
            Item it = new Item();
            it.Place = delegate(int y, int w)
            {
                if (fill && c.Width != w) { c.Width = w; c.Invalidate(); }
                else if (!fill) Fit(c, w);
                Put(c, S(PadX), y);
                return y + c.Height + S(8);
            };
            Add(it, c);
        }

        public void Gap(int n)
        {
            Item it = new Item();
            it.Place = delegate(int y, int w) { return y + S(n); };
            Add(it);
        }

        // Keeps the item added last visible while a search is active (the search box itself).
        public void KeepLastVisible() { if (items.Count > 0) items[items.Count - 1].Sticky = true; }

        // Shows only the rows whose text (or section name) contains every word. Returns the number of matching rows.
        public int Filter(string text)
        {
            query = (text ?? "").Trim();
            int matches = 0;
            Dictionary<int, bool> sectionsShown = new Dictionary<int, bool>();
            Dictionary<Item, bool> shown = new Dictionary<Item, bool>();
            foreach (Item it in items)
            {
                if (it.IsHeading) continue;
                bool hit = query.Length == 0 || it.Sticky || Matches(it);
                shown[it] = hit;
                if (hit && !it.Sticky) { matches++; sectionsShown[it.Section] = true; }
            }
            Host.SuspendLayout();
            foreach (Item it in items)
            {
                bool visible = it.IsHeading ? query.Length == 0 || sectionsShown.ContainsKey(it.Section) : shown[it];
                foreach (Control c in it.Controls) c.Visible = visible;
                hidden[it] = !visible;
            }
            Host.ResumeLayout();
            if (Host.AutoScroll) Host.AutoScrollPosition = Point.Empty;
            Reflow(true);
            return matches;
        }

        readonly Dictionary<Item, bool> hidden = new Dictionary<Item, bool>();

        bool Matches(Item it)
        {
            string name;
            sectionNames.TryGetValue(it.Section, out name);
            string hay = it.Text + " " + name;
            foreach (string word in query.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (hay.IndexOf(word, StringComparison.CurrentCultureIgnoreCase) < 0) return false;
            return true;
        }

        // Lays the page out again for the pane's current width.
        public void Reflow(bool force)
        {
            if (busy || Host.IsDisposed) return;
            int client = Host.ClientSize.Width;
            if (client < S(280)) return;                  // not sized yet (a page that was never shown)
            if (!force && client == laidOutWidth && Dpi == laidOutDpi) return;
            busy = true;
            try
            {
                // a second pass when the vertical scrollbar appeared or went away and changed the width
                for (int pass = 0; pass < 3; pass++)
                {
                    client = Host.ClientSize.Width;
                    laidOutWidth = client;
                    laidOutDpi = Dpi;
                    int width = Math.Max(S(260), Math.Min(S(MaxContent), client - S(PadX) * 2));
                    Host.SuspendLayout();
                    int y = S(16);
                    foreach (Item it in items)
                    {
                        bool gone;
                        if (hidden.TryGetValue(it, out gone) && gone) continue;
                        y = it.Place(y, width);
                    }
                    Host.ResumeLayout(true);
                    if (Host.ClientSize.Width == client) break;
                }
            }
            finally { busy = false; }
        }
    }
}
