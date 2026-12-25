// Zmenšený náhled obrázku pro zoom pod 100 % (velké snímky, 4K). Dřív GDI+ při každém překreslení zmenšoval obrázek znovu; tady se
// zmenší jednou a při kreslení se přepočítají jen dlaždice, kterých se úprava dotkla. Zmenšuje se průměrem plochy: jemné čáry a text
// nemizí a bílá zůstane přesně bílá. Paměť náhledu má strop, větší obrázky se kreslí po staru přímo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed unsafe class Preview : IDisposable
    {
        const int Tile = 64, One = 2048;                    // váhy v 11 bitech: 255 · 2048 · 2048 se vejde do 32 bitů
        public const long MaxPixels = 16L << 20;            // nejvýš 64 MB

        /// <summary>Vypínač pro měření a srovnání ve zkoušce.</summary>
        public static bool On = true;

        IntPtr mem; Bitmap bmp; int w, h, tw, th; bool[] valid;
        Doc doc; Size size; float zoom;
        Axis ax, ay;
        /// <summary>Našel se průhledný pixel: náhled se míchá s podkladem, jinak se jen kopíruje.</summary>
        public bool Transparent { get; private set; }
        public int TilesDone { get; private set; }          // pro zkoušku: kolik dlaždic se spočítalo

        /// <summary>Které zdrojové pixely a s jakou vahou tvoří jeden výsledný; váhy dají přesně One.</summary>
        sealed class Axis
        {
            public readonly int[] First, Count, Weight; public readonly int Max;
            public Axis(int n, int src, double step)
            {
                First = new int[n]; Count = new int[n]; Max = (int)Math.Ceiling(step) + 2; Weight = new int[n * Max];
                var part = new double[Max];
                for (int i = 0; i < n; i++)
                {
                    double a = Math.Min(i * step, src - 1e-6), b = Math.Min((i + 1) * step, src);
                    int f = Math.Min(src - 1, (int)Math.Floor(a + 1e-9)), l = Math.Max(f, Math.Min(src - 1, (int)Math.Ceiling(b - 1e-9) - 1)), c = Math.Min(Max, l - f + 1);
                    double sum = 0;
                    for (int k = 0; k < c; k++) sum += part[k] = Math.Max(1e-9, Math.Min(b, f + k + 1) - Math.Max(a, f + k));
                    int left = One, big = 0;
                    for (int k = 0; k < c; k++) { int v = (int)Math.Round(part[k] / sum * One); Weight[i * Max + k] = v; left -= v; if (part[k] > part[big]) big = k; }
                    Weight[i * Max + big] += left;
                    First[i] = f; Count[i] = c;
                }
            }
        }

        public static Size SizeFor(Size image, float zoom) => new Size(Math.Max(1, (int)Math.Ceiling(image.Width * zoom - 0.01f)), Math.Max(1, (int)Math.Ceiling(image.Height * zoom - 0.01f)));

        public static bool Fits(Size image, float zoom) { var s = SizeFor(image, zoom); return On && zoom < 1 && (long)s.Width * s.Height <= MaxPixels; }

        /// <summary>Náhled s hotovými dlaždicemi v oblasti need (souřadnice náhledu). Platí do dalšího volání.</summary>
        public Bitmap Get(Doc d, float z, Rectangle need)
        {
            if (bmp == null || doc != d || size != d.Bmp.Size || zoom != z) Setup(d, z);
            need.Intersect(new Rectangle(0, 0, w, h));
            if (need.Width <= 0 || need.Height <= 0) return bmp;
            var todo = new List<int>();
            for (int ty = need.Top / Tile; ty <= (need.Bottom - 1) / Tile; ty++)
                for (int tx = need.Left / Tile; tx <= (need.Right - 1) / Tile; tx++)
                    if (!valid[ty * tw + tx]) todo.Add(ty * tw + tx);
            if (todo.Count > 0) Compute(todo);
            return bmp;
        }

        void Setup(Doc d, float z)
        {
            var s = SizeFor(d.Bmp.Size, z);
            if (bmp == null || w != s.Width || h != s.Height)
            {
                Free();
                w = s.Width; h = s.Height;
                mem = Marshal.AllocHGlobal(new IntPtr((long)w * h * 4)); GC.AddMemoryPressure((long)w * h * 4);
                bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, mem);
                tw = (w + Tile - 1) / Tile; th = (h + Tile - 1) / Tile;
            }
            valid = new bool[tw * th]; Transparent = false;
            doc = d; size = d.Bmp.Size; zoom = z;
            ax = new Axis(w, size.Width, 1.0 / z); ay = new Axis(h, size.Height, 1.0 / z);
        }

        /// <summary>Změna obrázku: dotčené dlaždice se při příštím kreslení spočítají znovu (Empty = všechny).</summary>
        public void Invalidate(Rectangle r)
        {
            if (valid == null) return;
            if (r.IsEmpty) { Array.Clear(valid, 0, valid.Length); Transparent = false; return; }
            int x0 = Math.Max(0, (int)Math.Floor(r.Left * zoom) - 1) / Tile, y0 = Math.Max(0, (int)Math.Floor(r.Top * zoom) - 1) / Tile;
            int x1 = Math.Min(w - 1, (int)Math.Ceiling(r.Right * zoom) + 1) / Tile, y1 = Math.Min(h - 1, (int)Math.Ceiling(r.Bottom * zoom) + 1) / Tile;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) valid[y * tw + x] = false;
        }

        void Compute(List<int> todo)
        {
            var src = doc.Bmp;
            var data = src.LockBits(new Rectangle(0, 0, src.Width, src.Height), ImageLockMode.ReadOnly, Raster.Fmt);
            try
            {
                byte* scan = (byte*)data.Scan0; int stride = data.Stride; bool clear = false;
                if (todo.Count < 6) foreach (int t in todo) clear |= One_(scan, stride, t);
                else Parallel.ForEach(todo, () => false, (t, _, c) => c | One_(scan, stride, t), c => { if (c) lock (ax) clear = true; });
                Transparent |= clear;
            }
            finally { src.UnlockBits(data); }
            foreach (int t in todo) valid[t] = true;
            TilesDone += todo.Count;
        }

        /// <summary>Jedna dlaždice. Kanály se sčítají po dvou v 64 bitech; vrací true, když je v ní průhledný pixel.</summary>
        bool One_(byte* scan, int stride, int t)
        {
            int x0 = t % tw * Tile, y0 = t / tw * Tile, x1 = Math.Min(w, x0 + Tile), y1 = Math.Min(h, y0 + Tile), n = x1 - x0;
            ulong* rb = stackalloc ulong[Tile]; ulong* ag = stackalloc ulong[Tile];
            bool clear = false;
            fixed (int* xf = ax.First, xc = ax.Count, xw = ax.Weight)
                for (int y = y0; y < y1; y++)
                {
                    for (int i = 0; i < n; i++) rb[i] = ag[i] = 0x0020000000200000UL;             // zaokrouhlení
                    int rows = ay.Count[y], first = ay.First[y];
                    for (int k = 0; k < rows; k++)
                    {
                        ulong wy = (ulong)ay.Weight[y * ay.Max + k];
                        uint* row = (uint*)(scan + (long)(first + k) * stride);
                        for (int i = 0; i < n; i++)
                        {
                            int x = x0 + i, c = xc[x]; uint* s = row + xf[x]; int* wt = xw + x * ax.Max;
                            ulong a = 0, b = 0;
                            for (int j = 0; j < c; j++)
                            {
                                uint p = s[j]; ulong q = (ulong)wt[j];
                                if (p < 0xFF000000u)
                                {   // průhlednost: barvy násobené krytím (formát PArgb)
                                    uint al = p >> 24; clear = true;
                                    p = al << 24 | (((p >> 16) & 255) * al + 127) / 255 << 16 | (((p >> 8) & 255) * al + 127) / 255 << 8 | ((p & 255) * al + 127) / 255;
                                }
                                a += ((ulong)(p & 0xFF0000) << 16 | p & 0xFF) * q;
                                b += ((ulong)(p >> 24) << 32 | (p >> 8) & 0xFF) * q;
                            }
                            rb[i] += a * wy; ag[i] += b * wy;
                        }
                    }
                    uint* o = (uint*)mem + (long)y * w + x0;
                    for (int i = 0; i < n; i++)
                        o[i] = (uint)(ag[i] >> 54) << 24 | (uint)(rb[i] >> 54) << 16 | (uint)(ag[i] >> 22 & 255) << 8 | (uint)(rb[i] >> 22 & 255);
                }
            return clear;
        }

        /// <summary>Pro zkoušku: kolik pixelů hotových dlaždic nesouhlasí s čerstvě spočítaným náhledem (0 = nikde nechybí ohlášení změny).</summary>
        public int StalePixels()
        {
            if (bmp == null) return 0;
            int bad = 0;
            using (var fresh = new Preview())
            {
                fresh.Get(doc, zoom, new Rectangle(0, 0, w, h));
                uint* a = (uint*)mem, b = (uint*)fresh.mem;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (valid[y / Tile * tw + x / Tile] && a[(long)y * w + x] != b[(long)y * w + x]) bad++;
            }
            return bad;
        }

        void Free()
        {
            bmp?.Dispose(); bmp = null; valid = null;
            if (mem != IntPtr.Zero) { Marshal.FreeHGlobal(mem); GC.RemoveMemoryPressure((long)w * h * 4); mem = IntPtr.Zero; }
        }

        /// <summary>Uvolní paměť (zoom 100 % a víc, okno na pozadí).</summary>
        public void Drop() { Free(); doc = null; }

        public void Dispose() { Free(); GC.SuppressFinalize(this); }
        ~Preview() { if (mem != IntPtr.Zero) Marshal.FreeHGlobal(mem); }
    }
}
