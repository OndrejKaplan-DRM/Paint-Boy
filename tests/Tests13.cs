// Dlouhá stránka: slepování snímků (posun, pevná hlavička a patička, posuvník, bublina chatu, boční panel, prázdná místa, konec stránky).
using System;
using System.Collections.Generic;
using System.Drawing;
using PaintBoy.Core;

namespace PaintBoy.Tests
{
    static partial class T
    {
        /// <summary>Vymyšlená stránka: řádky „textu“, linky tabulky, obrázky a prázdná místa.</summary>
        static Bitmap LongPage(int w, int h, int seed, params Rectangle[] blank)
        {
            var b = Raster.New(w, h, Color.White); var r = new Random(seed); int y = 12;
            while (y < h - 40)
            {
                int kind = r.Next(10);
                if (kind < 7)
                {
                    for (int x = 20; x < w - 60;)
                    {
                        int n = r.Next(4, 40);
                        Raster.Fill(b, new Rectangle(x, y + r.Next(0, 3), n, r.Next(6, 11)), Color.FromArgb(r.Next(0, 90), r.Next(0, 90), r.Next(0, 90)));
                        x += n + r.Next(4, 12);
                    }
                    y += 22;
                }
                else if (kind < 9) { Raster.Fill(b, new Rectangle(20, y, w - 80, 1), Color.Silver); y += 20; }       // stejná linka pořád dokola
                else { using (var n = Noise(120, 60, r.Next())) Raster.Put(b, n, 40, y); y += 70; }
            }
            foreach (var e in blank) Raster.Fill(b, e, Color.White);
            return b;
        }

        /// <summary>Co je vidět v okně na dané pozici stránky; chrome přidá to, co se neposouvá.</summary>
        static Bitmap View(Bitmap page, int pos, int h, Action<Bitmap, int> chrome = null)
        {
            var v = Raster.Copy(page, new Rectangle(0, pos, page.Width, h));
            chrome?.Invoke(v, pos); return v;
        }

        static Bitmap Join(Bitmap page, int h, IEnumerable<int> at, out Stitch.Step end, Action<Bitmap, int> chrome = null, int expected = 0)
        {
            end = Stitch.Step.Added;
            using (var s = new Stitch())
            {
                foreach (int pos in at) { end = s.Add(View(page, pos, h, chrome), expected); if (end != Stitch.Step.Added) break; }
                return s.Finish();
            }
        }

        public static void TestStitchPlainPage()
        {
            using (var page = LongPage(500, 3000, 1))
            using (var res = Join(page, 600, new[] { 0, 300, 640, 641, 1100, 1650, 2200, 2400, 2400 }, out var end))
            {
                Need(end == Stitch.Step.Same, "konec stránky = Same, je " + end);
                Need(res.Height == 3000 && Raster.CountDiff(res, page) == 0,
                    $"stránka se složila přesně: výška {res.Height}, rozdíl {Raster.CountDiff(res, page)} px");
            }
        }

        public static void TestStitchFixedThings()
        {
            // pevná hlavička 70 px, patička 40 px, posuvník vpravo, boční panel vlevo, bublina chatu dole vpravo
            using (var page = LongPage(700, 4000, 2)) using (var nav = Noise(110, 600, 5))
            {
                const int h = 600, hd = 70, ft = 40;
                void Chrome(Bitmap v, int pos)
                {
                    Raster.Put(v, nav, 0, 0);
                    Raster.Fill(v, new Rectangle(0, 0, 700, hd), Color.SteelBlue); Raster.Fill(v, new Rectangle(30, 20, 200, 8), Color.White);
                    Raster.Fill(v, new Rectangle(0, h - ft, 700, ft), Color.Khaki); Raster.Fill(v, new Rectangle(30, h - 24, 300, 6), Color.Black);
                    Raster.Fill(v, new Rectangle(684, 0, 16, h), Color.Gainsboro);
                    Raster.Fill(v, new Rectangle(686, 10 + pos * 480 / 3400, 12, 90), Color.Gray);
                    Raster.Fill(v, new Rectangle(600, h - 110, 60, 60), Color.Crimson);
                }
                using (var res = Join(page, h, new[] { 0, 330, 660, 990, 1320, 1650, 1980, 2310, 2640, 2970, 3300, 3400, 3400 }, out var end, Chrome))
                {
                    Need(end == Stitch.Step.Same && res.Height == 4000, $"výška {res.Height}, konec {end}");
                    // obsah mezi panelem a posuvníkem sedí v celé stránce, hlavička jen nahoře, patička a bublina jen dole
                    var mid = new Rectangle(120, hd, 470, 4000 - hd - ft);
                    using (var x = Raster.Copy(res, mid)) using (var y = Raster.Copy(page, mid)) Need(Raster.CountDiff(x, y) == 0,
                        "obsah bez hlavičky uprostřed: rozdíl " + Raster.CountDiff(x, y));
                    var right = new Rectangle(600, hd, 60, 4000 - hd - 120);
                    using (var x = Raster.Copy(res, right)) using (var y = Raster.Copy(page, right)) Need(Raster.CountDiff(x, y) == 0,
                        "bublina chatu se neopakuje: rozdíl " + Raster.CountDiff(x, y));
                    Need(Raster.Pixel(res, 30, 5).ToArgb() == Color.SteelBlue.ToArgb() && Raster.Pixel(res, 500, 3990).ToArgb() == Color.Khaki.ToArgb(),
                        "hlavička nahoře a patička dole zůstaly");
                }
            }
        }

