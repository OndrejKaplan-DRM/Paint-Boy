// Výběr symbolů pro text, bubliny a nadpisy: záložky podle oboru (věda, lékařství, fyzika, matematika…) a naposledy použité.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;

namespace PaintBoy.UI
{
    static class Symbols
    {
        static string[] S(string s) => s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        static string[] Chars(string s)
        {
            var res = new List<string>();
            var e = StringInfo.GetTextElementEnumerator(s.Replace(" ", ""));
            while (e.MoveNext()) res.Add((string)e.Current);
            return res.ToArray();
        }

        /// <summary>Záložky: název a položky (znak nebo krátký zápis, třeba „SpO₂“).</summary>
        public static readonly (string Name, string[] Items)[] Groups =
        {
            ("Řecká", Chars("αβγδεζηθικλμνξοπρσςτυφχψω ϑϕϵ ΑΒΓΔΕΖΗΘΙΚΛΜΝΞΟΠΡΣΤΥΦΧΨΩ")),
            ("Matematika", Chars("±∓×÷·−≈≠≡≤≥≪≫∝∞√∛∑∏∫∬∮∂∇∆∈∉⊂⊃⊆⊇∪∩∅∀∃¬∧∨⇒⇔∴∵∠⊥∥≅∼°′″‰½⅓⅔¼¾⅛ℕℤℚℝℂ")),
            ("Fyzika a jednotky", S("° ℃ ℉ K Å µ Ω ħ λ ν ω Φ Ψ ε₀ μ₀ Δt Δx ∂ ∇ ⊙ ⊕ ⊗ ↯ ² ³ ⁻¹ ⁻² ×10³ ×10⁻³ ×10⁶ ×10⁻⁶ ×10⁹ m/s m·s⁻² m² m³ kg·m/s² N J W V A Pa Hz eV mol dB lx")),
            ("Chemie", S("→ ⇌ ⇄ ↑ ↓ Δ ‡ • ⁺ ⁻ ²⁺ ³⁺ ²⁻ ³⁻ H⁺ OH⁻ H₂O H₂O₂ CO₂ O₂ N₂ H₂ NH₃ NH₄⁺ Na⁺ K⁺ Cl⁻ Ca²⁺ Mg²⁺ Fe²⁺ Fe³⁺ SO₄²⁻ PO₄³⁻ HCO₃⁻ NO₃⁻ NaCl C₆H₁₂O₆ CH₃ COOH pH pKₐ [ ]")),
            ("Lékařství", S("♂ ♀ ℞ ⚕ ✚ † ↑ ↓ ↗ ↘ ⊕ ⊖ Ø ⌀ °C TK TF DF SpO₂ mmHg mmol/l µmol/l mg/dl g/l IU j. i.v. i.m. s.c. p.o. Rp. Dg. Th. 1× 2× 3× BMI kg/m² HbA1c CRP")),
            ("Šipky", Chars("←→↑↓↔↕↖↗↘↙⇐⇒⇑⇓⇔⇕➜➔➤➡⬅⬆⬇↩↪↺↻⟲⟳⤴⤵⇄⇆⇌⟶⟵⟷↯")),
            ("Indexy", Chars("⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾ⁿⁱ₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎ₐₑₒₓₕₖₗₘₙₚₛₜ")),
            ("Značky", Chars("✓✔✗✘★☆●○■□▲△▼▽◆◇♥⚠☎✉⌚⏎①②③④⑤⑥⑦⑧⑨⑩⑪⑫⑬⑭⑮⑯⑰⑱⑲⑳✱✚©®™§¶•…–—«»„“‚‘€$£¥¢№")),
        };

        public const string RecentName = "Naposledy";
        const char Sep = '\u001f';

        public static List<string> Recent() =>
            Settings.Str("symbols.recent").Split(new[] { Sep }, StringSplitOptions.RemoveEmptyEntries).Take(24).ToList();

        public static void Remember(string s)
        {
            var list = Recent();
            list.Remove(s);
            list.Insert(0, s);
            Settings.Set("symbols.recent", string.Join(Sep.ToString(), list.Take(24)));
        }

        public static IEnumerable<string> All => Groups.SelectMany(g => g.Items);
    }

    /// <summary>Rozbalovací panel symbolů: záložky nahoře, mřížka (delší zápisy zaberou víc buněk), náhled kódu dole.</summary>
    static class SymbolPicker
    {
        public static ToolStripDropDown Make(Action<string> pick)
        {
            var dd = new ToolStripDropDown { Padding = new Padding(2), Renderer = MainForm.Renderer };
            var panel = new SymbolGrid(s => { dd.Close(); Symbols.Remember(s); pick(s); });
            dd.Items.Add(new ToolStripControlHost(panel) { AutoSize = false, Size = panel.Size, Margin = Padding.Empty });
            dd.Opening += (o, e) => panel.Reset();
            return dd;
        }

