// Dlouhá stránka: snímky stejného místa obrazovky, mezi kterými se obsah posunul nahoru, složí pod sebe bez opakování.
// Posun se hledá porovnáním otisků řádků po svislých pruzích, takže ho nesplete pevná hlavička a patička, posuvník ani bublina chatu.
using System;
using System.Collections.Generic;
using System.Drawing;

namespace PaintBoy.Core
{
    public sealed class Stitch : IDisposable
    {
        /// <summary>Added = navázal a přidal, Same = obsah se neposunul (konec stránky), Lost = nenavazuje.</summary>
        public enum Step { Added, Same, Lost }

        const int MinRows = 6;                       // tolik různých řádků se musí shodnout, aby posun platil
        readonly List<Bitmap> parts = new List<Bitmap>();       // hotové řádky stránky shora dolů
        Bitmap last; ulong[][] lastRows;
        int top, done;                               // řádek stránky, kde začíná poslední snímek; kolik řádků už je v parts

        /// <summary>O kolik řádků se obsah naposledy posunul.</summary>
        public int Shift { get; private set; }
        /// <summary>Výška složené stránky i s celým posledním snímkem.</summary>
        public int Height => last == null ? 0 : top + last.Height;

        /// <summary>Přidá další snímek (převezme ho, volající ho nesmí uvolnit). expected = očekávaný posun, 0 = neznámý.</summary>
        public Step Add(Bitmap frame, int expected = 0)
        {
            var now = Rows(frame);
            if (last == null) { last = frame; lastRows = now; return Step.Added; }
            if (frame.Width != last.Width || frame.Height != last.Height) { frame.Dispose(); return Step.Lost; }
            int d = FindShift(lastRows, now, expected, out bool still, out var moving);
            if (d <= 0) { frame.Dispose(); return still ? Step.Same : Step.Lost; }
            int head = 0; while (head < frame.Height - d && Fixed(now, moving, head)) head++;       // pevná hlavička: na dalším snímku zakrývá obsah
            int cut = Math.Max(done, top + d + head);                    // odtud dál bere řádky z nového snímku (spodek starého bývá zakrytý lištou nebo bublinou)
            Take(cut);
            last.Dispose(); last = frame; lastRows = now; top += d; done = cut; Shift = d;
            return Step.Added;
        }

        bool Fixed(ulong[][] now, bool[] moving, int y)
        {
            for (int k = 0; k < now.Length; k++) if (moving[k] && now[k][y] != lastRows[k][y]) return false;
            return true;
        }

        void Take(int upTo)
        {
            int y = done - top, n = upTo - done;
            if (n > 0) parts.Add(Raster.Copy(last, new Rectangle(0, y, last.Width, n)));
            done = upTo;
        }

        /// <summary>Celá stránka jako jeden obrázek (nový, patří volajícímu).</summary>
        public Bitmap Finish()
        {
            if (last == null) return null;
            Take(top + last.Height);
            var res = new Bitmap(last.Width, done, Raster.Fmt); Raster.SameDpi(res, last);
            int y = 0; foreach (var p in parts) { Raster.Put(res, p, 0, y); y += p.Height; }
            return res;
        }

        public void Dispose() { foreach (var p in parts) p.Dispose(); parts.Clear(); last?.Dispose(); last = null; }

        /// <summary>Otisky řádků po svislých pruzích: [pruh][řádek].</summary>
        static ulong[][] Rows(Bitmap b)
        {
            int w = b.Width, h = b.Height, bands = Math.Max(1, Math.Min(12, w / 8));
            var px = Raster.Read(b, Raster.Bounds(b), out _); var res = new ulong[bands][];
            for (int k = 0; k < bands; k++)
            {
                int x0 = k * w / bands, x1 = (k + 1) * w / bands; var r = res[k] = new ulong[h];
                for (int y = 0; y < h; y++)
                {
                    ulong f = 1469598103934665603UL;
                    for (int i = y * w + x0, e = y * w + x1; i < e; i++) { f ^= px[i]; f *= 1099511628211UL; }
                    r[y] = f;
                }
            }
            return res;
        }

