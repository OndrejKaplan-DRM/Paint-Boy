// Panel Zkratky (záložka nahoře, Ctrl+K): hledání, přemapování kliknutím na klávesu, výchozí jedním klikem;
// druhá záložka Ukládání a chování: složka a jméno výstupů, nové verze, vložení při startu, rychlý ořez, Hotovo, běh na pozadí.
// Úplně všechny hodnoty ukáže okno Všechna nastavení (AllSettings.cs).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using PaintBoy.App;

namespace PaintBoy.UI
{
    sealed class ShortcutPanel : Control
    {
        readonly MainForm F;
        readonly TextBox search;
        readonly KeyList list;
        readonly Label note, help;
        readonly Button resetAll;
        readonly Panel outPage;
        TextBox dirBox, nameBox; Label preview; CheckBox sendTo; bool syncing;
        readonly List<(CheckBox box, string key)> checks = new List<(CheckBox, string)>();
        int tab;
        readonly int tabH = Ui.S(32), pad = Ui.S(10);
        Rectangle tab0, tab1;
        public int Page => tab;
        public string Note => note.Text;
        public KeyList List => list;

        public ShortcutPanel(MainForm f)
        {
            F = f;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = Ui.Sz(620, 636);
            BackColor = Theme.Paper; Font = Ui.Font;
            int w = Width - 2 * pad, y = tabH + pad;
            search = new TextBox { Location = new Point(pad, y), Width = w, BorderStyle = BorderStyle.FixedSingle };
            Cue(search, "Hledat příkaz nebo klávesu (třeba „šipka“ nebo „Ctrl+D“)");
            search.TextChanged += (s, e) => list.Filter(search.Text);
            search.KeyDown += (s, e) => { if (e.KeyCode == Keys.Down) { list.Focus(); e.Handled = true; } };
            y += search.Height + Ui.S(6);
            int bottom = Height - Ui.S(58);
            list = new KeyList(f, this) { Location = new Point(pad, y), Size = new Size(w, bottom - y) };
            help = new Label { AutoSize = false, Location = new Point(pad, bottom + Ui.S(4)), Size = new Size(w, Ui.S(18)), ForeColor = Theme.Ink2,
                Text = "Klikni na klávesu a stiskni novou · + přidá další · Del smaže · Esc zruší · ↺ vrátí výchozí" };
            note = new Label { AutoSize = false, Location = new Point(pad, bottom + Ui.S(26)), Size = new Size(w - Ui.S(130), Ui.S(22)), ForeColor = Theme.Accent };
            resetAll = new Button { Text = "Výchozí vše", FlatStyle = FlatStyle.System, Size = Ui.Sz(118, 26), Location = new Point(Width - pad - Ui.S(118), bottom + Ui.S(24)) };
            resetAll.Click += (s, e) =>
            {
                int own = F.Commands.Values.Count(c => c.Custom);
                if (own > 0 && Dialogs.Ask(F, $"Vrátit všechny klávesy na výchozí?\n\nVlastní nastavení u {own} příkazů se tím zahodí.", "Paint-Boy", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                KeyMap.ResetAll(F.Commands.Values);
                F.SaveKeys(); list.Rebuild();
                Say("Všechny klávesy jsou zase výchozí"); F.Status("Všechny klávesy jsou zase výchozí");
            };
            outPage = BuildOutPage();
            outPage.Visible = false;
            Controls.AddRange(new Control[] { search, list, help, note, resetAll, outPage });
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        /// <summary>Šedý text v prázdném poli (jen Windows).</summary>
        internal static void Cue(TextBox t, string text)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            t.HandleCreated += (s, e) => { try { SendMessage(t.Handle, 0x1501, (IntPtr)1, text); } catch { } };   // EM_SETCUEBANNER
        }

        public void Say(string s) { note.Text = s; note.ForeColor = Theme.Accent; }
        public void Warn(string s) { note.Text = s; note.ForeColor = Color.FromArgb(170, 60, 20); }

        /// <summary>Před otevřením: první záložka, prázdné hledání, aktuální klávesy a hodnoty.</summary>
        public void Reset()
        {
            list.Cancel();
            search.Text = "";
            note.Text = "";
            ShowTab(0);
            list.Rebuild();
            SyncOut();
        }

        public void FocusSearch() { if (tab == 0) BeginInvoke(new Action(() => search.Focus())); }

        public void ShowTab(int i)
        {
            tab = i;
            foreach (Control c in new Control[] { search, list, help, note, resetAll }) c.Visible = i == 0;
            outPage.Visible = i == 1;
            if (i == 1) SyncOut();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Paper);
            using (var b = new SolidBrush(Theme.Chrome)) g.FillRectangle(b, 0, 0, Width, tabH);
            int x = pad;
            tab0 = DrawTab(g, "Klávesové zkratky", ref x, tab == 0);
            tab1 = DrawTab(g, "Ukládání a chování", ref x, tab == 1);
            using (var p = new Pen(Theme.Line)) { g.DrawLine(p, 0, tabH - 1, Width, tabH - 1); g.DrawRectangle(p, 0, 0, Width - 1, Height - 1); }
        }

        Rectangle DrawTab(Graphics g, string text, ref int x, bool on)
        {
            var sz = TextRenderer.MeasureText(g, text, Ui.Bold);
            var r = new Rectangle(x, Ui.S(4), sz.Width + Ui.S(20), tabH - Ui.S(4));
            if (on) using (var b = new SolidBrush(Theme.Paper)) g.FillRectangle(b, r);
            TextRenderer.DrawText(g, text, on ? Ui.Bold : Ui.Font, r, on ? Theme.Ink : Theme.Ink2, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (on) using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, r.X, r.Bottom - Ui.S(3), r.Width, Ui.S(3));
            x = r.Right + Ui.S(4);
            return r;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (tab0.Contains(e.Location)) { ShowTab(0); FocusSearch(); }
            else if (tab1.Contains(e.Location)) ShowTab(1);
        }

        // ---- výstup a rychlost ----
        Panel BuildOutPage()
        {
            var p = new Panel { Location = new Point(0, tabH), Size = new Size(Width, Height - tabH), BackColor = Theme.Paper };
            int x = pad + Ui.S(4), w = Width - 2 * x, y = Ui.S(14);
            Label L(string text, bool bold = false)
            {
                var l = new Label { Text = text, AutoSize = false, Location = new Point(x, y), Size = new Size(w, Ui.S(20)), Font = bold ? Ui.Bold : Ui.Font, ForeColor = bold ? Theme.Ink : Theme.Ink2 };
                p.Controls.Add(l); y += Ui.S(22); return l;
            }
            Button B(string text, int bx, int bw, EventHandler click)
            {
                var b = new Button { Text = text, FlatStyle = FlatStyle.System, Location = new Point(bx, y), Size = new Size(Ui.S(bw), Ui.S(26)) };
                b.Click += click; p.Controls.Add(b); return b;
            }
            L("Složka výstupů", true);
            dirBox = new TextBox { Location = new Point(x, y), Width = w, ReadOnly = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Chrome };
            p.Controls.Add(dirBox); y += dirBox.Height + Ui.S(6);
            B("Změnit…", x, 96, (s, e) => PickFolder());
            B("Otevřít", x + Ui.S(102), 86, (s, e) => Output.Reveal(F.Doc?.AutoNamed == true ? F.Doc.Path : SafeDir()));
            B("Výchozí (Stažené soubory)", x + Ui.S(194), 190, (s, e) => { Settings.Set("out.dir", ""); Settings.Save(); SyncOut(); });
            y += Ui.S(38);
            L("Jméno nového obrázku (ve {…} je datum a čas)", true);
            nameBox = new TextBox { Location = new Point(x, y), Width = w, BorderStyle = BorderStyle.FixedSingle };
            nameBox.TextChanged += (s, e) => { preview.Text = "→ " + Output.Name(nameBox.Text, DateTime.Now) + Output.Ext() + "  (bez diakritiky a mezer)"; };
            nameBox.Leave += (s, e) => SaveName();
            nameBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { SaveName(); e.SuppressKeyPress = true; } };
            p.Controls.Add(nameBox); y += nameBox.Height + Ui.S(4);
            preview = L("");
            y += Ui.S(8);
            L("Ukládání", true);
            CheckBox C(string key, string text)
            {
                var c = new CheckBox { Text = text, AutoSize = false, Location = new Point(x, y), Size = new Size(w, Ui.S(24)), Checked = Settings.Bool(key) };
                c.CheckedChanged += (s, e) => { Settings.Set(key, c.Checked); Settings.Save(); F.RefreshOptions(); };
                checks.Add((c, key)); p.Controls.Add(c); y += Ui.S(25);
                return c;
            }
            C("out.quick", "Ctrl+S u nového obrázku uloží hned, bez dialogu");
            C("save.version", "Ctrl+S u otevřeného souboru uloží novou verzi vedle něj (jméno_v02.0) a původní nechá");
            C("discard.keep", $"Obrázek zahozený odpovědí Ne jde {Discarded.Hours} hodin vrátit (Soubor → Vrátit zahozený obrázek)");
            y += Ui.S(6);
            L("Rychlost", true);
            C("start.paste", "Při spuštění rovnou vložit obrázek ze schránky");
            C("crop.instant", "Ořez hned po puštění myši (Ctrl+Z vrátí)");
            C("done.minimize", "Hotovo po zkopírování schová okno na lištu");
            y += Ui.S(6);
            L("Windows", true);
            string gk = F.Commands["globalcapture"].KeyText.Length > 0 ? F.Commands["globalcapture"].KeyText : "výřez odkudkoli";
            C("start.windows", "Spouštět s Windows schovaně – " + gk + " půjde hned po zapnutí počítače").CheckedChanged += (s, e) => F.ApplyAutostart();
            C("out.tidy", $"Úklid složky výstupů: obrázky nad {Settings.Int("out.keep.count")} souborů nebo starší než {Settings.Int("out.keep.days")} dní do Koše");
            sendTo = new CheckBox { Text = "V Průzkumníku: pravé tlačítko na obrázku → Odeslat do → Paint-Boy – upravit", AutoSize = false, Location = new Point(x, y), Size = new Size(w, Ui.S(24)), Enabled = SendTo.Available };
            sendTo.CheckedChanged += (s, e) =>
            {
                if (syncing) return;
                try { SendTo.Set(sendTo.Checked); F.Status(sendTo.Checked ? "Paint-Boy je v nabídce Odeslat do (Průzkumník, pravé tlačítko na obrázku)" : "Paint-Boy už v nabídce Odeslat do není"); }
                catch (Exception ex) { F.Status("Nabídku Odeslat do se nepodařilo změnit: " + ex.Message); }
                SyncOut();
            };
            p.Controls.Add(sendTo); y += Ui.S(25);
            y += Ui.S(6);
            var all = B("Všechna nastavení…", x, 150, (s, e) => { CloseDrop(); F.Commands["allsettings"].Run(); });
            var tip = new Label { AutoSize = false, Location = new Point(x + Ui.S(162), y), Size = new Size(w - Ui.S(162), Height - tabH - y - Ui.S(6)), ForeColor = Theme.Ink2 };
            tip.Text = "Hotovo (" + F.Commands["done"].KeyText + ") zkopíruje obrázek a nový uloží; otevřený soubor nechá být. Při zavření se Paint-Boy vždy zeptá. " +
                       "Přepsaný obsah i úklid končí v Koši, nic se nemaže natrvalo.";
            p.Controls.Add(tip);
            return p;
        }

