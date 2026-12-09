// Druhá lišta: volby právě zvoleného nástroje (tloušťka, obrys/výplň, hlava šipky, písmo, styl bubliny…).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Model;

namespace PaintBoy.UI
{
    sealed class OptionsBar
    {
        public readonly ToolStrip Strip = new ToolStrip();
        readonly MainForm F;
        readonly Dictionary<string, List<ToolStripItem>> groups = new Dictionary<string, List<ToolStripItem>>();
        readonly Dictionary<string, Action> builders = new Dictionary<string, Action>();     // skupina se staví až při prvním zobrazení (start)
        readonly Dictionary<string, ToolStripItem> anchors = new Dictionary<string, ToolStripItem>();
        string building;
        readonly List<(ToolStripButton b, string key, string val)> toggles = new List<(ToolStripButton, string, string)>();
        readonly ToolStripLabel title = new ToolStripLabel { Font = Ui.Bold };
        ToolStripComboBox width, font, size, back, bubble, tol, nsize, ssize, rstrength;
        NumericUpDown next;
        ToolStripLabel redactWarn;
        string widthKey;
        bool syncing;

        static readonly Dictionary<string, string[]> map = new Dictionary<string, string[]>
        {
            ["select"] = new[] { "selops" }, ["crop"] = new[] { "crop" },
            ["pencil"] = new[] { "width" }, ["pen"] = new[] { "width" }, ["marker"] = new[] { "width" }, ["eraser"] = new[] { "width" },
            ["highlighter"] = new[] { "width", "hl" }, ["fill"] = new[] { "tol" }, ["picker"] = new string[0],
            ["text"] = new[] { "font", "back", "symbol", "shadow" }, ["bubble"] = new[] { "bubble", "width", "font", "symbol", "shadow" },
            ["arrow"] = new[] { "width", "head", "dash", "shadow" }, ["line"] = new[] { "width", "dash", "shadow" },
            ["rect"] = new[] { "width", "fill", "round", "dash", "shadow" }, ["ellipse"] = new[] { "width", "fill", "dash", "shadow" },
            ["polygon"] = new[] { "width", "fill", "dash", "shadow" }, ["number"] = new[] { "number", "shadow" },
            ["stamp"] = new[] { "stamp", "shadow" }, ["redact"] = new[] { "redact" },
        };

        static readonly Dictionary<string, string> widthKeys = new Dictionary<string, string>
        {
            ["pencil"] = "width.pencil", ["pen"] = "width.pen", ["marker"] = "width.marker", ["highlighter"] = "width.highlighter", ["eraser"] = "width.eraser",
            ["rect"] = "width.shape", ["ellipse"] = "width.shape", ["polygon"] = "width.shape", ["arrow"] = "width.arrow", ["line"] = "width.line", ["bubble"] = "width.bubble",
        };

        public OptionsBar(MainForm f)
        {
            F = f;
            Strip.Renderer = MainForm.Renderer;
            Strip.GripStyle = ToolStripGripStyle.Hidden;
            Strip.ImageScalingSize = new Size(Glyphs.IconSize, Glyphs.IconSize);
            Strip.Padding = new Padding(Ui.S(6), Ui.S(1), Ui.S(4), Ui.S(1));
            Strip.Items.Add(title);
            Build();
        }

        List<ToolStripItem> G(string name) { if (!groups.TryGetValue(name, out var l)) groups[name] = l = new List<ToolStripItem>(); return l; }

        void Put(string group, ToolStripItem it)
        {
            var g = G(group);
            var after = g.Count > 0 ? g[g.Count - 1] : anchors[group];
            Strip.Items.Insert(Strip.Items.IndexOf(after) + 1, it);
            g.Add(it);
        }

        void Sep(string group) { }

        /// <summary>Zaregistruje skupinu: na liště je hned jen oddělovač, ovládací prvky vzniknou při prvním použití.</summary>
        void Group(string name, Action build)
        {
            var sep = new ToolStripSeparator { Available = false };
            Strip.Items.Add(sep);
            anchors[name] = sep;
            builders[name] = build;
        }

        void Ensure(string name)
        {
            if (!builders.TryGetValue(name, out var b)) return;
            builders.Remove(name);
            G(name).Insert(0, anchors[name]);
            b();
        }
        void Lbl(string group, string text) => Put(group, new ToolStripLabel(text) { ForeColor = Theme.Ink2 });

        ToolStripButton Toggle(string group, string icon, string tip, string key, string val, string text = null)
        {
            var b = new ToolStripButton
            {
                Image = icon != null ? Glyphs.Get(icon, Glyphs.IconSize) : null, Text = text, ToolTipText = tip,
                DisplayStyle = icon != null ? ToolStripItemDisplayStyle.Image : ToolStripItemDisplayStyle.Text, AccessibleName = tip
            };
            b.Click += (s, e) =>
            {
                string v = val;
                if (val == null) v = Settings.Bool(key) ? "false" : "true";
                Settings.Set(key, v);
                SyncToggles(); Changed();
            };
            toggles.Add((b, key, val));
            Put(group, b);
            return b;
        }

