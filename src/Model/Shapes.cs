// Tvary: obdélník, elipsa, mnohoúhelník, číslo kroku, značka (12 druhů), zakrytí.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.Core;

namespace PaintBoy.Model
{
    sealed class BoxObj : Obj
    {
        public RectangleF R;
        public bool Ellipse, Round;
        public int Fill;      // 0 obrys, 1 výplň barvou 1, 2 obrys barvou 1 + výplň barvou 2
        public int Dash;

        public override string Kind => Ellipse ? "Elipsa" : "Obdélník";
        public override string Icon => Ellipse ? "ellipse" : "rect";
        public override RectangleF Extent() => R;

        GraphicsPath Path()
        {
            var p = new GraphicsPath();
            var r = R;
            if (r.Width < 1) r.Width = 1;
            if (r.Height < 1) r.Height = 1;
            if (Ellipse) p.AddEllipse(r);
            else if (Round) AddRound(p, r, Math.Min(24, Math.Min(r.Width, r.Height) * 0.2f));
            else p.AddRectangle(r);
            return p;
        }

        public static void AddRound(GraphicsPath p, RectangleF r, float rad)
        {
            float d = Math.Max(0.5f, rad * 2);
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
        }

        protected override void Render(Graphics g, bool sil)
        {
            using (var path = Path())
            {
                if (Fill == 1) { using (var br = new SolidBrush(sil ? Color.Black : C1)) g.FillPath(br, path); return; }
                if (Fill == 2) using (var br = new SolidBrush(sil ? Color.Black : C2)) g.FillPath(br, path);
                using (var pen = MakePen(sil ? Color.Black : C1, Width, Dash, Ellipse || Round)) g.DrawPath(pen, path);
            }
        }

        public override bool Hit(PointF p)
        {
            float t = Width / 2 + HitTol;
            if (Fill != 0) return RectangleF.Inflate(R, t, t).Contains(p) && (!Ellipse || EllipseDist(p) <= t || Inside(p));
            if (Ellipse) return EllipseDist(p) <= t;
            var outer = RectangleF.Inflate(R, t, t); var inner = RectangleF.Inflate(R, -t, -t);
            return outer.Contains(p) && !(inner.Width > 0 && inner.Height > 0 && inner.Contains(p));
        }

        bool Inside(PointF p)
        {
            float a = R.Width / 2, b = R.Height / 2, x = p.X - R.X - a, y = p.Y - R.Y - b;
            return a > 0 && b > 0 && x * x / (a * a) + y * y / (b * b) <= 1;
        }

        float EllipseDist(PointF p)
        {
            float a = Math.Max(0.5f, R.Width / 2), b = Math.Max(0.5f, R.Height / 2), x = p.X - R.X - a, y = p.Y - R.Y - b;
            double d = Math.Sqrt(x * x / (a * a) + y * y / (b * b));
            return (float)Math.Abs(d - 1) * Math.Min(a, b);
        }

        public override IList<Handle> Handles() => BoxHandles(R);
        public override void Drag(int id, PointF p, Keys mods) => R = DragBox(R, id, p, mods);
        public override void Move(float dx, float dy) => R.Offset(dx, dy);
        public override bool IsEmpty => R.Width < 2 && R.Height < 2;
    }

    sealed class PolyObj : Obj
    {
        public List<PointF> Pts = new List<PointF>();
        public bool Closed;
        public int Fill, Dash;

        public override string Kind => Closed ? "Mnohoúhelník" : "Lomená čára";
        public override string Icon => "polygon";

        public override RectangleF Extent()
        {
            if (Pts.Count == 0) return RectangleF.Empty;
            float l = Pts.Min(p => p.X), t = Pts.Min(p => p.Y), r = Pts.Max(p => p.X), b = Pts.Max(p => p.Y);
            return RectangleF.FromLTRB(l, t, r, b);
        }

        protected override void Render(Graphics g, bool sil)
        {
            if (Pts.Count < 2) return;
            using (var path = new GraphicsPath())
            {
                path.AddLines(Pts.ToArray());
                if (Closed) path.CloseFigure();
                if (Closed && Fill == 1) { using (var br = new SolidBrush(sil ? Color.Black : C1)) g.FillPath(br, path); return; }
                if (Closed && Fill == 2) using (var br = new SolidBrush(sil ? Color.Black : C2)) g.FillPath(br, path);
                using (var pen = MakePen(sil ? Color.Black : C1, Width, Dash)) g.DrawPath(pen, path);
            }
        }

