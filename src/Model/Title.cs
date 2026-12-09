// Nadpis: výrazné stylizované písmo (plakát, neon, razítko, komiks, duha, 3D, páska, obrys); píše se jako text.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace PaintBoy.Model
{
    sealed class TitleObj : TextObj
    {
        public int Style;
        public static readonly string[] Styles = { "Plakát", "Neon", "Razítko", "Komiks", "Duha", "3D", "Páska", "Obrys" };
        public static readonly string[] StyleFonts = { "Impact", "Segoe UI", "Consolas", "Comic Sans MS", "Segoe UI", "Impact", "Segoe UI", "Georgia" };
        const float StampAngle = -6;

        public TitleObj() { Width = 0; Back = 0; }
        public override string Kind => "Nadpis";
        public override string Icon => "title";
        bool Rotated => Style == 2 && !Editing;

        SizeF Pad()
        {
            switch (Style)
            {
                case 0: return new SizeF(Px * 0.14f + 6, Px * 0.14f + 6);
                case 1: return new SizeF(Px * 0.45f + 4, Px * 0.45f + 4);
                case 2: return new SizeF(Px * 0.42f + 6, Px * 0.26f + 6);
                case 3: return new SizeF(Px * 0.18f + 6, Px * 0.18f + 6);
                case 4: return new SizeF(Px * 0.08f + 3, Px * 0.08f + 3);
                case 5: return new SizeF(Px * 0.16f + 4, Px * 0.16f + 4);
                case 6: return new SizeF(Px * 0.8f + 6, Px * 0.22f + 5);
                default: return new SizeF(Px * 0.06f + 3, Px * 0.06f + 3);
            }
        }

        RectangleF Padded() { var p = Pad(); return RectangleF.Inflate(TextRect(), p.Width, p.Height); }

        public override RectangleF Frame() => Padded();

        public override RectangleF Extent()
        {
            var e = Padded();
            if (!Rotated) return e;
            var c = new PointF(e.X + e.Width / 2, e.Y + e.Height / 2);
            double a = StampAngle * Math.PI / 180;
            float cos = (float)Math.Abs(Math.Cos(a)), sin = (float)Math.Abs(Math.Sin(a));
            float w = e.Width * cos + e.Height * sin, h = e.Width * sin + e.Height * cos;
            return new RectangleF(c.X - w / 2, c.Y - h / 2, w, h);
        }

        GraphicsPath TextPath()
        {
            var p = new GraphicsPath(FillMode.Winding);
            var f = Font; var ls = Layout(); float lh = LineH;
            for (int i = 0; i < ls.Count; i++)
                if (ls[i].S.Length > 0) p.AddString(ls[i].S, f.FontFamily, (int)f.Style, f.Size, new PointF(Pos.X, Pos.Y + i * lh), Fonts.Format);
            return p;
        }

        static Color Mix(Color a, Color b, float t) =>
            Color.FromArgb(a.A, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

        static void Shifted(Graphics g, GraphicsPath p, float dx, float dy, Brush br)
        {
            using (var q = (GraphicsPath)p.Clone())
            using (var m = new Matrix()) { m.Translate(dx, dy); q.Transform(m); g.FillPath(br, q); }
        }

        protected override void Render(Graphics g, bool sil)
        {
            if (IsEmpty) return;
            var state = g.Save();
            if (Rotated)
            {
                var e = Padded();
                g.TranslateTransform(e.X + e.Width / 2, e.Y + e.Height / 2);
                g.RotateTransform(StampAngle);
                g.TranslateTransform(-(e.X + e.Width / 2), -(e.Y + e.Height / 2));
            }
            using (var path = TextPath())
            {
                if (sil) { g.FillPath(Brushes.Black, path); g.Restore(state); return; }
                var t = TextRect();
                switch (Style)
                {
                    case 0:   // plakát: obrys barvou 2, výplň barvou 1, měkký stín
                        using (var sh = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) Shifted(g, path, Px * 0.05f + 2, Px * 0.05f + 2, sh);
                        using (var pen = new Pen(C2, Px * 0.16f + 2) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                        using (var br = new SolidBrush(C1)) g.FillPath(br, path);
                        break;
                    case 1:   // neon: záře barvou 1, světlé jádro
                        for (int i = 4; i >= 1; i--)
                            using (var pen = new Pen(Color.FromArgb(46, C1), Px * 0.1f * i + 2) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                        using (var br = new SolidBrush(Mix(C1, Color.White, 0.8f))) g.FillPath(br, path);
                        using (var pen = new Pen(C1, Px * 0.025f + 1) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                        break;
                    case 2:   // razítko: poloprůhledná barva 1, dvojitý rámeček, pootočené
                    {
                        var c = Color.FromArgb(225, C1);
                        using (var br = new SolidBrush(c)) g.FillPath(br, path);
                        using (var outer = new GraphicsPath()) using (var inner = new GraphicsPath())
                        {
                            BoxObj.AddRound(outer, RectangleF.Inflate(t, Px * 0.3f + 4, Px * 0.15f + 4), Px * 0.12f + 2);
                            BoxObj.AddRound(inner, RectangleF.Inflate(t, Px * 0.18f + 2, Px * 0.06f + 2), Px * 0.08f + 1);
                            using (var pen = new Pen(c, Px * 0.08f + 2)) g.DrawPath(pen, outer);
                            using (var pen = new Pen(c, Px * 0.03f + 1)) g.DrawPath(pen, inner);
                        }
                        break;
                    }
                    case 3:   // komiks: tvrdý černý stín, černý obrys, výplň barvou 1
                        Shifted(g, path, Px * 0.07f + 2, Px * 0.07f + 2, Brushes.Black);
                        using (var pen = new Pen(Color.Black, Px * 0.12f + 2) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                        using (var br = new SolidBrush(C1)) g.FillPath(br, path);
                        break;
                    case 4:   // duha
                    {
                        using (var pen = new Pen(Color.FromArgb(45, 45, 45), Px * 0.08f + 2) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                        var gr = RectangleF.Inflate(t, 2, 2);
                        using (var br = new LinearGradientBrush(gr, Color.Red, Color.Violet, LinearGradientMode.Horizontal))
                        {
                            br.InterpolationColors = new ColorBlend
                            {
                                Colors = new[] { Color.FromArgb(228, 3, 3), Color.FromArgb(255, 140, 0), Color.FromArgb(255, 237, 0), Color.FromArgb(0, 128, 38), Color.FromArgb(0, 77, 255), Color.FromArgb(117, 7, 135) },
                                Positions = new[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f },
                            };
                            g.FillPath(br, path);
                        }
                        break;
                    }
                    case 5:   // 3D: vytažení tmavší barvou 1
                    {
                        int depth = Math.Max(2, (int)(Px * 0.1f + 2));
                        using (var br = new SolidBrush(Mix(C1, Color.Black, 0.45f)))
                            for (int i = depth; i >= 1; i--) Shifted(g, path, i, i, br);
                        using (var br = new SolidBrush(C1)) g.FillPath(br, path);
                        using (var pen = new Pen(Mix(C1, Color.Black, 0.6f), Px * 0.02f + 1) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                        break;
                    }
                    case 6:   // páska: pruh barvou 1 s vykrojenými konci, text kontrastní barvou
                    {
                        float px = Px * 0.35f + 4, py = Px * 0.12f + 3, notch = Px * 0.3f + 2;
                        var r = RectangleF.Inflate(t, px, py);
                        float cy = r.Y + r.Height / 2;
                        var band = new[] { new PointF(r.Left - notch, r.Top), new PointF(r.Right + notch, r.Top), new PointF(r.Right, cy), new PointF(r.Right + notch, r.Bottom), new PointF(r.Left - notch, r.Bottom), new PointF(r.Left, cy) };
                        using (var br = new SolidBrush(C1)) g.FillPolygon(br, band);
                        using (var br = new SolidBrush(Contrast(C1))) g.FillPath(br, path);
                        break;
                    }
                    default:  // obrys
                        using (var pen = new Pen(C1, Px * 0.05f + 1.5f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                        break;
                }
            }
            g.Restore(state);
        }

        public override bool Hit(PointF p) => RectangleF.Inflate(Extent(), HitTol, HitTol).Contains(p);

        public override IList<Handle> Handles()
        {
            var e = Padded();
            return new[] { new Handle(0, new PointF(e.Left, e.Top), System.Windows.Forms.Cursors.SizeAll), new Handle(1, new PointF(e.Right, e.Top + e.Height / 2), System.Windows.Forms.Cursors.SizeWE) };
        }

        public override void Drag(int id, PointF p, System.Windows.Forms.Keys mods)
        {
            var pad = Pad();
            if (id == 0) Pos = new PointF(p.X + pad.Width, p.Y + pad.Height);
            else Wrap = Math.Max(Px * 2, p.X - pad.Width - Pos.X);
        }
    }
}
