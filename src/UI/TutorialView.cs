// Průvodce: pruh dole s popisem (piktogramy nástrojů, psaný text, štítek klávesy, čas a postup) a ukazatel myši,
// který „kliká“ na skutečná tlačítka (styl ukázky ze Sluneční soustavy 200).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PaintBoy.UI
{
    sealed class CaptionBar : Control
    {
        public static readonly Color Bg = Color.FromArgb(22, 33, 59), Accent = Color.FromArgb(255, 138, 61), Muted = Color.FromArgb(160, 174, 200);
        string chapter = "", typed = "", key = "", time = "", hint = "mezerník = pauza  ·  → další  ·  Esc konec";
        string[] icons = new string[0];
        float progress; bool paused; DateTime keyAt;
        readonly Font big, small, bold;

        public CaptionBar()
        {
            Dock = DockStyle.Bottom;
            Height = Ui.S(96);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            big = new Font(Ui.Font.FontFamily, 13.5f * Ui.FontScale, FontStyle.Bold);
            small = new Font(Ui.Font.FontFamily, 9f * Ui.FontScale);
            bold = new Font(Ui.Font.FontFamily, 10f * Ui.FontScale, FontStyle.Bold);
        }

        public string Typed => typed;
        public string Chapter { set { chapter = value ?? ""; Invalidate(); } }
        public string Line { set { typed = value ?? ""; Invalidate(); } }
        public string[] Icons { set { icons = value ?? new string[0]; Invalidate(); } }
        public string Key { set { key = value ?? ""; keyAt = DateTime.Now; Invalidate(); } }
        public string Hint { set { hint = value ?? ""; Invalidate(); } }
        public void Clock(float fraction, string text, bool isPaused) { progress = fraction; time = text; paused = isPaused; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int pad = Ui.S(14), left = Ui.S(210), right = Ui.S(250);
            // vlevo: kapitola
            TextRenderer.DrawText(g, "PRŮVODCE · " + Tutorial.Minutes.ToUpperInvariant(), small, new Rectangle(pad, Ui.S(12), left - pad, Ui.S(18)), Muted, TextFormatFlags.Left);
            TextRenderer.DrawText(g, chapter, bold, new Rectangle(pad, Ui.S(32), left - pad - Ui.S(8), Height - Ui.S(40)), Color.White, TextFormatFlags.Left | TextFormatFlags.WordBreak);
            using (var p = new Pen(Color.FromArgb(52, 68, 104))) g.DrawLine(p, left, Ui.S(12), left, Height - Ui.S(16));
            // uprostřed: piktogramy a text
            int x = left + Ui.S(16), iy = Ui.S(12), isz = Ui.S(24);
            for (int i = 0; i < icons.Length; i++)
            {
                if (i > 0) { TextRenderer.DrawText(g, "→", bold, new Point(x, iy + Ui.S(2)), Muted); x += Ui.S(22); }
                using (var r = TaggedIcon(icons[i], isz)) if (r != null) g.DrawImage(r, x, iy);
                x += isz + Ui.S(6);
            }
            int tx = left + Ui.S(16), ty = Ui.S(44), tw = Width - left - right - Ui.S(24);
            var size = TextRenderer.MeasureText(g, typed, big, new Size(tw, Ui.S(44)), TextFormatFlags.WordBreak);
            TextRenderer.DrawText(g, typed, big, new Rectangle(tx, ty, tw, Ui.S(46)), Color.White, TextFormatFlags.Left | TextFormatFlags.WordBreak);
            if (key.Length > 0)
            {   // štítek klávesy: chvíli větší (vyskočí)
                double age = (DateTime.Now - keyAt).TotalMilliseconds;
                float pop = age < 220 ? 1.18f - (float)(age / 220) * 0.18f : 1f;
                var ks = TextRenderer.MeasureText(key, bold);
                int kw = (int)((ks.Width + Ui.S(18)) * pop), kh = (int)(Ui.S(28) * pop);
                var kr = new Rectangle(x + Ui.S(14), iy - (kh - Ui.S(24)) / 2, kw, kh);
                using (var p = FlatRenderer.Round(kr, Ui.S(6))) { g.FillPath(Brushes.WhiteSmoke, p); using (var pen = new Pen(Accent, Ui.S(2))) g.DrawPath(pen, p); }
                TextRenderer.DrawText(g, key, bold, kr, Bg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                if (age < 240) BeginInvoke(new Action(Invalidate));
            }
            // vpravo: čas, pauza a ovládání
            int rx = Width - right;
            using (var p = new Pen(Color.FromArgb(52, 68, 104))) g.DrawLine(p, rx, Ui.S(12), rx, Height - Ui.S(16));
            TextRenderer.DrawText(g, paused ? "⏸  Pauza" : time, bold, new Rectangle(rx + Ui.S(14), Ui.S(12), right - Ui.S(20), Ui.S(22)), paused ? Accent : Color.White, TextFormatFlags.Left);
            TextRenderer.DrawText(g, hint, small, new Rectangle(rx + Ui.S(14), Ui.S(40), right - Ui.S(20), Ui.S(40)), Muted, TextFormatFlags.Left | TextFormatFlags.WordBreak);
            // postup
            g.SmoothingMode = SmoothingMode.None;
            using (var b = new SolidBrush(Color.FromArgb(37, 52, 87))) g.FillRectangle(b, 0, Height - Ui.S(5), Width, Ui.S(5));
            using (var b = new SolidBrush(Accent)) g.FillRectangle(b, 0, Height - Ui.S(5), Width * Math.Max(0, Math.Min(1, progress)), Ui.S(5));
        }

        /// <summary>Ikona nástroje bíle na tmavém pruhu; „key:Ctrl+V“ nebo jiný text = malý štítek.</summary>
        static Bitmap TaggedIcon(string name, int size)
        {
            if (!Glyphs.Has(name)) return null;
            var b = new Bitmap(size, size);
            using (var g = Graphics.FromImage(b)) Glyphs.Draw(g, name, size, Color.White);
            return b;
        }

        protected override void Dispose(bool disposing) { if (disposing) { big.Dispose(); small.Dispose(); bold.Dispose(); } base.Dispose(disposing); }
    }

    /// <summary>Ukazatel myši průvodce: malé okno bez rámečku nad hlavním oknem, průhledné kolem šipky, klik = kroužek.</summary>
    sealed class CursorOverlay : Form
    {
        readonly int hot;           // poloha hrotu šipky v okně
        float ring = -1; Color ringColor = CaptionBar.Accent;

        public CursorOverlay()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            hot = Ui.S(22);
            Size = new Size(hot * 2, hot * 2);
            BackColor = Color.Magenta; TransparencyKey = Color.Magenta;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x80 | 0x20; return cp; }   // bez aktivace, bez lišty, klik projde
        }

        public Point Hot { get => new Point(Left + hot, Top + hot); set => Location = new Point(value.X - hot, value.Y - hot); }

        public void Ring(float t, bool right = false) { ring = t; ringColor = right ? Color.FromArgb(37, 99, 235) : CaptionBar.Accent; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.Magenta);
            g.SmoothingMode = SmoothingMode.None;     // bez vyhlazení: okraje by se míchaly s průhlednou barvou
            if (ring >= 0 && ring <= 1)
            {
                float r = Ui.S(6) + ring * Ui.S(14);
                using (var p = new Pen(ringColor, Ui.S(3))) g.DrawEllipse(p, hot - r, hot - r, 2 * r, 2 * r);
            }
            float k = Ui.S(1) * 1.25f;
            PointF P(float x, float y) => new PointF(hot + x * k, hot + y * k);
            var arrow = new[] { P(0, 0), P(0, 17), P(4.2f, 13.2f), P(7.2f, 19.8f), P(10, 18.6f), P(7.2f, 12.2f), P(12.6f, 12.2f) };
            g.FillPolygon(Brushes.White, arrow);
            using (var p = new Pen(Color.Black, Math.Max(1, Ui.S(1)))) g.DrawPolygon(p, arrow);
        }
    }
}