        public override bool Hit(PointF p)
        {
            for (int i = 0; i + 1 < Pts.Count; i++) if (DistToSegment(p, Pts[i], Pts[i + 1]) <= Width / 2 + HitTol) return true;
            if (Closed && Pts.Count > 2)
            {
                if (DistToSegment(p, Pts[Pts.Count - 1], Pts[0]) <= Width / 2 + HitTol) return true;
                if (Fill != 0) using (var path = new GraphicsPath()) { path.AddPolygon(Pts.ToArray()); return path.IsVisible(p); }
            }
            return false;
        }

        public override IList<Handle> Handles() => Pts.Select((p, i) => new Handle(i, p, Cursors.Cross)).ToList();
        public override void Drag(int id, PointF p, Keys mods) { if (id >= 0 && id < Pts.Count) Pts[id] = id > 0 ? Snap(Pts[id - 1], p, mods) : p; }
        public override void Move(float dx, float dy) { for (int i = 0; i < Pts.Count; i++) Pts[i] = new PointF(Pts[i].X + dx, Pts[i].Y + dy); }
        public override Obj Clone() { var o = (PolyObj)base.Clone(); o.Pts = new List<PointF>(Pts); return o; }
        public override bool IsEmpty => Pts.Count < 2;
    }

    sealed class NumberObj : Obj
    {
        public PointF Center;
        public int N = 1;
        public float D = 28;
        /// <summary>Velikost jako u písma: číslice v kroužku jsou zhruba stejně vysoké jako text téže velikosti v bodech.</summary>
        public static float DiameterFor(int pt) => Math.Max(12, pt * 2f);
        public static int PtFor(float d) => (int)Math.Round(d / 2);
        public bool Square;

        public override string Kind => "Číslo " + N;
        public override string Icon => "number";
        public override RectangleF Extent() => new RectangleF(Center.X - D / 2, Center.Y - D / 2, D, D);

        protected override void Render(Graphics g, bool sil)
        {
            var r = Extent();
            using (var path = new GraphicsPath())
            {
                if (Square) BoxObj.AddRound(path, r, D * 0.18f); else path.AddEllipse(r);
                using (var br = new SolidBrush(sil ? Color.Black : C1)) g.FillPath(br, path);
                if (sil) return;
                using (var pen = new Pen(Color.FromArgb(230, 255, 255, 255), Math.Max(1.2f, D * 0.06f))) g.DrawPath(pen, path);
            }
            string s = N.ToString();
            float em = D * (s.Length == 1 ? 0.62f : s.Length == 2 ? 0.5f : 0.38f);
            var fam = Fonts.Family("Segoe UI");
            using (var tp = new GraphicsPath())
            {
                tp.AddString(s, fam, (int)Fonts.Style(fam, true, false), em, PointF.Empty, StringFormat.GenericTypographic);
                var b = tp.GetBounds();
                using (var m = new Matrix()) { m.Translate(Center.X - b.X - b.Width / 2, Center.Y - b.Y - b.Height / 2); tp.Transform(m); }
                using (var br = new SolidBrush(Contrast(C1))) g.FillPath(br, tp);
            }
        }

        public override IList<Handle> Handles() { var r = Extent(); return new[] { new Handle(0, new PointF(r.Right, r.Bottom), Cursors.SizeNWSE) }; }
        public override void Drag(int id, PointF p, Keys mods) => D = Math.Max(12, Math.Min(400, 2 * Math.Max(Math.Abs(p.X - Center.X), Math.Abs(p.Y - Center.Y))));
        public override void Move(float dx, float dy) => Center = new PointF(Center.X + dx, Center.Y + dy);
        public override bool Hit(PointF p) => Dist(p, Center) <= D / 2 + HitTol;
    }

    /// <summary>Značka: tahy s bílým lemem (✓ ✗ ! ?) nebo odznak v kruhu; pozor, info, hvězda, zákaz.</summary>
    sealed class StampObj : Obj
    {
        public static readonly string[] Names =
        {
            "Fajfka", "Křížek", "Pozor", "Otazník v kroužku", "Info", "Hvězda",
            "Vykřičník", "Otazník", "Fajfka v kroužku", "Křížek v kroužku", "Vykřičník v kroužku", "Zákaz",
        };
        public static readonly Color Green = Color.FromArgb(46, 158, 68), RedC = Color.FromArgb(217, 48, 37),
            BlueC = Color.FromArgb(30, 111, 217), Orange = Color.FromArgb(239, 108, 0);
        public RectangleF R;
        public int Type;