        string SafeDir() { try { return Output.Ensure(); } catch { return Output.Dir; } }

        void SaveName()
        {
            string t = (nameBox.Text ?? "").Trim();
            Settings.Set("out.name", t.Length == 0 ? Output.DefaultName : t);
            Settings.Save();
        }

        void PickFolder()
        {
            string start = SafeDir();
            CloseDrop();
            using (var d = new FolderBrowserDialog { Description = "Složka, kam Paint-Boy ukládá nové obrázky", SelectedPath = start, ShowNewFolderButton = true })
            {
                if (Dialogs.Common(d, F) != DialogResult.OK) return;
                Settings.Set("out.dir", d.SelectedPath); Settings.Save();
                F.Status("Složka výstupů: " + d.SelectedPath);
            }
        }

        /// <summary>Zavře rozbalený panel (před dialogem: jinak by zůstal viset nad ním).</summary>
        void CloseDrop()
        {
            (Parent as ToolStripDropDown)?.Close();
            if (TopLevelControl is ToolStripDropDown dd) dd.Close();
        }

        void SyncOut()
        {
            if (dirBox == null) return;
            dirBox.Text = Output.Dir;
            nameBox.Text = Settings.Str("out.name");
            foreach (var (box, key) in checks) box.Checked = Settings.Bool(key);
            syncing = true; sendTo.Checked = SendTo.On; syncing = false;
        }