        ToolStripComboBox Combo(string group, int w, IEnumerable<object> items, bool editable, Action<string> apply, string tip)
        {
            var c = new ToolStripComboBox { AutoSize = false, Width = Ui.S(w), DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.System, ToolTipText = tip };
            c.Items.AddRange(items.ToArray());
            c.SelectedIndexChanged += (s, e) => { if (!syncing) { apply(c.Text); Changed(); } };
            c.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { apply(c.Text); Changed(); F.Canvas.Focus(); e.SuppressKeyPress = true; } };
            c.Leave += (s, e) => { if (!syncing && editable) { apply(c.Text); Changed(); } };
            Put(group, c);
            return c;
        }

        static int Num(string s, int def) => int.TryParse(new string((s ?? "").Where(char.IsDigit).ToArray()), out int v) ? v : def;

        void Build()
        {
            // tloušťka
            Group("width", () =>
            {
                Sep("width"); Lbl("width", "Tloušťka");
                width = Combo("width", 52, new object[] { 1, 2, 3, 4, 5, 6, 8, 10, 12, 16, 20, 24, 32, 48, 64 }, true, t => { if (widthKey != null) Settings.Set(widthKey, Num(t, Settings.Int(widthKey))); }, "Tloušťka v px ( [ a ] )");
            });
            // obrys / výplň
            Group("fill", () =>
            {
                Sep("fill");
                Toggle("fill", "outline", "Jen obrys (barva 1)", "shape.fill", "0");
                Toggle("fill", "filled", "Plný tvar (barva 1)", "shape.fill", "1");
                Toggle("fill", "both", "Obrys barvou 1, výplň barvou 2", "shape.fill", "2");
            });
            Group("round", () =>
            {
                Toggle("round", "round", "Zaoblené rohy", "shape.round", null);
            });
            // hlavy šipky
            Group("head", () =>
            {
                Sep("head");
                Toggle("head", "head0", "Plná hlava", "arrow.head", "0");
                Toggle("head", "head1", "Otevřená hlava", "arrow.head", "1");
                Toggle("head", "head2", "Oboustranná", "arrow.head", "2");
                Toggle("head", "head3", "Bloková šipka", "arrow.head", "3");
            });
            // čára
            Group("dash", () =>
            {
                Sep("dash");
                Toggle("dash", "dash0", "Plná čára", "line.dash", "0");
                Toggle("dash", "dash1", "Čárkovaná", "line.dash", "1");
                Toggle("dash", "dash2", "Tečkovaná", "line.dash", "2");
            });
            // bublina
            Group("bubble", () =>
            {
                Sep("bubble"); Lbl("bubble", "Bublina");
                bubble = Combo("bubble", 92, BubbleObj.Styles, false, t => Settings.Set("bubble.kind", Math.Max(0, Array.IndexOf(BubbleObj.Styles, t))), "Tvar bubliny");
            });
            // písmo
            Group("font", () =>
            {
                Sep("font"); Lbl("font", "Písmo");
                font = Combo("font", 128, Fonts.Names, false, t => Settings.Set("text.font", t), "Písmo (10 písem)");
                font.ComboBox.DrawMode = DrawMode.OwnerDrawFixed;
                font.ComboBox.ItemHeight = Ui.S(18);
                font.ComboBox.DrawItem += DrawFontItem;
                size = Combo("font", 46, new object[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 32, 36, 48, 64, 72 }, true, t => Settings.Set("text.size", Num(t, 14)), "Velikost písma");
                Toggle("font", "bold", "Tučně", "text.bold", null);
                Toggle("font", "italic", "Kurzíva", "text.italic", null);
            });
            Group("back", () =>
            {
                Sep("back");
                back = Combo("back", 128, new object[] { "Bez podkladu", "Podklad barvou 2", "Obrys barvou 2" }, false, t => Settings.Set("text.back", Math.Max(0, back.Items.IndexOf(t))), "Podklad textu: na pestrém snímku pomůže obrys");
            });
            // symboly
            Group("symbol", () =>
            {
                Sep("symbol");
                var sym = new ToolStripDropDownButton { Image = Glyphs.Get("symbol", Glyphs.IconSize), DisplayStyle = ToolStripItemDisplayStyle.Image, ToolTipText = "Vložit symbol", ShowDropDownArrow = false };
                sym.DropDown = SymbolPicker.Make(s => F.InsertSymbol(s));
                Put("symbol", sym);
            });
            // stín
            Group("shadow", () =>
            {
                Sep("shadow");
                Toggle("shadow", "shadow", "Stín pod objektem", "shape.shadow", null);
            });
            // tolerance výplně
            Group("tol", () =>
            {
                Sep("tol"); Lbl("tol", "Tolerance");
                tol = Combo("tol", 60, new object[] { "0 %", "5 %", "10 %", "15 %", "20 %", "30 %", "40 %", "50 %", "75 %" }, true, t => Settings.Set("fill.tolerance", Num(t, 10)), "Jak moc se smí lišit barva, aby se ještě vyplnila");
            });
            // zvýrazňovač
            Group("hl", () =>
            {
                Sep("hl"); Lbl("hl", "Barva");
                foreach (var hex in new[] { "#FFE600", "#9CFF3A", "#FF8AD8", "#7FD6FF", "#FFB347" })
                {
                    var c = Settings.ParseColor(hex, Color.Yellow);
                    var b = new ToolStripButton { Image = Swatch(c), DisplayStyle = ToolStripItemDisplayStyle.Image, ToolTipText = "Zvýrazňovač " + hex, Tag = hex };
                    b.Click += (s, e) => { Settings.Set("highlighter.color", c); SyncToggles(); };
                    Put("hl", b);
                }
            });
            // číslo kroku
            Group("number", () =>
            {
                Sep("number"); Lbl("number", "Další číslo");
                next = new NumericUpDown { Minimum = 0, Maximum = 9999, Width = Ui.S(56), BorderStyle = BorderStyle.FixedSingle };
                next.ValueChanged += (s, e) => { if (!syncing) Settings.Set("number.next", (int)next.Value); };
                Put("number", new ToolStripControlHost(next) { AutoSize = false, Width = Ui.S(58) });
                var from1 = new ToolStripButton("Od 1") { ToolTipText = "Začít znovu od jedničky" };
                from1.Click += (s, e) => { Settings.Set("number.next", 1); SyncValues(); };
                Put("number", from1);
                Lbl("number", "Velikost");
                nsize = Combo("number", 48, new object[] { 20, 24, 28, 32, 40, 48, 64 }, true, t => Settings.Set("number.size", Num(t, 28)), "Průměr čísla v px");
                Toggle("number", null, "Kruh", "number.shape", "0", "◯");
                Toggle("number", null, "Čtverec", "number.shape", "1", "▢");
            });
            // značky
            Group("stamp", () =>
            {
                Sep("stamp");
                for (int i = 0; i < StampObj.Names.Length; i++)
                {
                    var b = Toggle("stamp", null, StampObj.Names[i], "stamp.kind", i.ToString());
                    b.Image = StampIcon(i); b.DisplayStyle = ToolStripItemDisplayStyle.Image;
                }
                Lbl("stamp", "Velikost");
                ssize = Combo("stamp", 48, new object[] { 24, 32, 36, 48, 64, 96 }, true, t => Settings.Set("stamp.size", Num(t, 36)), "Velikost značky v px");
            });
            // zakrytí
            Group("redact", () =>
            {
                Sep("redact");
                for (int i = 0; i < 4; i++) Toggle("redact", null, RedactObj.Names[i], "redact.mode", i.ToString(), new[] { "Černě", "Okolní barvou", "Pixelace", "Rozmazání" }[i]);
                Lbl("redact", "Síla");
                rstrength = Combo("redact", 46, new object[] { 4, 6, 8, 12, 16, 24, 32 }, true, t => Settings.Set("redact.strength", Num(t, 12)), "Velikost bloku pixelace / síla rozmazání");
                redactWarn = new ToolStripLabel("⚠ pixelace a rozmazání text bezpečně neskryjí") { ForeColor = Color.FromArgb(160, 90, 0) };
                Put("redact", redactWarn);
            });
            // výběr
            Group("selops", () =>
            {
                Sep("selops");
                foreach (var id in new[] { "cropsel", "rotl", "rotr", "fliph", "flipv" }) Put("selops", CmdButton(id));
                Toggle("selops", "transparent", "Průhledné pozadí: barva 2 se při přesunu nekreslí", "select.transparent", null);
            });
            // ořez
            Group("crop", () =>
            {
                Sep("crop");
                var apply = new ToolStripButton("Oříznout", Glyphs.Get("apply", Glyphs.IconSize)) { ToolTipText = "Oříznout na vybranou oblast (Enter)" };
                apply.Click += (s, e) => { (F.CurrentTool as CropTool)?.Apply(); F.Canvas.Focus(); };
                Put("crop", apply);
                var cancel = new ToolStripButton("Zrušit", Glyphs.Get("cancel", Glyphs.IconSize)) { ToolTipText = "Zrušit výběr ořezu (Esc)" };
                cancel.Click += (s, e) => { F.CurrentTool?.Escape(); F.Canvas.Focus(); };
                Put("crop", cancel);
                Put("crop", CmdButton("trim"));
            });
        }

