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

        /// <summary>O kolik řádků se obsah mezi snímky a → b posunul nahoru; 0 = neposunul (still) nebo to nejde poznat.
        /// moving = pruhy, které se opravdu posunuly (bez posuvníku a pevných panelů).</summary>
        static int FindShift(ulong[][] a, ulong[][] b, int expected, out bool still, out bool[] moving)
        {
            int bands = a.Length, h = a[0].Length, seen = 0, fresh = 0;
            var good = new int[bands][]; var bad = new int[bands][]; var agree = new int[h]; var rows = new int[h];
            for (int k = 0; k < bands; k++)
            {
                var pa = a[k]; var pb = b[k]; var g = good[k] = new int[h]; var m = bad[k] = new int[h];
                var at = new Dictionary<ulong, List<int>>();
                for (int y = 0; y < h; y++) { if (!at.TryGetValue(pa[y], out var l)) at[pa[y]] = l = new List<int>(); l.Add(y); }
                for (int y = 1; y < h; y++)
                {
                    if (pb[y] == pb[y - 1]) continue;                  // prázdné místo a jednobarevná plocha nic neříkají
                    seen++;
                    if (pb[y] == pa[y]) continue;                      // stojí na místě: hlavička, patička, boční panel
                    fresh++;
                    if (at.TryGetValue(pb[y], out var l)) foreach (int q in l) if (q > y && pa[q] != pb[q]) g[q - y]++;
                    for (int d = 1; y + d < h; d++) if (pa[y + d] != pb[y + d]) m[d]++;         // nejdřív všechny porovnané, shody se odečtou níž
                }
                // každý pruh má jeden hlas: pro posun, když se shoduje, proti, když ne; posuvník, reklama nebo kraj bočního panelu jsou proti všem stejně
                for (int d = 1; d < h; d++) { m[d] -= g[d]; if (Votes(k, d)) { agree[d]++; rows[d] += g[d]; } else if (m[d] > 0) agree[d]--; }
            }
            bool Votes(int k, int d) => good[k][d] >= 3 && good[k][d] > 2 * bad[k][d];
            moving = new bool[bands];
            still = fresh * 2 <= seen;                                 // většina stojí: konec stránky, jen něco bliká
            int best = 0;
            for (int d = 1; d < h; d++) if (rows[d] >= MinRows && agree[d] > 0 && (best == 0 || agree[d] > agree[best] || agree[d] == agree[best] && rows[d] > rows[best])) best = d;
            // opakující se obsah (prázdná tabulka): z rovnocenných posunů platí ten očekávaný
            if (best > 0 && expected > 0 && expected < h && rows[expected] >= MinRows && agree[expected] >= agree[best]) best = expected;
            // překryv je celý prázdný: platí očekávaný posun, když mu nic neodporuje
            if (best == 0 && !still && expected > 0 && expected < h - 4 && Agrees(a, b, expected)) best = expected;
            if (best == 0) return 0;
            for (int k = 0; k < bands; k++) moving[k] = Votes(k, best);
            if (Array.IndexOf(moving, true) < 0) for (int k = 0; k < bands; k++) moving[k] = true;
            return best;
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
