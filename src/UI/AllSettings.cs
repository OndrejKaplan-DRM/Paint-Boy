// Všechna nastavení (1.0): okno s úplně každou hodnotou, kterou jde změnit, vyrobené ze schématu (Settings.Schema), takže nová
// hodnota se tu objeví sama. Hledání, popis vlastními slovy, změněné tučně, výchozí jedním klikem. Každodenní volby zůstávají
// v liště a v panelu Nastavení; tohle je pro toho, kdo si chce doladit všechno (Ondřej 2026-12-24: „maximální uživatelskou kontrolu“).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using PaintBoy.App;

namespace PaintBoy.UI
{
    sealed class AllSettingsForm : Form
    {
        /// <summary>Vnitřní paměť programu (poloha okna, naposledy zvolené…) a věci, které mají vlastní místo (paleta, klávesy).</summary>
        static readonly HashSet<string> Hidden = new HashSet<string>
        {
            "window.bounds", "window.max", "ui.history", "ui.gallery", "gallery.last", "tool", "folder.open", "folder.save", "recent", "color.1", "color.2", "palette", "colors.custom",
            "tool.colors", "symbols.recent", "out.tidy.last", "keys.map", "clip.seq", "curve.free", "number.next", "capture.last",
        };
        static readonly (string group, string[] prefix)[] Groups =
        {
            ("Ukládání a soubory", new[] { "save.", "out.", "discard.", "jpeg.", "recovery.", "new." }),
            ("Chování", new[] { "start.", "crop.", "done.", "color.", "history.", "capture." }),
            ("Text, bubliny a nadpisy", new[] { "text.", "bubble.", "title." }),
            ("Tloušťky čar", new[] { "width." }),
            ("Nástroje", new[] { "" }),
        };

        public enum Kind { Bool, Number, Choice, Color, Text }

        public sealed class Item
        {
            public Settings.Def Def; public string Group, Text; public Kind Kind; public List<(int value, string name)> Choices;
            public string Key => Def.Key;
            public bool Changed => Settings.Str(Key) != Def.Default;
            public string Value
            {
                get
                {
                    if (Kind == Kind.Bool) return Settings.Bool(Key) ? "ano" : "ne";
                    if (Kind == Kind.Choice) { int v = Settings.Int(Key); var c = Choices.FirstOrDefault(x => x.value == v); return c.name ?? v.ToString(); }
                    if (Kind == Kind.Number) return Settings.Int(Key).ToString();
                    string s = Settings.Str(Key); return s.Length == 0 ? "–" : s;
                }
            }
        }

        /// <summary>Položky okna ze schématu; druh hodnoty se pozná z výchozí hodnoty, mezí a popisu („0 obrys, 1 výplň“ = výběr).</summary>
        public static List<Item> Items()
        {
            var res = new List<Item>();
            foreach (var d in Settings.Schema.Where(d => !Hidden.Contains(d.Key)))
            {
                var it = new Item { Def = d, Group = Groups.First(g => g.prefix.Any(d.Key.StartsWith)).group, Text = char.ToUpper(d.Note[0]) + d.Note.Substring(1) };
                if (d.Default == "true" || d.Default == "false") it.Kind = Kind.Bool;
                else if (d.Default.StartsWith("#")) it.Kind = Kind.Color;
                else if (d.Min != double.MinValue && d.Max != double.MaxValue)
                {
                    it.Kind = Kind.Number;
                    var found = Regex.Matches(d.Note, @"(?<![\d–])(\d+) (\p{L}[^,;]*)").Cast<Match>().Select(m => (value: int.Parse(m.Groups[1].Value), name: m.Groups[2].Value.Trim())).ToList();
                    if (found.Count >= 2 && d.Max - d.Min < 12 && !d.Note.Contains("–") && !d.Note.Contains("…") && found.All(f => f.value >= d.Min && f.value <= d.Max) && found.Select(f => f.value).Distinct().Count() == found.Count)
                    {
                        it.Kind = Kind.Choice; it.Choices = found;
                        int at = d.Note.IndexOf(found[0].value + " " + found[0].name, StringComparison.Ordinal);
                        string head = d.Note.Substring(0, at).Trim(' ', ':');
                        if (head.Length > 0) it.Text = char.ToUpper(head[0]) + head.Substring(1) + ": " + string.Join(", ", found.Select(f => f.name));
                        else it.Text = Title(d.Key) + ": " + string.Join(", ", found.Select(f => f.name));
                    }
                }
                else it.Kind = Kind.Text;
                res.Add(it);
            }
            return res.OrderBy(i => Array.FindIndex(Groups, g => g.group == i.Group)).ToList();
        }