        ToolStripButton CmdButton(string id)
        {
            var c = F.Commands[id];
            var b = new ToolStripButton { Image = Glyphs.Get(c.Icon, Glyphs.IconSize), DisplayStyle = ToolStripItemDisplayStyle.Image, ToolTipText = c.Text + (c.Keys != Keys.None ? $" ({c.KeyText})" : "") };
            b.Click += (s, e) => { if (c.Enabled()) { c.Run(); F.RefreshCommands(); F.Canvas.Focus(); } };
            return b;
        }

        static Bitmap Swatch(Color c)
        {
            int s = Glyphs.IconSize;
            var b = new Bitmap(s, s);
            using (var g = Graphics.FromImage(b)) { using (var br = new SolidBrush(c)) g.FillRectangle(br, 2, 3, s - 4, s - 6); g.DrawRectangle(Pens.Gray, 2, 3, s - 5, s - 7); }
            return b;
        }

        static Bitmap StampIcon(int kind)
        {
            int s = Glyphs.IconSize;
            var b = new Bitmap(s, s);
            new StampObj { R = new RectangleF(1, 1, s - 2, s - 2), Type = kind }.Paint(b);
            return b;
        }

        void DrawFontItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0) return;
            string name = font.Items[e.Index].ToString();
            var f = Fonts.Get(name, Ui.S(13), false, false);
            using (var br = new SolidBrush(e.ForeColor))
            {
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                e.Graphics.DrawString(name, f, br, e.Bounds.X + 2, e.Bounds.Y + (e.Bounds.Height - Fonts.LineHeight(f)) / 2);
            }
        }

        void Changed() => F.CurrentTool?.OptionsChanged();

        public void Show(Tool t)
        {
            if (t == null) return;
            Strip.SuspendLayout();
            var want = map.TryGetValue(t.Id, out var g) ? g : new string[0];
            foreach (var name in want) Ensure(name);
            foreach (var kv in groups)
                foreach (var it in kv.Value)
                {
                    it.Available = want.Contains(kv.Key);
                    if (it is ToolStripControlHost host) host.Control.Visible = it.Available;   // Mono jinak nechá ovladač viditelný
                }
            title.Text = t.Name;
            widthKey = widthKeys.TryGetValue(t.Id, out var wk) ? wk : null;
            SyncValues();
            Strip.ResumeLayout();
        }

        void SyncValues()
        {
            syncing = true;
            if (widthKey != null && width != null) width.Text = Settings.Int(widthKey).ToString();
            if (font != null) font.SelectedItem = Fonts.Names.Contains(Settings.Str("text.font")) ? Settings.Str("text.font") : Fonts.Names[0];
            if (size != null) size.Text = Settings.Int("text.size").ToString();
            if (back != null) back.SelectedIndex = Settings.Int("text.back");
            if (bubble != null) bubble.SelectedIndex = Settings.Int("bubble.kind");
            if (tol != null) tol.Text = Settings.Int("fill.tolerance") + " %";
            if (next != null) next.Value = Settings.Int("number.next");
            if (nsize != null) nsize.Text = Settings.Int("number.size").ToString();
            if (ssize != null) ssize.Text = Settings.Int("stamp.size").ToString();
            if (rstrength != null) rstrength.Text = Settings.Int("redact.strength").ToString();
            syncing = false;
            SyncToggles();
        }

        void SyncToggles()
        {
            foreach (var (b, key, val) in toggles)
                b.Checked = val == null ? Settings.Bool(key) : Settings.Str(key) == val;
            foreach (var it in G("hl")) if (it is ToolStripButton b && b.Tag is string hex)
                    b.Checked = Settings.ParseColor(hex, Color.Empty).ToArgb() == Settings.Col("highlighter.color").ToArgb();
            if (redactWarn != null) redactWarn.Available = G("redact").Any(i => i != redactWarn && i.Available) && Settings.Int("redact.mode") >= 2;
        }

        public void NudgeWidth(int dir)
        {
            if (widthKey == null || width == null) return;
            int[] steps = { 1, 2, 3, 4, 5, 6, 8, 10, 12, 16, 20, 24, 32, 48, 64, 96 };
            int cur = Settings.Int(widthKey);
            int v = dir > 0 ? steps.FirstOrDefault(s => s > cur) : steps.LastOrDefault(s => s < cur);
            if (v <= 0) return;
            Settings.Set(widthKey, v);
            syncing = true; width.Text = Settings.Int(widthKey).ToString(); syncing = false;
            F.Status($"Tloušťka {Settings.Int(widthKey)} px");
            Changed();
        }

        public void SyncZoom(float z) => F.SyncZoomBox(z);
    }
}
