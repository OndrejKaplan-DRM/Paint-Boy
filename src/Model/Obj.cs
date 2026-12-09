// Základ upravitelných objektů (šipka, tvar, text, bublina…): kreslení do obrazu, táhla, stín, písma.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using PaintBoy.Core;

namespace PaintBoy.Model
{
    struct Handle
    {
        public PointF P; public int Id; public Cursor Cursor;
        public Handle(int id, PointF p, Cursor c) { Id = id; P = p; Cursor = c; }
    }

    abstract class Obj : IReopenable
    {
        public Color C1 = Color.Red, C2 = Color.White;
        public float Width = 3;
        public bool Shadow;
        public static float HitTol = 5;          // tolerance zásahu v pixelech obrazu (plátno ji nastaví podle zoomu)

        public abstract string Kind { get; }
        public virtual string Label => Kind;
        public abstract string Icon { get; }
        /// <summary>Geometrie objektu bez tloušťky čar a stínu.</summary>
        public abstract RectangleF Extent();
        public abstract IList<Handle> Handles();
        public abstract void Drag(int id, PointF p, Keys mods);
        public abstract void Move(float dx, float dy);
        /// <summary>Kreslí objekt v souřadnicích obrazu; silhouette = vše černě (podklad stínu).</summary>
        protected abstract void Render(Graphics g, bool silhouette);

        /// <summary>Rámeček kolem živého objektu na plátně (prázdný = jen táhla).</summary>
        public virtual RectangleF Frame() => Extent();
        /// <summary>Vodicí čáry k táhlům (řídicí body křivky); null = žádné.</summary>
        public virtual IList<(PointF, PointF)> Guides() => null;

        public virtual bool Hit(PointF p) => RectangleF.Inflate(Extent(), Width / 2 + HitTol, Width / 2 + HitTol).Contains(p);
        public virtual bool IsEmpty => false;

        const int ShadowOff = 3, ShadowBlur = 3;

        public virtual Rectangle Bounds()
        {
            var e = WithShadow(RectangleF.Inflate(Extent(), Width / 2 + 3, Width / 2 + 3));
            return Rectangle.FromLTRB((int)Math.Floor(e.Left), (int)Math.Floor(e.Top), (int)Math.Ceiling(e.Right) + 1, (int)Math.Ceiling(e.Bottom) + 1);
        }

        /// <summary>Stín se rozmaže trojím krabicovým filtrem (dosah 3 × poloměr) a posune o ShadowOff.</summary>
        protected RectangleF WithShadow(RectangleF e)
        {
            if (!Shadow) return e;
            var s = RectangleF.Inflate(e, ShadowBlur * 3 + 1, ShadowBlur * 3 + 1);
            s.Offset(ShadowOff, ShadowOff);
            return RectangleF.Union(e, s);
        }

        /// <summary>Nakreslí objekt do obrazu (pod ním už musí být původní pixely).</summary>
        public virtual void Paint(Bitmap target)
        {
            if (Shadow) PaintShadow(target);
            using (var g = Graphics.FromImage(target)) { Setup(g); Render(g, false); }
        }

        public static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.CompositingQuality = CompositingQuality.HighQuality;
        }

