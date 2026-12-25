// Zkouška jen v CI: monitor s jiným měřítkem, než s jakým program začal (notebook 125 % + monitor 100 %, dokování). Okno se má samo
// přestavět (1.3) a výřez vzít každý bod (1.1.1), i když Windows program na měřítko monitoru nepustí (Vlastnosti → Kompatibilita).
// Na chvíli přepne měřítko obrazovky, proto se spouští jen s proměnnou PAINTBOY_ZMENA_MERITKA=1; na počítači uživatele nikdy.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
        [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags, ref uint paths, IntPtr pathArray, ref uint modes, IntPtr modeArray,
            IntPtr topology);
        [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(IntPtr packet);
        [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo(IntPtr packet);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

        /// <summary>Měřítko první obrazovky v krocích od doporučeného (100, 125, 150 %…): zjistí, nebo nastaví. Hlavička: druh, délka, grafika, obrazovka.</summary>
        static int DisplayScale(int kind, int size, ref int a, ref int b, ref int c)
        {
            int rc = GetDisplayConfigBufferSizes(2, out uint np, out uint nm); if (rc != 0 || np == 0) return rc != 0 ? rc : -1;
            IntPtr paths = Marshal.AllocHGlobal((int)np * 72), modes = Marshal.AllocHGlobal((int)nm * 64), q = Marshal.AllocHGlobal(32);
            try
            {
                rc = QueryDisplayConfig(2, ref np, paths, ref nm, modes, IntPtr.Zero); if (rc != 0) return rc;
                Marshal.WriteInt32(q, 0, kind); Marshal.WriteInt32(q, 4, size);
                for (int i = 0; i < 12; i += 4) Marshal.WriteInt32(q, 8 + i, Marshal.ReadInt32(paths, i));
                Marshal.WriteInt32(q, 20, a); Marshal.WriteInt32(q, 24, b); Marshal.WriteInt32(q, 28, c);
                rc = size == 32 ? DisplayConfigGetDeviceInfo(q) : DisplayConfigSetDeviceInfo(q);
                a = Marshal.ReadInt32(q, 20); b = Marshal.ReadInt32(q, 24); c = Marshal.ReadInt32(q, 28);
                return rc;
            }
            finally { Marshal.FreeHGlobal(paths); Marshal.FreeHGlobal(modes); Marshal.FreeHGlobal(q); }
        }

        static void MixedScale()
        {
            if (Environment.GetEnvironmentVariable("PAINTBOY_ZMENA_MERITKA") != "1" || !IsWin) return;
            int min = 0, now = 0, max = 0, zero = 0; var before = SystemInformation.VirtualScreen.Size;
            int rc = DisplayScale(-3, 32, ref min, ref now, ref max); int want = now + 1;
            Need("CI: měřítko obrazovky jde zjistit a zvětšit", rc == 0 && want <= max, $"kód {rc}, kroky {min} až {max}, teď {now}");
            if (rc != 0 || want > max) return;
            bool Wait(Func<bool> ok)
            {
                var sw = Stopwatch.StartNew(); while (!ok() && sw.ElapsedMilliseconds < 10000)
                {
                    Pump(); Thread.Sleep(100);
                }
                for (int i = 0; i < 15; i++) { Pump(); Application.RaiseIdle(EventArgs.Empty); Thread.Sleep(100); } return ok();
            }
            F.NewBlank(520, 300, Color.White); Use("arrow"); Drag(new PointF(40, 220), new PointF(300, 60)); F.CurrentTool.Commit();
            F.Status(F.CurrentTool.Hint); F.Canvas.SetZoom(1); Pump();
            float own = Ui.Scale; int built = F.Rescales, letters = TextRenderer.MeasureText("Hotovo", Ui.Bold).Width; var place = F.Bounds;
            IntPtr aware = IntPtr.Zero;
            var fresh = WindowPixels();
            try
            {
                rc = DisplayScale(-4, 24, ref want, ref zero, ref zero);
                bool changed = Wait(() => Ui.Scale != own); float grown = Ui.Scale / own;
                Need("CI: monitor má jiné měřítko a okno se podle něj samo přestavělo", rc == 0 && changed && F.Rescales == built + 1 &&
                    Math.Abs(Ui.Scale - Ui.ScaleOf(F.Handle)) < 0.01f && Math.Abs(F.Width - place.Width * grown) <= 8 &&
                    Math.Abs(F.Height - place.Height * grown) <= 8,
                    $"kód {rc}, měřítko {own} → {Ui.Scale}, monitor {Ui.ScaleOf(F.Handle)}, přestaveb {F.Rescales - built}, okno {place.Size} → {F.Size}");
                if (!changed) return;
                int bigger = TextRenderer.MeasureText("Hotovo", Ui.Bold).Width;
                Need("na monitoru s jiným měřítkem je písmo větší přesně o měřítko a obrázek při 100 % bod na bod", Math.Abs(bigger - letters * grown) <= 2 &&
                    F.Canvas.Zoom == 1, $"slovo Hotovo {letters} → {bigger} px, zoom {F.Canvas.Zoom}");
                F.Location = new Point(0, 0); ShotWindow("okno-jiny-monitor.png"); ListsFit("měřítku jiného monitoru");
                string shot = "";
                Dialogs.ShowHook = d =>
                {
                    d.Show(F); for (int i = 0; i < 4; i++) { Pump(); Thread.Sleep(30); } ShotForm(d, "dialog-jiny-monitor" + shot + ".png"); d.Hide();
                    return DialogResult.Cancel;
                };
                Dialogs.CanvasSize(F, D.Bmp, Color.White);
                foreach (var id in new[] { "allsettings", "findcmd", "keys" }) { shot = "-" + id; F.Commands[id].Run(); Pump(); }
                Dialogs.ShowHook = null;
                aware = SetThreadDpiAwarenessContext((IntPtr)(-2));             // odteď jako program, který Windows na měřítko monitoru nepustí
                var seen = SystemInformation.VirtualScreen.Size;
                Need("CI: program bez měřítka monitoru vidí obrazovku přepočítanou", seen.Width != before.Width, $"{before} → {seen}");
                var at = new Rectangle(211, 157, 641, 403); Form w; Size cover = Size.Empty; Rectangle picked = Rectangle.Empty;
                using (var pattern = Raster.New(at.Width, at.Height, Color.White))
                {
                    var rnd = new Random(5);
                    for (int y = 0; y < at.Height; y++) for (int x = 0; x < at.Width; x++) if (((x ^ y) & 1) == 0 || rnd.Next(7) == 0) pattern.SetPixel(x, y,
                        Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
                    using (new TruePixels())
                    {
                        w = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, TopMost = true,
                            Bounds = at }; w.Paint += (s, e) =>
                        {
                            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor; e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
                            e.Graphics.DrawImage(pattern, new Rectangle(Point.Empty, at.Size), 0, 0, at.Width, at.Height, GraphicsUnit.Pixel);
                        }; w.Show();
                    }
                    using (w)
                    {
                        for (int i = 0; i < 10; i++) { Pump(); Thread.Sleep(50); }
                        Size plain; using (var p = ScreenCapture.Grab()) plain = p.Size;                   // takhle velký by byl snímek bez přepnutí
                        void Mouse(CaptureForm f, string what, int x, int y) => typeof(CaptureForm).GetMethod(what, Hidden).Invoke(f,
                            new object[] { new MouseEventArgs(MouseButtons.Left, 1, x, y, 0) });
                        Dialogs.ShowHook = d =>
                        {
                            var f = (CaptureForm)d; f.Show(); for (int i = 0; i < 6; i++) { Pump(); Thread.Sleep(50); }
                            cover = f.Size; int cx = at.X + at.Width / 2, cy = at.Y + at.Height / 2;
                            Mouse(f, "OnMouseMove", cx, cy); Pump(); ShotForm(f, "vyrez-jine-meritko.png");
                            Mouse(f, "OnMouseDown", cx, cy); Mouse(f, "OnMouseUp", cx, cy); picked = f.Result; f.Hide(); return f.DialogResult;
                        };
                        using (var res = ScreenCapture.Take(F, true, false))
                        {
                            int diff = -1;
                            if (res != null && res.Size == pattern.Size)
                            {
                                diff = 0;
                                for (int y = 0; y < at.Height; y++) for (int x = 0; x < at.Width; x++) if (!Same(Raster.Pixel(res, x, y),
                                    Raster.Pixel(pattern, x, y))) diff++;
                            }
                            Need("výřez na monitoru s jiným měřítkem než program: celá obrazovka v jejích bodech, okno pod myší přesně, nic přepočítaného",
                                cover == before && picked == at && diff == 0,
                                $"obrazovka {before}, program vidí {seen}, snímek bez přepnutí {plain}, překryv {cover}, okno {picked}, jiných bodů {diff}");
                        }
                        // totéž skutečným dialogem (ShowDialog a jeho smyčka zpráv), jako když výřez spustí člověk; myš zastoupí časovač
                        Dialogs.ShowHook = null; var state = F.WindowState; F.WindowState = FormWindowState.Minimized; Pump();
                        using (var hand = new System.Windows.Forms.Timer { Interval = 500 })
                        {
                            Rectangle covered = Rectangle.Empty;
                            hand.Tick += (s, e) =>
                            {
                                CaptureForm f = null; foreach (Form x in Application.OpenForms) f = x as CaptureForm ?? f;
                                if (f == null) return;
                                hand.Stop(); covered = f.Bounds; int cx = at.X + at.Width / 2, cy = at.Y + at.Height / 2;
                                Mouse(f, "OnMouseMove", cx, cy); Mouse(f, "OnMouseDown", cx, cy); Mouse(f, "OnMouseUp", cx, cy);
                            };
                            hand.Start();
                            using (var res = ScreenCapture.Take(F, true, false))
                                Need("totéž přes skutečný dialog výřezu", res != null && res.Size == pattern.Size && Raster.Hash(res) == Raster.Hash(pattern) &&
                                    covered.Size == before, $"{res?.Size}, překryv {covered}");
                        }
                        F.WindowState = state; Pump();
                        using (var again = ScreenCapture.Repeat(F, false))
                            Need("stejné místo znovu na monitoru s jiným měřítkem", again != null && again.Size == pattern.Size &&
                                Raster.Hash(again) == Raster.Hash(pattern), again?.Size.ToString());
                    }
                }
            }
            finally
            {
                Dialogs.ShowHook = null; if (aware != IntPtr.Zero) SetThreadDpiAwarenessContext(aware);
                DisplayScale(-4, 24, ref now, ref zero, ref zero); bool back = Wait(() => Ui.Scale == own);
                F.Bounds = place; F.Status(F.CurrentTool.Hint); F.Canvas.SetZoom(1); Pump();
                using (fresh) using (var again = WindowPixels())
                {
                    string d = Difference(fresh, again);
                    if (d != "") { fresh.Save(System.IO.Path.Combine(dir, "monitor-pred.png")); again.Save(System.IO.Path.Combine(dir, "monitor-po.png")); }
                    Need("po návratu na původní měřítko je okno na bod stejné jako předtím", back && d == "", $"měřítko {Ui.Scale}; {d}");
                }
            }
        }
    }
}