        public static void TestStitchBlankAndRepeating()
        {
            // prázdné místo delší než překryv: platí očekávaný posun (kolečko posouvá pořád stejně)
            using (var page = LongPage(400, 2600, 3, new Rectangle(0, 700, 400, 620)))
            using (var res = Join(page, 500, new[] { 0, 300, 600, 900, 1200, 1500, 1800, 2100, 2100 }, out var end, null, 300))
                Need(end == Stitch.Step.Same && res.Height == 2600 && Raster.CountDiff(res, page) == 0, $"prázdné místo: výška {res.Height}, konec {end}");
            // prázdná tabulka se stejnými řádky po 20 px: bez čísel řádků rozhodne očekávaný posun, s čísly to pozná i bez něj
            foreach (bool numbers in new[] { false, true })
                using (var page = Raster.New(480, 2000, Color.White))
                {
                    var r = new Random(9);
                    for (int y = 0; y < 2000; y += 20)
                    {
                        Raster.Fill(page, new Rectangle(0, y, 480, 1), Color.Silver);
                        if (numbers) Raster.Fill(page, new Rectangle(4 + r.Next(6), y + 6, r.Next(8, 20), 8), Color.FromArgb(r.Next(200), 20, 20));
                    }
                    for (int x = 0; x < 480; x += 60) Raster.Fill(page, new Rectangle(x, 0, 1, 2000), Color.Silver);
                    using (var res = Join(page, 400, new[] { 0, 250, 500, 750, 1000, 1250, 1500, 1600, 1600 }, out var end, null, numbers ? 0 : 250))
                        Need(numbers ? res.Height == 2000 && Raster.CountDiff(res, page) == 0 : res.Height >= 1900 && res.Height <= 2150,
                            $"tabulka (čísla {numbers}): výška {res.Height}, konec {end}");
                    if (numbers) using (var res = Join(page, 400, new[] { 0, 250, 500, 600, 760, 1000, 1240, 1480, 1600, 1600 }, out var end, null, 250))
                        Need(res.Height == 2000 && Raster.CountDiff(res, page) == 0,
                            $"špatné očekávání nepřebije čísla řádků: výška {res.Height}, konec {end}");
                }
        }

        public static void TestStitchRandomShifts()
        {
            var r = new Random(20261225); int wrong = 0, joined = 0; string first = "";
            for (int i = 0; i < 60; i++)
                using (var page = LongPage(300 + 40 * (i % 9), 1500, 100 + i)) using (var other = LongPage(page.Width, 1500, 900 + i))
                {
                    int h = 300 + 50 * (i % 5), d = r.Next(1, h * 3 / 4), pos = r.Next(0, 1500 - h - d);
                    using (var s = new Stitch())
                    {
                        s.Add(View(page, pos, h)); var st = s.Add(View(page, pos + d, h));
                        if (st != Stitch.Step.Added || s.Shift != d) { wrong++; if (first == "") first = $"{i}: výška {h}, posun {d} → {st} {s.Shift}"; }
                    }
                    using (var s = new Stitch()) { s.Add(View(page, pos, h)); if (s.Add(View(other, pos + d, h)) == Stitch.Step.Added) joined++; }
                }
            Need(wrong == 0, $"{wrong} z 60 posunů špatně, první {first}");
            Need(joined == 0, $"{joined} z 60 cizích stránek se slepilo");
        }