        /// <summary>Pro hledání: malá písmena bez diakritiky.</summary>
        public static string Fold(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in (s ?? "").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(ch));
            return sb.ToString();
        }
    }

    /// <summary>Seznam příkazů po skupinách: ikona, název, klávesy jako dlaždice; klik na dlaždici čeká na novou klávesu.</summary>
    sealed class KeyList : Control
    {
        readonly MainForm F;
        readonly ShortcutPanel P;
        readonly VScrollBar bar = new VScrollBar();
        readonly List<(string header, Cmd c)> rows = new List<(string, Cmd)>();
        readonly List<(Rectangle r, Cmd c, int slot, int kind)> hits = new List<(Rectangle, Cmd, int, int)>();   // kind 0 klávesa, 1 přidat, 2 výchozí
        static readonly string[] order = { "Rychlé", "Nástroje", "Soubor", "Úpravy", "Obrázek", "Barvy", "Zobrazení", "Nápověda" };
        string filter = "";
        int hoverRow = -1;
        readonly int rh = Ui.S(26);
        public Cmd Capturing { get; private set; }
        int capSlot;

        public KeyList(MainForm f, ShortcutPanel p)
        {
            F = f; P = p;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Paper;
            bar.Dock = DockStyle.Right;
            bar.Scroll += (s, e) => Invalidate();
            bar.ValueChanged += (s, e) => Invalidate();
            Controls.Add(bar);
        }

        public int RowCount => rows.Count;

        public void Filter(string text) { filter = ShortcutPanel.Fold(text ?? "").Trim(); Rebuild(); }

        public void Rebuild()
        {
            rows.Clear();
            var all = F.Commands.Values.ToList();
            foreach (var grp in order.Concat(all.Select(c => c.Group).Distinct().Where(g => !order.Contains(g))))
            {
                var items = all.Where(c => c.Group == grp && Match(c)).ToList();
                if (items.Count == 0) continue;
                rows.Add((grp, null));
                foreach (var c in items) rows.Add((null, c));
            }
            bar.Minimum = 0;
            bar.LargeChange = Math.Max(1, Height);
            bar.SmallChange = rh;
            bar.Maximum = Math.Max(0, rows.Count * rh);
            bar.Value = Math.Min(bar.Value, Math.Max(0, bar.Maximum - bar.LargeChange + 1));
            bar.Visible = rows.Count * rh > Height;
            Invalidate();
        }

        bool Match(Cmd c)
        {
            if (filter.Length == 0) return true;
            return ShortcutPanel.Fold(c.Text).Contains(filter) || ShortcutPanel.Fold(c.Group).Contains(filter) ||
                   ShortcutPanel.Fold(c.AllKeys).Replace(" ", "").Contains(filter.Replace(" ", ""));
        }

        int Scroll => bar.Visible ? bar.Value : 0;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            hits.Clear();
            int w = Width - (bar.Visible ? bar.Width : 0);
            int first = Math.Max(0, Scroll / rh), last = Math.Min(rows.Count - 1, (Scroll + Height) / rh);
            for (int i = first; i <= last; i++)
            {
                var r = new Rectangle(0, i * rh - Scroll, w, rh);
                var (header, c) = rows[i];
                if (c == null)
                {
                    using (var b = new SolidBrush(Theme.Chrome)) g.FillRectangle(b, r);
                    TextRenderer.DrawText(g, header, Ui.Bold, new Rectangle(r.X + Ui.S(8), r.Y, r.Width, r.Height), Theme.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                    continue;
                }
                if (c == Capturing) using (var b = new SolidBrush(Theme.AccentSoft)) g.FillRectangle(b, r);
                else if (i == hoverRow) using (var b = new SolidBrush(Theme.Hover)) g.FillRectangle(b, r);
                DrawIcon(g, c, new Rectangle(r.X + Ui.S(10), r.Y + (rh - Ui.S(16)) / 2, Ui.S(16), Ui.S(16)));
                int x = r.Right - Ui.S(6);
                if (c.Custom) { var rr = Chip(g, "↺", ref x, r, false, true); hits.Add((rr, c, -1, 2)); }
                if (c == Capturing && capSlot < 0) Chip(g, "stiskni klávesu…", ref x, r, true, false);
                else { var ra = Chip(g, "+", ref x, r, false, true); hits.Add((ra, c, -1, 1)); }
                for (int k = c.Bound.Count - 1; k >= 0; k--)
                {
                    bool cap = c == Capturing && capSlot == k;
                    var rk = Chip(g, cap ? "stiskni klávesu…" : Cmd.KeyName(c.Bound[k]), ref x, r, cap, false);
                    hits.Add((rk, c, k, 0));
                }
                var tr = new Rectangle(r.X + Ui.S(34), r.Y, x - r.X - Ui.S(38), r.Height);
                TextRenderer.DrawText(g, c.Text, Ui.Font, tr, Theme.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }
            using (var p = new Pen(Theme.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        void DrawIcon(Graphics g, Cmd c, Rectangle r)
        {
            if (!c.Swatch.IsEmpty)
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(c.Swatch)) g.FillEllipse(b, r);
                using (var p = new Pen(Theme.Ink3)) g.DrawEllipse(p, r);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                return;
            }
            Bitmap img = c.Tool != null ? c.Tool.Image(r.Width) : Glyphs.Has(c.Icon) ? Glyphs.Get(c.Icon, r.Width) : null;
            if (img != null) g.DrawImage(img, r);
        }

        /// <summary>Dlaždice klávesy zprava doleva; vrací její obdélník.</summary>
        Rectangle Chip(Graphics g, string text, ref int x, Rectangle row, bool active, bool small)
        {
            var sz = TextRenderer.MeasureText(g, text, Ui.Font);
            int cw = sz.Width + Ui.S(small ? 8 : 12), ch = rh - Ui.S(8);
            var r = new Rectangle(x - cw, row.Y + (rh - ch) / 2, cw, ch);
            using (var path = FlatRenderer.Round(r, Ui.S(4)))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(active ? Theme.Accent : small ? Theme.Paper : Theme.Chrome)) g.FillPath(b, path);
                using (var p = new Pen(active ? Theme.Accent : Theme.Line)) g.DrawPath(p, path);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
            }
            TextRenderer.DrawText(g, text, Ui.Font, r, active ? Color.White : small ? Theme.Ink2 : Theme.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            x = r.Left - Ui.S(4);
            return r;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = (e.Y + Scroll) / rh;
            if (i != hoverRow) { hoverRow = i; Invalidate(); }
            Cursor = hits.Any(h => h.r.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e) { hoverRow = -1; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (!bar.Visible) return;
            bar.Value = Math.Max(0, Math.Min(bar.Maximum - bar.LargeChange + 1, bar.Value - Math.Sign(e.Delta) * rh * 3));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            var h = hits.FirstOrDefault(x => x.r.Contains(e.Location));
            if (h.c == null) { Cancel(); return; }
            if (h.kind == 2) { KeyMap.Reset(F.Commands.Values, h.c); F.SaveKeys(); P.Say($"{h.c.Text}: výchozí klávesy {Show(h.c)}"); Cancel(); Rebuild(); return; }
            Start(h.c, h.kind == 1 ? -1 : h.slot);
        }

        static string Show(Cmd c) => c.Bound.Count == 0 ? "(žádná)" : c.AllKeys;

        /// <summary>Čeká na klávesu pro příkaz (slot = kterou nahradit, -1 = přidat další).</summary>
        public void Start(Cmd c, int slot)
        {
            Capturing = c; capSlot = slot;
            P.Say($"{c.Text}: stiskni novou klávesu · Esc zruší" + (slot >= 0 ? " · Del smaže" : ""));
            Invalidate();
        }

        public void Cancel() { if (Capturing == null) return; Capturing = null; Invalidate(); }

        protected override bool IsInputKey(Keys keyData) => Capturing != null || base.IsInputKey(keyData);

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (Capturing != null) { Feed(keyData); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Klávesa při čekání: Esc zruší, Del smaže, jinak přiřadí (vyhrazené odmítne, střet vyřeší).</summary>
        public void Feed(Keys k)
        {
            var c = Capturing;
            if (c == null) return;
            Keys code = k & Keys.KeyCode, mods = k & Keys.Modifiers;
            if (code == Keys.ShiftKey || code == Keys.ControlKey || code == Keys.Menu) return;     // čeká se na skutečnou klávesu
            if (mods == Keys.None && code == Keys.Escape) { Cancel(); P.Say("Beze změny"); return; }
            if (mods == Keys.None && (code == Keys.Delete || code == Keys.Back))
            {
                if (capSlot >= 0 && capSlot < c.Bound.Count) { var old = c.Bound[capSlot]; c.Bound.RemoveAt(capSlot); F.SaveKeys(); P.Say($"{c.Text}: klávesa {Cmd.KeyName(old)} smazána"); }
                Cancel(); Rebuild(); return;
            }
            string why = KeyMap.Reserved(k, c.Global);
            if (why != null) { P.Warn($"{Cmd.KeyName(k)} nejde: {why}. Zkus jinou, Esc zruší."); return; }
            var had = KeyMap.Assign(F.Commands.Values, c, k, capSlot);
            F.SaveKeys();
            Cancel(); Rebuild();
            if (had != null) P.Warn($"{Cmd.KeyName(k)} teď dělá „{c.Text}“; „{had.Text}“ ji ztratil" + (had.Bound.Count > 0 ? $" (zbývá {had.AllKeys})" : " a nemá žádnou klávesu"));
            else P.Say($"{Cmd.KeyName(k)} teď dělá „{c.Text}“");
        }

        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); if (rows.Count > 0) Rebuild(); }
    }
}