        public override string Kind => "Značka " + Names[Math.Max(0, Math.Min(Names.Length - 1, Type))].ToLowerInvariant();
        public override string Icon => "stamp";
        public override RectangleF Extent() => R;

        /// <summary>Tahová podoba značky k odznaku a naopak (přepínač „v kroužku“).</summary>
        public static int Badge(int type, bool badge)
        {
            int[] stroke = { 0, 1, 6, 7 }, round = { 8, 9, 10, 3 };
            int i = Array.IndexOf(badge ? stroke : round, type);
            return i < 0 ? type : (badge ? round : stroke)[i];
        }

        protected override void Render(Graphics g, bool sil)
        {
            float s = Math.Min(R.Width, R.Height);
            PointF P(float x, float y) => new PointF(R.X + x * s, R.Y + y * s);
            Color K(Color c) => sil ? Color.Black : c;
            void Strokes(Color c, params PointF[][] lines)
            {
                using (var halo = MakePen(K(Color.White), s * 0.22f))
                using (var pen = MakePen(K(c), s * 0.13f))
                {
                    foreach (var l in lines) g.DrawLines(halo, l);
                    foreach (var l in lines) g.DrawLines(pen, l);
                }
            }
            void Disc(Color c)
            {
                var cr = new RectangleF(R.X + s * 0.04f, R.Y + s * 0.04f, s * 0.92f, s * 0.92f);
                using (var br = new SolidBrush(K(c))) g.FillEllipse(br, cr);
                using (var pen = new Pen(K(Color.White), Math.Max(1, s * 0.05f))) g.DrawEllipse(pen, cr);
            }
            void Glyph(string text, string font, float em, Color fill, Color halo)
            {
                var fam = Fonts.Family(font);
                using (var tp = new GraphicsPath())
                {
                    tp.AddString(text, fam, (int)Fonts.Style(fam, true, false), em, PointF.Empty, StringFormat.GenericTypographic);
                    var b = tp.GetBounds();
                    using (var m = new Matrix()) { m.Translate(R.X + s / 2 - b.X - b.Width / 2, R.Y + s / 2 - b.Y - b.Height / 2); tp.Transform(m); }
                    if (!halo.IsEmpty) using (var pen = new Pen(K(halo), s * 0.1f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, tp);
                    using (var br = new SolidBrush(K(fill))) g.FillPath(br, tp);
                }
            }
            void Bang(Color c, float w)
            {
                using (var pen = MakePen(K(c), s * w)) g.DrawLine(pen, P(.5f, .2f), P(.5f, .56f));
                float d = s * w * 1.15f;
                using (var br = new SolidBrush(K(c))) g.FillEllipse(br, R.X + .5f * s - d / 2, R.Y + .78f * s - d / 2, d, d);
            }
            switch (Type)
            {
                case 0: Strokes(Green, new[] { P(.16f, .55f), P(.41f, .79f), P(.86f, .24f) }); break;
                case 1: Strokes(RedC, new[] { P(.22f, .22f), P(.78f, .78f) }, new[] { P(.78f, .22f), P(.22f, .78f) }); break;
                case 2:
                {
                    var tri = new[] { P(.5f, .05f), P(.97f, .9f), P(.03f, .9f) };
                    using (var br = new SolidBrush(K(Color.FromArgb(255, 179, 0)))) g.FillPolygon(br, tri);
                    using (var pen = MakePen(K(Color.FromArgb(93, 64, 55)), s * 0.035f)) g.DrawPolygon(pen, tri);
                    using (var pen = MakePen(K(Color.FromArgb(33, 33, 33)), s * 0.1f)) g.DrawLine(pen, P(.5f, .36f), P(.5f, .6f));
                    using (var br = new SolidBrush(K(Color.FromArgb(33, 33, 33)))) g.FillEllipse(br, R.X + .5f * s - .055f * s, R.Y + .76f * s - .055f * s, .11f * s, .11f * s);
                    break;
                }
                case 3: Disc(BlueC); if (!sil) Glyph("?", "Segoe UI", s * 0.66f, Color.White, Color.Empty); break;
                case 4: Disc(BlueC); if (!sil) Glyph("i", "Georgia", s * 0.66f, Color.White, Color.Empty); break;
                case 6:
                {
                    using (var halo = MakePen(K(Color.White), s * 0.27f)) g.DrawLine(halo, P(.5f, .2f), P(.5f, .56f));
                    using (var br = new SolidBrush(K(Color.White))) g.FillEllipse(br, R.X + .5f * s - .145f * s, R.Y + .78f * s - .145f * s, .29f * s, .29f * s);
                    Bang(RedC, 0.165f);
                    break;
                }
                case 7: Glyph("?", "Segoe UI", s * 0.86f, BlueC, Color.White); break;
                case 8: Disc(Green); if (!sil) using (var pen = MakePen(Color.White, s * 0.11f)) g.DrawLines(pen, new[] { P(.27f, .52f), P(.44f, .69f), P(.74f, .33f) }); break;
                case 9:
                    Disc(RedC);
                    if (!sil) using (var pen = MakePen(Color.White, s * 0.11f)) { g.DrawLine(pen, P(.33f, .33f), P(.67f, .67f)); g.DrawLine(pen, P(.67f, .33f), P(.33f, .67f)); }
                    break;
                case 10: Disc(Orange); if (!sil) Bang(Color.White, 0.11f); break;
                case 11:
                {
                    var cr = new RectangleF(R.X + s * 0.11f, R.Y + s * 0.11f, s * 0.78f, s * 0.78f);
                    float a = (float)(Math.Sqrt(0.5) * 0.39);
                    using (var halo = new Pen(K(Color.White), s * 0.19f)) { g.DrawEllipse(halo, cr); g.DrawLine(halo, P(.5f - a, .5f - a), P(.5f + a, .5f + a)); }
                    using (var pen = new Pen(K(RedC), s * 0.11f)) { g.DrawEllipse(pen, cr); g.DrawLine(pen, P(.5f - a, .5f - a), P(.5f + a, .5f + a)); }
                    break;
                }
                default:
                {
                    var pts = new PointF[10];
                    for (int i = 0; i < 10; i++)
                    {
                        double a = -Math.PI / 2 + i * Math.PI / 5, rr = (i % 2 == 0 ? 0.48 : 0.2) * s;
                        pts[i] = new PointF(R.X + s / 2 + (float)(Math.Cos(a) * rr), R.Y + s * 0.53f + (float)(Math.Sin(a) * rr));
                    }
                    using (var br = new SolidBrush(K(Color.FromArgb(255, 193, 7)))) g.FillPolygon(br, pts);
                    using (var pen = MakePen(K(Color.FromArgb(141, 110, 0)), s * 0.035f)) g.DrawPolygon(pen, pts);
                    break;
                }
            }
        }

        public override IList<Handle> Handles() => new[] { new Handle(4, new PointF(R.Right, R.Bottom), Cursors.SizeNWSE) };
        public override void Drag(int id, PointF p, Keys mods)
        {
            float s = Math.Max(12, Math.Max(p.X - R.X, p.Y - R.Y));
            R = new RectangleF(R.X, R.Y, s, s);
        }
        public override void Move(float dx, float dy) => R.Offset(dx, dy);
    }

