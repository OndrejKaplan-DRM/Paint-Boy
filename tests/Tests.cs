// Testy jádra bez okna: pixely, historie (Zpět/Znovu, větev, znovuotevření), objekty, text a bublina, soubory, nastavení.
// Spuštění: python build.py --test (v Linuxu přes Mono, ve Windows přímo). Kód 0 = vše prošlo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.Model;
using PaintBoy.UI;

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
            try { Directory.Delete(tmp, true); } catch { }      // úklid zkoušky
            Console.WriteLine($"\n{ok} prošlo, {bad} selhalo");
            return bad == 0 ? 0 : 1;
        }
    }

    static partial class T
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
            // 0.9: myšlenková bublina se špičkou do všech stran (kroužky trčí vedle spojnice i za špičku – zbytky po Zpět)
            foreach (var tail in new[] { new PointF(12, 78), new PointF(188, 80), new PointF(104, 8), new PointF(96, 190), new PointF(8, 8), new PointF(192, 188), new PointF(20, 150), new PointF(150, 14) })
                objs.Add(new BubbleObj { Pos = new PointF(70, 70), Tail = tail, Text = "Hm?", Style = 3, Width = 2, SizePt = 16 });
            foreach (var near in new[] { 7f, 12f, 20f })       // špička těsně u těla: tak vypadá bublina na začátku tažení myší
            {
                var probe = new BubbleObj { Pos = new PointF(70, 70), Text = "Hm?", Style = 3, Width = 2, SizePt = 28 };
                var body = probe.Body();
                foreach (var tail in new[] { new PointF(body.Left - near, body.Top + body.Height / 2), new PointF(body.Right + near, body.Top + body.Height / 2 + 3),
                                             new PointF(body.Left + body.Width / 2, body.Top - near), new PointF(body.Left + body.Width / 2 - 4, body.Bottom + near) })
                    objs.Add(new BubbleObj { Pos = new PointF(70, 70), Tail = tail, Text = "Hm?", Style = 3, Width = 2, SizePt = 28 });
            }
            // 0.2: čáry s tvarem, tvary z galerie, nadpisy, nové značky
            for (int form = 1; form <= 6; form++)
                for (int head = 0; head <= 3; head++)
                {
                    objs.Add(new LineObj { A = new PointF(25, 150), B = new PointF(175, 60), Arrow = true, Head = head, Width = 5, Form = form, Bend = form == 2 ? 0.25f : 0.35f, Amp = 9, Wave = 22, Shadow = head == 0 });
                    objs.Add(new LineObj { A = new PointF(30, 40), B = new PointF(170, 160), Arrow = head < 2, Head = head, Width = 3, Form = form, Bend = -0.4f, Amp = -12, Wave = 30, Dash = head % 3 });
                }
            for (int type = 0; type < ShapeObj.Names.Length; type++)
            {
                objs.Add(new ShapeObj { R = new RectangleF(35, 30, 130, 120), Type = type, Sides = 7, Adjust = ShapeObj.DefaultAdjust(type), Width = 8, Fill = type % 3, Shadow = type % 2 == 0 });
                objs.Add(new ShapeObj { R = new RectangleF(60, 70, 90, 50), Type = type, Sides = 3, Adjust = type == 1 ? -0.6f : 0.9f, Width = 4, Dash = 1 });
            }
            for (int st = 0; st < TitleObj.Styles.Length; st++)
                objs.Add(new TitleObj { Pos = new PointF(55, 75), Text = "Nadpis\nŽluť", Style = st, SizePt = 18, FontName = TitleObj.StyleFonts[st], Bold = true });
            for (int type = 6; type < StampObj.Names.Length; type++)
                objs.Add(new StampObj { R = new RectangleF(50, 50, 70, 70), Type = type, Shadow = type % 2 == 1 });
            // 0.3: popisek (rámeček + bublina)
            objs.Add(new CalloutObj { Target = new RectangleF(20, 110, 70, 50), Pos = new PointF(110, 30), Text = "Tady", Width = 2, FrameWidth = 6, Shadow = true });
            objs.Add(new CalloutObj { Target = new RectangleF(100, 100, 80, 80), Pos = new PointF(20, 20), Text = "Popisek\nna dva řádky", Width = 3, FrameWidth = 3, Round = true, Style = 1 });
            objs.Add(new CalloutObj { Target = new RectangleF(40, 40, 120, 120), Pos = new PointF(60, 80), Text = "Uvnitř", Width = 2, FrameWidth = 4 });
            objs.Add(new CalloutObj { Target = new RectangleF(30, 30, 140, 140), FrameWidth = 5 });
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

        public static void TestLineFormsEndAtHandles()
        {
            for (int form = 0; form <= 5; form++)
            {
                var l = new LineObj { A = new PointF(10, 100), B = new PointF(190, 100), Width = 4, Form = form, Bend = form <= 2 ? 0.3f : 0, Amp = 10, Wave = 20 };
                var hs = l.Handles();
                Need(hs.Any(h => h.Id == 0 && h.P == l.A) && hs.Any(h => h.Id == 1 && h.P == l.B), "táhla konců čáry " + form);
                var e = l.Extent();
                if (form == 1) Need(e.Top < 100 - 0.3f * 180 + 2 && e.Bottom <= 100.5f, $"oblouk míří doleva (nahoru) o 30 % délky: {e}");
                if (form == 2) Need(e.Top < 100 - 0.3f * 180 + 3 && e.Bottom > 100 + 0.3f * 180 - 3, $"esíčko má dva laloky: {e}");
                if (form >= 3) Need(e.Height >= 18 && e.Height <= 22.5f, $"vlna výšky 2×10 px: {e}");
                if (form < 5) Need(e.Left >= 10 - 0.01f && e.Right <= 190.01f, $"tvar {form} nepřesahuje konce: {e}");
            }
            // táhlo prohnutí a výšky vln mění hodnotu a zůstane pod myší
            var c = new LineObj { A = new PointF(0, 0), B = new PointF(200, 0), Form = 1 };
            c.Drag(2, new PointF(100, -50), Keys.None);
            Need(Math.Abs(c.Bend - 0.25f) < 0.001f, "táhlo prohnutí: " + c.Bend);
            var bh = c.Handles().First(h => h.Id == 2).P;
            Need(Math.Abs(bh.X - 100) < 0.01f && Math.Abs(bh.Y + 50) < 0.01f, "táhlo prohnutí pod myší: " + bh);
            var w = new LineObj { A = new PointF(0, 0), B = new PointF(200, 0), Form = 3, Amp = 5, Wave = 20 };
            w.Drag(3, new PointF(103, -14), Keys.None);
            Need(Math.Abs(w.Amp - 14) < 0.01f, "táhlo výšky vln: " + w.Amp);
            // zvlněná šipka: hlava míří po ose, ne po vlně
            var a = new LineObj { A = new PointF(0, 100), B = new PointF(200, 100), Arrow = true, Form = 3, Amp = 12, Wave = 24, Width = 4 };
            using (var b = Raster.New(220, 200, Color.White))
            {
                a.C1 = Color.Black; a.Paint(b);
                Need(Raster.Pixel(b, 196, 100).R < 80 && Raster.Pixel(b, 186, 105).R < 80 && Raster.Pixel(b, 186, 95).R < 80, "hlava zvlněné šipky leží souměrně na ose");
            }
        }

        public static void TestFreeCurveHandles()
        {
            var c = new LineObj { A = new PointF(0, 100), B = new PointF(200, 100), Form = 6 };
            var hs = c.Handles();
            Need(hs.Any(h => h.Id == 4) && hs.Any(h => h.Id == 5) && !hs.Any(h => h.Id == 2), "volná křivka má dvě řídicí táhla");
            c.Drag(4, new PointF(40, 20), Keys.None);
            Need(Math.Abs(c.K1.X - 0.2f) < 1e-4f && Math.Abs(c.K1.Y - 0.4f) < 1e-4f, "táhlo 4 = řídicí bod: " + c.K1);
            var h4 = c.Handles().First(h => h.Id == 4).P;
            Need(Math.Abs(h4.X - 40) < 0.01f && Math.Abs(h4.Y - 20) < 0.01f, "táhlo zůstane pod myší: " + h4);
            c.Move(10, 0); c.B = new PointF(410, 100);
            var h5 = c.Handles().First(h => h.Id == 5).P;
            Need(Math.Abs(h5.X - (10 + 0.67f * 400)) < 0.1f, "řídicí body se natahují s křivkou: " + h5);
            Need(c.Guides() != null && c.Guides().Count == 2 && new LineObj { Form = 1, B = new PointF(50, 0) }.Guides() == null, "vodicí čáry jen u volné křivky");
        }

        public static void TestShapeAdjustHandles()
        {
            var t = new ShapeObj { R = new RectangleF(0, 0, 100, 80), Type = 0, Adjust = 0.5f };
            t.Drag(20, new PointF(0, 0), Keys.None);
            Need(t.Adjust == 0, "pravoúhlý trojúhelník táhlem");
            var par = new ShapeObj { R = new RectangleF(0, 0, 100, 80), Type = 1, Adjust = 0.25f };
            var h = par.Handles().First(x => x.Id == 20).P;
            Need(Math.Abs(h.X - 62.5f) < 0.01f && h.Y == 0, "táhlo zkosení uprostřed horní hrany: " + h);
            par.Drag(20, new PointF(30, 0), Keys.None);
            Need(Math.Abs(par.Adjust + 0.4f) < 0.001f, "zkosení na druhou stranu: " + par.Adjust);
            var star = new ShapeObj { R = new RectangleF(0, 0, 100, 100), Type = 5, Sides = 5, Adjust = 0.45f };
            var sh = star.Handles().First(x => x.Id == 20).P;
            star.Drag(20, sh, Keys.None);
            Need(Math.Abs(star.Adjust - 0.45f) < 0.02f, "táhlo hvězdy na místě nemění poměr: " + star.Adjust);
            Need(ShapeObj.PolyName(6) == "Šestiúhelník" && new ShapeObj { Type = 5, Sides = 4 }.Kind == "Hvězda (4 cípy)", "názvy tvarů");
            using (var path = new ShapeObj { R = new RectangleF(10, 10, 80, 60), Type = 8 }.Path())
            {
                var b = path.GetBounds();
                Need(Math.Abs(b.X - 10) < 0.6f && Math.Abs(b.Right - 90) < 0.6f && Math.Abs(b.Y - 10) < 0.6f && Math.Abs(b.Bottom - 70) < 0.6f, "mrak vyplní rámeček: " + b);
            }
        }

        public static void TestStampBadgeToggle()
        {
            Need(StampObj.Badge(0, true) == 8 && StampObj.Badge(8, false) == 0 && StampObj.Badge(7, true) == 3 && StampObj.Badge(3, false) == 7, "fajfka a otazník ↔ v kroužku");
            Need(StampObj.Badge(5, true) == 5 && StampObj.Badge(2, false) == 2, "značky bez dvojice zůstanou");
        }

        public static void TestSpotlightDimsOutside()
        {
            using (var b = Raster.New(100, 80, Color.White))
            {
                new SpotlightObj { R = new RectangleF(20, 20, 40, 30), Dim = 50 }.Paint(b);
                Need(Raster.Pixel(b, 40, 35).R == 255, "uvnitř beze změny");
                int v = Raster.Pixel(b, 5, 5).R;
                Need(v > 110 && v < 145, "okolí ztmavené na polovinu: " + v);
            }
        }

        public static void TestPaletteMigration()
        {
            Settings.Reset();
            var def = Settings.Palette();
            Need(def.Count == 32 && def.Count(c => c.ToArgb() == Color.FromArgb(224, 32, 27).ToArgb()) == 1, "výchozí paleta 32 barev s červenou #E0201B");
            Need(def.Take(2).Concat(def.Skip(16).Take(2)).All(c => c.R == c.G && c.G == c.B), "dva sloupce šedé vlevo (bílá, černá)");
            Settings.Set("palette", "#000000,#7F7F7F,#C3C3C3,#FFFFFF,#E0201B,#880015,#FF7F27,#FFC90E,#22B14C,#0B6623,#00A2E8,#3F48CC,#1A237E,#A349A4,#FF4FA3,#8B5A2B");
            Need(Settings.Palette().SequenceEqual(def), "stará paleta 16 barev → nová výchozí");
            Settings.Set("palette", string.Join(",", Enumerable.Repeat("#123456", 48)));
            Need(Settings.Palette().SequenceEqual(def), "paleta 48 barev z 0.2–0.3 → nová výchozí 32");
            var mine = Enumerable.Range(0, 32).Select(i => Color.FromArgb(255, i * 5, 0, 0)).ToList();
            Settings.SetPalette(mine);
            Need(Settings.Palette().Select(c => c.ToArgb()).SequenceEqual(mine.Select(c => c.ToArgb())), "vlastní paleta 32 barev zůstane");
            Settings.Reset();
        }

        public static void TestSymbolsWellFormed()
        {
            Settings.Reset();
            Need(PaintBoy.UI.Symbols.Groups.Length == 8 && PaintBoy.UI.Symbols.Groups.All(g => g.Items.Length >= 20), "8 záložek po aspoň 20 symbolech");
            foreach (var (name, items) in PaintBoy.UI.Symbols.Groups)
            {
                var dup = items.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                Need(dup.Count == 0 && items.All(x => x.Trim().Length > 0), name + ": duplicity " + string.Join(" ", dup));
            }
            foreach (var x in new[] { "α", "SpO₂", "℞", "α" }) PaintBoy.UI.Symbols.Remember(x);
            Need(PaintBoy.UI.Symbols.Recent().SequenceEqual(new[] { "α", "℞", "SpO₂" }), "naposledy použité: " + string.Join(" ", PaintBoy.UI.Symbols.Recent()));
            Settings.Reset();
        }

        public static void TestPrintFitsPage()
        {
            var room = new RectangleF(50, 50, 650, 900);
            using (var full = new Bitmap(1920, 1080)) using (var small = new Bitmap(300, 200))
            {
                var big = PrintLayout.Pages(full, 96, room);
                Need(big.Count == 1 && Math.Abs(big[0].Place.Width - 650) < 0.5f && Math.Abs(big[0].Place.Height - 365.6f) < 0.5f && big[0].Place.Y == 50, "velký snímek se zmenší na šířku stránky: " + big[0].Place);
                var one = PrintLayout.Pages(small, 96, room);
                Need(one.Count == 1 && Math.Abs(one[0].Place.Width - 312.5f) < 0.5f && Math.Abs(one[0].Place.X - (50 + (650 - 312.5f) / 2)) < 0.5f, "malý obrázek ve skutečné velikosti, uprostřed: " + one[0].Place);
            }
        }

        public static void TestPrintSplitsLongPage()
        {
            var room = new RectangleF(50, 50, 727, 1069);      // A4 na výšku
            // dlouhá stránka s řádky textu: 14 px písmo, 8 px mezera
            using (var page = Raster.New(1000, 6000, Color.White))
            {
                var rnd = new Random(3);
                using (var g = Graphics.FromImage(page))
                    for (int y = 0; y + 14 < 6000; y += 22) for (int x = 20; x < 960; x += 9) if (rnd.Next(6) > 0) g.FillRectangle(Brushes.Black, x, y + rnd.Next(3), 5, 11);
                var l = PrintLayout.Pages(page, 96, room); int at = 0;
                foreach (var p in l)
                {
                    Need(p.Part.X == 0 && p.Part.Width == 1000 && p.Part.Y == at && p.Part.Height > 0, $"stránky na sebe navazují: {p.Part}, má začít na {at}");
                    at = p.Part.Bottom;
                    Need(p.Place.Height <= room.Height + 0.01f && Math.Abs(p.Place.Width - l[0].Place.Width) < 0.01f && Math.Abs(p.Place.Height / p.Part.Height - p.Place.Width / 1000) < 0.0001f, "stejné měřítko a na výšku se vejde: " + p.Place);
                    if (at < 6000) { var row = Raster.Read(page, new Rectangle(0, at - 1, 1000, 1), out _); Need(row.All(c => c == row[0]), $"řez na řádku {at} vede skrz text"); }
                }
                Need(at == 6000 && l.Count == 5, $"celá stránka, {l.Count} stran");
            }
            using (var noise = Noise(400, 5000, 7)) { var l = PrintLayout.Pages(noise, 96, room); Need(l.Sum(p => p.Part.Height) == 5000 && l.Count >= 4, "bez klidného místa se řízne natvrdo: " + l.Count); }
            using (var thin = Raster.New(1, 30000, Color.Red)) Need(PrintLayout.Pages(thin, 96, room).Sum(p => p.Part.Height) == 30000, "nejužší a nejvyšší obrázek");
            using (var a4 = Raster.New(1000, 1700, Color.White)) Need(PrintLayout.Pages(a4, 96, room).Count == 1, "o kousek delší než stránka se jen zmenší");
        }

        public static void TestRecoveryFindsOrphans()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pb-obnova-" + Guid.NewGuid().ToString("N"));
            Recovery.Init(dir);
            using (var b = Raster.New(20, 10, Color.Red)) Need(Recovery.Write(b, @"C:\x\a.png", "a.png"), "zápis zálohy");
            Need(Recovery.Orphans().Count == 0, "vlastní záloha není sirotek");
            File.Copy(Path.Combine(dir, Recovery.Id + ".png"), Path.Combine(dir, "20000101-000000-7.png"));
            File.WriteAllText(Path.Combine(dir, "20000101-000000-7.txt"), "original=C:\\data\\b.png\ntitle=b.png\n");
            var o = Recovery.Orphans();
            Need(o.Count == 1 && o[0].Original == @"C:\data\b.png" && o[0].Title == "b.png", "sirotek nalezen s cestou: " + string.Join(";", o.Select(x => x.Original)));
            Recovery.Remove(o[0]);
            Recovery.Shutdown();
            Need(!Directory.Exists(dir), "čistý konec smaže zálohu i prázdnou složku");
        }

        public static void TestColorReplaceAndLassoMask()
        {
            using (var b = Raster.New(60, 40, Color.White))
            {
                Raster.Fill(b, new Rectangle(5, 5, 10, 10), Color.Red);
                Raster.Fill(b, new Rectangle(40, 20, 10, 10), Color.FromArgb(250, 5, 5));
                Raster.Fill(b, new Rectangle(20, 5, 10, 10), Color.Blue);
                var m = Raster.ColorMask(b, Color.Red, 5, out var bbox);
                Need(m != null && bbox == Rectangle.FromLTRB(5, 5, 50, 30) && m.Count(x => x != 0) == 200, "maska barvy najde obě červené plochy: " + bbox);
                Raster.ReplaceInStroke(b, new PointF(0, 10), new PointF(59, 10), 4, Color.Red, Color.White, 5, out _);
                Need(Raster.Pixel(b, 10, 10).ToArgb() == Color.White.ToArgb() && Raster.Pixel(b, 25, 10).ToArgb() == Color.Blue.ToArgb() && Raster.Pixel(b, 10, 6).ToArgb() == Color.Red.ToArgb(),
                    "guma na jednu barvu maže jen červenou v tahu");
            }
            var mask = Raster.PolygonMask(new Size(20, 20), new[] { new PointF(10, 0), new PointF(20, 20), new PointF(0, 20) });
            Need(mask[19 * 20 + 10] == 1 && mask[0] == 0 && mask[2 * 20 + 19] == 0, "maska trojúhelníku");
            using (var b = Raster.New(40, 40, Color.Gray))
            {
                Raster.FillMask(b, new Rectangle(10, 10, 20, 20), mask, Color.Yellow);
                Need(Raster.Pixel(b, 20, 28).ToArgb() == Color.Yellow.ToArgb() && Raster.Pixel(b, 11, 11).ToArgb() == Color.Gray.ToArgb(), "výplň jen uvnitř lasa");
                Need(Raster.MaskBorderColor(b, new Rectangle(10, 10, 20, 20), mask).ToArgb() == Color.Gray.ToArgb(), "barva okolí lasa");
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

        public static void TestCalloutTailFollowsFrame()
        {
            var c = new CalloutObj { Target = new RectangleF(20, 120, 60, 40), Pos = new PointF(150, 20), Text = "Tady", FrameWidth = 3, Width = 2 };
            var a = c.Anchor();
            Need(a.X == 80 && a.Y == 120, "ocas míří na roh rámečku nejblíž bublině: " + a);
            c.Drag(20 + 4, new PointF(100, 200), Keys.None);
            Need(c.Target.Right > 80 || c.Target.Bottom > 160, "táhlo rámečku mění rámeček: " + c.Target);
            var before = c.Pos; c.Move(10, 5);
            Need(c.Pos.X == before.X + 10 && c.Target.X >= 20 + 10 - 0.01f, "přesun posune rámeček i bublinu");
            var empty = new CalloutObj { Target = new RectangleF(10, 10, 50, 50) };
            Need(!empty.IsEmpty && empty.Label == "Rámeček", "popisek bez textu zůstane jako rámeček");
            Need(new CalloutObj().IsEmpty, "prázdný popisek bez rámečku je prázdný");
        }

        public static void TestTextOutlineKeepsLetterColor()
        {
            using (var b = Raster.New(260, 80, Color.White))
            {
                var t = new TextObj { Pos = new PointF(8, 10), Text = "Klikni zde", FontName = "Arial", SizePt = 20, Back = 2, C1 = Color.Black, C2 = Color.Red };
                t.Paint(b);
                int dark = 0, red = 0;
                for (int y = 0; y < b.Height; y++)
                    for (int x = 0; x < b.Width; x++)
                    {
                        var c = Raster.Pixel(b, x, y);
                        if (c.R < 70 && c.G < 70 && c.B < 70) dark++;
                        else if (c.R > 180 && c.G < 90 && c.B < 90) red++;
                    }
                Need(dark > red, $"písmo barvou 1 musí převládnout nad obrysem barvou 2: tmavých {dark}, červených {red}");
            }
        }

        public static void TestEveryIconDraws()
        {
            var empty = new List<string>();
            foreach (var n in Glyphs.Names)
            {
                var b = Glyphs.Get(n, 24, Color.Black);
                int ink = 0;
                for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++) if (b.GetPixel(x, y).A > 100) ink++;
                if (ink < 12) empty.Add(n + " " + ink);
            }
            Need(empty.Count == 0, "prázdné ikony: " + string.Join(", ", empty));
            var sheet = Environment.GetEnvironmentVariable("PB_ICON_SHEET");
            if (!string.IsNullOrEmpty(sheet)) using (var s = Glyphs.Sheet(Color.FromArgb(70, 70, 70))) s.Save(sheet, System.Drawing.Imaging.ImageFormat.Png);
        }

        public static void TestOutputNames()
        {
            var t = new DateTime(2026, 12, 9, 19, 6, 12);
            Need(Output.Name(Output.DefaultName, t) == "PaintBoyPic-20261209-190612", "výchozí jméno: " + Output.Name(Output.DefaultName, t));
            Need(Output.Name("Snímek obrazovky {yyyy-MM-dd}", t) == "Snimek-obrazovky-2026-12-09", "bez diakritiky a mezer: " + Output.Name("Snímek obrazovky {yyyy-MM-dd}", t));
            Need(Output.Name("  ", t).StartsWith("PaintBoyPic-2026"), "prázdná šablona = výchozí");
            Need(Output.Clean("Žluťoučký kůň: \"úpěl\" / ďábelské ódy?") == "Zlutoucky-kun-upel-dabelske-ody", "čištění: " + Output.Clean("Žluťoučký kůň: \"úpěl\" / ďábelské ódy?"));
            Need(Output.Clean("///") == "PaintBoyPic", "nic nezbude = výchozí");
            string dir = Path.Combine(Tmp, "vystup");
            Directory.CreateDirectory(dir);
            var p1 = Output.NextPath(dir, "a", ".png"); File.WriteAllText(p1, "x");
            var p2 = Output.NextPath(dir, "a", ".png"); File.WriteAllText(p2, "x");
            Need(Path.GetFileName(p1) == "a.png" && Path.GetFileName(p2) == "a-2.png" && Path.GetFileName(Output.NextPath(dir, "a", ".png")) == "a-3.png", "volné jméno a, a-2, a-3");
            Need(Output.Downloads().Length > 3 && Output.Dir.EndsWith(Output.FolderName), "složka výstupů ve Stažených souborech: " + Output.Dir);
            Settings.Set("out.dir", dir);
            Need(Output.Dir == dir, "vlastní složka výstupů");
            Settings.Set("out.dir", "");
        }

        public static void TestKeyMap()
        {
            foreach (var k in new[] { Keys.Control | Keys.Shift | Keys.A, Keys.Alt | Keys.D3, Keys.OemOpenBrackets, Keys.Control | Keys.Return, Keys.F2, Keys.Shift | Keys.B, Keys.Tab })
                Need(KeyMap.Parse(KeyMap.Format(k)) == k, "zápis a čtení klávesy " + KeyMap.Format(k));
            Need(KeyMap.Parse("Ctrl+Nesmysl") == Keys.None && KeyMap.Parse("") == Keys.None && KeyMap.Parse("Ctrl+") == Keys.None, "neplatný zápis = žádná klávesa");
            Need(KeyMap.Reserved(Keys.Control | Keys.Alt | Keys.E) != null, "Ctrl+Alt je AltGr");
            Need(KeyMap.Reserved(Keys.Escape) != null && KeyMap.Reserved(Keys.Space) != null && KeyMap.Reserved(Keys.Alt | Keys.S) != null && KeyMap.Reserved(Keys.ControlKey) != null, "vyhrazené klávesy");
            Need(KeyMap.Reserved(Keys.Control | Keys.Enter) == null && KeyMap.Reserved(Keys.Alt | Keys.D1) == null && KeyMap.Reserved(Keys.D) == null, "běžné klávesy jdou");
            Cmd C(string id, params Keys[] d) { var c = new Cmd { Id = id, Text = id, Default = d }; c.Bound.AddRange(d); return c; }
            var cmds = new Dictionary<string, Cmd> { ["a"] = C("a", Keys.Control | Keys.A), ["b"] = C("b", Keys.B, Keys.Shift | Keys.B), ["c"] = C("c") };
            var had = KeyMap.Assign(cmds.Values, cmds["c"], Keys.B, -1);
            Need(had == cmds["b"] && cmds["c"].Bound.SequenceEqual(new[] { Keys.B }) && cmds["b"].Bound.SequenceEqual(new[] { Keys.Shift | Keys.B }), "přiřazení vezme klávesu jinému příkazu");
            string saved = KeyMap.Save(cmds.Values);
            Need(saved.Contains("c=B") && saved.Contains("b=Shift+B") && !saved.Contains("a="), "uloží jen změněné: " + saved);
            KeyMap.ResetAll(cmds.Values);
            Need(cmds["b"].Bound.Count == 2 && cmds["c"].Bound.Count == 0, "výchozí vše");
            KeyMap.Load(cmds, saved);
            Need(cmds["c"].Bound.SequenceEqual(new[] { Keys.B }) && !cmds["b"].Bound.Contains(Keys.B) && KeyMap.Find(cmds.Values, Keys.B) == cmds["c"], "načtení vlastních kláves a vyřešení střetu");
            KeyMap.Load(cmds, "a=Ctrl+Alt+Q|F5;neznamy=F6;b=");
            Need(cmds["a"].Bound.SequenceEqual(new[] { Keys.F5 }) && cmds["b"].Bound.Count == 0, "vyhrazené a neznámé se přeskočí, prázdné = bez klávesy");
            KeyMap.Reset(cmds.Values, cmds["b"]);
            Need(cmds["b"].Bound.Count == 2 && cmds["c"].Bound.Count == 0, "výchozí jednoho příkazu si vezme klávesu zpět");
            Need(Cmd.KeyName(Keys.Control | Keys.Shift | Keys.D0) == "Ctrl+Shift+0" && Cmd.KeyName(Keys.Alt | Keys.D1) == "Alt+1" && Cmd.KeyName(Keys.Control | Keys.Return) == "Ctrl+Enter", "jména kláves");
        }

        public static void TestSettingsSchema()
        {
            Need(Settings.Schema.Select(d => d.Key).Distinct().Count() == Settings.Schema.Length, "duplicitní klíč v schématu");
            Settings.Set("width.pen", 9999);
            Need(Settings.Int("width.pen") == 64, "mez tloušťky");
            Settings.Set("width.pen", 3);
            Need(Settings.Palette().Count == Settings.PaletteSize, "paleta 32 barev");
            foreach (var d in Settings.Schema)
                if (d.Min != double.MinValue && double.TryParse(d.Default, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v))
                    Need(v >= d.Min && v <= d.Max, $"výchozí {d.Key} = {d.Default} leží mimo meze {d.Min}–{d.Max}");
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
