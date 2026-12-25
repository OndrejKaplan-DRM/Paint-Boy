// Testy 0.6: prohnutí rovné šipky prostředním táhlem, počet barev, text údajů o obrázku, výběr souborů k úklidu.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.Model;
using PaintBoy.UI;

namespace PaintBoy.Tests
{
    static partial class T
    {
        public static void TestStraightArrowBendsByMiddleHandle()
        {
            var l = new LineObj { A = new PointF(10, 100), B = new PointF(210, 100), Arrow = true, Width = 4, C1 = Color.Red };
            Need(l.Handles().Any(h => h.Id == 2), "rovná šipka má prostřední táhlo");
            var mid = l.Handles().First(h => h.Id == 2);
            Need(Math.Abs(mid.P.X - 110) < 0.5f && Math.Abs(mid.P.Y - 100) < 0.5f, "rovná šipka má prostřední táhlo uprostřed");
            l.Drag(2, new PointF(110, 40), Keys.None);
            Need(l.Form == 1 && Math.Abs(Math.Abs(l.Bend) - 0.3f) < 0.01f && l.Kind == "Prohnutá šipka", $"táhlo ohne šipku do oblouku ({l.Form}, {l.Bend})");
            var tip = l.Handles().First(h => h.Id == 2).P;
            Need(Math.Abs(tip.Y - 40) < 1, "táhlo zůstává na vrcholu oblouku");
            var box = l.Extent();
            Need(box.Top < 75, "oblouk se počítá do rozměru objektu (Zpět nenechá zbytky)");
            l.Drag(2, new PointF(110, 101), Keys.None);
            Need(l.Form == 0 && l.Bend == 0, "táhlo zpátky na přímku = zase rovná šipka");
            var shortLine = new LineObj { A = new PointF(0, 0), B = new PointF(20, 0) };
            Need(shortLine.Handles().All(h => h.Id != 2), "krátká čára nemá prostřední táhlo (nepere se s konci)");
        }

        public static void TestCountColors()
        {
            using (var b = new Bitmap(10, 10, Raster.Fmt))
            {
                Raster.Fill(b, new Rectangle(0, 0, 10, 10), Color.White);
                Raster.Fill(b, new Rectangle(0, 0, 5, 5), Color.Red);
                Raster.Fill(b, new Rectangle(5, 5, 5, 5), Color.FromArgb(0, 0, 255));
                Need(Raster.CountColors(b, out bool a) == 3 && !a, "tři barvy, bez průhlednosti");
                Raster.Fill(b, new Rectangle(9, 0, 1, 1), Color.FromArgb(0, 0, 0, 0));
                Need(Raster.CountColors(b, out a) == 4 && a, "průhledný pixel se pozná");
            }
        }

        public static void TestImageInfoText()
        {
            Need(ImageInfo.Colors(1) == "1 barva" && ImageInfo.Colors(3) == "3 barvy" && ImageInfo.Colors(5) == "5 barev", "skloňování barev");
            Need(ImageInfo.Colors(1234).Replace(' ', ' ') == "1 234 barev", "tisíce s mezerou: " + ImageInfo.Colors(1234));
            var d = new Doc(Raster.New(1024, 768, Color.White));
            string s = ImageInfo.Size(d, 2, false);
            Need(s == "1024 × 768 px · 96 DPI · 27,1 × 20,3 cm · 2 barvy", "první řádek: " + s);
            Need(ImageInfo.File(d, -1).StartsWith("Neuloženo · Hotovo uloží do "), "nový obrázek řekne, kam se uloží");
            d.Path = System.IO.Path.Combine(Tmp, "PaintBoyPic-1.png");
            Need(ImageInfo.File(d, 33587) == "PaintBoyPic-1.png · 32,8 kB · " + Tmp, "druhý řádek: " + ImageInfo.File(d, 33587));
        }