        sealed class SymbolGrid : Control
        {
            readonly Action<string> pick;
            readonly List<(string name, Rectangle r)> tabs = new List<(string, Rectangle)>();
            readonly List<(string s, Rectangle r)> cells = new List<(string, Rectangle)>();
            string tab; int hover = -1;
            readonly int unit = Ui.S(28), per = 13, tabH = Ui.S(22), info = Ui.S(20);
            static Font font;

            public SymbolGrid(Action<string> pick)
            {
                this.pick = pick;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                BackColor = Color.White;
                Cursor = Cursors.Hand;
                font = font ?? new Font(Model.Fonts.Family("Segoe UI Symbol"), Ui.S(15), FontStyle.Regular, GraphicsUnit.Pixel);
                int rows = Math.Max(4, Symbols.Groups.Max(gr => Place(gr.Items, 0).Item2));
                Size = new Size(per * unit + 1, tabH * 2 + Ui.S(6) + unit * rows + info);
                Reset();
            }

            public void Reset() { Select(Symbols.Recent().Count > 0 ? Symbols.RecentName : Symbols.Groups[0].Name); }

            void Select(string name)
            {
                tab = name;
                tabs.Clear();
                int x = 0, y = 0;
                var names = new[] { Symbols.RecentName }.Concat(Symbols.Groups.Select(g => g.Name));
                foreach (var n in names)
                {
                    int w = TextRenderer.MeasureText(n, Ui.Small).Width + Ui.S(12);
                    if (x + w > Width) { x = 0; y += tabH; }
                    tabs.Add((n, new Rectangle(x, y, w, tabH - Ui.S(2))));
                    x += w + Ui.S(2);
                }
                var items = name == Symbols.RecentName ? Symbols.Recent().ToArray() : Symbols.Groups.First(g => g.Name == name).Items;
                cells.Clear();
                cells.AddRange(Place(items, tabH * 2 + Ui.S(6)).Item1);
                hover = -1;
                Invalidate();
            }

            /// <summary>Rozloží položky do řádků po „per“ buňkách; delší zápis zabere 2–4 buňky. Vrací buňky a počet řádků.</summary>
            (List<(string, Rectangle)>, int) Place(IEnumerable<string> items, int top)
            {
                var res = new List<(string, Rectangle)>();
                int cx = 0, row = 0;
                var g = Model.Fonts.Measure;
                foreach (var s in items)
                {
                    int span = Math.Max(1, Math.Min(4, (int)Math.Ceiling((g.MeasureString(s, font).Width + Ui.S(4)) / unit)));
                    if (cx + span > per) { cx = 0; row++; }
                    res.Add((s, new Rectangle(cx * unit, top + row * unit, span * unit, unit)));
                    cx += span;
                }
                return (res, res.Count == 0 ? 0 : row + 1);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(Color.White);
                foreach (var (n, r) in tabs)
                {
                    bool on = n == tab;
                    using (var p = FlatRenderer.Round(r, Ui.S(3)))
                    {
                        using (var b = new SolidBrush(on ? Theme.AccentSoft : Theme.Chrome)) g.FillPath(b, p);
                        if (on) using (var pen = new Pen(Theme.Accent)) g.DrawPath(pen, p);
                    }
                    TextRenderer.DrawText(g, n, Ui.Small, r, on ? Theme.Accent : Theme.Ink2, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                if (cells.Count == 0)
                    TextRenderer.DrawText(g, "Zatím nic – vlož symbol z jiné záložky.", Ui.Small, new Rectangle(0, tabH * 2 + Ui.S(10), Width, Ui.S(20)), Theme.Ink2, TextFormatFlags.HorizontalCenter);
                using (var pen = new Pen(Theme.Line))
                    for (int i = 0; i < cells.Count; i++)
                    {
                        var r = cells[i].r;
                        if (i == hover) using (var b = new SolidBrush(Theme.AccentSoft)) g.FillRectangle(b, r);
                        g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
                        TextRenderer.DrawText(g, cells[i].s, font, r, Theme.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                string infoText = hover >= 0 ? Describe(cells[hover].s) : "Klik vloží do textu, bubliny nebo nadpisu (jinak vznikne nový text)";
                TextRenderer.DrawText(g, infoText, Ui.Small, new Rectangle(Ui.S(4), Height - info, Width - Ui.S(8), info), Theme.Ink2, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            static string Describe(string s)
            {
                var codes = new List<string>();
                for (int i = 0; i < s.Length; i++)
                {
                    int cp = char.ConvertToUtf32(s, i);
                    if (char.IsSurrogatePair(s, i)) i++;
                    codes.Add("U+" + cp.ToString("X4"));
                    if (codes.Count == 4) { codes.Add("…"); break; }
                }
                return s + "   " + string.Join(" ", codes);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                int h = cells.FindIndex(c => c.r.Contains(e.Location));
                if (h != hover) { hover = h; Invalidate(); }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                foreach (var (n, r) in tabs) if (r.Contains(e.Location)) { Select(n); return; }
                int i = cells.FindIndex(c => c.r.Contains(e.Location));
                if (i >= 0) pick(cells[i].s);
            }
        }
    }
}
