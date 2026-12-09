// Tvary: čára a šipka (4 hlavy), obdélník, elipsa, mnohoúhelník, číslo kroku, značka, zakrytí.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.Core;

namespace PaintBoy.Model
{
    sealed class LineObj : Obj
    {
        public PointF A, B;
        public bool Arrow;
        public int Head;      // 0 plná, 1 otevřená, 2 oboustranná, 3 bloková
        public int Dash;      // 0 plná, 1 čárkovaná, 2 tečkovaná

        public override string Kind => Arrow ? "Šipka" : "Čára";
        public override string Icon => Arrow ? "arrow" : "line";
        float HeadLen => Width * 2.6f + 9;
        float BlockHalf => Width * 1.3f + 3;

        public override RectangleF Extent()
        {
            var r = Norm(A, B);
            float m = !Arrow ? 0 : Head == 3 ? BlockHalf * 2.3f : HeadLen * 0.6f;
            r.Inflate(m, m);
            return r;
        }

        protected override void Render(Graphics g, bool sil)
        {
            var c = sil ? Color.Black : C1;
            float len = Dist(A, B);
            if (len < 0.5f) { using (var br = new SolidBrush(c)) g.FillEllipse(br, A.X - Width / 2, A.Y - Width / 2, Width, Width); return; }
            var u = new PointF((B.X - A.X) / len, (B.Y - A.Y) / len);
            var n = new PointF(-u.Y, u.X);
            PointF P(PointF o, float a, float b) => new PointF(o.X + u.X * a + n.X * b, o.Y + u.Y * a + n.Y * b);
            if (!Arrow) { using (var pen = MakePen(c, Width, Dash)) g.DrawLine(pen, A, B); return; }
            if (Head == 3)
            {
                float t = BlockHalf, hh = t * 2.3f, hl = Math.Min(t * 3.2f, len * 0.6f);
                var pts = new[] { P(A, 0, t), P(B, -hl, t), P(B, -hl, hh), B, P(B, -hl, -hh), P(B, -hl, -t), P(A, 0, -t) };
                using (var br = new SolidBrush(c)) g.FillPolygon(br, pts);
                return;
            }
            bool both = Head == 2;
            float L = Math.Min(HeadLen, len * (both ? 0.45f : 0.8f)), H = L * (Head == 1 ? 0.55f : 0.5f);
            var s0 = both ? P(A, L * 0.85f, 0) : A;
            var s1 = Head == 1 ? B : P(B, -L * 0.85f, 0);
            using (var pen = MakePen(c, Width, Dash))
            {
                if (Head != 1) pen.EndCap = LineCap.Flat;
                if (both) pen.StartCap = LineCap.Flat;
                g.DrawLine(pen, s0, s1);
            }
            if (Head == 1)
            {
                using (var pen = MakePen(c, Width)) g.DrawLines(pen, new[] { P(B, -L, H), B, P(B, -L, -H) });
                return;
            }
            using (var br = new SolidBrush(c))
            {
                g.FillPolygon(br, new[] { B, P(B, -L, H), P(B, -L, -H) });
                if (both) g.FillPolygon(br, new[] { A, P(A, L, H), P(A, L, -H) });
            }
        }

        public override bool Hit(PointF p) => DistToSegment(p, A, B) <= Width / 2 + HitTol + (Arrow ? HeadLen * 0.3f : 0);
        public override RectangleF Frame() => RectangleF.Empty;
        public override IList<Handle> Handles() => new[] { new Handle(0, A, Cursors.Cross), new Handle(1, B, Cursors.Cross) };
        public override void Drag(int id, PointF p, Keys mods) { if (id == 0) A = Snap(B, p, mods); else B = Snap(A, p, mods); }
        public override void Move(float dx, float dy) { A = new PointF(A.X + dx, A.Y + dy); B = new PointF(B.X + dx, B.Y + dy); }
        public override bool IsEmpty => Dist(A, B) < 2;
    }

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

    sealed class StampObj : Obj
    {
        public static readonly string[] Names = { "Fajfka", "Křížek", "Pozor", "Otazník", "Info", "Hvězda" };
        public RectangleF R;
        public int Type;

        public override string Kind => "Značka " + Names[Math.Max(0, Math.Min(Names.Length - 1, Type))].ToLowerInvariant();
        public override string Icon => "stamp";
        public override RectangleF Extent() => R;

        protected override void Render(Graphics g, bool sil)
        {
            float s = Math.Min(R.Width, R.Height);
            PointF P(float x, float y) => new PointF(R.X + x * s, R.Y + y * s);
            Color K(Color c) => sil ? Color.Black : c;
            switch (Type)
            {
                case 0:
                case 1:
                {
                    var lines = Type == 0 ? new[] { new[] { P(.16f, .55f), P(.41f, .79f), P(.86f, .24f) } }
                                          : new[] { new[] { P(.22f, .22f), P(.78f, .78f) }, new[] { P(.78f, .22f), P(.22f, .78f) } };
                    using (var halo = MakePen(K(Color.White), s * 0.22f))
                    using (var pen = MakePen(K(Type == 0 ? Color.FromArgb(46, 158, 68) : Color.FromArgb(217, 48, 37)), s * 0.13f))
                    {
                        foreach (var l in lines) g.DrawLines(halo, l);
                        foreach (var l in lines) g.DrawLines(pen, l);
                    }
                    break;
                }
                case 2:
                {
                    var tri = new[] { P(.5f, .05f), P(.97f, .9f), P(.03f, .9f) };
                    using (var br = new SolidBrush(K(Color.FromArgb(255, 179, 0)))) g.FillPolygon(br, tri);
                    using (var pen = MakePen(K(Color.FromArgb(93, 64, 55)), s * 0.035f)) g.DrawPolygon(pen, tri);
                    using (var pen = MakePen(K(Color.FromArgb(33, 33, 33)), s * 0.1f)) g.DrawLine(pen, P(.5f, .36f), P(.5f, .6f));
                    using (var br = new SolidBrush(K(Color.FromArgb(33, 33, 33)))) g.FillEllipse(br, R.X + .5f * s - .055f * s, R.Y + .76f * s - .055f * s, .11f * s, .11f * s);
                    break;
                }
                case 3:
                case 4:
                {
                    var c = new RectangleF(R.X + s * 0.04f, R.Y + s * 0.04f, s * 0.92f, s * 0.92f);
                    using (var br = new SolidBrush(K(Color.FromArgb(30, 111, 217)))) g.FillEllipse(br, c);
                    using (var pen = new Pen(K(Color.White), Math.Max(1, s * 0.05f))) g.DrawEllipse(pen, c);
                    if (sil) break;
                    var fam = Fonts.Family(Type == 3 ? "Segoe UI" : "Georgia");
                    using (var tp = new GraphicsPath())
                    {
                        tp.AddString(Type == 3 ? "?" : "i", fam, (int)Fonts.Style(fam, true, false), s * 0.66f, PointF.Empty, StringFormat.GenericTypographic);
                        var b = tp.GetBounds();
                        using (var m = new Matrix()) { m.Translate(R.X + s / 2 - b.X - b.Width / 2, R.Y + s / 2 - b.Y - b.Height / 2); tp.Transform(m); }
                        g.FillPath(Brushes.White, tp);
                    }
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
