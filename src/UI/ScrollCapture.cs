// Výřez dlouhé stránky: kolečkem posouvá stránku pod vybranou oblastí a snímky skládá pod sebe (Core/Stitch).
// Skončí na konci stránky, klávesou Esc, pohybem myši nebo na mezi velikosti; co je hotové, zůstane vždycky.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    static class ScrollCapture
    {
        public enum End { Bottom, Stopped, Limit, Lost, Still }

        const long MaxPixels = 40L << 20;                    // 160 MB: víc by na 8GB stroji brzdilo každý krok historie

        /// <summary>Zkoušky bez Windows: snímek oblasti, posun o daný počet dílků kolečka (záporný = zpátky; true = zpráva přímo oknu) a zastavení.</summary>
        internal static Func<Rectangle, Bitmap> GrabHook;
        internal static Action<int, bool> WheelHook;
        internal static Func<bool> StopHook;

        /// <summary>Vyfotí oblast obrazovky r a všechno, co je pod ní po posunutí dolů. Vždy vrátí aspoň první snímek.</summary>
        public static Bitmap Run(Rectangle r, out End end)
        {
            var home = Cursor.Position; var at = new Point(r.X + r.Width / 2, r.Y + r.Height * 4 / 5);        // dole: zvýraznění pod myší se do výsledku nedostane
            bool real = WheelHook == null;
            int limit = (int)Math.Min(Settings.Int("capture.long"), MaxPixels / Math.Max(1, r.Width));
            if (real) { Native.Front(at); Cursor.Position = at; }
            bool stopped = false;
            bool Stop() => stopped = stopped || (StopHook != null ? StopHook() : real && (Native.Pressed() || Moved(at)));
            end = End.Limit;
            using (var note = new LongNote(r))
            using (var s = new Stitch())
                try
                {
                    ulong seen = 0; s.Add(Settled(r, ref seen, real ? 250 : 0, real ? 900 : 0, () => false));
                    if (real) { Cursor.Position = at; Native.Pressed(); }              // ruka po tažení ještě dojíždí: zastavení platí až odteď
                    int notches = 1, perNotch = 0, most = 12; bool posted = false, again = false;
                    void Turn(int n) { if (real) Native.Wheel(at, n, posted); else WheelHook(n, posted); }
                    while (s.Height < limit)
                    {
                        if (Stop()) { end = End.Stopped; break; }
                        Turn(notches);
                        var step = s.Add(Settled(r, ref seen, real ? 120 : 0, real ? 1600 : 0, Stop), perNotch * notches);
                        if (step == Stitch.Step.Same && perNotch == 0 && !posted) { posted = true; continue; }        // okno na kolečko nereaguje: zpráva přímo jemu
                        if (step == Stitch.Step.Same && perNotch > 0 && !again) { again = true; continue; }          // konec, nebo jen pomalá stránka? jednou se to zkusí znovu
                        if (step == Stitch.Step.Lost && notches > 1)             // zrychlující se kolečko přejelo dál než výška oblasti: kousek zpátky a dál po menších krocích
                        {
                            Turn(1 - notches); most = notches = Math.Max(1, notches / 2);
                            step = s.Add(Settled(r, ref seen, real ? 120 : 0, real ? 1600 : 0, Stop), perNotch);
                        }
                        if (step != Stitch.Step.Added) { end = step == Stitch.Step.Lost ? End.Lost : perNotch == 0 ? End.Still : End.Bottom; break; }
                        again = false; perNotch = Math.Max(perNotch, s.Shift / notches);
                        // zrychluje se postupně (první posun může být vyfocený v půlce plynulého pohybu), nejvýš na 55 % výšky: zbytek je na navázání
                        notches = Math.Max(1, Math.Min(Math.Min(notches * 2, most), r.Height * 55 / 100 / Math.Max(1, perNotch)));
                        note.Say(s.Height);
                    }
                    note.Hide();
                    if (end == End.Bottom && stopped) end = End.Stopped;
                    var res = s.Finish();
                    if (res.Height <= limit) return res;
                    using (res) return Raster.Copy(res, new Rectangle(0, 0, res.Width, limit));
                }
                finally { if (real && !Moved(at)) Cursor.Position = home; }
        }

        static bool Moved(Point at) => Math.Abs(Cursor.Position.X - at.X) + Math.Abs(Cursor.Position.Y - at.Y) > 40;

        public static string Text(End e) => e == End.Bottom ? "až na konec stránky" : e == End.Stopped ? "zastaveno" : e == End.Limit ? "víc už se nevejde (nejvyšší výška je ve Všech nastaveních)"
            : e == End.Lost ? "dál na sebe snímky nenavazovaly – pro zbytek udělej další výřez" : "stránka se neposunula – je to jen to, co bylo vidět";

        /// <summary>Počká, až se obraz po posunutí změní a ustálí (plynulé posouvání prohlížeče), a vrátí ho.</summary>
        static Bitmap Settled(Rectangle r, ref ulong seen, int atLeast, int atMost, Func<bool> stop)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); Bitmap f = null; ulong h = 0; bool changed = seen == 0;
            while (true)
            {
                var g = Grab(r); ulong n = Raster.Hash(g);
                bool same = f != null && n == h; f?.Dispose(); f = g; h = n; changed |= n != seen;
                // beze změny se čeká jen půl doby: konec stránky nemá zdržovat
                if (sw.ElapsedMilliseconds >= atMost || sw.ElapsedMilliseconds >= atLeast && same && (changed || sw.ElapsedMilliseconds >= atMost / 2)) break;
                if (stop()) break;
                for (int i = 0; i < 4; i++) { Application.DoEvents(); Thread.Sleep(12); }
            }
            seen = h; return f;
        }

        static Bitmap Grab(Rectangle r)
        {
            if (GrabHook != null) return GrabHook(r);
            using (var rgb = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(rgb)) g.CopyFromScreen(r.X, r.Y, 0, 0, r.Size, CopyPixelOperation.SourceCopy);
                return ImageIO.ToArgb(rgb);
            }
        }

        static class Native
        {
            [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, int data, IntPtr extra);
            [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
            [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint what);
            [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
            [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
            [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);

            public static void Front(Point p) { var h = GetAncestor(WindowFromPoint(p), 2); if (h != IntPtr.Zero) SetForegroundWindow(h); }

            /// <summary>Esc nebo tlačítko myši od posledního dotazu.</summary>
            public static bool Pressed() { bool any = false; foreach (int k in new[] { 0x1B, 1, 2 }) any |= GetAsyncKeyState(k) != 0; return any; }

            /// <summary>Otočí kolečkem o daný počet dílků (kladné = dolů).</summary>
            public static void Wheel(Point p, int notches, bool post)
            {
                int turn = notches > 0 ? -120 : 120;
                for (int i = 0; i < Math.Abs(notches); i++)
                {
                    if (post) PostMessage(WindowFromPoint(p), 0x020A, (IntPtr)unchecked(turn << 16), (IntPtr)(p.Y << 16 | p.X & 0xFFFF));
                    else mouse_event(0x0800, 0, 0, turn, IntPtr.Zero);
                    Thread.Sleep(8);
                }
            }
        }
    }

    /// <summary>Řádek „kolik už je hotovo, jak to zastavit“. Leží mimo fotografovanou oblast, myš jím projde a do snímku se nedostane.</summary>
    sealed class LongNote : Form
    {
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);
        string text = "Dlouhá stránka: posouvám… Esc nebo pohyb myší = dost";

        public LongNote(Rectangle r)
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; BackColor = Color.FromArgb(30, 35, 41);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(TextRenderer.MeasureText("Dlouhá stránka: 00 000 px · Esc nebo pohyb myší = dost", Ui.Font).Width + Ui.S(28), Ui.S(32));
            var m = Screen.FromRectangle(r).Bounds; int x = Math.Max(m.X, Math.Min(m.Right - Width, r.X + (r.Width - Width) / 2)), gap = Ui.S(6);
            Location = new Point(x, r.Y - Height - gap >= m.Y ? r.Y - Height - gap : r.Bottom + gap + Height <= m.Bottom ? r.Bottom + gap : m.Y + gap);
            Show();
            // Windows 10 2004+ umí okno ze snímků vynechat; jinde se přes fotografovanou oblast neukáže
            bool hidden = false; if (Environment.OSVersion.Platform == PlatformID.Win32NT) try { hidden = SetWindowDisplayAffinity(Handle, 0x11); } catch { }      // starší Windows: pruh se před snímkem schová
            if (!hidden && Bounds.IntersectsWith(r)) Hide();
            Application.DoEvents();
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80 | 0x8 | 0x20 | 0x80000; return p; } }    // bez zaměření, mimo lištu, nahoře, myš projde

        public void Say(int px) { text = $"Dlouhá stránka: {px:# ##0} px · Esc nebo pohyb myší = dost"; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            TextRenderer.DrawText(e.Graphics, text, Ui.Font, ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
