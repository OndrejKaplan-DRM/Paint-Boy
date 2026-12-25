// Snímek obrazovky: skryje okno, vyfotí všechny monitory, u výřezu nechá nad zmraženým snímkem táhnout oblast nebo kliknout na okno.
// 1.1: výběr okna kliknutím, stejné místo znovu, výřez se zpožděním (stihneš otevřít nabídku) a dlouhá stránka (ScrollCapture).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    static class ScreenCapture
    {
        /// <summary>Výřez (region) nebo celá obrazovka. delay = odpočet v sekundách, -1 = podle nastavení capture.delay.</summary>
        public static Bitmap Take(Form owner, bool region, bool hideOwner = true, int delay = -1) =>
            WithScreen(owner, hideOwner, delay < 0 ? Settings.Int("capture.delay") : delay, region ? WindowList() : null, (shot, windows) =>
            {
                if (!region) return Raster.Copy(shot, Raster.Bounds(shot));
                var r = Pick(shot, windows, CaptureForm.Help);
                return r.Width > 0 ? Raster.Copy(shot, r) : null;
            });

        /// <summary>Dlouhá stránka: vybraná oblast a všechno, co se pod ní ukáže po posunutí dolů. Null = zrušeno.</summary>
        public static Bitmap Long(Form owner, bool hideOwner, out ScrollCapture.End end)
        {
            var how = ScrollCapture.End.Still;
            var res = WithScreen(owner, hideOwner, 0, WindowList(), (shot, windows) =>
            {
                var r = Pick(shot, windows, "Táhni přes obsah stránky (bez posuvníku) · pak se posouvá sama dolů · klik = celé okno · Esc = zrušit");
                if (r.Width <= 0) return null;
                r.Offset(SystemInformation.VirtualScreen.Location);
                return ScrollCapture.Run(r, out how);
            });
            end = how; return res;
        }

        /// <summary>Nechá vybrat oblast nad zmraženým snímkem a zapamatuje si ji. Vrací souřadnice ve snímku, prázdné = zrušeno.</summary>
        static Rectangle Pick(Bitmap shot, List<Rectangle> windows, string help)
        {
            using (var f = new CaptureForm(shot, windows) { Hint = help })
            {
                if (Dialogs.Show(f, null) != DialogResult.OK || f.Result.Width <= 0 || f.Result.Height <= 0) return Rectangle.Empty;
                var r = f.Result; r.Offset(SystemInformation.VirtualScreen.Location); Last = r;
                return f.Result;
            }
        }

        /// <summary>Stejné místo obrazovky jako minule, bez výběru. Null = místo už na žádném monitoru není.</summary>
        public static Bitmap Repeat(Form owner, bool hideOwner)
        {
            Rectangle r;
            using (new TruePixels())
            {
                var vs = SystemInformation.VirtualScreen; r = Rectangle.Intersect(Last, vs);
                if (r.Width < 1 || r.Height < 1) return null;
                r.Offset(-vs.X, -vs.Y);
            }
            return WithScreen(owner, hideOwner, 0, null, (shot, w) => Raster.Copy(shot, r));
        }

        /// <summary>Poslední výřez v souřadnicích obrazovky (prázdný = žádný nebyl).</summary>
        public static Rectangle Last
        {
            get
            {
                var p = Settings.Str("capture.last").Split(','); var v = new int[4];
                for (int i = 0; i < 4; i++) if (p.Length != 4 || !int.TryParse(p[i], out v[i])) return Rectangle.Empty;
                return v[2] > 0 && v[3] > 0 ? new Rectangle(v[0], v[1], v[2], v[3]) : Rectangle.Empty;
            }
            set => Settings.Set("capture.last", $"{value.X},{value.Y},{value.Width},{value.Height}");
        }

        static Func<List<Rectangle>> WindowList() => WindowsHook ?? Windows;

        /// <summary>Schová okno Paint-Boye (klávesa odkudkoli: okno vzadu nebo na liště neschovává), případně odpočítá, vyfotí obrazovku a vrátí výsledek.</summary>
        static Bitmap WithScreen(Form owner, bool hideOwner, int delay, Func<List<Rectangle>> windows, Func<Bitmap, List<Rectangle>, Bitmap> pick)
        {
            bool hide = hideOwner && Settings.Bool("capture.hide");
            var state = owner.WindowState;
            try
            {
                if (hide) { owner.Hide(); Application.DoEvents(); if (delay == 0) Thread.Sleep(260); }
                using (new TruePixels())                                // až po schování okna: to patří do měřítka programu
                {
                    if (delay > 0 && !Countdown.Wait(delay)) return null;
                    var list = windows?.Invoke();                       // dřív než překryvné okno, ať není samo v seznamu
                    using (var shot = Grab()) return pick(shot, list);
                }
            }
            finally { if (hide) { owner.Show(); owner.WindowState = state; owner.Activate(); } }
        }

        /// <summary>Celá virtuální obrazovka (všechny monitory) v 32 bpp s neprůhledností.</summary>
        public static Bitmap Grab()
        {
            var vs = SystemInformation.VirtualScreen;
            using (var rgb = new Bitmap(vs.Width, vs.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(rgb)) g.CopyFromScreen(vs.Left, vs.Top, 0, 0, vs.Size, CopyPixelOperation.SourceCopy);
                return ImageIO.ToArgb(rgb);
            }
        }

        // ---- okna na obrazovce ----
        /// <summary>Zkoušky: vlastní seznam oken místo skutečných.</summary>
        internal static Func<List<Rectangle>> WindowsHook;

        /// <summary>Viditelná okna shora dolů v souřadnicích obrazovky, bez neviditelného stínu kolem nich a bez plochy.</summary>
        internal static List<Rectangle> Windows()
        {
            var res = new List<Rectangle>();
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return res;
            try
            {
                Native.EnumWindows((h, _) =>
                {
                    if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true;
                    if (Native.DwmInt(h, 14, out int cloaked, 4) == 0 && cloaked != 0) return true;              // okno na jiné ploše nebo uspaná aplikace
                    int ex = Native.GetWindowLong(h, -20);
                    if ((ex & 0x80020) == 0x80020) return true;                                                  // průhledná vrstva, kterou myš propadne
                    var name = new StringBuilder(64); Native.GetClassName(h, name, 64);
                    string cls = name.ToString(); if (cls == "Progman" || cls == "WorkerW") return true;         // plocha: klik na ni = celý monitor
                    if (!Native.GetWindowRect(h, out var w)) return true;
                    var r = w.Rect;
                    if (Native.DwmRect(h, 9, out var d, 16) == 0)
                    {
                        // skutečný okraj okna; na monitoru s jiným měřítkem je v jiných souřadnicích, pak platí okno i s okrajem
                        var f = d.Rect; int m = Ui.S(14);
                        if (Math.Abs(f.X - r.X) <= m && Math.Abs(f.Y - r.Y) <= m && Math.Abs(f.Right - r.Right) <= m && Math.Abs(f.Bottom - r.Bottom) <= m) r = f;
                    }
                    if (r.Width >= 16 && r.Height >= 16) res.Add(r);
                    return true;
                }, IntPtr.Zero);
            }
            catch { res.Clear(); }          // bez seznamu oken výřez funguje dál, klik vezme monitor
            return res;
        }

        static class Native
        {
            public delegate bool Each(IntPtr h, IntPtr l);
            public struct R { public int L, T, Ri, B; public Rectangle Rect => Rectangle.FromLTRB(L, T, Ri, B); }
            [DllImport("user32.dll")] public static extern bool EnumWindows(Each f, IntPtr l);
            [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
            [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
            [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
            [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
            [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] public static extern int DwmInt(IntPtr h, int a, out int v, int n);
            [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] public static extern int DwmRect(IntPtr h, int a, out R v, int n);
        }
    }

    /// <summary>Po dobu výřezu počítá vlákno ve skutečných bodech každého monitoru. Od 1.3 tak běží celý program (app.manifest); pojistka
    /// platí pro Windows, které manifest neznají (10 před verzí 1703), a pro program spuštěný s vynuceným měřítkem (Vlastnosti exe →
    /// Kompatibilita): tam by monitor s jiným měřítkem Windows přepočítaly a snímek by byl rozmazaný, jinak velký a okno pod myší vedle.</summary>
    sealed class TruePixels : IDisposable
    {
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        readonly IntPtr old;

        public TruePixels()
        {
            try { old = SetThreadDpiAwarenessContext((IntPtr)(-4)); if (old == IntPtr.Zero) old = SetThreadDpiAwarenessContext((IntPtr)(-3)); } catch { }      // Windows starší než 10 (1607): bez přepnutí
        }

        public void Dispose() { if (old != IntPtr.Zero) SetThreadDpiAwarenessContext(old); }
    }

    /// <summary>Odpočet před výřezem: malé okénko dole v rohu, které nebere zaměření, takže otevřená nabídka zůstane otevřená. Klik na něj výřez zruší.</summary>
    sealed class Countdown : Form
    {
        int left; bool cancelled;

        Countdown(int seconds)
        {
            left = seconds;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Size = Ui.Sz(230, 64);
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea; Location = new Point(wa.Right - Width - Ui.S(16), wa.Bottom - Height - Ui.S(16));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80 | 0x8; return p; } }      // bez zaměření, mimo lištu, nahoře

        /// <summary>Zkoušky: zruší běžící odpočet jako klik.</summary>
        internal static bool CancelNow;

        public static bool Wait(int seconds)
        {
            using (var f = new Countdown(seconds))
            {
                f.Show();
                var sw = Stopwatch.StartNew(); long total = seconds * 1000L;
                while (!f.cancelled && !CancelNow && sw.ElapsedMilliseconds < total)
                {
                    int now = (int)((total - sw.ElapsedMilliseconds + 999) / 1000);
                    if (now != f.left) { f.left = now; f.Invalidate(); }
                    Application.DoEvents(); Thread.Sleep(15);
                }
                bool ok = !f.cancelled && !CancelNow; CancelNow = false;
                f.Hide(); Application.DoEvents(); if (ok) Thread.Sleep(120);                 // okénko nesmí zůstat na snímku
                return ok;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e) => cancelled = true;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Color.FromArgb(30, 35, 41));
            using (var p = new Pen(Theme.Accent, Ui.S(2))) g.DrawRectangle(p, Ui.S(1), Ui.S(1), Width - Ui.S(2), Height - Ui.S(2));
            using (var big = new Font(Ui.Font.FontFamily, Ui.Font.Size * 2.2f, FontStyle.Bold))
                TextRenderer.DrawText(g, left.ToString(), big, new Rectangle(Ui.S(6), 0, Ui.S(52), Height), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "Výřez obrazovky\nklik sem = zrušit", Ui.Font, new Rectangle(Ui.S(62), 0, Width - Ui.S(68), Height), Color.White, TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>Výběr výřezu přes celou obrazovku: táhni oblast · klik = okno pod myší (na ploše celý monitor) · M = monitor · Enter = vše · Esc = zrušit.</summary>
    sealed class CaptureForm : Form
    {
        readonly Bitmap shot, dim;
        readonly List<Rectangle> windows;           // shora dolů, v souřadnicích snímku
        readonly Rectangle all; readonly Point origin;
        Point start; bool dragging;
        Rectangle sel, hover, banner;
        public Rectangle Result { get; private set; }
        /// <summary>Okno, které by teď vzal klik (prázdné = celý monitor).</summary>
        public Rectangle Hover => hover;

        public CaptureForm(Bitmap shot, IEnumerable<Rectangle> screenWindows = null)
        {
            this.shot = shot; all = Raster.Bounds(shot); origin = SystemInformation.VirtualScreen.Location;
            windows = (screenWindows ?? new Rectangle[0]).Select(r => { r.Offset(-origin.X, -origin.Y); return Rectangle.Intersect(r, all); }).Where(r => r.Width >= 4 && r.Height >= 4).ToList();
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; Bounds = SystemInformation.VirtualScreen;
            TopMost = true; ShowInTaskbar = false; KeyPreview = true; Cursor = Cursors.Cross;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            dim = new Bitmap(shot.Width, shot.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(dim))
            {
                g.DrawImage(shot, all, all, GraphicsUnit.Pixel);
                using (var b = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillRectangle(b, all);
            }
        }

        Rectangle WindowAt(Point p) => windows.FirstOrDefault(r => r.Contains(p));

        Rectangle MonitorAt(Point p)
        {
            var r = Screen.FromPoint(new Point(p.X + origin.X, p.Y + origin.Y)).Bounds; r.Offset(-origin.X, -origin.Y);
            r = Rectangle.Intersect(r, all);
            return r.Width > 0 && r.Height > 0 ? r : all;
        }

        /// <summary>Kreslí se jen změněná část: na T460 je celá obrazovka při každém pohybu myši znát.</summary>
        void Redraw(Rectangle r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            r = Rectangle.Inflate(r, Ui.S(5), Ui.S(34)); if (r.Width < Ui.S(320)) r.Width = Ui.S(320);         // i s popiskem nad výřezem
            Invalidate(r);
        }

        void SetHover(Point p)
        {
            var w = WindowAt(p); var b = BannerAt(p);
            if (w != hover) { Redraw(hover); hover = w; Redraw(hover); }
            if (b != banner) { Invalidate(banner); banner = b; Invalidate(banner); }
        }

        /// <summary>Řádek nahoře, co kde udělá myš a klávesy.</summary>
        public string Hint = Help;
        public static string Help => Screen.AllScreens.Length > 1
            ? "Táhni myší výřez · klik = okno pod myší · M = celý monitor · Enter = všechny monitory · Esc = zrušit"
            : "Táhni myší výřez · klik = okno pod myší · Enter = celá obrazovka · Esc = zrušit";

        Rectangle BannerAt(Point p)
        {
            var m = MonitorAt(p); var s = TextRenderer.MeasureText(Hint, Ui.Font);
            return new Rectangle(m.X + (m.Width - s.Width) / 2 - Ui.S(10), m.Y + Ui.S(16), s.Width + Ui.S(20), s.Height + Ui.S(10));
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); SetHover(PointToClient(Cursor.Position)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var clip = Rectangle.Intersect(e.ClipRectangle, all);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            if (clip.Width > 0 && clip.Height > 0) g.DrawImage(dim, clip, clip, GraphicsUnit.Pixel);
            bool region = sel.Width >= 4 && sel.Height >= 4; var show = region ? sel : dragging ? Rectangle.Empty : hover;
            if (show.Width > 0)
            {
                var part = Rectangle.Intersect(show, clip);
                if (part.Width > 0 && part.Height > 0) g.DrawImage(shot, part, part, GraphicsUnit.Pixel);
                g.PixelOffsetMode = PixelOffsetMode.Default;
                int t = region ? 2 : Ui.S(3);
                using (var p = new Pen(Theme.Accent, t) { Alignment = PenAlignment.Inset }) g.DrawRectangle(p, show);
                Label(g, region ? $"{show.Width} × {show.Height}" : $"Okno {show.Width} × {show.Height} – klik ho vezme", show);
            }
            if (!dragging && banner.Width > 0)
            {
                using (var b = new SolidBrush(Color.FromArgb(230, 30, 35, 41))) g.FillRectangle(b, banner);
                TextRenderer.DrawText(g, Hint, Ui.Font, banner, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        static void Label(Graphics g, string text, Rectangle at)
        {
            var s = TextRenderer.MeasureText(text, Ui.Font); int h = s.Height + Ui.S(4), y = at.Y - h - 2;
            var r = new Rectangle(at.X, y < 0 ? at.Y + Ui.S(3) : y, s.Width + Ui.S(8), h);
            using (var b = new SolidBrush(Color.FromArgb(30, 35, 41))) g.FillRectangle(b, r);
            TextRenderer.DrawText(g, text, Ui.Font, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { DialogResult = DialogResult.Cancel; return; }
            start = e.Location; dragging = true; sel = Rectangle.Empty; Invalidate(banner);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging) { SetHover(e.Location); return; }
            var old = sel;
            sel = Rectangle.FromLTRB(Math.Min(start.X, e.X), Math.Min(start.Y, e.Y), Math.Max(start.X, e.X), Math.Max(start.Y, e.Y));
            if (hover.Width > 0) { Redraw(hover); hover = Rectangle.Empty; }
            Redraw(old); Redraw(sel);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!dragging) return;
            dragging = false;
            if (sel.Width >= 4 && sel.Height >= 4) Finish(sel);
            else { var w = WindowAt(e.Location); Finish(w.Width > 0 ? w : MonitorAt(e.Location)); }
        }

        void Finish(Rectangle r) { Result = Rectangle.Intersect(r, all); DialogResult = DialogResult.OK; }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel;
            if (e.KeyCode == Keys.Enter) Finish(all);
            if (e.KeyCode == Keys.M && e.Modifiers == Keys.None) Finish(MonitorAt(PointToClient(Cursor.Position)));
            base.OnKeyDown(e);
        }

        protected override void Dispose(bool disposing) { if (disposing) dim.Dispose(); base.Dispose(disposing); }
    }
}