        /// <summary>O kolik řádků se obsah mezi snímky a → b posunul nahoru; 0 = neposunul (still) nebo to nejde s jistotou poznat.
        /// Rozhodují řádky, které jsou v obou snímcích jen jednou (čísla, různá slova): opakující se linky a stejná slova formuláře svádějí
        /// ke špatnému navázání. moving = pruhy, které se opravdu posunuly (bez posuvníku a pevných panelů).</summary>
        static int FindShift(ulong[][] a, ulong[][] b, int expected, out bool still, out bool[] moving)
        {
            int bands = a.Length, h = a[0].Length, seen = 0, fresh = 0;
            var any = new Tally[bands]; var sure = new Tally[bands];
            for (int k = 0; k < bands; k++)
            {
                var pa = a[k]; var pb = b[k]; any[k] = new Tally(h); sure[k] = new Tally(h);
                var at = new Dictionary<ulong, List<int>>(); var times = new Dictionary<ulong, int>();
                for (int y = 0; y < h; y++)                            // jen první z několika stejných řádků pod sebou (svislé tahy písmen, plochy)
                {
                    if (y == 0 || pa[y] != pa[y - 1]) { if (!at.TryGetValue(pa[y], out var l)) at[pa[y]] = l = new List<int>(); l.Add(y); }
                    if (y == 0 || pb[y] != pb[y - 1]) { times.TryGetValue(pb[y], out int c); times[pb[y]] = c + 1; }
                }
                for (int y = 1; y < h; y++)
                {
                    if (pb[y] == pb[y - 1]) continue;                  // prázdné místo a jednobarevná plocha nic neříkají
                    seen++;
                    if (pb[y] == pa[y]) continue;                      // stojí na místě: hlavička, patička, boční panel
                    fresh++;
                    at.TryGetValue(pb[y], out var l); bool once = times[pb[y]] == 1 && (l == null || l.Count == 1);
                    if (l != null) foreach (int q in l) if (q > y && pa[q] != pb[q]) { any[k].Same[q - y]++; if (once) sure[k].Same[q - y]++; }
                    for (int d = 1; y + d < h; d++) if (pa[y + d] != pb[y + d] && pa[y + d] != pb[y]) { any[k].Other[d]++; if (once) sure[k].Other[d]++; }
                }
            }
            still = fresh * 2 <= seen;                                 // většina stojí: konec stránky, jen něco bliká

            // každý pruh má jeden hlas; posuvník, reklama nebo kraj bočního panelu jsou proti všem posunům stejně
            int best = 0, bestLead = 0, bestRows = 0;
            for (int d = 1; d < h; d++)
            {
                Count(sure, d, out int yes, out int no, out int rows);
                bool near = expected > 0 && Math.Abs(d - expected) <= 2 + expected / 20;
                if (rows < MinRows || (near ? yes <= no : yes <= 2 * no)) continue;          // neočekávaný posun musí být jasnější
                if (yes - no > bestLead || yes - no == bestLead && rows > bestRows) { best = d; bestLead = yes - no; bestRows = rows; }
            }
            if (best == 0 && expected > 0 && expected < h - 4)
            {
                // samé stejné řádky (prázdná tabulka) nebo prázdný překryv: platí očekávaný posun, když mu nic neodporuje
                Count(any, expected, out int yes, out int no, out int rows);
                if (rows >= MinRows ? yes > 0 && no == 0 : !still && Agrees(a, b, expected)) best = expected;
            }
            moving = new bool[bands];
            if (best == 0) return 0;
            for (int k = 0; k < bands; k++) moving[k] = any[k].Yes(best);
            if (Array.IndexOf(moving, true) < 0) for (int k = 0; k < bands; k++) moving[k] = true;
            return best;
        }

        /// <summary>Jeden pruh: kolik řádků se pro posun d shoduje a kolik ne.</summary>
        sealed class Tally
        {
            public readonly int[] Same, Other;
            public Tally(int h) { Same = new int[h]; Other = new int[h]; }
            public bool Yes(int d) => Same[d] >= 2 && Same[d] > 2 * Other[d];
            public bool No(int d) => Other[d] >= 2 && Same[d] <= 2 * Other[d];
        }

        static void Count(Tally[] t, int d, out int yes, out int no, out int rows)
        {
            yes = no = rows = 0;
            foreach (var x in t) if (x.Yes(d)) { yes++; rows += x.Same[d]; } else if (x.No(d)) no++;
        }

        static bool Agrees(ulong[][] a, ulong[][] b, int d)
        {
            int h = a[0].Length, ok = 0;
            for (int k = 0; k < a.Length; k++)
            {
                bool all = true;
                for (int y = 0; all && y + d < h; y++) all = b[k][y] == a[k][y + d] || b[k][y] == a[k][y];
                if (all) ok++;
            }
            return ok * 4 >= a.Length * 3;
        }
    }
}