    /// <summary>Zakrytí citlivého místa. Pixelace a rozmazání nejsou bezpečné pro text (Depix), výchozí je černá.</summary>
    sealed class RedactObj : Obj
    {
        public RectangleF R;
        public int Mode;          // 0 černě, 1 okolní barvou, 2 pixelace, 3 rozmazání
        public int Strength = 12;
        public static readonly string[] Names = { "Zakrytí černě", "Zakrytí okolní barvou", "Pixelace", "Rozmazání" };

        public override string Kind => Names[Math.Max(0, Math.Min(3, Mode))];
        public override string Icon => "redact";
        public override RectangleF Extent() => R;
        public override Rectangle Bounds() => Rectangle.Round(R);

        public override void Paint(Bitmap target)
        {
            var r = Rectangle.Intersect(Rectangle.Round(R), Raster.Bounds(target));
            if (r.Width <= 0 || r.Height <= 0) return;
            switch (Mode)
            {
                case 0: Raster.Fill(target, r, Color.Black); break;
                case 1: Raster.Fill(target, r, Raster.BorderColor(target, r)); break;
                case 2: Raster.Pixelate(target, r, Strength); break;
                default: Raster.Blur(target, r, Math.Max(2, Strength / 2)); break;
            }
        }

        protected override void Render(Graphics g, bool sil) { using (var br = new SolidBrush(Color.Black)) g.FillRectangle(br, R); }
        public override IList<Handle> Handles() => BoxHandles(R);
        public override void Drag(int id, PointF p, Keys mods) => R = DragBox(R, id, p, mods);
        public override void Move(float dx, float dy) => R.Offset(dx, dy);
        public override bool IsEmpty => R.Width < 2 || R.Height < 2;
    }
}
