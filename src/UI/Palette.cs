// Paleta dole: barva 1 a 2, 32 pracovních barev ve 2 řadách (levé = 1, pravé = 2, dvojklik = změnit), mřížka 256 barev,
// vlastní barva a vpravo údaje o obrázku (px, DPI, barvy, jméno, složka). Tamtéž jednoduché efekty nad pixely.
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
        Rectangle swatch1, swatch2, swap, more, custom, info1, info2;
        string text1 = "", text2 = "", infoPath;
        readonly Rectangle[] cells = new Rectangle[Settings.PaletteSize];
        const int PerRow = 16;
        readonly ToolTip tip = new ToolTip();

        public Palette(MainForm f)
        {
            F = f;
            Dock = DockStyle.Bottom;
            Height = Ui.S(52);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Chrome;
            Reload();
            Layout_();
        }

        public void Reload() { colors = Settings.Palette(); Invalidate(); }

        void Layout_()
        {
            int pad = Ui.S(6), s = Ui.S(18), gap = Ui.S(2), y0 = Ui.S(6);
            swatch1 = new Rectangle(pad + Ui.S(4), y0 + Ui.S(2), Ui.S(26), Ui.S(26));
            swatch2 = new Rectangle(swatch1.X + Ui.S(14), y0 + Ui.S(16), Ui.S(26), Ui.S(26));
            swap = new Rectangle(swatch1.X + Ui.S(30), y0, Ui.S(12), Ui.S(12));
            int x0 = swatch2.Right + Ui.S(14);
            for (int i = 0; i < cells.Length; i++)
            {
                int col = i % PerRow;
                cells[i] = new Rectangle(x0 + col * (s + gap) + (col >= 2 ? Ui.S(5) : 0), y0 + (i / PerRow) * (s + gap), s, s);   // šedé sloupce zvlášť
            }
            int h2 = s * 2 + gap;
            more = new Rectangle(cells[PerRow - 1].Right + Ui.S(12), y0, Ui.S(96), h2);
            custom = new Rectangle(more.Right + Ui.S(6), y0, Ui.S(88), h2);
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
            for (int i = 0; i < cells.Length; i++) Swatch(g, cells[i], colors[i]);
            Button(g, more, "256 barev", false);
            Button(g, custom, "Vlastní", true);
            // údaje o obrázku: dva řádky vpravo od tlačítek
            int x = custom.Right + Ui.S(14), lh = Ui.Small.Height + Ui.S(3), top = custom.Y + (custom.Height - 2 * lh) / 2;
            info1 = new Rectangle(x, top, Math.Max(0, Width - x - Ui.S(8)), lh);
            info2 = new Rectangle(x, top + lh, info1.Width, lh);
            const TextFormatFlags tf = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, text1, Ui.Small, info1, Theme.Ink, tf);
            TextRenderer.DrawText(g, text2, Ui.Small, info2, Theme.Ink2, tf);
        }

        /// <summary>Údaje o obrázku (MainForm.RefreshInfo); path = soubor nebo složka, kterou otevře klik na 2. řádek.</summary>
        public void SetInfo(string line1, string line2, string path)
        {
            if (line1 == text1 && line2 == text2 && path == infoPath) return;
            text1 = line1 ?? ""; text2 = line2 ?? ""; infoPath = path;
            Invalidate(new Rectangle(custom.Right, 0, Math.Max(0, Width - custom.Right), Height));
        }
        public string InfoText => text1 + "\n" + text2;

        static void Swatch(Graphics g, Rectangle r, Color c)
        {
            if (c.A < 255) { g.FillRectangle(Brushes.White, r); using (var h = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.Gainsboro, Color.White)) g.FillRectangle(h, r); }
            using (var b = new SolidBrush(c)) g.FillRectangle(b, r);
            using (var p = new Pen(Color.FromArgb(120, 0, 0, 0))) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
        }

        /// <summary>Tlačítko s obrázkem: mřížka barev (256), nebo barevné kolo (vlastní barva).</summary>
        static void Button(Graphics g, Rectangle r, string text, bool wheel)
        {
            using (var p = FlatRenderer.Round(r, Ui.S(3))) { g.FillPath(Brushes.White, p); using (var pen = new Pen(Theme.Line)) g.DrawPath(pen, p); }
            int d = Ui.S(22);
            var ic = new Rectangle(r.X + Ui.S(7), r.Y + (r.Height - d) / 2, d, d);
            if (wheel) Wheel(g, ic);
            else
            {
                int n = 4, c = d / n;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                        using (var b = new SolidBrush(ColorFromHsv(j * 90 + i * 22, 0.85, 1 - i * 0.18))) g.FillRectangle(b, ic.X + j * c, ic.Y + i * c, c - 1, c - 1);
            }
            var tr = new Rectangle(ic.Right + Ui.S(4), r.Y, r.Right - ic.Right - Ui.S(6), r.Height);
            TextRenderer.DrawText(g, text, Ui.Small, tr, Theme.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        static void Wheel(Graphics g, Rectangle r)
        {
            var old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int a = 0; a < 360; a += 30)
                using (var b = new SolidBrush(ColorFromHsv(a, 0.9, 1))) g.FillPie(b, r, a - 90, 31);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, Rectangle.Inflate(r, -r.Width / 4, -r.Height / 4));
            using (var p = new Pen(Color.FromArgb(90, 0, 0, 0))) g.DrawEllipse(p, r);
            g.SmoothingMode = old;
        }

        static Color ColorFromHsv(double h, double s, double v)
        {
            h = ((h % 360) + 360) % 360; double c = v * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - c, r = 0, gg = 0, b = 0;
            if (h < 60) { r = c; gg = x; } else if (h < 120) { r = x; gg = c; } else if (h < 180) { gg = c; b = x; } else if (h < 240) { gg = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            return Color.FromArgb((int)((r + m) * 255), (int)((gg + m) * 255), (int)((b + m) * 255));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int which = e.Button == MouseButtons.Right ? 2 : 1;
            for (int i = 0; i < cells.Length; i++) if (cells[i].Contains(e.Location)) { F.SetColor(colors[i], which); return; }
            if (swap.Contains(e.Location) || (swatch1.Contains(e.Location) && e.Clicks > 1)) { F.SwapColors(); return; }
            if (swatch1.Contains(e.Location)) { PickCustom(1); return; }
            if (swatch2.Contains(e.Location)) { PickCustom(2); return; }
            if (more.Contains(e.Location)) { ShowGrid(); return; }
            if (custom.Contains(e.Location)) { PickCustom(which); return; }
            if (info1.Contains(e.Location) && F.Commands.TryGetValue("props", out var props)) { props.Run(); return; }
            if (info2.Contains(e.Location) && infoPath != null) { Output.Reveal(infoPath); return; }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            for (int i = 0; i < cells.Length; i++)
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
            for (int i = 0; i < cells.Length; i++) if (cells[i].Contains(e.Location)) t = Settings.ToHex(colors[i]) + " · levé = barva 1, pravé = barva 2, dvojklik = změnit";
            if (swap.Contains(e.Location)) t = "Prohodit barvu 1 a 2";
            if (swatch1.Contains(e.Location)) t = "Barva 1 " + Settings.ToHex(F.C1) + " (klik = změnit)";
            if (swatch2.Contains(e.Location)) t = "Barva 2 " + Settings.ToHex(F.C2) + " (pozadí, výplň, guma)";
            if (more.Contains(e.Location)) t = "Mřížka 256 barev";
            if (custom.Contains(e.Location)) t = "Vlastní barva: libovolný odstín (levé = barva 1, pravé = barva 2)";
            if (swatch1.Contains(e.Location) && F.CurrentTool is HighlighterTool) t = "Barva zvýrazňovače " + Settings.ToHex(Settings.Col("highlighter.color")) + " (klik = změnit)";
            if (info1.Contains(e.Location)) t = "Vlastnosti obrázku (DPI pro tisk) · klik";
            if (info2.Contains(e.Location)) t = (infoPath ?? "") + " · klik otevře složku";
            Cursor = info1.Contains(e.Location) || info2.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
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
            if (Dialogs.Common(dialog, FindForm()) != DialogResult.OK) return null;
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

        /// <summary>Otevřená mřížka 256 barev (zkouška v okně na ni kliká); po zavření null.</summary>
        public ToolStripDropDown GridDrop { get; private set; }

        /// <summary>Které políčko mřížky je pod bodem (x, y); -1 = pod poslední řadou. Okraj mřížky (1 px kolem) patří krajnímu políčku:
        /// bez toho klik na pravý okraj vybral první barvu další řady.</summary>
        public static int GridIndex(int x, int y, int cell, int perRow, int count)
        {
            int col = Math.Min(perRow - 1, Math.Max(0, x - 1) / cell), row = Math.Max(0, y - 1) / cell;
            int i = row * perRow + col;
            return i < count ? i : -1;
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
                int i = GridIndex(e.X, e.Y, s, n, cols.Count);
                if (i < 0) return;
                F.SetColor(cols[i], e.Button == MouseButtons.Right ? 2 : 1);
                dd.Close();
            };
            dd.Closed += (o, e) => { if (GridDrop == dd) GridDrop = null; BeginInvoke(new Action(dd.Dispose)); };
            GridDrop = dd;
            dd.Show(this, new Point(more.X, -grid.Height - Ui.S(30)));
        }

        protected override void Dispose(bool disposing) { if (disposing) tip.Dispose(); base.Dispose(disposing); }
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