        public static void TestTidyCandidates()
        {
            var now = new DateTime(2026, 12, 10, 12, 0, 0);
            string P(string n) => System.IO.Path.Combine(Tmp, n);
            string N(DateTime t, string ext = ".png") => P(Output.Name(Output.DefaultName, t) + ext);
            var files = Enumerable.Range(0, 300).Select(i => (N(now.AddHours(-i)), now.AddHours(-i))).ToList();
            string oldest = N(now.AddDays(-300), ".jpg"), newest = N(now), last = N(now.AddHours(-299));
            files.Add((oldest, now.AddDays(-300)));
            files.Add((P("muj-dokument.png"), now.AddDays(-900)));
            files.Add((P("PaintBoyPic-poznamky.txt"), now.AddDays(-900)));
            var c = Tidy.Candidates(files, Output.DefaultName, now, 256, 256);
            Need(c.Count == 300 - 256 + 1, "nad 256 nejnovějších a starší než 256 dní: " + c.Count);
            Need(!c.Contains(P("muj-dokument.png")) && !c.Contains(P("PaintBoyPic-poznamky.txt")), "cizí soubory a jiné přípony se nikdy neberou");
            Need(c.Contains(oldest) && c.Contains(last) && !c.Contains(newest), "bere nejstarší, nechá nejnovější");
            var keep = Tidy.Candidates(files, Output.DefaultName, now, 256, 256, last);
            Need(!keep.Contains(last), "otevřený obrázek se neuklidí");
            Need(Tidy.Candidates(files, Output.DefaultName, now, 0, 0).Count == 0, "0 a 0 = úklid vypnutý");
            Need(Tidy.Candidates(files, Output.DefaultName, now, 0, 256).Count == 300 + 1 - 256, "jen podle počtu");
            Need(Tidy.Candidates(files, Output.DefaultName, now, 256, 0).Single() == oldest, "jen podle stáří");
            Need(Tidy.Prefix("{yyyyMMdd}") == null && Tidy.Candidates(files, "{yyyyMMdd}", now, 1, 1).Count == 0, "šablona bez předpony = úklid nic nebere");
            Need(Tidy.Prefix("Snímek obrazovky {yyyy}") == "Snimek-obrazovky", "předpona jako jméno souboru: " + Tidy.Prefix("Snímek obrazovky {yyyy}"));

            // 0.9: jen jména přesně ve tvaru šablony – stejný začátek nestačí (úklid by jinak sebral cizí obrázky)
            var old = now.AddDays(-900);
            string stamp = Output.Name(Output.DefaultName, old);
            var mixed = new List<(string, DateTime)>
            {
                (P(stamp + ".png"), old), (P(stamp + "-2.png"), old), (P(stamp + "-17.jpg"), old),          // naše, i s pořadím
                (P(stamp + " faktura.png"), old), (P(stamp + "-upraveno.png"), old),                         // přejmenované člověkem
                (P("PaintBoyPic-000.png"), old), (P("PaintBoyPic-dovolena.png"), old), (P("PaintBoyPicture-20200101-101010.png"), old),
                (P("PaintBoyPic-20200101.png"), old), (P("x" + stamp + ".png"), old),
            };
            var m = Tidy.Candidates(mixed, Output.DefaultName, now, 256, 0).Select(System.IO.Path.GetFileName).OrderBy(x => x).ToList();
            Need(m.Count == 3 && m.All(x => x.StartsWith(stamp)) && !m.Any(x => x.Contains("faktura") || x.Contains("upraveno")),
                "jen přesný tvar šablony: " + string.Join(", ", m));
            var photos = new List<(string, DateTime)> { (P("IMG_1234.jpg"), old), (P("IMG-2020.jpg"), old), (P("IMG-20200101.jpg"), old), (P("IMG.jpg"), old) };
            var ph = Tidy.Candidates(photos, "IMG-{yyyyMMdd}", now, 256, 0).Select(System.IO.Path.GetFileName).ToList();
            Need(ph.Count == 1 && ph[0] == "IMG-20200101.jpg", "šablona „IMG-{yyyyMMdd}“ nesebere fotky IMG_1234: " + string.Join(", ", ph));
            Need(Tidy.Pattern("{d.M.yyyy} snímek") == null && Tidy.Pattern("Snímek {d.M.yyyy}").IsMatch("Snimek-5.3.2026"), "den a měsíc bez nuly sedí taky");
        }
    }
}
