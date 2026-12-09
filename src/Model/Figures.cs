// Tvary z galerie v obdélníku (trojúhelník, kosodélník, lichoběžník, kosočtverec, n-úhelník, hvězda, výbuch, srdce, mrak,
// zakroužkování, kříž) a zvýraznění oblasti (ztmavení okolí).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace PaintBoy.Model
{
    sealed class ShapeObj : Obj
    {
        public static readonly string[] Names =
            { "Trojúhelník", "Kosodélník", "Lichoběžník", "Kosočtverec", "Mnohoúhelník", "Hvězda", "Výbuch", "Srdce", "Mrak", "Zakroužkování", "Kříž" };
        public RectangleF R;
        public int Type, Sides = 5, Fill, Dash;
        public float Adjust = 0.5f;          // vrchol trojúhelníku, zkosení, zúžení, vnitřní poloměr hvězdy, šířka ramen kříže

        public static float DefaultAdjust(int type) => type == 1 || type == 2 ? 0.25f : type == 5 ? 0.45f : type == 10 ? 0.34f : 0.5f;
        public static bool HasAdjust(int type) => type == 0 || type == 1 || type == 2 || type == 5 || type == 10;
        public static bool HasSides(int type) => type == 4 || type == 5;
        bool OutlineOnly => Type == 9;

        public override string Kind => Type == 4 ? PolyName(Sides) : Type == 5 ? $"Hvězda ({Sides} {(Sides < 5 ? "cípy" : "cípů")})" : Names[Math.Max(0, Math.Min(Names.Length - 1, Type))];
        public override string Icon => "shape";
        public override RectangleF Extent() => R;

        public static string PolyName(int n)
        {
            string[] w = { "Troj", "Čtyř", "Pěti", "Šesti", "Sedmi", "Osmi", "Devíti", "Deseti", "Jedenácti", "Dvanácti" };
            return n >= 3 && n <= 12 ? w[n - 3] + "úhelník" : n + "úhelník";
        }

        // ---- obrys ----
        public GraphicsPath Path()
        {
            var r = R;
            if (r.Width < 1) r.Width = 1;
            if (r.Height < 1) r.Height = 1;
            float l = r.Left, t = r.Top, w = r.Width, h = r.Height, rr = r.Right, b = r.Bottom, cx = l + w / 2, cy = t + h / 2;
            var p = new GraphicsPath(FillMode.Winding);
            switch (Type)
            {
                case 0: p.AddPolygon(new[] { new PointF(l + Clamp(Adjust, 0, 1) * w, t), new PointF(rr, b), new PointF(l, b) }); break;
                case 1:
                {
                    float o = Clamp(Adjust, -0.9f, 0.9f) * w;
                    p.AddPolygon(new[] { new PointF(l + Math.Max(0, o), t), new PointF(rr + Math.Min(0, o), t), new PointF(rr - Math.Max(0, o), b), new PointF(l - Math.Min(0, o), b) });
                    break;
                }
                case 2:
                {
                    float k = Clamp(Adjust, 0, 0.49f) * w;
                    p.AddPolygon(new[] { new PointF(l + k, t), new PointF(rr - k, t), new PointF(rr, b), new PointF(l, b) });
                    break;
                }
                case 3: p.AddPolygon(new[] { new PointF(cx, t), new PointF(rr, cy), new PointF(cx, b), new PointF(l, cy) }); break;
                case 4: p.AddPolygon(Fit(Regular(Sides, 0), r)); break;
                case 5: p.AddPolygon(Fit(Regular(Sides, Clamp(Adjust, 0.1f, 0.95f)), r)); break;
                case 6: p.AddPolygon(Fit(Burst(), r)); break;
                case 7: Heart(p); FitPath(p, r); break;
                case 8: Cloud(p); FitPath(p, r); break;
                case 9: p.AddLines(Sketch()); FitPath(p, r); break;
                default:
                {
                    float a = Clamp(Adjust, 0.1f, 0.9f), hw = a * w / 2, hh = a * h / 2;
                    p.AddPolygon(new[]
                    {
                        new PointF(cx - hw, t), new PointF(cx + hw, t), new PointF(cx + hw, cy - hh), new PointF(rr, cy - hh), new PointF(rr, cy + hh), new PointF(cx + hw, cy + hh),
                        new PointF(cx + hw, b), new PointF(cx - hw, b), new PointF(cx - hw, cy + hh), new PointF(l, cy + hh), new PointF(l, cy - hh), new PointF(cx - hw, cy - hh),
                    });
                    break;
                }
            }
            return p;
        }

        static float Clamp(float v, float lo, float hi) => Math.Max(lo, Math.Min(hi, v));

        /// <summary>Pravidelný n-úhelník (inner = 0) nebo hvězda s n cípy v jednotkové kružnici, první vrchol nahoře.</summary>
        PointF[] Regular(int n, float inner)
        {
            n = Math.Max(3, Math.Min(16, n));
            int m = inner > 0 ? 2 * n : n;
            var pts = new PointF[m];
            for (int i = 0; i < m; i++)
            {
                double a = -Math.PI / 2 + i * 2 * Math.PI / m, rad = inner > 0 && i % 2 == 1 ? inner : 1;
                pts[i] = new PointF((float)(Math.Cos(a) * rad), (float)(Math.Sin(a) * rad));
            }
            return pts;
        }

        static PointF[] Burst()
        {
            float[] outer = { 1f, .86f, .97f, .82f, 1f, .9f, .94f, .84f, 1f, .88f, .96f, .83f }, jit = { 0, 5, -4, 6, -2, 4, -5, 3, 1, -4, 5, -3 };
            var pts = new PointF[24];
            for (int i = 0; i < 12; i++)
            {
                double a = (-90 + i * 30 + jit[i]) * Math.PI / 180, ai = (-75 + i * 30 + jit[(i + 5) % 12] * 0.5) * Math.PI / 180;
                float ri = 0.55f + 0.06f * ((i * 7) % 3);
                pts[2 * i] = new PointF((float)Math.Cos(a) * outer[i], (float)Math.Sin(a) * outer[i]);
                pts[2 * i + 1] = new PointF((float)Math.Cos(ai) * ri, (float)Math.Sin(ai) * ri);
            }
            return pts;
        }

        static void Heart(GraphicsPath p)
        {
            p.AddBezier(500, 960, 160, 700, 0, 460, 60, 240);
            p.AddBezier(60, 240, 120, 30, 420, 0, 500, 230);
            p.AddBezier(500, 230, 580, 0, 880, 30, 940, 240);
            p.AddBezier(940, 240, 1000, 460, 840, 700, 500, 960);
            p.CloseFigure();
            p.Flatten();
        }

        static void Cloud(GraphicsPath p)
        {
            const int n = 11;
            double[] jit = { 0, 0.06, -0.05, 0.04, -0.03, 0.07, -0.06, 0.03, -0.04, 0.05, -0.02 };
            var pts = new PointF[n]; var dir = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                double a = 2 * Math.PI * i / n + jit[i];
                dir[i] = new PointF((float)Math.Cos(a), (float)Math.Sin(a));
                pts[i] = new PointF(500 + dir[i].X * 400, 500 + dir[i].Y * 300);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float chord = (float)Math.Sqrt((pts[j].X - pts[i].X) * (pts[j].X - pts[i].X) + (pts[j].Y - pts[i].Y) * (pts[j].Y - pts[i].Y)), k = chord * 0.62f;
                p.AddBezier(pts[i], new PointF(pts[i].X + dir[i].X * k, pts[i].Y + dir[i].Y * k), new PointF(pts[j].X + dir[j].X * k, pts[j].Y + dir[j].Y * k), pts[j]);
            }
            p.CloseFigure();
            p.Flatten();
        }

        /// <summary>Kroužek jako od ruky: trochu nepravidelný a s přetaženým koncem.</summary>
        static PointF[] Sketch()
        {
            var pts = new List<PointF>();
            double t0 = -1.9, t1 = t0 + 2 * Math.PI + 0.75;
            for (int i = 0; i <= 90; i++)
            {
                double t = t0 + (t1 - t0) * i / 90, r = 1 + 0.045 * Math.Sin(2.3 * t + 0.7) + 0.02 * Math.Sin(5.1 * t) - 0.07 * (t - t0) / (2 * Math.PI);
                pts.Add(new PointF((float)(Math.Cos(t) * r * 500), (float)(Math.Sin(t) * r * 440)));
            }
            return pts.ToArray();
        }

        static PointF[] Fit(PointF[] pts, RectangleF r)
        {
            var b = Poly.Bounds(pts);
            float sx = r.Width / Math.Max(1e-4f, b.Width), sy = r.Height / Math.Max(1e-4f, b.Height);
            return pts.Select(q => new PointF(r.X + (q.X - b.X) * sx, r.Y + (q.Y - b.Y) * sy)).ToArray();
        }

        static void FitPath(GraphicsPath p, RectangleF r)
        {
            var b = Poly.Bounds(p.PathPoints);
            using (var m = new Matrix())
            {
                m.Translate(r.X, r.Y);
                m.Scale(r.Width / Math.Max(1e-4f, b.Width), r.Height / Math.Max(1e-4f, b.Height));
                m.Translate(-b.X, -b.Y);
                p.Transform(m);
            }
        }

        protected override void Render(Graphics g, bool sil)
        {
            using (var path = Path())
            {
                if (!OutlineOnly && Fill == 1) { using (var br = new SolidBrush(sil ? Color.Black : C1)) g.FillPath(br, path); return; }
                if (!OutlineOnly && Fill == 2) using (var br = new SolidBrush(sil ? Color.Black : C2)) g.FillPath(br, path);
                using (var pen = MakePen(sil ? Color.Black : C1, Width, Dash)) g.DrawPath(pen, path);
            }
        }

        public override bool Hit(PointF p)
        {
            using (var path = Path())
            using (var pen = new Pen(Color.Black, Width + 2 * HitTol))
                return (!OutlineOnly && Fill != 0 && path.IsVisible(p)) || path.IsOutlineVisible(p, pen);
        }

        // ---- táhla: 0–7 rám, 20 tvarové táhlo ----
        PointF AdjustPoint()
        {
            float l = R.Left, t = R.Top, w = R.Width, h = R.Height, cx = l + w / 2, cy = t + h / 2;
            switch (Type)
            {
                case 0: return new PointF(l + Clamp(Adjust, 0, 1) * w, t);
                case 1: return new PointF(cx + Clamp(Adjust, -0.9f, 0.9f) * w / 2, t);
                case 2: return new PointF(l + Clamp(Adjust, 0, 0.49f) * w, t);
                case 5: return Fit(Regular(Sides, Clamp(Adjust, 0.1f, 0.95f)), R)[1];
                default: { float a = Clamp(Adjust, 0.1f, 0.9f); return new PointF(cx + a * w / 2, cy - a * h / 2); }
            }
        }

        public override IList<Handle> Handles()
        {
            var hs = new List<Handle>(BoxHandles(R));
            if (HasAdjust(Type) && R.Width > 6 && R.Height > 6) hs.Add(new Handle(20, AdjustPoint(), Cursors.Hand));
            return hs;
        }

        public override void Drag(int id, PointF p, Keys mods)
        {
            if (id != 20) { R = DragBox(R, id, p, mods); return; }
            float l = R.Left, w = Math.Max(1, R.Width), h = Math.Max(1, R.Height), cx = l + w / 2, cy = R.Top + h / 2;
            switch (Type)
            {
                case 0: Adjust = Clamp((p.X - l) / w, 0, 1); break;
                case 1: Adjust = Clamp(2 * (p.X - cx) / w, -0.9f, 0.9f); break;
                case 2: Adjust = Clamp((p.X - l) / w, 0, 0.49f); break;
                case 5:
                {
                    var unit = Regular(Sides, Clamp(Adjust, 0.1f, 0.95f)); var b = Poly.Bounds(unit);
                    float ux = b.X + (p.X - R.X) / w * b.Width, uy = b.Y + (p.Y - R.Y) / h * b.Height;
                    Adjust = Clamp((float)Math.Sqrt(ux * ux + uy * uy), 0.1f, 0.95f);
                    break;
                }
                default: Adjust = Clamp(2 * Math.Abs(p.X - cx) / w, 0.1f, 0.9f); break;
            }
            if ((mods & Keys.Shift) != 0) Adjust = (float)Math.Round(Adjust * 20) / 20;
        }

        public override void Move(float dx, float dy) => R.Offset(dx, dy);
        public override bool IsEmpty => R.Width < 3 && R.Height < 3;
    }

    /// <summary>Zvýraznění oblasti: okolí obdélníku nebo elipsy se ztmaví, oblast zůstane, jak je.</summary>
    sealed class SpotlightObj : Obj
    {
        public RectangleF R;
        public bool Ellipse;
        public int Dim = 55;          // ztmavení okolí v %

        public override string Kind => "Zvýraznění oblasti";
        public override string Icon => "spotlight";
        public override RectangleF Extent() => R;
        public override Rectangle Bounds() => new Rectangle(-(1 << 24), -(1 << 24), 1 << 25, 1 << 25);   // mění celý obraz (historie si ho ořízne)

        public override void Paint(Bitmap target)
        {
            using (var g = Graphics.FromImage(target))
            using (var path = new GraphicsPath(FillMode.Alternate))
            {
                Setup(g);
                g.CompositingQuality = CompositingQuality.AssumeLinear;   // ztmavení přesně o Dim % (HighQuality ve Windows míchá s gamou a ztmaví méně)
                path.AddRectangle(new RectangleF(-2, -2, target.Width + 4, target.Height + 4));
                var r = R;
                if (Ellipse) path.AddEllipse(r); else path.AddRectangle(r);
                using (var br = new SolidBrush(Color.FromArgb(Math.Max(0, Math.Min(255, Dim * 255 / 100)), 0, 0, 0))) g.FillPath(br, path);
                using (var pen = new Pen(Color.FromArgb(170, 255, 255, 255), 1.5f))
                    if (Ellipse) g.DrawEllipse(pen, r); else g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            }
        }

        protected override void Render(Graphics g, bool sil) { }
        public override bool Hit(PointF p) => RectangleF.Inflate(R, HitTol, HitTol).Contains(p);
        public override IList<Handle> Handles() => BoxHandles(R);
        public override void Drag(int id, PointF p, Keys mods) => R = DragBox(R, id, p, mods);
        public override void Move(float dx, float dy) => R.Offset(dx, dy);
        public override bool IsEmpty => R.Width < 4 || R.Height < 4;
    }
}
