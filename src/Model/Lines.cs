// Čára a šipka: rovná, oblouk, esíčko, vlnovka, klikatice, smyčky; čtyři druhy hlavy, čárkování, táhla prohnutí a výšky vln.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PaintBoy.Model
{
    sealed class LineObj : Obj
    {
        public PointF A, B;
        public bool Arrow;
        public int Head;      // 0 plná, 1 otevřená, 2 oboustranná, 3 bloková
        public int Dash;      // 0 plná, 1 čárkovaná, 2 tečkovaná
        public int Form;      // 0 rovná, 1 oblouk, 2 esíčko, 3 vlnovka, 4 klikatice, 5 smyčky, 6 volná křivka (dvě táhla jako ve starém Malování)
        public float Bend;    // prohnutí jako podíl délky (kladné = doleva při pohledu od A k B)
        public float Amp = 6, Wave = 24;   // výška a délka vlny v px
        public PointF K1 = new PointF(0.33f, 0.3f), K2 = new PointF(0.67f, -0.3f);   // volná křivka: řídicí body (podíl délky podél AB, kolmo doleva)

        public static readonly string[] Forms = { "Rovná", "Oblouk", "Esíčko", "Vlnovka", "Klikatice", "Smyčky", "Volná křivka" };
        public bool Curved => Form == 1 || Form == 2 || Form == 6;
        public const float StraightBendMin = 30;   // rovná čára dostane prostřední táhlo až od této délky (px), ať se nepere s konci
        public const float StraightSnap = 0.02f;   // prohnutí pod 2 % délky = rovná
        public bool Wavy => Form >= 3 && Form <= 5;

        public override string Kind => Arrow ? (Form == 0 ? "Šipka" : Curved ? "Prohnutá šipka" : "Zvlněná šipka")
                                             : (Form == 0 ? "Čára" : Curved ? "Křivka" : Form == 3 ? "Vlnovka" : Form == 4 ? "Klikatice" : "Smyčky");
        public override string Icon => Form == 0 ? (Arrow ? "arrow" : "line") : Curved ? (Arrow ? "arrowcurve" : "curve") : (Arrow ? "arrowwave" : "wave");
        float HeadLen => Width * 2.6f + 9;
        float BlockHalf => Width * 1.3f + 3;

        // ---- geometrie (mezipaměť podle parametrů) ----
        sealed class Geo
        {
            public PointF[] Path;                  // celá osa od A do B
            public PointF[] Shaft;                 // část osy kreslená perem
            public List<PointF[]> Fills = new List<PointF[]>();   // plné hlavy, bloková šipka
            public PointF[] Open;                  // otevřená hlava
            public RectangleF Box;
        }
        string geoKey; Geo geo;

        Geo G()
        {
            string key = string.Join("|", A.X, A.Y, B.X, B.Y, Form, Bend, Amp, Wave, Width, Head, Arrow, K1.X, K1.Y, K2.X, K2.Y);
            if (key == geoKey) return geo;
            geo = Build(); geoKey = key;
            return geo;
        }

        public override RectangleF Extent() => G().Box;

        Geo Build()
        {
            var g = new Geo();
            float chord = Dist(A, B);
            g.Path = chord < 0.5f ? new[] { A, B } : Wavy ? Modulate(Spine(), chord) : Spine();
            var cum = Poly.Cum(g.Path);
            float L = cum[cum.Length - 1];
            if (!Arrow || L < 0.5f) g.Shaft = g.Path;
            else if (Head == 3) { g.Shaft = new PointF[0]; g.Fills.Add(Block(g.Path, cum, L)); }
            else
            {
                bool both = Head == 2;
                float hl = Math.Min(HeadLen, L * (both ? 0.45f : 0.8f)), hh = hl * (Head == 1 ? 0.55f : 0.5f);
                var u = Dir(Poly.At(g.Path, cum, L - hl), B);
                var n = new PointF(-u.Y, u.X);
                PointF P(PointF o, float a, float b) => new PointF(o.X + u.X * a + n.X * b, o.Y + u.Y * a + n.Y * b);
                if (Head == 1) { g.Shaft = g.Path; g.Open = new[] { P(B, -hl, hh), B, P(B, -hl, -hh) }; }
                else
                {
                    g.Shaft = Poly.Cut(g.Path, cum, both ? hl * 0.85f : 0, L - hl * 0.85f);
                    g.Fills.Add(new[] { B, P(B, -hl, hh), P(B, -hl, -hh) });
                    if (both)
                    {
                        var v = Dir(Poly.At(g.Path, cum, hl), A); var m = new PointF(-v.Y, v.X);
                        g.Fills.Add(new[] { A, new PointF(A.X - v.X * hl + m.X * hh, A.Y - v.Y * hl + m.Y * hh), new PointF(A.X - v.X * hl - m.X * hh, A.Y - v.Y * hl - m.Y * hh) });
                    }
                }
            }
            var all = new List<PointF>(g.Path);
            all.AddRange(g.Shaft);
            foreach (var f in g.Fills) all.AddRange(f);
            if (g.Open != null) all.AddRange(g.Open);
            g.Box = Poly.Bounds(all);
            return g;
        }

        static PointF Dir(PointF from, PointF to)
        {
            float d = Dist(from, to);
            return d < 1e-4f ? new PointF(1, 0) : new PointF((to.X - from.X) / d, (to.Y - from.Y) / d);
        }

        /// <summary>Bloková šipka podél osy: pás šířky 2t a hlava na konci.</summary>
        PointF[] Block(PointF[] path, float[] cum, float L)
        {
            float t = BlockHalf, hh = t * 2.3f, hl = Math.Min(t * 3.2f, L * 0.6f);
            var baseP = Poly.At(path, cum, L - hl);
            var u = Dir(baseP, B); var n = new PointF(-u.Y, u.X);
            var band = Poly.Cut(path, cum, 0, L - hl);
            var side1 = Poly.Offset(band, t); var side2 = Poly.Offset(band, -t);
            var pts = new List<PointF>(side1);
            pts.Add(new PointF(baseP.X + n.X * t, baseP.Y + n.Y * t));
            pts.Add(new PointF(baseP.X + n.X * hh, baseP.Y + n.Y * hh));
            pts.Add(B);
            pts.Add(new PointF(baseP.X - n.X * hh, baseP.Y - n.Y * hh));
            pts.Add(new PointF(baseP.X - n.X * t, baseP.Y - n.Y * t));
            for (int i = side2.Length - 1; i >= 0; i--) pts.Add(side2[i]);
            return pts.ToArray();
        }

        // ---- osa: rovná, oblouk (kvadratická Bézierova), esíčko (kubická) ----
        PointF U => Dir(A, B);
        PointF N { get { var u = U; return new PointF(u.Y, -u.X); } }   // „doleva“ při pohledu od A k B

        PointF[] Spine()
        {
            float len = Dist(A, B);
            if (len < 1 || Form == 0 || Wavy && Math.Abs(Bend) < 1e-4f) return new[] { A, B };
            var u = U; var n = N;
            int count = Math.Max(24, Math.Min(600, (int)(len / 2)));
            var pts = new PointF[count + 1];
            if (Form == 6)
            {
                var c1 = Ctrl(K1); var c2 = Ctrl(K2);
                for (int i = 0; i <= count; i++) pts[i] = Cubic(A, c1, c2, B, i / (float)count);
            }
            else if (Form == 2)
            {
                float h = 3.4641f * Bend * len;   // vrchol laloku = Bend × délka
                var c1 = new PointF(A.X + u.X * len / 3 + n.X * h, A.Y + u.Y * len / 3 + n.Y * h);
                var c2 = new PointF(A.X + u.X * len * 2 / 3 - n.X * h, A.Y + u.Y * len * 2 / 3 - n.Y * h);
                for (int i = 0; i <= count; i++) pts[i] = Cubic(A, c1, c2, B, i / (float)count);
            }
            else
            {
                var c = new PointF((A.X + B.X) / 2 + n.X * 2 * Bend * len, (A.Y + B.Y) / 2 + n.Y * 2 * Bend * len);
                for (int i = 0; i <= count; i++)
                {
                    float t = i / (float)count, a = (1 - t) * (1 - t), b = 2 * (1 - t) * t, d = t * t;
                    pts[i] = new PointF(a * A.X + b * c.X + d * B.X, a * A.Y + b * c.Y + d * B.Y);
                }
            }
            pts[0] = A; pts[count] = B;
            return pts;
        }

        /// <summary>Řídicí bod volné křivky v souřadnicích obrazu (k = podíl délky podél AB a kolmo doleva).</summary>
        PointF Ctrl(PointF k)
        {
            float len = Dist(A, B); var u = U; var n = N;
            return new PointF(A.X + u.X * k.X * len + n.X * k.Y * len, A.Y + u.Y * k.X * len + n.Y * k.Y * len);
        }

        PointF Frac(PointF p)
        {
            float len = Math.Max(1, Dist(A, B)); var u = U; var n = N;
            float dx = p.X - A.X, dy = p.Y - A.Y;
            return new PointF((dx * u.X + dy * u.Y) / len, (dx * n.X + dy * n.Y) / len);
        }

        /// <summary>Vodicí čáry od konců k řídicím bodům volné křivky (kreslí je plátno pod táhla).</summary>
        public override IList<(PointF, PointF)> Guides() =>
            Form == 6 && Dist(A, B) > 8 ? new[] { (A, Ctrl(K1)), (B, Ctrl(K2)) } : null;

        static PointF Cubic(PointF p0, PointF p1, PointF p2, PointF p3, float t)
        {
            float a = (1 - t) * (1 - t) * (1 - t), b = 3 * (1 - t) * (1 - t) * t, c = 3 * (1 - t) * t * t, d = t * t * t;
            return new PointF(a * p0.X + b * p1.X + c * p2.X + d * p3.X, a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y);
        }

        // ---- vlnění podél osy; u šipky vlna dobíhá před hlavou, aby hlava mířila po ose ----
        void WaveSpan(float L, out float s0, out float s1)
        {
            float hl = !Arrow ? 0 : Head == 3 ? Math.Min(BlockHalf * 3.2f, L * 0.6f) : Math.Min(HeadLen, L * (Head == 2 ? 0.45f : 0.8f));
            s0 = Arrow && Head == 2 ? hl : 0;
            s1 = Math.Max(s0, L - hl);
        }

        PointF[] Modulate(PointF[] spine, float chord)
        {
            var cum = Poly.Cum(spine);
            float L = cum[cum.Length - 1];
            WaveSpan(L, out float s0, out float s1);
            float span = s1 - s0, wl0 = Math.Max(4, Wave);
            if (span < wl0 * 0.75f || Math.Abs(Amp) < 0.25f) return spine;
            int k = Math.Max(1, (int)Math.Round(span / wl0));
            float wl = span / k, ramp = Math.Min(wl * 0.5f, span / 2);
            float Env(float s) { float x = Math.Max(0, Math.Min(1, Math.Min(s - s0, s1 - s) / ramp)); return x * x * (3 - 2 * x); }
            var res = new List<PointF>();
            for (float s = 0; s < s0; s += 2) res.Add(Poly.At(spine, cum, s));
            if (Form == 5)
            {
                float a = wl / (float)(2 * Math.PI);
                int per = Math.Max(24, Math.Min(160, (int)((2 * Math.PI * Math.Abs(Amp) + wl) / 1.5f)));
                int n = k * per;
                for (int i = 0; i <= n; i++)
                {
                    double th = 2 * Math.PI * i / per;
                    float x = s0 + (float)(a * th), b = Amp * Env(x);
                    float along = x - b * (float)Math.Sin(th), off = b * (float)Math.Cos(th);
                    res.Add(Poly.AtOffset(spine, cum, along, off));
                }
            }
            else
            {
                int per = Form == 4 ? 4 : Math.Max(16, Math.Min(96, (int)(wl / 1.5f)));
                int n = k * per;
                for (int i = 0; i <= n; i++)
                {
                    float f = (i % per) / (float)per, s = s0 + span * i / n;
                    float w = Form == 4 ? (f < 0.25f ? 4 * f : f < 0.75f ? 2 - 4 * f : 4 * f - 4) : (float)Math.Sin(2 * Math.PI * f);
                    res.Add(Poly.AtOffset(spine, cum, s, Amp * Env(s) * w));
                }
            }
            for (float s = s1 + 2; s < L; s += 2) res.Add(Poly.At(spine, cum, s));
            res.Add(B);
            res[0] = A;
            return res.ToArray();
        }

        protected override void Render(Graphics g, bool sil)
        {
            var c = sil ? Color.Black : C1;
            var geo = G();
            if (Dist(A, B) < 0.5f) { using (var br = new SolidBrush(c)) g.FillEllipse(br, A.X - Width / 2, A.Y - Width / 2, Width, Width); return; }
            if (geo.Shaft.Length >= 2)
                using (var pen = MakePen(c, Width, Dash))
                {
                    if (Arrow && Head != 1) pen.EndCap = LineCap.Flat;
                    if (Arrow && Head == 2) pen.StartCap = LineCap.Flat;
                    g.DrawLines(pen, geo.Shaft);
                }
            if (geo.Open != null) using (var pen = MakePen(c, Width)) g.DrawLines(pen, geo.Open);
            if (geo.Fills.Count > 0) using (var br = new SolidBrush(c)) foreach (var f in geo.Fills) g.FillPolygon(br, f, FillMode.Winding);
        }

        public override bool Hit(PointF p)
        {
            var path = G().Path;
            float tol = Width / 2 + HitTol + (Arrow ? (Head == 3 ? BlockHalf : HeadLen * 0.3f) : 0) + (Wavy ? Math.Abs(Amp) * 0.5f : 0);
            for (int i = 0; i + 1 < path.Length; i++) if (DistToSegment(p, path[i], path[i + 1]) <= tol) return true;
            return false;
        }

        public override RectangleF Frame() => RectangleF.Empty;

        // ---- táhla: 0 začátek, 1 konec, 2 prohnutí, 3 výška vln ----
        PointF BendPoint()
        {
            float len = Dist(A, B); var u = U; var n = N;
            float along = Form == 2 ? 0.2113f : 0.5f;
            return new PointF(A.X + u.X * along * len + n.X * Bend * len, A.Y + u.Y * along * len + n.Y * Bend * len);
        }

        PointF WavePoint(out PointF onSpine, out PointF normal)
        {
            var spine = Spine(); var cum = Poly.Cum(spine);
            float L = cum[cum.Length - 1];
            WaveSpan(L, out float s0, out float s1);
            float s = (s0 + s1) / 2;
            onSpine = Poly.At(spine, cum, s);
            normal = Poly.NormalAt(spine, cum, s);
            return new PointF(onSpine.X + normal.X * Amp, onSpine.Y + normal.Y * Amp);
        }

        public override IList<Handle> Handles()
        {
            var hs = new List<Handle> { new Handle(0, A, Cursors.Cross), new Handle(1, B, Cursors.Cross) };
            if (Form == 6 && Dist(A, B) > 8) { hs.Add(new Handle(4, Ctrl(K1), Cursors.Hand)); hs.Add(new Handle(5, Ctrl(K2), Cursors.Hand)); }
            else if (Form != 0 && Dist(A, B) > 8 || Form == 0 && Dist(A, B) > StraightBendMin) hs.Add(new Handle(2, BendPoint(), Cursors.Hand));
            if (Wavy && Dist(A, B) > 8) hs.Add(new Handle(3, WavePoint(out _, out _), Cursors.SizeNS));
            return hs;
        }

        public override void Drag(int id, PointF p, Keys mods)
        {
            if (id == 0) A = Snap(B, p, mods);
            else if (id == 1) B = Snap(A, p, mods);
            else if (id == 2)
            {
                if (Form == 0) Form = 1;    // rovná čára se prostředním táhlem ohne do oblouku (jako v Excalidraw a Snagitu)
                float len = Math.Max(1, Dist(A, B)); var u = U; var n = N;
                float along = Form == 2 ? 0.2113f : 0.5f;
                var basePt = new PointF(A.X + u.X * along * len, A.Y + u.Y * along * len);
                Bend = Math.Max(-1.5f, Math.Min(1.5f, ((p.X - basePt.X) * n.X + (p.Y - basePt.Y) * n.Y) / len));
                if ((mods & Keys.Shift) != 0) Bend = (float)Math.Round(Bend * 20) / 20;
                if (Form == 1 && Math.Abs(Bend) < StraightSnap) { Form = 0; Bend = 0; }   // zpátky skoro na přímku = zase rovná
            }
            else if (id == 4 || id == 5)
            {
                var k = Frac(p);
                k = new PointF(Math.Max(-3, Math.Min(4, k.X)), Math.Max(-3, Math.Min(3, k.Y)));
                if (id == 4) K1 = k; else K2 = k;
            }
            else if (id == 3)
            {
                WavePoint(out var on, out var nn);
                Amp = Math.Max(-200, Math.Min(200, (p.X - on.X) * nn.X + (p.Y - on.Y) * nn.Y));
                if (Math.Abs(Amp) < 1) Amp = Amp < 0 ? -1 : 1;
            }
        }

        public override void Move(float dx, float dy) { A = new PointF(A.X + dx, A.Y + dy); B = new PointF(B.X + dx, B.Y + dy); }
        public override bool IsEmpty => Dist(A, B) < 2;
    }

    /// <summary>Pomocné výpočty nad lomenou čarou: délka, bod podle délky oblouku, výřez, odsazení.</summary>
    static class Poly
    {
        public static float[] Cum(PointF[] p)
        {
            var c = new float[p.Length];
            for (int i = 1; i < p.Length; i++)
            {
                float dx = p[i].X - p[i - 1].X, dy = p[i].Y - p[i - 1].Y;
                c[i] = c[i - 1] + (float)Math.Sqrt(dx * dx + dy * dy);
            }
            return c;
        }

        static int Seg(float[] cum, float s)
        {
            int lo = 0, hi = cum.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (cum[m] <= s) lo = m; else hi = m; }
            return lo;
        }

        static PointF Tangent(PointF[] p, int i)
        {
            int j = Math.Min(p.Length - 1, i + 1); i = j - 1;
            float dx = p[j].X - p[i].X, dy = p[j].Y - p[i].Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            return d < 1e-5f ? new PointF(1, 0) : new PointF(dx / d, dy / d);
        }

        /// <summary>Bod ve vzdálenosti s od začátku; mimo rozsah pokračuje po krajní tečně.</summary>
        public static PointF At(PointF[] p, float[] cum, float s)
        {
            if (p.Length == 1) return p[0];
            int i = Seg(cum, Math.Max(0, Math.Min(cum[cum.Length - 1], s)));
            var t = Tangent(p, i);
            float rest = s - cum[i];
            return new PointF(p[i].X + t.X * rest, p[i].Y + t.Y * rest);
        }

        /// <summary>Normála „doleva“ ve vzdálenosti s (průměr sousedních úseků kvůli hladkosti).</summary>
        public static PointF NormalAt(PointF[] p, float[] cum, float s)
        {
            if (p.Length < 2) return new PointF(0, -1);
            int i = Seg(cum, Math.Max(0, Math.Min(cum[cum.Length - 1], s)));
            var t = Tangent(p, i);
            float segLen = cum[Math.Min(cum.Length - 1, i + 1)] - cum[i];
            if (segLen > 1e-4f)
            {
                float f = (s - cum[i]) / segLen;
                var t2 = f > 0.5f ? Tangent(p, Math.Min(p.Length - 2, i + 1)) : Tangent(p, Math.Max(0, i - 1));
                float w = f > 0.5f ? f - 0.5f : 0.5f - f;
                t = new PointF(t.X * (1 - w) + t2.X * w, t.Y * (1 - w) + t2.Y * w);
                float d = (float)Math.Sqrt(t.X * t.X + t.Y * t.Y);
                if (d > 1e-5f) t = new PointF(t.X / d, t.Y / d);
            }
            return new PointF(t.Y, -t.X);
        }

        public static PointF AtOffset(PointF[] p, float[] cum, float s, float off)
        {
            var q = At(p, cum, s); var n = NormalAt(p, cum, s);
            return new PointF(q.X + n.X * off, q.Y + n.Y * off);
        }

        /// <summary>Část lomené čáry mezi délkami a a b.</summary>
        public static PointF[] Cut(PointF[] p, float[] cum, float a, float b)
        {
            float L = cum[cum.Length - 1];
            a = Math.Max(0, a); b = Math.Min(L, b);
            if (b <= a) return new PointF[0];
            var res = new List<PointF> { At(p, cum, a) };
            for (int i = 0; i < p.Length; i++) if (cum[i] > a && cum[i] < b) res.Add(p[i]);
            res.Add(At(p, cum, b));
            return res.ToArray();
        }

        /// <summary>Rovnoběžka ve vzdálenosti d (kladná = doleva).</summary>
        public static PointF[] Offset(PointF[] p, float d)
        {
            var res = new PointF[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                var a = Tangent(p, Math.Max(0, i - 1)); var b = Tangent(p, Math.Min(p.Length - 2, i));
                var t = new PointF(a.X + b.X, a.Y + b.Y);
                float l = (float)Math.Sqrt(t.X * t.X + t.Y * t.Y);
                t = l < 1e-5f ? b : new PointF(t.X / l, t.Y / l);
                res[i] = new PointF(p[i].X - t.Y * d, p[i].Y + t.X * d);
            }
            return res;
        }

        public static RectangleF Bounds(IEnumerable<PointF> pts)
        {
            float l = float.MaxValue, t = float.MaxValue, r = float.MinValue, b = float.MinValue;
            foreach (var p in pts) { if (p.X < l) l = p.X; if (p.Y < t) t = p.Y; if (p.X > r) r = p.X; if (p.Y > b) b = p.Y; }
            return l > r ? RectangleF.Empty : RectangleF.FromLTRB(l, t, r, b);
        }
    }
}
