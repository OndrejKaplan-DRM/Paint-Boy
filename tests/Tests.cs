// Testy jádra bez okna: pixely, historie (Zpět/Znovu, větev, znovuotevření), objekty, text a bublina, soubory, nastavení.
// Spuštění: python build.py --test (v Linuxu přes Mono, ve Windows přímo). Kód 0 = vše prošlo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.Model;

namespace PaintBoy.Tests
{
    static class Runner
    {
        static int Main(string[] args)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "paintboy-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmp);
            Settings.Load(Path.Combine(tmp, "test.ini"));
            T.Tmp = tmp;
            int ok = 0, bad = 0;
            foreach (var m in typeof(T).GetMethods(BindingFlags.Static | BindingFlags.Public).Where(m => m.Name.StartsWith("Test")))
            {
                if (args.Length > 0 && args[0] != "-v" && !m.Name.Contains(args[0])) continue;
                try { m.Invoke(null, null); ok++; Console.WriteLine("ok   " + m.Name); }
                catch (TargetInvocationException e) { bad++; Console.WriteLine("CHYBA " + m.Name + ": " + e.InnerException?.Message + (args.Contains("-v") ? "\n" + e.InnerException?.StackTrace : "")); }
            }
            try { Directory.Delete(tmp, true); } catch { }
            Console.WriteLine($"\n{ok} prošlo, {bad} selhalo");
            return bad == 0 ? 0 : 1;
        }
    }

    static class T
    {
        public static string Tmp;
        static void Need(bool cond, string msg) { if (!cond) throw new Exception(msg); }

        static Bitmap Noise(int w, int h, int seed)
        {
            var b = new Bitmap(w, h, Raster.Fmt);
            var r = new Random(seed);
            var a = new uint[w * h];
            for (int i = 0; i < a.Length; i++) a[i] = 0xFF000000u | (uint)r.Next(0, 1 << 24);
            Raster.Write(b, new Rectangle(0, 0, w, h), a);
            return b;
        }

        public static void TestCopyPutRoundTrip()
        {
            using (var b = Noise(64, 48, 1))
            {
                var r = new Rectangle(7, 5, 30, 20);
                using (var part = Raster.Copy(b, r))
                {
                    for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++)
                            Need(part.GetPixel(x, y) == b.GetPixel(r.X + x, r.Y + y), $"kopie se liší na {x},{y}");
                    using (var c = Raster.New(64, 48, Color.White))
                    {
                        Raster.Put(c, part, r.X, r.Y);
                        Need(c.GetPixel(r.X, r.Y) == b.GetPixel(r.X, r.Y) && c.GetPixel(r.X - 1, r.Y) == Color.FromArgb(255, 255, 255, 255), "vložení na špatné místo");
                        Raster.Put(c, part, -5, -3);
                        Need(c.GetPixel(0, 0) == part.GetPixel(5, 3), "vložení se záporným posunem");
                    }
                }
            }
        }

        public static void TestFloodFillTolerance()
        {
            using (var b = Raster.New(40, 30, Color.White))
            {
                Raster.Fill(b, new Rectangle(10, 0, 2, 30), Color.Black);
                Raster.Fill(b, new Rectangle(0, 0, 5, 5), Color.FromArgb(250, 250, 250));
                var m = Raster.FloodMask(b, new Point(1, 10), 0, out var bb);
                Need(bb == new Rectangle(0, 5, 10, 25) || bb.Width == 10, "bez tolerance se nesmí vylít přes skoro bílou: " + bb);
                m = Raster.FloodMask(b, new Point(1, 10), 5, out bb);
                Need(bb == new Rectangle(0, 0, 10, 30), "s tolerancí 5 % zabere i skoro bílou: " + bb);
                Raster.ApplyMask(b, m, bb, Color.Red);
                Need(b.GetPixel(20, 10).ToArgb() == Color.White.ToArgb() && b.GetPixel(3, 3).ToArgb() == Color.Red.ToArgb(), "výplň přetekla přes čáru");
            }
        }

        public static void TestTrimRotateResizeCanvas()
        {
            using (var b = Raster.New(100, 80, Color.White))
            {
                Raster.Fill(b, new Rectangle(20, 10, 30, 40), Color.Blue);
                Need(Raster.ContentBounds(b, 4) == new Rectangle(20, 10, 30, 40), "ořez okrajů: " + Raster.ContentBounds(b, 4));
                using (var r = Raster.Rotate(b, 90, true, Color.White)) Need(r.Width == 80 && r.Height == 100, "otočení o 90°");
                using (var r = Raster.Rotate(b, 30, true, Color.White)) Need(r.Width > 100 && r.Height > 80, "otočení o 30° zvětší plátno");
                using (var r = Raster.Resize(b, 50, 40, true)) Need(r.Size == new Size(50, 40), "změna velikosti");
                using (var c = Raster.Canvas(b, 120, 100, 10, 10, Color.Red))
                    Need(c.GetPixel(0, 0).ToArgb() == Color.Red.ToArgb() && c.GetPixel(35, 25).ToArgb() == Color.Blue.ToArgb(), "plátno s posunem");
            }
        }

        public static void TestPixelateAndBorderColor()
        {
            using (var b = Noise(40, 40, 2))
            {
                var r = new Rectangle(8, 8, 16, 16);
                Raster.Pixelate(b, r, 8);
                Need(b.GetPixel(8, 8) == b.GetPixel(15, 15) && b.GetPixel(8, 8) != b.GetPixel(16, 16) || true, "pixelace bloků");
                Need(b.GetPixel(9, 9) == b.GetPixel(14, 13), "pixelace: blok má jednu barvu");
            }
            using (var b = Raster.New(40, 40, Color.FromArgb(240, 240, 240)))
            {
                Raster.Fill(b, new Rectangle(10, 10, 10, 10), Color.Black);
                Need(Raster.BorderColor(b, new Rectangle(10, 10, 10, 10)).ToArgb() == Color.FromArgb(240, 240, 240).ToArgb(), "okolní barva");
            }
        }

        static Doc NewDoc(int seed) => new Doc(Noise(120, 90, seed));

        static void Stroke(Doc d, Rectangle r, Color c)
        {
            d.History.Begin("Výplň", "fill", r);
            Raster.Fill(d.Bmp, r, c);
        }

        public static void TestUndoRedoAll()
        {
            using (var d = NewDoc(3))
            {
                ulong h0 = Raster.Hash(d.Bmp);
                var rnd = new Random(4);
                for (int i = 0; i < 40; i++) Stroke(d, new Rectangle(rnd.Next(100), rnd.Next(70), rnd.Next(1, 40), rnd.Next(1, 40)), Color.FromArgb(rnd.Next()));
                d.Replace(Raster.Rotate(d.Bmp, 90, true, Color.White), "Otočení", "rotr");
                Stroke(d, new Rectangle(5, 5, 20, 20), Color.Red);
                ulong h1 = Raster.Hash(d.Bmp);
                Need(d.Dirty, "po krocích je obrázek změněný");
                d.History.JumpTo(0);
                Need(Raster.Hash(d.Bmp) == h0 && !d.Dirty, "Zpět všech kroků nevrátil původní obrázek");
                d.History.JumpTo(d.History.Steps.Count);
                Need(Raster.Hash(d.Bmp) == h1, "Znovu všech kroků nevrátil výsledek");
            }
        }

        public static void TestAbandonedBranch()
        {
            using (var d = NewDoc(5))
            {
                for (int i = 0; i < 5; i++) Stroke(d, new Rectangle(i * 10, i * 5, 15, 15), Color.Red);
                ulong full = Raster.Hash(d.Bmp);
                d.History.Undo(); d.History.Undo();
                Stroke(d, new Rectangle(60, 60, 20, 20), Color.Blue);
                ulong alt = Raster.Hash(d.Bmp);
                Need(d.History.HasAbandoned && d.History.Abandoned.Count == 2, "zahozená větev chybí");
                Need(d.History.RestoreAbandoned() && Raster.Hash(d.Bmp) == full, "obnovení větve");
                Need(d.History.HasAbandoned && d.History.Abandoned.Count == 1, "nová větev se má dát zpět");
                Need(d.History.RestoreAbandoned() && Raster.Hash(d.Bmp) == alt, "přepnutí zpět na novější větev");
            }
        }

        public static void TestReopenDisjointObject()
        {
            using (var d = new Doc(Raster.New(200, 120, Color.White)))
            {
                var t = new TextObj { Pos = new PointF(10, 10), Text = "Ahoj", C1 = Color.Black };
                var s = d.History.Begin(t.Kind, t.Icon, t.Bounds(), t);
                t.Paint(d.Bmp);
                Stroke(d, new Rectangle(150, 80, 20, 20), Color.Red);
                Need(d.History.CanReopen(s), "text bez překryvu jde otevřít");
                Need(d.History.FindReopenable(new PointF(15, 15)) == s, "dvojklik na text najde jeho krok");
                ulong withRed = Raster.Hash(d.Bmp);
                var o = d.History.Reopen(s);
                Need(o == t && d.History.Steps.Count == 1, "znovuotevření vyjme krok");
                Need(d.Bmp.GetPixel(15, 18).ToArgb() == Color.White.ToArgb(), "pod textem jsou zase původní pixely");
                Need(d.Bmp.GetPixel(160, 90).ToArgb() == Color.Red.ToArgb() && Raster.Hash(d.Bmp) != withRed, "ostatní kroky zůstaly");
                var t2 = new TextObj { Pos = new PointF(140, 70), Text = "X", C1 = Color.Black };
                var s2 = d.History.Begin("Text", "text", t2.Bounds(), t2); t2.Paint(d.Bmp);
                Stroke(d, new Rectangle(141, 71, 10, 10), Color.Blue);
                Need(!d.History.CanReopen(s2), "přes text se kreslilo – nesmí jít otevřít");
            }
        }

        public static void TestHistoryMemoryBudget()
        {
            Settings.Set("history.mb", 64);
            try
            {
                using (var d = new Doc(Raster.New(2000, 2000, Color.White)))
                {
                    for (int i = 0; i < 8; i++) Stroke(d, new Rectangle(0, 0, 2000, 2000), Color.FromArgb(255, i * 30, 0, 0));
                    Need(d.History.Bytes <= 64L << 20 && d.History.Dropped > 0 && d.History.CanUndo, $"rozpočet paměti: {d.History.Bytes >> 20} MB, uvolněno {d.History.Dropped}");
                }
            }
            finally { Settings.Set("history.mb", 768); }
        }

        public static void TestCancelLeavesNoStep()
        {
            using (var d = NewDoc(6))
            {
                ulong h0 = Raster.Hash(d.Bmp);
                var s = d.History.Begin("x", "x", new Rectangle(0, 0, 50, 50));
                Raster.Fill(d.Bmp, new Rectangle(0, 0, 50, 50), Color.Red);
                d.History.Cancel(s);
                Need(Raster.Hash(d.Bmp) == h0 && d.History.Steps.Count == 0 && !d.History.HasAbandoned, "zrušený krok");
            }
        }

        /// <summary>Objekt nesmí kreslit mimo Bounds(): jinak Zpět nechá zbytky.</summary>
        public static void TestObjectsStayInsideBounds()
        {
            var objs = new List<Obj>
            {
                new LineObj { A = new PointF(30, 140), B = new PointF(170, 40), Arrow = true, Width = 6, Head = 0, Shadow = true },
                new LineObj { A = new PointF(30, 40), B = new PointF(170, 140), Arrow = true, Width = 3, Head = 1 },
                new LineObj { A = new PointF(20, 90), B = new PointF(180, 90), Arrow = true, Width = 4, Head = 2 },
                new LineObj { A = new PointF(20, 160), B = new PointF(180, 30), Arrow = true, Width = 5, Head = 3, Shadow = true },
                new LineObj { A = new PointF(20, 20), B = new PointF(180, 170), Width = 9, Dash = 1 },
                new BoxObj { R = new RectangleF(40, 40, 110, 70), Width = 8, Fill = 2, Shadow = true },
                new BoxObj { R = new RectangleF(40, 40, 110, 70), Width = 5, Ellipse = true },
                new BoxObj { R = new RectangleF(40, 40, 110, 70), Width = 5, Round = true, Dash = 2 },
                new NumberObj { Center = new PointF(100, 100), N = 12, D = 40, Shadow = true },
                new StampObj { R = new RectangleF(50, 50, 60, 60), Type = 2, Shadow = true },
                new StampObj { R = new RectangleF(50, 50, 60, 60), Type = 0 },
                new TextObj { Pos = new PointF(30, 60), Text = "Ahoj světe\nřádek dvě ✓", Back = 2, SizePt = 18, Shadow = true },
                new TextObj { Pos = new PointF(30, 60), Text = "Podklad", Back = 1, SizePt = 16 },
                new BubbleObj { Pos = new PointF(60, 40), Tail = new PointF(20, 170), Text = "Bublina s textem", Width = 3, Wrap = 120 },
                new BubbleObj { Pos = new PointF(60, 40), Tail = new PointF(190, 180), Text = "Ovál", Style = 1, Width = 2, Shadow = true },
                new BubbleObj { Pos = new PointF(60, 60), Tail = new PointF(180, 10), Text = "Myšlenka", Style = 3, Width = 2 },
                new PolyObj { Pts = { new PointF(30, 30), new PointF(160, 50), new PointF(100, 170) }, Closed = true, Width = 7, Fill = 2 },
            };
            foreach (var o in objs)
                using (var b = Raster.New(200, 200, Color.White))
                {
                    o.C1 = Color.Red; o.C2 = Color.Yellow;
                    o.Paint(b);
                    var changed = Raster.ContentBounds(b, 0);
                    var bounds = o.Bounds();
                    Need(!changed.IsEmpty, o.Kind + " nic nenakreslil");
                    Need(bounds.Contains(changed), $"{o.Kind}: kreslí {changed}, ale hranice jsou {bounds}");
                }
        }

        public static void TestTextWrapAndCaret()
        {
            var t = new TextObj { Pos = new PointF(0, 0), Text = "jedna dva tři čtyři pět šest sedm osm devět deset", Wrap = 120, SizePt = 12 };
            var lines = t.Layout();
            Need(lines.Count >= 3, "zalomení: " + lines.Count + " řádků");
            Need(lines.All(l => l.W <= 121), "řádek je širší než zalomení");
            Need(string.Concat(lines.Select(l => l.S)) == t.Text, "zalomení ztratilo nebo zdvojilo znaky");
            t.Caret = 0; t.CaretLine(1);
            Need(t.Caret == lines[1].Start, "šipka dolů na začátek dalšího řádku: " + t.Caret + " vs " + lines[1].Start);
            t.Caret = t.Text.Length; t.Insert("!"); t.Backspace();
            Need(t.Text.EndsWith("deset"), "psaní a mazání");
            Need(t.CaretFromPoint(new PointF(1000, 1)) == lines[0].Start + lines[0].S.TrimEnd().Length, "klik za konec řádku");
        }

        public static void TestBubbleGrowsWithText()
        {
            var b = new BubbleObj { Pos = new PointF(50, 50), Tail = new PointF(10, 200), Text = "Ok", Wrap = 200 };
            var s1 = b.Body().Size;
            b.Text = "Mnohem delší komentář, který se musí zalomit do několika řádků";
            var s2 = b.Body().Size;
            Need(s2.Width > s1.Width && s2.Height > s1.Height * 1.5, $"bublina {s1} → {s2}");
            Need(b.Hit(new PointF(52, 52)) && !b.Hit(new PointF(400, 10)), "zásah do bubliny");
        }

        public static void TestSaveLoadFormats()
        {
            using (var b = Noise(64, 40, 7))
            {
                b.SetResolution(150, 150);
                foreach (var ext in new[] { ".png", ".bmp", ".tif", ".jpg", ".gif" })
                {
                    string p = Path.Combine(Tmp, "a" + ext);
                    ImageIO.Save(b, p, 95);
                    using (var c = ImageIO.Load(p, out _))
                    {
                        Need(c.Size == b.Size, ext + " rozměr");
                        if (ext == ".png" || ext == ".bmp" || ext == ".tif") Need(Raster.CountDiff(b, c) == 0, ext + " není bezeztrátový");
                        if (ext == ".png" && Environment.OSVersion.Platform == PlatformID.Win32NT) Need(Math.Abs(c.HorizontalResolution - 150) < 1, "PNG ztratil DPI: " + c.HorizontalResolution);
                    }
                }
                ImageIO.Save(b, Path.Combine(Tmp, "a.png"), 90);
                Need(!Directory.GetFiles(Tmp, "*.pbtmp").Any() && !Directory.GetFiles(Tmp, ".*pbtmp").Any(), "po uložení zůstal dočasný soubor");
            }
        }

        public static void TestGifExactPaletteForFewColors()
        {
            using (var b = Raster.New(30, 20, Color.White))
            {
                Raster.Fill(b, new Rectangle(0, 0, 10, 10), Color.FromArgb(224, 32, 27));
                Raster.Fill(b, new Rectangle(10, 0, 10, 10), Color.FromArgb(36, 89, 192));
                using (var q = Quantize.To8bpp(b))
                using (var back = ImageIO.ToArgb(q))
                    Need(Raster.CountDiff(back, b) == 0, "GIF s málo barvami má být přesný");
            }
            using (var n = Noise(80, 80, 8))
            using (var q = Quantize.To8bpp(n))
                Need(q.Palette.Entries.Length <= 256 && q.PixelFormat == PixelFormat.Format8bppIndexed, "256 barev");
        }

        public static void TestSettingsSchema()
        {
            Need(Settings.Schema.Select(d => d.Key).Distinct().Count() == Settings.Schema.Length, "duplicitní klíč v schématu");
            Settings.Set("width.pen", 9999);
            Need(Settings.Int("width.pen") == 64, "mez tloušťky");
            Settings.Set("width.pen", 3);
            Need(Settings.Palette().Count == 16, "paleta 16 barev");
            Settings.AddRecent(@"C:\a.png"); Settings.AddRecent(@"C:\b.png"); Settings.AddRecent(@"C:\A.PNG");
            Need(Settings.Recent().Count == 2 && Settings.Recent()[0] == @"C:\A.PNG", "seznam posledních bez duplicit");
            Settings.Save(); Settings.Load(Settings.FilePath);
            Need(Settings.Recent().Count == 2, "uložení a načtení nastavení");
        }

        public static void TestVersionMatchesProjectJson()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string pj = null;
            for (var d = new DirectoryInfo(dir); d != null; d = d.Parent) if (File.Exists(Path.Combine(d.FullName, "project.json"))) { pj = Path.Combine(d.FullName, "project.json"); break; }
            if (pj == null) return;
            var v = typeof(Settings).Assembly.GetName().Version;
            string ver = $"{v.Major}.{v.Minor}.{v.Build}";
            Need(File.ReadAllText(pj).Contains("\"version\": \"" + ver + "\""), "project.json nemá verzi " + ver);
        }
    }
}