        /// <summary>Formulář: na každém řádku stejná slova a jen čísla jiná; opakování, které svádí ke špatnému navázání.</summary>
        static Bitmap FormPage(int w, int h, int seed)
        {
            var b = Raster.New(w, h, Color.White); var r = new Random(seed);
            void Word(int x0, int x1, int y, Random q)
            {
                for (int x = x0; x < x1;)
                {
                    int n = q.Next(2, 6); Raster.Fill(b, new Rectangle(x, y + q.Next(0, 4), n, q.Next(4, 9)), Color.FromArgb(20, 20, 20)); x += n + 2;
                }
            }
            for (int y = 14, i = 1; y < h - 30; i++)
            {
                if (i % 9 == 0)
                {
                    Raster.Fill(b, new Rectangle(20, y, w - 60, 70), Color.SteelBlue); Raster.Fill(b, new Rectangle(21, y + 1, w - 62, 68), Color.AliceBlue);
                    Word(34, 180, y + 26, new Random(2)); Word(184, 200, y + 26, r); y += 86; continue;
                }
                Word(24, 42, y, r); Word(50, w / 2, y, new Random(1)); Word(w / 2 + 8, w / 2 + 70, y, r); y += 24;
                if (i % 5 == 0) { Raster.Fill(b, new Rectangle(20, y, w - 60, 1), Color.Silver); y += 10; }
            }
            return b;
        }

        public static void TestStitchForms()
        {
            var r = new Random(7); int wrong = 0, joined = 0; string first = "";
            for (int i = 0; i < 200; i++)
                using (var page = FormPage(400 + 60 * (i % 7), 3000, 100 + i))
                {
                    int h = 300 + 60 * (i % 6), d = r.Next(20, h * 6 / 10), pos = r.Next(0, 3000 - 2 * h - 60);
                    using (var s = new Stitch())
                    {
                        s.Add(View(page, pos, h)); var st = s.Add(View(page, pos + d, h));
                        if (st != Stitch.Step.Added || s.Shift != d) { wrong++; if (first == "") first = $"{i}: výška {h}, posun {d} → {st} {s.Shift}"; }
                    }
                    int far = h - 10 + r.Next(60);                      // překryv nejvýš 10 řádků nebo žádný: buď přesně, nebo přiznat, že nenavazuje
                    using (var s = new Stitch())
                    {
                        s.Add(View(page, pos, h)); if (s.Add(View(page, pos + far, h)) == Stitch.Step.Added && s.Shift != far) joined++;
                    }
                }
            Need(wrong == 0, $"{wrong} z 200 posunů špatně, první {first}");
            Need(joined == 0, $"{joined} z 200 snímků bez překryvu se slepilo špatně");
        }

        public static void TestStitchStops()
        {
            using (var page = LongPage(500, 2000, 4)) using (var other = LongPage(500, 2000, 77))
            using (var s = new Stitch())
            {
                s.Add(View(page, 0, 500));
                var caret = View(page, 0, 500); Raster.Fill(caret, new Rectangle(250, 200, 2, 16), Color.Black);
                Need(s.Add(caret) == Stitch.Step.Same, "blikající kurzor není posun");
                Need(s.Add(View(other, 700, 500)) == Stitch.Step.Lost, "jiný obsah nenavazuje");
                Need(s.Add(View(page, 480, 500)) == Stitch.Step.Lost || s.Height == 980, "skoro žádný překryv: buď přesně, nebo vůbec");
                using (var small = Raster.New(300, 300, Color.White)) Need(s.Add(Raster.Copy(small, Raster.Bounds(small))) == Stitch.Step.Lost, "jiný rozměr");
                using (var res = s.Finish()) using (var want = Raster.Copy(page, new Rectangle(0, 0, 500, res.Height))) Need(Raster.CountDiff(res, want) == 0,
                    "po neúspěchu zůstane, co už je");
            }
        }
    }
}
