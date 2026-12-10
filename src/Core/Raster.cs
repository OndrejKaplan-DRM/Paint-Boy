// Operace nad pixely (32 bpp ARGB): kopie oblastí, výplň, pixelace, rozmazání, ořez okrajů, otočení, změna velikosti.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace PaintBoy.Core
{
    static unsafe class Raster
    {
        public const PixelFormat Fmt = PixelFormat.Format32bppArgb;

        public static Bitmap New(int w, int h, Color bg, float dpi = 96)
        {
            var b = new Bitmap(Math.Max(1, w), Math.Max(1, h), Fmt);
            b.SetResolution(dpi, dpi);
            Fill(b, new Rectangle(0, 0, b.Width, b.Height), bg);
            return b;
        }

        public static Rectangle Bounds(Bitmap b) => new Rectangle(0, 0, b.Width, b.Height);

        /// <summary>DPI obrazu; nový obraz v Mono má 0, ve Windows DPI obrazovky.</summary>
        public static float Dpi(Bitmap b) => b.HorizontalResolution >= 1 && b.HorizontalResolution < 100000 ? b.HorizontalResolution : 96f;
        public static void SameDpi(Bitmap dst, Bitmap src) => dst.SetResolution(Dpi(src), src.VerticalResolution >= 1 && src.VerticalResolution < 100000 ? src.VerticalResolution : Dpi(src));

        // Zamyká se vždy celý obraz a posun se počítá ručně: libgdiplus (Mono) zapisuje zámek podoblasti
        // na špatné místo (ověřeno 2026-12-09, 300 z 300 pixelů), GDI+ ve Windows má u stejného formátu přímý ukazatel.
        static BitmapData Lock(Bitmap b, ImageLockMode m) => b.LockBits(Bounds(b), m, Fmt);
        static byte* At(BitmapData d, int x, int y) => (byte*)d.Scan0 + (long)y * d.Stride + x * 4L;

        /// <summary>Přesná kopie oblasti (vždy nový samostatný obraz).</summary>
        public static Bitmap Copy(Bitmap src, Rectangle r)
        {
            r.Intersect(Bounds(src));
            var dst = new Bitmap(Math.Max(1, r.Width), Math.Max(1, r.Height), Fmt);
            SameDpi(dst, src);
            if (r.Width <= 0 || r.Height <= 0) return dst;
            var sd = Lock(src, ImageLockMode.ReadOnly);
            var dd = Lock(dst, ImageLockMode.ReadWrite);
            try
            {
                long row = r.Width * 4L;
                for (int y = 0; y < r.Height; y++) Buffer.MemoryCopy(At(sd, r.X, r.Y + y), At(dd, 0, y), row, row);
            }
            finally { src.UnlockBits(sd); dst.UnlockBits(dd); }
            return dst;
        }

        /// <summary>Vloží obraz na pozici bez míchání (přepíše pixely včetně průhlednosti).</summary>
        public static void Put(Bitmap dst, Bitmap piece, int x, int y)
        {
            var r = Rectangle.Intersect(new Rectangle(x, y, piece.Width, piece.Height), Bounds(dst));
            if (r.Width <= 0 || r.Height <= 0) return;
            var dd = Lock(dst, ImageLockMode.ReadWrite);
            var sd = Lock(piece, ImageLockMode.ReadOnly);
            try
            {
                long row = r.Width * 4L;
                for (int yy = 0; yy < r.Height; yy++) Buffer.MemoryCopy(At(sd, r.X - x, r.Y - y + yy), At(dd, r.X, r.Y + yy), row, row);
            }
            finally { dst.UnlockBits(dd); piece.UnlockBits(sd); }
        }

        public static void Fill(Bitmap b, Rectangle r, Color c)
        {
            r.Intersect(Bounds(b));
            if (r.Width <= 0 || r.Height <= 0) return;
            uint v = (uint)c.ToArgb();
            var d = Lock(b, ImageLockMode.ReadWrite);
            try
            {
                for (int y = 0; y < r.Height; y++)
                {
                    uint* p = (uint*)At(d, r.X, r.Y + y);
                    for (int x = 0; x < r.Width; x++) p[x] = v;
                }
            }
            finally { b.UnlockBits(d); }
        }

        public static uint[] Read(Bitmap b, Rectangle r, out int stride)
        {
            r.Intersect(Bounds(b));
            stride = Math.Max(0, r.Width);
            var a = new uint[Math.Max(0, r.Width * r.Height)];
            if (a.Length == 0) return a;
            var d = Lock(b, ImageLockMode.ReadOnly);
            try
            {
                fixed (uint* dst = a)
                    for (int y = 0; y < r.Height; y++) Buffer.MemoryCopy(At(d, r.X, r.Y + y), dst + (long)y * r.Width, r.Width * 4L, r.Width * 4L);
            }
            finally { b.UnlockBits(d); }
            return a;
        }

        public static void Write(Bitmap b, Rectangle r, uint[] a)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            var d = Lock(b, ImageLockMode.ReadWrite);
            try
            {
                fixed (uint* src = a)
                    for (int y = 0; y < r.Height; y++) Buffer.MemoryCopy(src + (long)y * r.Width, At(d, r.X, r.Y + y), r.Width * 4L, r.Width * 4L);
            }
            finally { b.UnlockBits(d); }
        }

        public static Color Pixel(Bitmap b, int x, int y)
        {
            if (x < 0 || y < 0 || x >= b.Width || y >= b.Height) return Color.Empty;
            return Color.FromArgb((int)Read(b, new Rectangle(x, y, 1, 1), out _)[0]);
        }

        public static bool Near(uint a, uint b, int tol)
        {
            if (a == b) return true;
            int d0 = Math.Abs((int)(a & 255) - (int)(b & 255));
            int d1 = Math.Abs((int)((a >> 8) & 255) - (int)((b >> 8) & 255));
            int d2 = Math.Abs((int)((a >> 16) & 255) - (int)((b >> 16) & 255));
            int d3 = Math.Abs((int)(a >> 24) - (int)(b >> 24));
            return Math.Max(Math.Max(d0, d1), Math.Max(d2, d3)) <= tol;
        }

        /// <summary>Maska plochy pro výplň (bez zápisu do obrazu); bbox = co se změní.</summary>
        public static byte[] FloodMask(Bitmap b, Point start, int tolPercent, out Rectangle bbox)
        {
            bbox = Rectangle.Empty;
            int w = b.Width, h = b.Height;
            if (start.X < 0 || start.Y < 0 || start.X >= w || start.Y >= h) return null;
            uint[] px = Read(b, Bounds(b), out _);
            int tol = (int)Math.Round(Math.Max(0, Math.Min(100, tolPercent)) * 2.55);
            uint seed = px[start.Y * w + start.X];
            var mask = new byte[w * h];
            int minX = w, minY = h, maxX = -1, maxY = -1;
            var stack = new Stack<int>();
            stack.Push(start.Y * w + start.X);
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                if (mask[i] != 0) continue;
                int y = i / w, x = i % w;
                int l = x, rr = x;
                while (l > 0 && mask[y * w + l - 1] == 0 && Near(px[y * w + l - 1], seed, tol)) l--;
                while (rr < w - 1 && mask[y * w + rr + 1] == 0 && Near(px[y * w + rr + 1], seed, tol)) rr++;
                if (!Near(px[i], seed, tol)) continue;
                for (int xx = l; xx <= rr; xx++) mask[y * w + xx] = 1;
                if (l < minX) minX = l; if (rr > maxX) maxX = rr; if (y < minY) minY = y; if (y > maxY) maxY = y;
                for (int dy = -1; dy <= 1; dy += 2)
                {
                    int ny = y + dy;
                    if (ny < 0 || ny >= h) continue;
                    bool run = false;
                    for (int xx = l; xx <= rr; xx++)
                    {
                        int j = ny * w + xx;
                        bool ok = mask[j] == 0 && Near(px[j], seed, tol);
                        if (ok && !run) { stack.Push(j); run = true; }
                        else if (!ok) run = false;
                    }
                }
            }
            if (maxX < 0) return null;
            bbox = Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
            return mask;
        }

        /// <summary>Maska všech pixelů podobných barvě (výplň „všude“, mazání konkrétní barvy); bbox = co se změní.</summary>
        public static byte[] ColorMask(Bitmap b, Color c, int tolPercent, out Rectangle bbox)
        {
            bbox = Rectangle.Empty;
            int w = b.Width, h = b.Height;
            uint[] px = Read(b, Bounds(b), out _);
            int tol = (int)Math.Round(Math.Max(0, Math.Min(100, tolPercent)) * 2.55);
            uint seed = (uint)c.ToArgb();
            var mask = new byte[w * h];
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (Near(px[y * w + x], seed, tol))
                    {
                        mask[y * w + x] = 1;
                        if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
            if (maxX < 0) return null;
            bbox = Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
            return mask;
        }

        /// <summary>Maska mnohoúhelníku (laso) o velikosti size; body jsou vůči levému hornímu rohu masky.</summary>
        public static byte[] PolygonMask(Size size, PointF[] pts)
        {
            var mask = new byte[Math.Max(0, size.Width * size.Height)];
            if (pts == null || pts.Length < 3 || mask.Length == 0) return mask;
            using (var bmp = new Bitmap(size.Width, size.Height, Fmt))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                    g.FillPolygon(Brushes.White, pts, System.Drawing.Drawing2D.FillMode.Winding);
                }
                var a = Read(bmp, Bounds(bmp), out _);
                for (int i = 0; i < a.Length; i++) mask[i] = (byte)(a[i] >> 24 > 127 ? 1 : 0);
            }
            return mask;
        }

        /// <summary>Vyplní barvou jen pixely masky (masku má oblast r, řádek = r.Width).</summary>
        public static void FillMask(Bitmap b, Rectangle r, byte[] mask, Color c)
        {
            var clip = Rectangle.Intersect(r, Bounds(b));
            if (clip.Width <= 0 || clip.Height <= 0) return;
            uint v = (uint)c.ToArgb();
            var a = Read(b, clip, out int s);
            for (int y = 0; y < clip.Height; y++)
                for (int x = 0; x < clip.Width; x++)
                    if (mask[(clip.Y - r.Y + y) * r.Width + clip.X - r.X + x] != 0) a[y * s + x] = v;
            Write(b, clip, a);
        }

        /// <summary>Pixely mimo masku zprůhlední (obsah lasa).</summary>
        public static void ClearOutside(Bitmap b, byte[] mask)
        {
            var r = Bounds(b);
            var a = Read(b, r, out _);
            for (int i = 0; i < a.Length; i++) if (mask[i] == 0) a[i] = 0;
            Write(b, r, a);
        }

        /// <summary>Nejčastější barva těsně vně masky (díra po lase se vyplní barvou okolí).</summary>
        public static Color MaskBorderColor(Bitmap b, Rectangle r, byte[] mask)
        {
            var ring = Rectangle.Inflate(r, 1, 1);
            ring.Intersect(Bounds(b));
            if (ring.Width <= 0 || ring.Height <= 0) return Color.White;
            var a = Read(b, ring, out int s);
            bool In(int x, int y) => x >= r.X && y >= r.Y && x < r.Right && y < r.Bottom && mask[(y - r.Y) * r.Width + x - r.X] != 0;
            var count = new Dictionary<uint, int>();
            for (int y = ring.Y; y < ring.Bottom; y++)
                for (int x = ring.X; x < ring.Right; x++)
                    if (!In(x, y) && (In(x - 1, y) || In(x + 1, y) || In(x, y - 1) || In(x, y + 1)))
                    {
                        uint p = a[(y - ring.Y) * s + x - ring.X];
                        count.TryGetValue(p, out int n); count[p] = n + 1;
                    }
            if (count.Count == 0) return BorderColor(b, r);
            uint best = 0; int bn = -1;
            foreach (var kv in count) if (kv.Value > bn) { bn = kv.Value; best = kv.Key; }
            return Color.FromArgb((int)best);
        }

        /// <summary>Guma jen na jednu barvu: v tahu čtvercovou špičkou nahradí pixely podobné barvě from barvou to.</summary>
        public static void ReplaceInStroke(Bitmap b, PointF p0, PointF p1, float width, Color from, Color to, int tolPercent, out Rectangle changed)
        {
            float hw = Math.Max(0.5f, width / 2);
            var r = Rectangle.FromLTRB((int)Math.Floor(Math.Min(p0.X, p1.X) - hw), (int)Math.Floor(Math.Min(p0.Y, p1.Y) - hw),
                                       (int)Math.Ceiling(Math.Max(p0.X, p1.X) + hw) + 1, (int)Math.Ceiling(Math.Max(p0.Y, p1.Y) + hw) + 1);
            r.Intersect(Bounds(b));
            changed = r;
            if (r.Width <= 0 || r.Height <= 0) return;
            var a = Read(b, r, out int s);
            var hit = new bool[a.Length];
            float len = (float)Math.Sqrt((p1.X - p0.X) * (p1.X - p0.X) + (p1.Y - p0.Y) * (p1.Y - p0.Y));
            int n = Math.Max(1, (int)Math.Ceiling(len));
            for (int i = 0; i <= n; i++)
            {
                float cx = p0.X + (p1.X - p0.X) * i / n, cy = p0.Y + (p1.Y - p0.Y) * i / n;
                int x0 = Math.Max(r.X, (int)Math.Floor(cx - hw)), x1 = Math.Min(r.Right, (int)Math.Floor(cx - hw) + (int)Math.Max(1, Math.Round(width)));
                int y0 = Math.Max(r.Y, (int)Math.Floor(cy - hw)), y1 = Math.Min(r.Bottom, (int)Math.Floor(cy - hw) + (int)Math.Max(1, Math.Round(width)));
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) hit[(y - r.Y) * s + x - r.X] = true;
            }
            uint f = (uint)from.ToArgb(), t = (uint)to.ToArgb();
            int tol = (int)Math.Round(Math.Max(0, Math.Min(100, tolPercent)) * 2.55);
            for (int i = 0; i < a.Length; i++) if (hit[i] && Near(a[i], f, tol)) a[i] = t;
            Write(b, r, a);
        }

        public static void ApplyMask(Bitmap b, byte[] mask, Rectangle r, Color c)
        {
            uint v = (uint)c.ToArgb();
            int w = b.Width;
            var a = Read(b, r, out int s);
            for (int y = 0; y < r.Height; y++)
                for (int x = 0; x < r.Width; x++)
                    if (mask[(r.Y + y) * w + r.X + x] != 0) a[y * s + x] = v;
            Write(b, r, a);
        }

        public static void Pixelate(Bitmap b, Rectangle r, int block)
        {
            r.Intersect(Bounds(b));
            if (r.Width <= 0 || r.Height <= 0) return;
            block = Math.Max(2, block);
            var a = Read(b, r, out int s);
            for (int by = 0; by < r.Height; by += block)
                for (int bx = 0; bx < r.Width; bx += block)
                {
                    int ex = Math.Min(r.Width, bx + block), ey = Math.Min(r.Height, by + block);
                    long sa = 0, sr = 0, sg = 0, sb = 0, n = 0;
                    for (int y = by; y < ey; y++)
                        for (int x = bx; x < ex; x++)
                        {
                            uint p = a[y * s + x];
                            sa += p >> 24; sr += (p >> 16) & 255; sg += (p >> 8) & 255; sb += p & 255; n++;
                        }
                    uint v = (uint)(sa / n) << 24 | (uint)(sr / n) << 16 | (uint)(sg / n) << 8 | (uint)(sb / n);
                    for (int y = by; y < ey; y++)
                        for (int x = bx; x < ex; x++) a[y * s + x] = v;
                }
            Write(b, r, a);
        }

        /// <summary>Rozmazání oblasti: trojí krabicový filtr (blízko Gaussovu), okraje uvnitř oblasti.</summary>
        public static void Blur(Bitmap b, Rectangle r, int radius)
        {
            r.Intersect(Bounds(b));
            if (r.Width <= 0 || r.Height <= 0 || radius < 1) return;
            var a = Read(b, r, out int s);
            var tmp = new uint[a.Length];
            for (int pass = 0; pass < 3; pass++)
            {
                BoxLine(a, tmp, r.Width, r.Height, radius, true);
                BoxLine(tmp, a, r.Width, r.Height, radius, false);
            }
            Write(b, r, a);
        }

        static void BoxLine(uint[] src, uint[] dst, int w, int h, int rad, bool horizontal)
        {
            int lines = horizontal ? h : w, len = horizontal ? w : h;
            for (int l = 0; l < lines; l++)
            {
                long sa = 0, sr = 0, sg = 0, sb = 0;
                int Idx(int k) { k = k < 0 ? 0 : k >= len ? len - 1 : k; return horizontal ? l * w + k : k * w + l; }
                for (int k = -rad; k <= rad; k++)
                {
                    uint p = src[Idx(k)];
                    sa += p >> 24; sr += (p >> 16) & 255; sg += (p >> 8) & 255; sb += p & 255;
                }
                int n = rad * 2 + 1;
                for (int k = 0; k < len; k++)
                {
                    dst[Idx(k)] = (uint)(sa / n) << 24 | (uint)(sr / n) << 16 | (uint)(sg / n) << 8 | (uint)(sb / n);
                    uint o = src[Idx(k - rad)], p = src[Idx(k + rad + 1)];
                    sa += (p >> 24) - (long)(o >> 24); sr += ((p >> 16) & 255) - (long)((o >> 16) & 255);
                    sg += ((p >> 8) & 255) - (long)((o >> 8) & 255); sb += (p & 255) - (long)(o & 255);
                }
            }
        }

        /// <summary>Nejčastější barva na obvodu oblasti (těsně vně, kde to jde) – „zakrýt okolní barvou“.</summary>
        public static Color BorderColor(Bitmap b, Rectangle r)
        {
            var ring = Rectangle.Inflate(r, 1, 1);
            ring.Intersect(Bounds(b));
            if (ring.Width <= 0 || ring.Height <= 0) return Color.White;
            var a = Read(b, ring, out int s);
            var count = new Dictionary<uint, int>();
            void Add(int x, int y) { uint p = a[y * s + x]; count.TryGetValue(p, out int n); count[p] = n + 1; }
            for (int x = 0; x < ring.Width; x++) { Add(x, 0); Add(x, ring.Height - 1); }
            for (int y = 1; y < ring.Height - 1; y++) { Add(0, y); Add(ring.Width - 1, y); }
            uint best = 0; int bn = -1;
            foreach (var kv in count) if (kv.Value > bn) { bn = kv.Value; best = kv.Key; }
            return Color.FromArgb((int)best);
        }

        /// <summary>Obsah bez jednobarevného okraje (barva podle rohů). Prázdný = celý obraz má jednu barvu.</summary>
        public static Rectangle ContentBounds(Bitmap b, int tolPercent)
        {
            int w = b.Width, h = b.Height, tol = (int)(tolPercent * 2.55);
            var a = Read(b, Bounds(b), out _);
            var corners = new[] { a[0], a[w - 1], a[(h - 1) * w], a[h * w - 1] };
            uint bg = corners[0]; int best = 0;
            foreach (var c in corners)
            {
                int n = 0; foreach (var d in corners) if (Near(c, d, tol)) n++;
                if (n > best) { best = n; bg = c; }
            }
            bool RowEmpty(int y) { for (int x = 0; x < w; x++) if (!Near(a[y * w + x], bg, tol)) return false; return true; }
            bool ColEmpty(int x, int y0, int y1) { for (int y = y0; y <= y1; y++) if (!Near(a[y * w + x], bg, tol)) return false; return true; }
            int top = 0; while (top < h && RowEmpty(top)) top++;
            if (top == h) return Rectangle.Empty;
            int bottom = h - 1; while (bottom > top && RowEmpty(bottom)) bottom--;
            int left = 0; while (left < w && ColEmpty(left, top, bottom)) left++;
            int right = w - 1; while (right > left && ColEmpty(right, top, bottom)) right--;
            return Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
        }

        public static Bitmap Resize(Bitmap src, int w, int h, bool smooth)
        {
            var dst = new Bitmap(Math.Max(1, w), Math.Max(1, h), Fmt);
            SameDpi(dst, src);
            using (var g = Graphics.FromImage(dst))
            using (var ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = smooth ? InterpolationMode.HighQualityBicubic : InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = smooth ? PixelOffsetMode.HighQuality : PixelOffsetMode.Half;
                g.DrawImage(src, new Rectangle(0, 0, dst.Width, dst.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
            }
            return dst;
        }

        /// <summary>Nové plátno w×h; původní obraz leží na (ox, oy), zbytek má barvu bg.</summary>
        public static Bitmap Canvas(Bitmap src, int w, int h, int ox, int oy, Color bg)
        {
            var dst = New(w, h, bg, Dpi(src));
            Put(dst, src, ox, oy);
            return dst;
        }

        public static Bitmap Rotate(Bitmap src, double deg, bool expand, Color bg)
        {
            double n = ((deg % 360) + 360) % 360;
            if (Math.Abs(n % 90) < 1e-9)
            {
                var c = Copy(src, Bounds(src));
                c.RotateFlip(n == 90 ? RotateFlipType.Rotate90FlipNone : n == 180 ? RotateFlipType.Rotate180FlipNone :
                             n == 270 ? RotateFlipType.Rotate270FlipNone : RotateFlipType.RotateNoneFlipNone);
                return c;
            }
            double rad = deg * Math.PI / 180, cos = Math.Abs(Math.Cos(rad)), sin = Math.Abs(Math.Sin(rad));
            int w = src.Width, h = src.Height;
            int nw = expand ? (int)Math.Ceiling(w * cos + h * sin - 1e-6) : w;
            int nh = expand ? (int)Math.Ceiling(w * sin + h * cos - 1e-6) : h;
            var dst = New(nw, nh, bg, Dpi(src));
            using (var g = Graphics.FromImage(dst))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(nw / 2f, nh / 2f);
                g.RotateTransform((float)deg);
                g.DrawImage(src, new RectangleF(-w / 2f, -h / 2f, w, h), new RectangleF(0, 0, w, h), GraphicsUnit.Pixel);
            }
            return dst;
        }

        /// <summary>Počet různých barev (RGB; průhlednost se nepočítá zvlášť) a zda je někde průhledný pixel.
        /// Bitová mapa 2^24 bitů (2 MB), obraz se nekopíruje, takže zvládne i velké snímky.</summary>
        public static int CountColors(Bitmap b, out bool alpha)
        {
            alpha = false;
            if (b.Width == 0 || b.Height == 0) return 0;
            var seen = new ulong[1 << 18]; int n = 0;
            var d = Lock(b, ImageLockMode.ReadOnly);
            try
            {
                for (int y = 0; y < b.Height; y++)
                {
                    uint* p = (uint*)At(d, 0, y);
                    for (int x = 0; x < b.Width; x++)
                    {
                        uint c = p[x];
                        if (c < 0xFF000000u) alpha = true;
                        uint k = c & 0xFFFFFFu; ulong bit = 1UL << (int)(k & 63);
                        if ((seen[k >> 6] & bit) == 0) { seen[k >> 6] |= bit; n++; }
                    }
                }
            }
            finally { b.UnlockBits(d); }
            return n;
        }

        public static bool IsOpaque(Bitmap b)
        {
            var a = Read(b, Bounds(b), out _);
            foreach (var p in a) if (p >> 24 != 255) return false;
            return true;
        }

        /// <summary>Kopie bez průhlednosti (podklad bg) ve 24 bitech: JPG, BMP, schránka pro Office.</summary>
        public static Bitmap To24(Bitmap b, Color bg)
        {
            var d = new Bitmap(b.Width, b.Height, PixelFormat.Format24bppRgb);
            SameDpi(d, b);
            using (var g = Graphics.FromImage(d))
            {
                g.Clear(bg);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel);
            }
            return d;
        }

        /// <summary>Otisk pixelů (FNV-1a 64) pro testy: stejný obraz = stejné číslo.</summary>
        public static ulong Hash(Bitmap b)
        {
            var a = Read(b, Bounds(b), out _);
            ulong hsh = 1469598103934665603UL;
            foreach (var p in a) { hsh ^= p; hsh *= 1099511628211UL; }
            hsh ^= (ulong)b.Width << 32 | (uint)b.Height;
            return hsh;
        }

        public static int CountDiff(Bitmap a, Bitmap b)
        {
            if (a.Width != b.Width || a.Height != b.Height) return int.MaxValue;
            var x = Read(a, Bounds(a), out _); var y = Read(b, Bounds(b), out _);
            int n = 0; for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) n++;
            return n;
        }

        /// <summary>Zvýrazňovač: výsledek = původní × barva podle masky (násobení, text pod ním zůstane čitelný).</summary>
        public static void MultiplyMask(Bitmap dst, Rectangle r, Bitmap before, Point beforeOrigin, Bitmap mask, Color c)
        {
            r.Intersect(Bounds(dst));
            if (r.Width <= 0 || r.Height <= 0) return;
            var src = Read(before, new Rectangle(r.X - beforeOrigin.X, r.Y - beforeOrigin.Y, r.Width, r.Height), out int s1);
            var m = Read(mask, r, out int s2);
            int cr = c.R, cg = c.G, cb = c.B;
            for (int i = 0; i < src.Length; i++)
            {
                int cov = (int)(m[i] >> 24);
                if (cov == 0) continue;
                uint p = src[i];
                int pr = (int)((p >> 16) & 255), pg = (int)((p >> 8) & 255), pb = (int)(p & 255);
                int mr = 255 * 255 - cov * (255 - cr), mg = 255 * 255 - cov * (255 - cg), mb = 255 * 255 - cov * (255 - cb);
                pr = pr * mr / 65025; pg = pg * mg / 65025; pb = pb * mb / 65025;
                src[i] = (p & 0xFF000000u) | (uint)pr << 16 | (uint)pg << 8 | (uint)pb;
            }
            Write(dst, r, src);
        }
    }
}