        /// <summary>Nadpis u výběru, jehož popis začíná rovnou možnostmi.</summary>
        static string Title(string key)
        {
            switch (key)
            {
                case "shape.fill": return "Tvary";
                case "arrow.head": return "Hrot šipky";
                case "line.dash": return "Čára";
                case "text.back": return "Podklad textu";
                case "bubble.kind": return "Bublina";
                case "number.shape": return "Číslo kroku";
                default: return key;
            }
        }

        readonly MainForm F;
        readonly List<Item> all = Items();
        readonly List<object> rows = new List<object>();        // nadpis skupiny (string) nebo Item
        readonly TextBox search;
        readonly ListBox list;
        readonly Panel editor;
        readonly Label note;
        readonly Button reset, resetAll;
        Control input;
        bool filling;
        public Item Current => list.SelectedIndex >= 0 && list.SelectedIndex < rows.Count ? rows[list.SelectedIndex] as Item : null;
        public Control Input => input;

        public AllSettingsForm(MainForm f)
        {
            F = f;
            Text = "Všechna nastavení"; Font = Ui.Font; BackColor = Theme.Paper; ClientSize = Ui.Sz(700, 560); MinimumSize = Ui.Sz(520, 420);
            MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; ShowIcon = false; StartPosition = FormStartPosition.CenterParent; KeyPreview = true;
            int pad = Ui.S(12), w = ClientSize.Width - 2 * pad;
            search = new TextBox { Location = new Point(pad, pad), Width = w, BorderStyle = BorderStyle.FixedSingle, Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right };
            ShortcutPanel.Cue(search, "Hledat nastavení (třeba „šipka“, „jpg“ nebo „koš“)");
            int bottom = ClientSize.Height - Ui.S(128);
            list = new ListBox { Location = new Point(pad, search.Bottom + Ui.S(8)), Size = new Size(w, bottom - Ui.S(8) - search.Bottom - Ui.S(8)), IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = Ui.S(24),
                BorderStyle = BorderStyle.FixedSingle, Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom };
            note = new Label { AutoSize = false, Location = new Point(pad, bottom), Size = new Size(w, Ui.S(52)), ForeColor = Theme.Ink, Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
            editor = new Panel { Location = new Point(pad, bottom + Ui.S(54)), Size = new Size(w, Ui.S(28)), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
            reset = new Button { Text = "Výchozí", FlatStyle = FlatStyle.System, Size = Ui.Sz(90, 26), Dock = DockStyle.Right };
            editor.Controls.Add(reset);
            resetAll = new Button { Text = "Všechno na výchozí…", FlatStyle = FlatStyle.System, Size = Ui.Sz(150, 26), Location = new Point(pad, ClientSize.Height - Ui.S(38)), Anchor = AnchorStyles.Left | AnchorStyles.Bottom };
            var close = new Button { Text = "Zavřít", FlatStyle = FlatStyle.System, DialogResult = DialogResult.OK, Size = Ui.Sz(90, 26), Location = new Point(ClientSize.Width - pad - Ui.S(90), ClientSize.Height - Ui.S(38)), Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
            CancelButton = close;
            Controls.AddRange(new Control[] { search, list, note, editor, resetAll, close });
            search.TextChanged += (s, e) => Refill();
            search.KeyDown += (s, e) => { if (e.KeyCode == Keys.Down) { list.Focus(); e.Handled = true; } };
            list.DrawItem += DrawRow;
            list.SelectedIndexChanged += (s, e) => ShowEditor();
            list.DoubleClick += (s, e) => { if (Current?.Kind == Kind.Bool) Apply(!Settings.Bool(Current.Key)); };
            reset.Click += (s, e) => { if (Current != null) { Apply(Current.Def.Default); ShowEditor(); } };
            resetAll.Click += (s, e) => ResetAll();
            Refill();
            Shown += (s, e) => search.Focus();
        }

        public string Query { get => search.Text; set => search.Text = value; }
        public int RowCount => rows.Count(r => r is Item);

        void Refill()
        {
            var words = CommandSearch.Fold(search.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            rows.Clear(); string group = null;
            foreach (var it in all)
            {
                string hay = " " + CommandSearch.Fold(it.Group + " " + it.Def.Note + " " + it.Key + " " + it.Text);
                if (!words.All(w => hay.Contains(" " + w))) continue;
                if (it.Group != group) rows.Add(group = it.Group);
                rows.Add(it);
            }
            list.BeginUpdate(); list.Items.Clear(); list.Items.AddRange(rows.Select(r => (object)r.ToString()).ToArray()); list.EndUpdate();
            list.SelectedIndex = rows.Count > 1 ? 1 : -1;
            ShowEditor();
        }

        public void Select(string key) { int i = rows.FindIndex(r => (r as Item)?.Key == key); if (i >= 0) list.SelectedIndex = i; }

        void ShowEditor()
        {
            var it = Current;
            if (input != null) { editor.Controls.Remove(input); input.Dispose(); input = null; }
            reset.Enabled = it != null;
            if (it == null) { note.Text = rows.Count == 0 ? "Nic takového v nastavení není." : ""; return; }
            note.Text = it.Text + "\n" + "v souboru nastavení: " + it.Key;
            filling = true;
            switch (it.Kind)
            {
                case Kind.Bool:
                    var c = new CheckBox { Text = "zapnuto", Checked = Settings.Bool(it.Key), AutoSize = false, Width = Ui.S(200) };
                    c.CheckedChanged += (s, e) => Apply(c.Checked); input = c; break;
                case Kind.Number:
                    var n = new NumericUpDown { Minimum = (decimal)it.Def.Min, Maximum = (decimal)it.Def.Max, Value = Settings.Int(it.Key), Width = Ui.S(120), TextAlign = HorizontalAlignment.Right };
                    n.ValueChanged += (s, e) => Apply((int)n.Value); input = n; break;
                case Kind.Choice:
                    var b = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = Ui.S(260) };
                    foreach (var x in it.Choices) b.Items.Add(x.name);
                    b.SelectedIndex = it.Choices.FindIndex(x => x.value == Settings.Int(it.Key));
                    b.SelectedIndexChanged += (s, e) => { if (b.SelectedIndex >= 0) Apply(it.Choices[b.SelectedIndex].value); }; input = b; break;
                case Kind.Color:
                    var p = new Button { Text = Settings.Str(it.Key), BackColor = Settings.Col(it.Key), FlatStyle = FlatStyle.Flat, Width = Ui.S(120) };
                    p.Click += (s, e) =>
                    {
                        using (var d = new ColorDialog { Color = Settings.Col(it.Key), FullOpen = true })
                            if (Dialogs.Common(d, this) == DialogResult.OK) { Apply(Settings.ToHex(d.Color)); p.BackColor = d.Color; p.Text = Settings.ToHex(d.Color); }
                    };
                    input = p; break;
                default:
                    var options = it.Key.EndsWith(".font") ? Fonts() : it.Key == "save.format" ? Core.ImageIO.SaveExt.Select(x => x.TrimStart('.')).ToArray() : null;
                    Control t = options != null ? new ComboBox { DropDownStyle = it.Key == "save.format" ? ComboBoxStyle.DropDownList : ComboBoxStyle.DropDown, Width = Ui.S(260) } : (Control)new TextBox { Width = Ui.S(420), BorderStyle = BorderStyle.FixedSingle };
                    if (t is ComboBox tb) { tb.Items.AddRange(options); tb.SelectedIndexChanged += (s, e) => Apply(tb.Text.Trim()); }
                    t.Text = Settings.Str(it.Key);
                    t.Leave += (s, e) => { if (t.Text.Trim() != Settings.Str(it.Key)) Apply(t.Text.Trim()); };
                    t.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { Apply(t.Text.Trim()); e.SuppressKeyPress = true; } };
                    input = t; break;
            }
            input.Location = new Point(0, Ui.S(1));
            editor.Controls.Add(input);
            filling = false;
        }

        static string[] Fonts() { try { return FontFamily.Families.Select(f => f.Name).Where(n => n.Length > 0).ToArray(); } catch { return new string[0]; } }

        /// <summary>Zapíše hodnotu označeného řádku a hned ji uplatní.</summary>
        public void Apply(object value)
        {
            var it = Current;
            if (it == null || filling) return;
            Settings.Set(it.Key, value); Settings.Save();
            F.SettingChanged(it.Key);
            list.Invalidate();
        }

        void ResetAll()
        {
            var changed = all.Where(i => i.Changed).ToList();
            if (changed.Count == 0) { note.Text = "Všechno už je výchozí."; return; }
            if (Dialogs.Ask(this, $"Vrátit {changed.Count} {(changed.Count == 1 ? "změněné" : changed.Count < 5 ? "změněná" : "změněných")} nastavení na výchozí?\n\nPaleta, vlastní klávesy a poloha okna zůstanou.", "Paint-Boy", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            foreach (var i in changed) Settings.Set(i.Key, i.Def.Default);
            Settings.Save();
            foreach (var i in changed) F.SettingChanged(i.Key);
            ShowEditor(); list.Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            if (k == (Keys.Control | Keys.F)) { search.Focus(); search.SelectAll(); return true; }
            return base.ProcessCmdKey(ref msg, k);
        }

        void DrawRow(object s, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= rows.Count) return;
            var r = e.Bounds; bool sel = (e.State & DrawItemState.Selected) != 0;
            var fmt = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (rows[e.Index] is string head)
            {
                using (var b = new SolidBrush(Theme.Chrome)) e.Graphics.FillRectangle(b, r);
                TextRenderer.DrawText(e.Graphics, head, Ui.Bold, new Rectangle(r.X + Ui.S(6), r.Y, r.Width, r.Height), Theme.Ink, fmt);
                return;
            }
            var it = (Item)rows[e.Index]; var font = it.Changed ? Ui.Bold : Ui.Font; int vw = Ui.S(170);
            using (var b = new SolidBrush(sel ? Theme.AccentSoft : Theme.Paper)) e.Graphics.FillRectangle(b, r);
            TextRenderer.DrawText(e.Graphics, it.Text, font, new Rectangle(r.X + Ui.S(12), r.Y, r.Width - vw - Ui.S(20), r.Height), Theme.Ink, fmt);
            var vr = new Rectangle(r.Right - vw, r.Y, vw - Ui.S(8), r.Height);
            if (it.Kind == Kind.Color) using (var b = new SolidBrush(Settings.Col(it.Key))) e.Graphics.FillRectangle(b, vr.X - Ui.S(22), vr.Y + Ui.S(5), Ui.S(14), vr.Height - Ui.S(10));
            TextRenderer.DrawText(e.Graphics, it.Value, font, vr, it.Changed ? Theme.Accent : Theme.Ink2, fmt);
        }
    }
}
