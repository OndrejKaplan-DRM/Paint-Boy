// Převod na 256 barev pro GIF: přesná paleta, když barev je málo (snímky obrazovky), jinak median cut.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

namespace PaintBoy.Core
{
    static class Quantize
    {
        public static Bitmap To8bpp(Bitmap src)
        {
            int w = src.Width, h = src.Height;
            var px = Raster.Read(src, Raster.Bounds(src), out _);
            List<Color> palette;
            var exact = new Dictionary<uint, byte>();
            foreach (var p in px)
            {
                uint rgb = p & 0xFFFFFF;
                if (!exact.ContainsKey(rgb)) { if (exact.Count == 256) { exact = null; break; } exact[rgb] = (byte)exact.Count; }
            }
            var index = new byte[px.Length];
            if (exact != null)
            {
                palette = exact.Keys.Select(k => Color.FromArgb((int)(k | 0xFF000000u))).ToList();
                for (int i = 0; i < px.Length; i++) index[i] = exact[px[i] & 0xFFFFFF];
            }
            else
            {
                var hist = new int[32768];
                foreach (var p in px) hist[Bin(p)]++;
                palette = MedianCut(hist, 256);
                var map = new short[32768];
                for (int i = 0; i < map.Length; i++) map[i] = -1;
                for (int i = 0; i < px.Length; i++)
                {
                    int bn = Bin(px[i]);
                    if (map[bn] < 0) map[bn] = (short)Nearest(palette, px[i]);
                    index[i] = (byte)map[bn];
                }
            }
            var dst = new Bitmap(w, h, PixelFormat.Format8bppIndexed);
            Raster.SameDpi(dst, src);
            var pal = dst.Palette;
            for (int i = 0; i < pal.Entries.Length; i++) pal.Entries[i] = i < palette.Count ? palette[i] : Color.Black;
            dst.Palette = pal;
            var bd = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);
            for (int y = 0; y < h; y++) Marshal.Copy(index, y * w, bd.Scan0 + y * bd.Stride, w);
            dst.UnlockBits(bd);
            return dst;
        }

        static int Bin(uint p) => (int)(((p >> 19) & 31) << 10 | ((p >> 11) & 31) << 5 | ((p >> 3) & 31));

        static int Nearest(List<Color> pal, uint p)
        {
            int r = (int)((p >> 16) & 255), g = (int)((p >> 8) & 255), b = (int)(p & 255), best = 0, bd = int.MaxValue;
            for (int i = 0; i < pal.Count; i++)
            {
                int dr = pal[i].R - r, dg = pal[i].G - g, db = pal[i].B - b, d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        sealed class Box { public List<int> Bins; public long Count; }

        static List<Color> MedianCut(int[] hist, int n)
        {
            var all = new List<int>();
            for (int i = 0; i < hist.Length; i++) if (hist[i] > 0) all.Add(i);
            var boxes = new List<Box> { new Box { Bins = all, Count = all.Sum(i => (long)hist[i]) } };
            while (boxes.Count < n)
            {
                Box pick = null; int axis = 0, best = -1;
                foreach (var bx in boxes)
                {
                    if (bx.Bins.Count < 2) continue;
                    for (int a = 0; a < 3; a++)
                    {
                        int lo = 31, hi = 0;
                        foreach (var i in bx.Bins) { int v = (i >> (10 - 5 * a)) & 31; if (v < lo) lo = v; if (v > hi) hi = v; }
                        int score = (hi - lo) * (int)Math.Min(int.MaxValue / 64, Math.Sqrt(bx.Count) + 1);
                        if (score > best) { best = score; pick = bx; axis = a; }
                    }
                }
                if (pick == null || best <= 0) break;
                int sh = 10 - 5 * axis;
                pick.Bins.Sort((x, y) => ((x >> sh) & 31).CompareTo((y >> sh) & 31));
                long half = pick.Count / 2, acc = 0; int cut = 0;
                for (; cut < pick.Bins.Count - 1; cut++) { acc += hist[pick.Bins[cut]]; if (acc >= half) break; }
                var a1 = pick.Bins.GetRange(0, cut + 1);
                var a2 = pick.Bins.GetRange(cut + 1, pick.Bins.Count - cut - 1);
                if (a2.Count == 0) break;
                boxes.Remove(pick);
                boxes.Add(new Box { Bins = a1, Count = a1.Sum(i => (long)hist[i]) });
                boxes.Add(new Box { Bins = a2, Count = a2.Sum(i => (long)hist[i]) });
            }
            return boxes.Select(bx =>
            {
                double r = 0, g = 0, b = 0, c = 0;
                foreach (var i in bx.Bins)
                {
                    double k = hist[i];
                    r += (((i >> 10) & 31) * 8 + 4) * k; g += (((i >> 5) & 31) * 8 + 4) * k; b += ((i & 31) * 8 + 4) * k; c += k;
                }
                c = Math.Max(1, c);
                return Color.FromArgb(255, (int)(r / c), (int)(g / c), (int)(b / c));
            }).ToList();
        }
    }
}
