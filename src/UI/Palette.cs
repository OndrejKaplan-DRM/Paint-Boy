// Paleta dole: barva 1 a 2, 16 pracovních barev (levé = 1, pravé = 2, dvojklik = změnit), mřížka 256 barev, vlastní barva.
// Tamtéž výběr symbolů a jednoduché efekty nad pixely.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed class Palette : Control
    {
        readonly MainForm F;
        List<Color> colors;
        static ColorDialog dialog;
        Rectangle swatch1, swatch2, swap, more, custom;
        readonly Rectangle[] cells = new Rectangle[16];
        readonly ToolTip tip = new ToolTip();

        public Palette(MainForm f)
        {
            F = f;
            Dock = DockStyle.Bottom;
            Height = Ui.S(46);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Chrome;
            Reload();
            Layout_();
        }

        public void Reload() { colors = Settings.Palette(); Invalidate(); }

        void Layout_()
        {
            int pad = Ui.S(6), s = Ui.S(17), gap = Ui.S(2), y0 = Ui.S(5);
            swatch1 = new Rectangle(pad + Ui.S(4), y0, Ui.S(24), Ui.S(24));
            swatch2 = new Rectangle(swatch1.X + Ui.S(12), y0 + Ui.S(12), Ui.S(24), Ui.S(24));
            swap = new Rectangle(swatch1.X + Ui.S(28), y0 - Ui.S(1), Ui.S(12), Ui.S(12));
            int x0 = swatch2.Right + Ui.S(14);
            for (int i = 0; i < 16; i++) cells[i] = new Rectangle(x0 + (i % 8) * (s + gap), y0 + (i / 8) * (s + gap), s, s);
            more = new Rectangle(cells[7].Right + Ui.S(10), y0, Ui.S(72), s * 2 + gap);
            custom = new Rectangle(more.Right + Ui.S(6), y0, Ui.S(72), s * 2 + gap);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Chrome);
            using (var p = new Pen(Theme.Line)) g.DrawLine(p, 0, 0, Width, 0);
            bool hl = F.CurrentTool is HighlighterTool;
            Color first = hl ? Settings.Col("highlighter.color") : F.C1;
            Swatch(g, swatch2, F.C2); Swatch(g, swatch1, first);
            g.TranslateTransform(swap.X, swap.Y); Glyphs.Draw(g, "swap", swap.Width, Theme.Ink2); g.ResetTransform();
            for (int i = 0; i < 16; i++) Swatch(g, cells[i], colors[i]);
            Button(g, more, "256 barev…");
            Button(g, custom, "Vlastní…");
            using (var b = new SolidBrush(Theme.Ink2))
                g.DrawString(hl ? "Barva zvýrazňovače" : "Levé tlačítko = barva 1, pravé = barva 2 · dvojklik změní barvu v paletě",
                    Ui.Small, b, custom.Right + Ui.S(12), Height / 2 - Ui.Small.Height / 2);
        }

        static void Swatch(Graphics g, Rectangle r, Color c)
        {
            if (c.A < 255) { g.FillRectangle(Brushes.White, r); using (var h = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.Gainsboro, Color.White)) g.FillRectangle(h, r); }
            using (var b = new SolidBrush(c)) g.FillRectangle(b, r);
            using (var p = new Pen(Color.FromArgb(120, 0, 0, 0))) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
        }

        static void Button(Graphics g, Rectangle r, string text)
        {
            using (var p = FlatRenderer.Round(r, Ui.S(3))) { g.FillPath(Brushes.White, p); using (var pen = new Pen(Theme.Line)) g.DrawPath(pen, p); }
            TextRenderer.DrawText(g, text, Ui.Small, r, Theme.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int which = e.Button == MouseButtons.Right ? 2 : 1;
            for (int i = 0; i < 16; i++) if (cells[i].Contains(e.Location)) { F.SetColor(colors[i], which); return; }
            if (swap.Contains(e.Location) || (swatch1.Contains(e.Location) && e.Clicks > 1)) { F.SwapColors(); return; }
            if (swatch1.Contains(e.Location)) { PickCustom(1); return; }
            if (swatch2.Contains(e.Location)) { PickCustom(2); return; }
            if (more.Contains(e.Location)) { ShowGrid(); return; }
            if (custom.Contains(e.Location)) { PickCustom(which); return; }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            for (int i = 0; i < 16; i++)
                if (cells[i].Contains(e.Location))
                {
                    var c = Ask(colors[i]);
                    if (c == null) return;
                    colors[i] = c.Value; Settings.SetPalette(colors); F.SetColor(c.Value, 1); Invalidate();
                    return;
                }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            string t = null;
            for (int i = 0; i < 16; i++) if (cells[i].Contains(e.Location)) t = Settings.ToHex(colors[i]) + " · levé = barva 1, pravé = barva 2, dvojklik = změnit";
            if (swap.Contains(e.Location)) t = "Prohodit barvu 1 a 2";
            if (swatch1.Contains(e.Location)) t = "Barva 1 " + Settings.ToHex(F.C1) + " (klik = změnit)";
            if (swatch2.Contains(e.Location)) t = "Barva 2 " + Settings.ToHex(F.C2) + " (pozadí, výplň, guma)";
            if (tip.GetToolTip(this) != (t ?? "")) tip.SetToolTip(this, t ?? "");
        }

        public void PickCustom(int which)
        {
            var c = Ask(which == 1 ? F.C1 : F.C2);
            if (c != null) F.SetColor(c.Value, which);
        }

        Color? Ask(Color start)
        {
            if (dialog == null)
            {
                dialog = new ColorDialog { FullOpen = true, AnyColor = true };
                var saved = Settings.Str("colors.custom").Split(',').Select(s => int.TryParse(s, out int v) ? v : -1).Where(v => v >= 0).ToArray();
                if (saved.Length > 0) dialog.CustomColors = saved;
            }
            dialog.Color = start;
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return null;
            Settings.Set("colors.custom", string.Join(",", dialog.CustomColors));
            return dialog.Color;
        }

        /// <summary>Mřížka 256 barev: 32 šedí a 16 odstínů × 14 světlostí a sytostí.</summary>
        public static List<Color> Colors256()
        {
            var list = new List<Color>();
            for (int i = 0; i < 32; i++) { int v = (int)Math.Round(255 * (31 - i) / 31.0); list.Add(Color.FromArgb(v, v, v)); }
            for (int row = 0; row < 14; row++)
                for (int col = 0; col < 16; col++)
                {
                    double h = col * 22.5, s = row < 9 ? 1.0 : 0.45, l = row < 9 ? 0.9 - row * 0.075 : 0.8 - (row - 9) * 0.12;
                    list.Add(Hsl(h, s, l));
                }
            return list;
        }

        static Color Hsl(double h, double s, double l)
        {
            double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2, r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; } else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            int K(double v) => Math.Max(0, Math.Min(255, (int)Math.Round((v + m) * 255)));
            return Color.FromArgb(K(r), K(g), K(b));
        }

        public void ShowGrid()
        {
            var cols = Colors256();
            int s = Ui.S(15), n = 16;
            var grid = new Control { Size = new Size(n * s + 2, cols.Count / n * s + 2), Cursor = Cursors.Hand };
            grid.Paint += (o, e) =>
            {
                for (int i = 0; i < cols.Count; i++)
                    using (var b = new SolidBrush(cols[i])) e.Graphics.FillRectangle(b, 1 + i % n * s, 1 + i / n * s, s - 1, s - 1);
            };
            var host = new ToolStripControlHost(grid) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = grid.Size };
            var dd = new ToolStripDropDown { Padding = new Padding(2), Renderer = MainForm.Renderer };
            dd.Items.Add(host);
            dd.Items.Add(new ToolStripLabel("Levé tlačítko = barva 1, pravé = barva 2") { ForeColor = Theme.Ink2, Font = Ui.Small });
            grid.MouseDown += (o, e) =>
            {
                int i = (e.Y - 1) / s * n + (e.X - 1) / s;
                if (i < 0 || i >= cols.Count) return;
                F.SetColor(cols[i], e.Button == MouseButtons.Right ? 2 : 1);
                dd.Close();
            };
            dd.Closed += (o, e) => BeginInvoke(new Action(dd.Dispose));
            dd.Show(this, new Point(more.X, -grid.Height - Ui.S(30)));
        }

        protected override void Dispose(bool disposing) { if (disposing) tip.Dispose(); base.Dispose(disposing); }
    }

    /// <summary>Mřížka symbolů pro text a bubliny (šipky, fajfky, čísla v kroužku, měna, matematika…).</summary>
    static class SymbolPicker
    {
        public const string Symbols = "→←↑↓↔↕⇒⇐➜➤✓✔✗✘★☆●○■□▲△▼▽◆◇♥⚠☎✉⌚⏎①②③④⑤⑥⑦⑧⑨⑩✱✚±×÷≈≠≤≥∞√∑°‰€$£¥©®™§¶•…–—«»„“";

        public static ToolStripDropDown Make(Action<string> pick)
        {
            int n = 12, s = Ui.S(26);
            var chars = new List<string>();
            var e = System.Globalization.StringInfo.GetTextElementEnumerator(Symbols);
            while (e.MoveNext()) chars.Add((string)e.Current);
            var grid = new Control { Size = new Size(n * s + 1, (chars.Count + n - 1) / n * s + 1), Cursor = Cursors.Hand, BackColor = Color.White };
            var f = new Font("Segoe UI Symbol", 12f);
            grid.Paint += (o, ev) =>
            {
                using (var p = new Pen(Theme.Line))
                    for (int i = 0; i < chars.Count; i++)
                    {
                        var r = new Rectangle(i % n * s, i / n * s, s, s);
                        ev.Graphics.DrawRectangle(p, r);
                        TextRenderer.DrawText(ev.Graphics, chars[i], f, r, Theme.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
            };
            var dd = new ToolStripDropDown { Padding = new Padding(2), Renderer = MainForm.Renderer };
            dd.Items.Add(new ToolStripControlHost(grid) { AutoSize = false, Size = grid.Size, Margin = Padding.Empty });
            grid.MouseDown += (o, ev) =>
            {
                int i = ev.Y / s * n + ev.X / s;
                if (i < 0 || i >= chars.Count) return;
                dd.Close();
                pick(chars[i]);
            };
            return dd;
        }
    }

    static class Effects
    {
        public static void Invert(Bitmap b)
        {
            var r = Raster.Bounds(b); var a = Raster.Read(b, r, out _);
            for (int i = 0; i < a.Length; i++) a[i] = (a[i] & 0xFF000000u) | (~a[i] & 0x00FFFFFFu);
            Raster.Write(b, r, a);
        }

        public static void Gray(Bitmap b)
        {
            var r = Raster.Bounds(b); var a = Raster.Read(b, r, out _);
            for (int i = 0; i < a.Length; i++)
            {
                uint p = a[i];
                uint y = (uint)((((p >> 16) & 255) * 299 + ((p >> 8) & 255) * 587 + (p & 255) * 114) / 1000);
                a[i] = (p & 0xFF000000u) | y << 16 | y << 8 | y;
            }
            Raster.Write(b, r, a);
        }
    }
}