        void PaintShadow(Bitmap target)
        {
            var e = RectangleF.Inflate(Extent(), Width / 2 + ShadowBlur * 2 + 2, Width / 2 + ShadowBlur * 2 + 2);
            var r = Rectangle.FromLTRB((int)Math.Floor(e.Left), (int)Math.Floor(e.Top), (int)Math.Ceiling(e.Right), (int)Math.Ceiling(e.Bottom));
            if (r.Width <= 0 || r.Height <= 0 || r.Width > 8000 || r.Height > 8000) return;
            using (var tmp = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(tmp))
                {
                    Setup(g);
                    g.TranslateTransform(-r.X, -r.Y);
                    Render(g, true);
                }
                Raster.Blur(tmp, new Rectangle(0, 0, r.Width, r.Height), ShadowBlur);
                using (var g = Graphics.FromImage(target))
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(new ColorMatrix { Matrix33 = 0.38f });
                    g.DrawImage(tmp, new Rectangle(r.X + ShadowOff, r.Y + ShadowOff, r.Width, r.Height), 0, 0, r.Width, r.Height, GraphicsUnit.Pixel, ia);
                }
            }
        }

        public virtual Obj Clone() => (Obj)MemberwiseClone();

        // ---- pomocníci pro potomky ----
        protected static Pen MakePen(Color c, float w, int dash = 0, bool round = true)
        {
            var p = new Pen(c, Math.Max(0.5f, w));
            if (round) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; }
            else p.LineJoin = LineJoin.Miter;
            if (dash == 1) { p.DashStyle = DashStyle.Dash; p.DashCap = DashCap.Round; }
            else if (dash == 2) { p.DashPattern = new[] { 0.1f, 2f }; p.DashCap = DashCap.Round; }
            return p;
        }

        protected static RectangleF Norm(PointF a, PointF b) =>
            RectangleF.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

        protected static float Dist(PointF a, PointF b) { float dx = a.X - b.X, dy = a.Y - b.Y; return (float)Math.Sqrt(dx * dx + dy * dy); }

        protected static float DistToSegment(PointF p, PointF a, PointF b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, l2 = dx * dx + dy * dy;
            if (l2 < 1e-6f) return Dist(p, a);
            float t = Math.Max(0, Math.Min(1, ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / l2));
            return Dist(p, new PointF(a.X + t * dx, a.Y + t * dy));
        }

        /// <summary>Se Shiftem přichytí směr k násobkům 15°.</summary>
        public static PointF Snap(PointF from, PointF to, Keys mods)
        {
            if ((mods & Keys.Shift) == 0) return to;
            double ang = Math.Atan2(to.Y - from.Y, to.X - from.X), len = Dist(from, to);
            double step = Math.PI / 12;
            ang = Math.Round(ang / step) * step;
            return new PointF(from.X + (float)(Math.Cos(ang) * len), from.Y + (float)(Math.Sin(ang) * len));
        }

        protected static IList<Handle> BoxHandles(RectangleF r)
        {
            float l = r.Left, t = r.Top, rr = r.Right, b = r.Bottom, cx = (l + rr) / 2, cy = (t + b) / 2;
            return new[]
            {
                new Handle(0, new PointF(l, t), Cursors.SizeNWSE), new Handle(1, new PointF(cx, t), Cursors.SizeNS),
                new Handle(2, new PointF(rr, t), Cursors.SizeNESW), new Handle(3, new PointF(rr, cy), Cursors.SizeWE),
                new Handle(4, new PointF(rr, b), Cursors.SizeNWSE), new Handle(5, new PointF(cx, b), Cursors.SizeNS),
                new Handle(6, new PointF(l, b), Cursors.SizeNESW), new Handle(7, new PointF(l, cy), Cursors.SizeWE),
            };
        }

        /// <summary>Přesun táhla obdélníku; Shift u rohu drží čtverec.</summary>
        protected static RectangleF DragBox(RectangleF r, int id, PointF p, Keys mods)
        {
            float l = r.Left, t = r.Top, rr = r.Right, b = r.Bottom;
            if (id == 0 || id == 6 || id == 7) l = p.X;
            if (id == 2 || id == 3 || id == 4) rr = p.X;
            if (id == 0 || id == 1 || id == 2) t = p.Y;
            if (id == 4 || id == 5 || id == 6) b = p.Y;
            if ((mods & Keys.Shift) != 0 && (id % 2 == 0))
            {
                float s = Math.Max(Math.Abs(rr - l), Math.Abs(b - t));
                if (id == 0) { l = rr - s * Math.Sign(rr - l + 1e-6f); t = b - s * Math.Sign(b - t + 1e-6f); }
                if (id == 2) { rr = l + s * Math.Sign(rr - l + 1e-6f); t = b - s * Math.Sign(b - t + 1e-6f); }
                if (id == 4) { rr = l + s * Math.Sign(rr - l + 1e-6f); b = t + s * Math.Sign(b - t + 1e-6f); }
                if (id == 6) { l = rr - s * Math.Sign(rr - l + 1e-6f); b = t + s * Math.Sign(b - t + 1e-6f); }
            }
            return RectangleF.FromLTRB(Math.Min(l, rr), Math.Min(t, b), Math.Max(l, rr), Math.Max(t, b));
        }

        public static IList<Handle> BoxHandlesOf(RectangleF r) => BoxHandles(r);
        public static RectangleF DragBoxOf(RectangleF r, int id, PointF p, Keys mods) => DragBox(r, id, p, mods);

        protected static Color Contrast(Color c) => (c.R * 299 + c.G * 587 + c.B * 114) / 1000 > 150 ? Color.Black : Color.White;
    }

    /// <summary>Písma v pixelech (nezávisle na DPI obrázku) a měření textu; vše v jednom vlákně okna.</summary>
    static class Fonts
    {
        public static readonly string[] Names =
            { "Segoe UI", "Arial", "Calibri", "Verdana", "Georgia", "Times New Roman", "Consolas", "Comic Sans MS", "Impact", "Segoe Print" };

        static readonly Dictionary<string, Font> cache = new Dictionary<string, Font>();
        static readonly Dictionary<string, FontFamily> families = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
        static Bitmap measureBmp;
        static Graphics measureG;
        public static readonly StringFormat Format = MakeFormat();

        static StringFormat MakeFormat()
        {
            var f = (StringFormat)StringFormat.GenericTypographic.Clone();
            f.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
            return f;
        }

        public static FontFamily Family(string name)
        {
            if (families.TryGetValue(name ?? "", out var f)) return f;
            foreach (var n in new[] { name, "Segoe UI", "Arial", "DejaVu Sans" })
            {
                if (string.IsNullOrEmpty(n)) continue;
                try { f = new FontFamily(n); break; } catch (ArgumentException) { }
            }
            f = f ?? FontFamily.GenericSansSerif;
            families[name ?? ""] = f;
            return f;
        }

        public static FontStyle Style(FontFamily fam, bool bold, bool italic)
        {
            var s = (bold ? FontStyle.Bold : 0) | (italic ? FontStyle.Italic : 0);
            if (fam.IsStyleAvailable(s)) return s;
            foreach (var t in new[] { FontStyle.Bold, FontStyle.Italic, FontStyle.Regular })
                if ((s & t) != 0 && fam.IsStyleAvailable(t)) return t;
            return FontStyle.Regular;
        }

        public static Font Get(string name, float px, bool bold, bool italic)
        {
            var fam = Family(name);
            var st = Style(fam, bold, italic);
            string key = fam.Name + "|" + px.ToString("0.0") + "|" + (int)st;
            if (cache.TryGetValue(key, out var font)) return font;
            if (cache.Count > 48) { foreach (var f in cache.Values) f.Dispose(); cache.Clear(); }
            font = new Font(fam, Math.Max(1f, px), st, GraphicsUnit.Pixel);
            cache[key] = font;
            return font;
        }

        public static float LineHeight(Font f) =>
            f.Size * f.FontFamily.GetLineSpacing(f.Style) / f.FontFamily.GetEmHeight(f.Style);

        public static Graphics Measure
        {
            get
            {
                if (measureG == null)
                {
                    measureBmp = new Bitmap(1, 1);
                    measureG = Graphics.FromImage(measureBmp);
                    measureG.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    measureG.PageUnit = GraphicsUnit.Pixel;
                }
                return measureG;
            }
        }

        public static float Width(string s, Font f) => string.IsNullOrEmpty(s) ? 0 : Measure.MeasureString(s, f, PointF.Empty, Format).Width;
    }
}
