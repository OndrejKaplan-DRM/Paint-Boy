// Zkouška 1.1 ve skutečném okně: výřez okna klikem, stejné místo znovu, odpočet a dlouhá stránka, která se sama posouvá a skládá.
// Spouští ji Steps12 (SelfTest12.cs), v CI ve Windows i se skutečným kolečkem.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        // ---- výřez: okno pod myší, stejné místo znovu, odpočet ----
        static void Captures()
        {
            void Mouse(CaptureForm f, string what, int x, int y, MouseButtons b = MouseButtons.Left) =>
                typeof(CaptureForm).GetMethod(what, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(f,
                    new object[] { new MouseEventArgs(b, 1, x, y, 0) });
            var vs = SystemInformation.VirtualScreen;
            Rectangle top = new Rectangle(vs.X + 60, vs.Y + 50, 300, 200), under = new Rectangle(vs.X + 20, vs.Y + 20, 700, 420);
            Rectangle Rel(Rectangle r) { r.Offset(-vs.X, -vs.Y); return r; }
            using (var shot = Raster.New(vs.Width, vs.Height, Color.White))
            {
                Rectangle Pick(int x, int y, Action<CaptureForm> before = null)
                { using (var f = new CaptureForm(shot, new[] { top, under }))
                {
                    before?.Invoke(f); Mouse(f, "OnMouseMove", x, y); Mouse(f, "OnMouseDown", x, y); Mouse(f, "OnMouseUp", x + 1, y); return f.Result;
                }
                }
                Need("výřez: klik vezme okno pod myší, to horní", Pick(100, 100) == Rel(top) && Pick(500, 300) == Rel(under),
                    Pick(100, 100) + " " + Pick(500, 300));
                var free = Pick(vs.Width - 5, vs.Height - 5);
                Need("výřez: klik mimo okna vezme celý monitor", free.Width >= 640 && free.Contains(vs.Width - 5, vs.Height - 5), free.ToString());
                using (var f = new CaptureForm(shot, new[] { top, under }))
                {
                    Mouse(f, "OnMouseMove", 100, 100); bool lit = f.Hover == Rel(top);
                    Mouse(f, "OnMouseDown", 100, 100); Mouse(f, "OnMouseMove", 180, 170); bool off = f.Hover.IsEmpty; Mouse(f, "OnMouseUp", 180, 170);
                    Need("výřez: okno pod myší je zvýrazněné, tažení uvnitř okna dá přesně taženou oblast", lit && off &&
                        f.Result == new Rectangle(100, 100, 80, 70), f.Result.ToString());
                }
                using (var f = new CaptureForm(shot, new[] { new Rectangle(vs.X - 200, vs.Y - 50, 260, 120) }))
                {
                    Mouse(f, "OnMouseDown", 5, 5); Mouse(f, "OnMouseUp", 5, 5);
                    Need("výřez: okno přes okraj obrazovky se vezme jen po okraj", f.Result == new Rectangle(0, 0, 60, 70), f.Result.ToString());
                }
            }
            if (IsWin)
            {
                var list = ScreenCapture.Windows(); var b = F.Bounds;
                Need("seznam oken na obrazovce obsahuje okno Paint-Boye se skutečným okrajem",
                    list.Any(r => b.Contains(r) && b.Width - r.Width <= Ui.S(24) && b.Height - r.Height <= Ui.S(24)),
                    b + " · " + string.Join(" ", list.Take(6)));
            }

            // skutečný příkaz: okno se schová, ukáže se překryv, oblast se zapamatuje; podruhé už bez výběru
            string timer = Settings.Str("capture.timer"); int shown = 0;
            F.NewBlank(300, 200, Color.White); D.MarkSaved(); Settings.Set("capture.last", "");
            ScreenCapture.WindowsHook = () => new List<Rectangle> { top, under };
            Dialogs.ShowHook = d =>
            {
                shown++; var f = (CaptureForm)d; f.Show(); Pump();
                Mouse(f, "OnMouseMove", 200, 150); ShotForm(f, "vyrez-okno.png");
                Mouse(f, "OnMouseDown", 200, 150); Mouse(f, "OnMouseMove", 440, 330); ShotForm(f, "vyrez-tazeni.png"); Mouse(f, "OnMouseUp", 440, 330);
                f.Hide(); return f.DialogResult;
            };
            try
            {
                F.Commands["capture"].Run(); Pump();
                Need("Výřez obrazovky: tažená oblast je v okně a místo se zapamatuje", shown == 1 && D.Width == 240 && D.Height == 180 &&
                    ScreenCapture.Last == new Rectangle(vs.X + 200, vs.Y + 150, 240, 180) && F.Visible, D.Bmp.Size + " " + Settings.Str("capture.last"));
                D.MarkSaved(); F.Commands["capturelast"].Run(); Pump();
                Need("Zopakovat poslední výřez: stejně velký obrázek bez výběru, neuložený", shown == 1 && D.Width == 240 && D.Height == 180 && D.Fresh &&
                    F.StatusText.Contains("ze stejného místa"), D.Bmp.Size + " " + F.StatusText);
                Settings.Set("capture.last", "99999,99999,50,50"); D.MarkSaved(); var doc = F.Doc; F.Commands["capturelast"].Run(); Pump();
                Need("poslední výřez na odpojeném monitoru: obrázek zůstane a stav to řekne", F.Doc == doc && F.StatusText.Contains("na žádném monitoru"),
                    F.StatusText);
                Settings.Set("capture.last", "nesmysl"); Need("poškozené místo výřezu = žádné", ScreenCapture.Last.IsEmpty);

                Settings.Set("capture.timer", 1); F.HotkeyRegion = false;
                var sw = System.Diagnostics.Stopwatch.StartNew(); F.Commands["capturedelay"].Run(); Pump();
                Need("Výřez se zpožděním: odpočítá a vyfotí", sw.ElapsedMilliseconds >= 1000 && D.Width == vs.Width && F.Visible,
                    sw.ElapsedMilliseconds + " ms " + D.Bmp.Size);
                D.MarkSaved(); doc = F.Doc; Countdown.CancelNow = true; F.Commands["capturedelay"].Run(); Pump();
                Need("klik na odpočet výřez zruší a okno se vrátí", F.Doc == doc && F.Visible && F.StatusText.Contains("zrušen"), F.StatusText);
            }
            finally
            {
                ScreenCapture.WindowsHook = null; Dialogs.ShowHook = null; F.HotkeyRegion = true; Settings.Set("capture.timer", timer);
                Settings.Set("capture.last", "");
            }
        }

        // ---- dlouhá stránka: posouvá se sama a skládá se pod sebe ----
        static Bitmap TallPage(int w, int h)
        {
            var b = Raster.New(w, h, Color.White); var r = new Random(4);
            using (var g = Graphics.FromImage(b)) using (var f = new Font("Arial", 11))
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                for (int y = 14, i = 1; y < h - 30; i++)
                {
                    if (i % 9 == 0)
                    {
                        g.FillRectangle(Brushes.AliceBlue, 20, y, w - 60, 70); g.DrawRectangle(Pens.SteelBlue, 20, y, w - 60, 70);
                        g.DrawString("Vložený rámeček " + i, f, Brushes.SteelBlue, 34, y + 24); y += 86; continue;
                    }
                    g.DrawString($"{i}. řádek vymyšlené stránky, číslo jednací {r.Next(1000, 9999)}/{r.Next(10, 99)}", f, Brushes.Black, 24, y); y += 24;
                    if (i % 5 == 0) { g.DrawLine(Pens.Silver, 20, y, w - 40, y); y += 10; }
                }
            }
            return b;
        }

        static void LongPages()
        {
            var vs = SystemInformation.VirtualScreen; var area = new Rectangle(40, 60, 640, 480);
            using (var page = TallPage(640, 3300))
            {
                int pos = 0, calls = 0, notch = 110; bool deaf = false, frozen = false, fast = false;
                Bitmap Look(Rectangle r)
                {
                    var v = Raster.Copy(page, new Rectangle(0, pos, r.Width,
                        r.Height));                    // posuvník vpravo a pevná lišta nahoře jako v prohlížeči
                    Raster.Fill(v, new Rectangle(0, 0, r.Width, 36), Color.SlateGray);
                    Raster.Fill(v, new Rectangle(r.Width - 14, 36, 14, r.Height - 36), Color.Gainsboro);
                    Raster.Fill(v, new Rectangle(r.Width - 12, 40 + pos * 340 / 3300, 10, 60), Color.DimGray); return v;
                }
                ScrollCapture.GrabHook = Look; ScrollCapture.StopHook = () => false;
                ScrollCapture.WheelHook = (n, post) =>
                {
                    calls++;
                    if (!frozen && (!deaf || post)) pos = Math.Max(0, Math.Min(page.Height - area.Height, pos + n * notch * (fast && n > 1 ? 9 : 4) / 4));
                };
                Dialogs.ShowHook = d =>
                {
                    var f = (CaptureForm)d; f.Show(); Pump(); ShotForm(f, "vyrez-dlouhy.png");
                    foreach (var (what, x, y) in new[] { ("OnMouseDown", area.X, area.Y), ("OnMouseMove", area.Right, area.Bottom),
                        ("OnMouseUp", area.Right, area.Bottom) })
                        typeof(CaptureForm).GetMethod(what, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(f,
                            new object[] { new MouseEventArgs(MouseButtons.Left, 1, x, y, 0) });
                    f.Hide(); return f.DialogResult;
                };
                // proti stránce: obsah vedle posuvníku musí sedět na pixel, lišta je jen jednou nahoře
                bool Exact(int height)
                {
                    if (D.Width != area.Width || D.Height != height) return false;
                    var r = new Rectangle(0, 36, area.Width - 14, height - 36);
                    using (var x = Raster.Copy(D.Bmp, r)) using (var y = Raster.Copy(page, r)) return Raster.CountDiff(x, y) == 0 &&
                        Raster.Pixel(D.Bmp, 5, 5).ToArgb() == Color.SlateGray.ToArgb();
                }
                float Fitted() { F.Commands["fit"].Run(); Pump(); return F.Canvas.Zoom; }
                void Go() { pos = 0; calls = 0; F.NewBlank(300, 200, Color.White); D.MarkSaved(); F.Commands["capturelong"].Run(); Pump(); }
                try
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew(); Go();
                    Need("Výřez dlouhé stránky: sjede až dolů a složí ji na pixel přesně, lišta stránky je jen jednou", Exact(3300) && D.Fresh &&
                        F.StatusText.Contains("až na konec"),
                        D.Bmp.Size + $", {calls} posunutí, {sw.ElapsedMilliseconds} ms · " + F.StatusText); ShotWindow("okno-dlouha.png");
                    Need("dlouhá stránka se otevře čitelně od začátku, ne jako proužek; Na velikost okna ji ukáže celou", F.Canvas.Zoom == 1f &&
                        F.Canvas.ToView(new PointF(0, 0)).Y > 0 && Fitted() < 0.4f, $"{F.Canvas.Zoom}");
                    deaf = true; Go();
                    Need("dlouhá stránka: okno, které na kolečko nereaguje, dostane zprávu přímo", Exact(3300), D.Bmp.Size + $", {calls} posunutí");
                    deaf = false;
                    frozen = true; Go();
                    Need("dlouhá stránka: nic se neposouvá, zůstane jen viditelná část a stav to řekne", Exact(480) && F.StatusText.Contains("neposunula"),
                        D.Bmp.Size + " " + F.StatusText); frozen = false;
                    int asked = 0; ScrollCapture.StopHook = () => ++asked > 5; Go();
                    Need("dlouhá stránka: Esc zastaví a hotové zůstane", D.Height > 480 && D.Height < 3300 && Exact(D.Height) &&
                        F.StatusText.Contains("zastaveno"), D.Bmp.Size + " " + F.StatusText); ScrollCapture.StopHook = () => false;
                    int was = Settings.Int("capture.long"); Settings.Set("capture.long", 2000); Go();
                    Need("dlouhá stránka: nejvyšší výška platí přesně", Exact(2000) && F.StatusText.Contains("nevejde"), D.Bmp.Size + " " + F.StatusText);
                    Settings.Set("capture.long", was);
                    fast = true; Go();
                    Need("dlouhá stránka: zrychlující se kolečko přejede, vrátí se a složí to přesně", Exact(3300) && F.StatusText.Contains("až na konec"),
                        D.Bmp.Size + $", {calls} posunutí · " + F.StatusText); fast = false;
                    notch = 470; Go();
                    Need("dlouhá stránka: posun skoro o celou výšku nic nepokazí (buď přesně, nebo to řekne)", Exact(3300) || Exact(480) &&
                        F.StatusText.Contains("nenavazovaly"), D.Bmp.Size + " " + F.StatusText);
                    Dialogs.ShowHook = d => DialogResult.Cancel; var doc = F.Doc; F.Commands["capturelong"].Run(); Pump();
                    Need("dlouhá stránka: Esc při výběru nechá obrázek být", F.Doc == doc && F.StatusText.Contains("zrušen"), F.StatusText);
                }
                finally
                {
                    ScrollCapture.GrabHook = null; ScrollCapture.WheelHook = null; ScrollCapture.StopHook = null; Dialogs.ShowHook = null;
                    Settings.Set("capture.last", ""); D.MarkSaved();
                }
                if (IsWin) { RealScroll(page); BrowserScroll(); }
            }
        }

        /// <summary>Jen Windows: skutečné okno s posuvníkem, skutečné kolečko a skutečné snímky obrazovky.</summary>
        static void RealScroll(Bitmap page)
        {
            using (var w = new Form { Text = "Zkušební stránka", StartPosition = FormStartPosition.Manual, Location = new Point(120, 120),
                ClientSize = new Size(690, 520), TopMost = true, ShowInTaskbar = false })
            using (var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true })
            using (var pic = new PictureBox { Image = page, Size = page.Size, Location = Point.Empty, SizeMode = PictureBoxSizeMode.Normal })
            {
                panel.Controls.Add(pic); w.Controls.Add(panel); w.Show(); w.Activate();
                for (int i = 0; i < 10; i++) { Pump(); System.Threading.Thread.Sleep(30); }
                var r = panel.RectangleToScreen(new Rectangle(0, 0, page.Width, panel.ClientSize.Height)); var mouse = Cursor.Position;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                using (var res = ScrollCapture.Run(r, out var end))
                {
                    long ms = sw.ElapsedMilliseconds; res.Save(System.IO.Path.Combine(dir, "dlouha-stranka.png"));
                    Need("dlouhá stránka ve skutečném okně: kolečko, snímky obrazovky a výsledek na pixel stejný jako stránka",
                        end == ScrollCapture.End.Bottom && Raster.CountDiff(res, page) == 0,
                        $"{res.Size}, {end}, rozdíl {Raster.CountDiff(res, page)} px, {ms} ms");
                    Need("dlouhá stránka: myš se vrátí, kde byla", Cursor.Position == mouse, $"{mouse} → {Cursor.Position}");
                    times["dlouha_stranka_ms"] = ms;
                }
                w.Hide(); pic.Image = null;
            }
            F.Activate(); Pump();
        }
    }
}
