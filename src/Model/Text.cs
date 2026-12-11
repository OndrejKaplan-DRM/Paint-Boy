// Text a bublina: rozložení řádků se zalomením, kurzor, podklad a obrys, bublina podle velikosti textu.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace PaintBoy.Model
{
    class TextObj : Obj
    {
        public PointF Pos;                  // levý horní roh textu
        public string Text = "";
        public string FontName = "Segoe UI";
        public float SizePt = 14;
        public bool Bold, Italic;
        public int Back;                    // 0 bez, 1 podklad barvou 2, 2 obrys písmen barvou 2
        public float Wrap;                  // šířka zalomení v px (0 = jen Enter)
        public int Caret;
        public bool Editing;

        public float Px => SizePt * 96f / 72f;
        public Font Font => Fonts.Get(FontName, Px, Bold, Italic);
        public float LineH => Fonts.LineHeight(Font);
        public override string Kind => "Text";
        public override string Label => Kind + " „" + Short(Text) + "“";
        public override string Icon => "text";
        public override bool IsEmpty => string.IsNullOrWhiteSpace(Text);

        protected static string Short(string s)
        {
            s = (s ?? "").Replace('\n', ' ').Trim();
            return s.Length <= 18 ? s : s.Substring(0, 17) + "…";
        }

        public struct Line { public string S; public int Start; public float W; }

        string layoutKey; List<Line> layout;

        public List<Line> Layout()
        {
            var f = Font;
            string key = Text + "\u0001" + f.Name + f.Size + f.Style + Wrap;
            if (key == layoutKey) return layout;
            var res = new List<Line>();
            int idx = 0;
            foreach (var para in Text.Split('\n'))
            {
                if (Wrap <= 0 || para.Length == 0) res.Add(new Line { S = para, Start = idx, W = Fonts.Width(para, f) });
                else WrapPara(para, idx, f, res);
                idx += para.Length + 1;
            }
            layoutKey = key; layout = res;
            return res;
        }

        void WrapPara(string para, int offset, Font f, List<Line> res)
        {
            var tokens = new List<string>();
            int i = 0;
            while (i < para.Length)
            {
                int j = i;
                while (j < para.Length && para[j] != ' ') j++;
                while (j < para.Length && para[j] == ' ') j++;
                tokens.Add(para.Substring(i, j - i));
                i = j;
            }
            string cur = ""; int start = 0, pos = 0;
            foreach (var t in tokens)
            {
                if (cur.Length > 0 && Fonts.Width((cur + t).TrimEnd(), f) > Wrap)
                {
                    res.Add(new Line { S = cur, Start = offset + start, W = Fonts.Width(cur.TrimEnd(), f) });
                    start = pos; cur = "";
                }
                cur += t; pos += t.Length;
                while (Fonts.Width(cur.TrimEnd(), f) > Wrap && cur.TrimEnd().Length > 1)
                {
                    int k = cur.Length - 1;
                    while (k > 1 && Fonts.Width(cur.Substring(0, k), f) > Wrap) k--;
                    res.Add(new Line { S = cur.Substring(0, k), Start = offset + start, W = Fonts.Width(cur.Substring(0, k), f) });
                    start += k; cur = cur.Substring(k);
                }
            }
            res.Add(new Line { S = cur, Start = offset + start, W = Fonts.Width(cur.TrimEnd(), f) });
        }

        public SizeF TextSize()
        {
            var ls = Layout();
            float w = Math.Max(Px * 0.6f, ls.Count == 0 ? 0 : ls.Max(l => l.W));
            return new SizeF((float)Math.Ceiling(w), (float)Math.Ceiling(Math.Max(1, ls.Count) * LineH));
        }

        public RectangleF TextRect() => new RectangleF(Pos, TextSize());
        float BackPad => Back == 1 ? Px * 0.22f + 3 : Back == 2 ? Math.Max(2, Px * 0.12f) : 0;

        public override RectangleF Extent() => RectangleF.Inflate(TextRect(), BackPad, BackPad);

        public TextObj() { Width = 0; }

        /// <summary>Písmena mohou přesahovat změřenou šířku (kurzíva, diakritika, symboly z jiného písma): rezerva pro historii.</summary>
        public override Rectangle Bounds() => Rectangle.Inflate(base.Bounds(), (int)(Px * 0.3f) + 2, (int)(Px * 0.2f) + 2);

        protected override void Render(Graphics g, bool sil)
        {
            if (IsEmpty && !Editing) return;
            var f = Font;
            var r = TextRect();
            if (Back == 1 && !IsEmpty)
                using (var br = new SolidBrush(sil ? Color.Black : C2)) g.FillRectangle(br, RectangleF.Inflate(r, BackPad, BackPad * 0.8f));
            DrawLines(g, f, sil ? Color.Black : C1, sil ? Color.Empty : Back == 2 ? C2 : Color.Empty);
        }

        protected void DrawLines(Graphics g, Font f, Color fore, Color halo)
        {
            // Ostré písmo (Ondřej 2026-12-10: „rozmazané, nevýrazné“): bez posunu o půl pixelu a s lineárním mícháním.
            // Míchání s gamou (HighQuality) ve Windows zesvětlí vyhlazené okraje tenkých písmen; porovnání text-ostrost.png z CI.
            var state = g.Save();
            g.PixelOffsetMode = PixelOffsetMode.None;
            g.CompositingQuality = CompositingQuality.AssumeLinear;
            try { DrawLinesCore(g, f, fore, halo); } finally { g.Restore(state); }
        }

        void DrawLinesCore(Graphics g, Font f, Color fore, Color halo)
        {
            var ls = Layout();
            float lh = LineH;
            if (!halo.IsEmpty)
                using (var pen = new Pen(halo, Math.Max(1.4f, Px * 0.065f)) { LineJoin = LineJoin.Round })       // tenký obrys: písmo zůstane barvou 1 (0.3: tlustý obrys přebil tenká písmena)
                using (var path = new GraphicsPath())
                {
                    for (int i = 0; i < ls.Count; i++)
                        if (ls[i].S.Length > 0) path.AddString(ls[i].S, f.FontFamily, (int)f.Style, f.Size, new PointF(Pos.X, Pos.Y + i * lh), Fonts.Format);
                    g.DrawPath(pen, path);
                }
            using (var br = new SolidBrush(fore))
                for (int i = 0; i < ls.Count; i++)
                    if (ls[i].S.Length > 0) g.DrawString(ls[i].S, f, br, new PointF(Pos.X, Pos.Y + i * lh), Fonts.Format);
        }

        // ---- psaní ----
        int LineOf(int caret)
        {
            var ls = Layout();
            for (int i = ls.Count - 1; i >= 0; i--) if (caret >= ls[i].Start) return i;
            return 0;
        }

        public RectangleF CaretRect()
        {
            var ls = Layout();
            int k = LineOf(Caret);
            var l = ls[k];
            int n = Math.Max(0, Math.Min(l.S.Length, Caret - l.Start));
            float x = Pos.X + Fonts.Width(l.S.Substring(0, n), Font);
            return new RectangleF(x, Pos.Y + k * LineH, Math.Max(1, Px / 14f), LineH);
        }

        public int CaretFromPoint(PointF p)
        {
            var ls = Layout();
            int k = Math.Max(0, Math.Min(ls.Count - 1, (int)Math.Floor((p.Y - Pos.Y) / LineH)));
            return ls[k].Start + IndexAtX(ls[k], p.X - Pos.X);
        }

        int IndexAtX(Line l, float x)
        {
            var f = Font; float prev = 0;
            for (int i = 1; i <= l.S.Length; i++)
            {
                float w = Fonts.Width(l.S.Substring(0, i), f);
                if (x < (prev + w) / 2) return i - 1;
                prev = w;
            }
            return l.S.TrimEnd().Length < l.S.Length && LineEndsWrapped(l) ? l.S.TrimEnd().Length : l.S.Length;
        }

        bool LineEndsWrapped(Line l) => l.Start + l.S.Length < Text.Length && Text[l.Start + l.S.Length] != '\n';

        public void Insert(string s)
        {
            s = (s ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace('\t', ' ');
            Caret = Math.Max(0, Math.Min(Text.Length, Caret));
            Text = Text.Insert(Caret, s);
            Caret += s.Length;
        }

        public void Backspace() { if (Caret > 0) { Text = Text.Remove(Caret - 1, 1); Caret--; } }
        public void DeleteChar() { if (Caret < Text.Length) Text = Text.Remove(Caret, 1); }
        public void CaretBy(int d) => Caret = Math.Max(0, Math.Min(Text.Length, Caret + d));

        public void CaretHomeEnd(bool end)
        {
            var ls = Layout(); var l = ls[LineOf(Caret)];
            Caret = end ? l.Start + (LineEndsWrapped(l) ? l.S.TrimEnd().Length : l.S.Length) : l.Start;
        }

        public void CaretLine(int d)
        {
            var ls = Layout(); int k = LineOf(Caret), t = k + d;
            if (t < 0 || t >= ls.Count) { Caret = t < 0 ? 0 : Text.Length; return; }
            float x = CaretRect().X - Pos.X;
            Caret = ls[t].Start + IndexAtX(ls[t], x);
        }

        public override bool Hit(PointF p) => RectangleF.Inflate(Frame(), HitTol, HitTol).Contains(p);

        /// <summary>Rámeček a táhla s odstupem od písmen, ať při psaní nic nepřekrývá text (Ondřej 2026-12-10).</summary>
        protected float EditPad => Math.Max(5, Px * 0.2f);
        public override RectangleF Frame() => RectangleF.Inflate(Extent(), EditPad, EditPad * 0.6f);

        public override IList<Handle> Handles()
        {
            var e = Frame();
            return new[] { new Handle(0, new PointF(e.Left, e.Top), Cursors.SizeAll), new Handle(1, new PointF(e.Right, e.Top + e.Height / 2), Cursors.SizeWE) };
        }

        public override void Drag(int id, PointF p, Keys mods)
        {
            var f = Frame();
            if (id == 0) Pos = new PointF(p.X + (Pos.X - f.Left), p.Y + (Pos.Y - f.Top));
            else Wrap = Math.Max(Px * 2, p.X - (f.Right - Extent().Right) - Pos.X);
        }

        public override void Move(float dx, float dy) => Pos = new PointF(Pos.X + dx, Pos.Y + dy);
        public override Obj Clone() { var o = (TextObj)base.Clone(); o.Editing = false; o.layoutKey = null; return o; }
    }

    class BubbleObj : TextObj
    {
        public PointF Tail;
        public int Style;                   // 0 zaoblená, 1 ovál, 2 obdélník, 3 myšlenka
        public static readonly string[] Styles = { "Zaoblená", "Ovál", "Obdélník", "Myšlenka" };

        public override string Kind => "Bublina";
        public override string Icon => "bubble";
        protected float Pad => Math.Max(6, Px * 0.6f);
        bool Oval => Style == 1 || Style == 3;

        public RectangleF Body()
        {
            var t = TextRect();
            float w = t.Width + Pad * 2, h = t.Height + Pad * 1.5f;
            if (Oval) { w = t.Width * 1.42f + Pad * 1.6f; h = t.Height * 1.42f + Pad * 1.2f; }
            w = Math.Max(w, 44); h = Math.Max(h, 30);
            float cx = t.X + t.Width / 2, cy = t.Y + t.Height / 2;
            return new RectangleF(cx - w / 2, cy - h / 2, w, h);
        }

        public override RectangleF Frame() => Body();

        public override RectangleF Extent()
        {
            var b = Body();
            var e = RectangleF.Union(b, new RectangleF(Tail.X - 1, Tail.Y - 1, 2, 2));
            foreach (var (c, r) in Dots(b)) e = RectangleF.Union(e, new RectangleF(c.X - r, c.Y - r, r * 2, r * 2));    // kroužky myšlenky trčí do stran i za špičku
            return e;
        }

        /// <summary>Kroužky myšlenkové bubliny mezi okrajem oválu a špičkou (střed, poloměr); žádné, když špička leží v těle.
        /// Jediné místo: kreslení i meze objektu (jinak po Zpět zůstanou zbytky kroužků).</summary>
        List<(PointF c, float r)> Dots(RectangleF r)
        {
            var res = new List<(PointF, float)>();
            if (Style != 3 || RectangleF.Inflate(r, -2, -2).Contains(Tail)) return res;
            float a = r.Width / 2, b = r.Height / 2, cx = r.X + a, cy = r.Y + b;
            double t0 = Math.Atan2((Tail.Y - cy) / b, (Tail.X - cx) / a);
            var e = new PointF(cx + (float)(a * Math.Cos(t0)), cy + (float)(b * Math.Sin(t0)));
            for (int i = 1; i <= 2; i++)
            {
                float k = i == 1 ? 0.38f : 0.75f, rr = i == 1 ? Px * 0.32f + 3 : Px * 0.2f + 2;
                res.Add((new PointF(e.X + (Tail.X - e.X) * k, e.Y + (Tail.Y - e.Y) * k), rr));
            }
            return res;
        }

        protected override void Render(Graphics g, bool sil)
        {
            using (var path = Shape())
            {
                using (var br = new SolidBrush(sil ? Color.Black : C2)) g.FillPath(br, path);
                if (Width > 0) using (var pen = MakePen(sil ? Color.Black : C1, Width)) g.DrawPath(pen, path);
            }
            if (!sil) DrawLines(g, Font, C1, Color.Empty);
        }

        GraphicsPath Shape()
        {
            var p = new GraphicsPath();
            var r = Body();
            bool inside = RectangleF.Inflate(r, -2, -2).Contains(Tail);
            if (Oval) { OvalShape(p, r, inside); return p; }
            float rad = Style == 0 ? Math.Min(14, Math.Min(r.Width, r.Height) / 2.5f) : 0;
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            float nx = (Tail.X - cx) / (r.Width / 2), ny = (Tail.Y - cy) / (r.Height / 2);
            int side = inside ? -1 : Math.Abs(nx) > Math.Abs(ny) ? (nx > 0 ? 1 : 3) : (ny > 0 ? 2 : 0);   // 0 nahoře, 1 vpravo, 2 dole, 3 vlevo
            float horizontal = Math.Max(10, Math.Min(28, r.Width * 0.22f)), vertical = Math.Max(10, Math.Min(24, r.Height * 0.3f));
            float bw = side == 1 || side == 3 ? vertical : horizontal;
            float Clamp(float v, float lo, float hi) => lo > hi ? (lo + hi) / 2 : Math.Max(lo, Math.Min(hi, v));
            float bx = Clamp(cx + (Tail.X - cx) * 0.35f, r.Left + rad + bw / 2 + 1, r.Right - rad - bw / 2 - 1);
            float by = Clamp(cy + (Tail.Y - cy) * 0.35f, r.Top + rad + bw / 2 + 1, r.Bottom - rad - bw / 2 - 1);
            var pts = new List<PointF>();
            void Edge(int s, PointF a, PointF b)
            {
                pts.Add(a);
                if (s == side)
                {
                    if (s == 0) { pts.Add(new PointF(bx - bw / 2, r.Top)); pts.Add(Tail); pts.Add(new PointF(bx + bw / 2, r.Top)); }
                    if (s == 1) { pts.Add(new PointF(r.Right, by - bw / 2)); pts.Add(Tail); pts.Add(new PointF(r.Right, by + bw / 2)); }
                    if (s == 2) { pts.Add(new PointF(bx + bw / 2, r.Bottom)); pts.Add(Tail); pts.Add(new PointF(bx - bw / 2, r.Bottom)); }
                    if (s == 3) { pts.Add(new PointF(r.Left, by + bw / 2)); pts.Add(Tail); pts.Add(new PointF(r.Left, by - bw / 2)); }
                }
                pts.Add(b);
            }
            void Flush() { if (pts.Count > 1) p.AddLines(pts.ToArray()); pts.Clear(); }
            float d = rad * 2;
            Edge(0, new PointF(r.Left + rad, r.Top), new PointF(r.Right - rad, r.Top)); Flush();
            if (d > 0) p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            Edge(1, new PointF(r.Right, r.Top + rad), new PointF(r.Right, r.Bottom - rad)); Flush();
            if (d > 0) p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            Edge(2, new PointF(r.Right - rad, r.Bottom), new PointF(r.Left + rad, r.Bottom)); Flush();
            if (d > 0) p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            Edge(3, new PointF(r.Left, r.Bottom - rad), new PointF(r.Left, r.Top + rad)); Flush();
            if (d > 0) p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.CloseFigure();
            return p;
        }

        void OvalShape(GraphicsPath p, RectangleF r, bool inside)
        {
            float a = r.Width / 2, b = r.Height / 2, cx = r.X + a, cy = r.Y + b;
            if (inside) { p.AddEllipse(r); return; }
            double t0 = Math.Atan2((Tail.Y - cy) / b, (Tail.X - cx) / a);
            PointF E(double t) => new PointF(cx + (float)(a * Math.Cos(t)), cy + (float)(b * Math.Sin(t)));
            if (Style == 3)
            {
                p.AddEllipse(r);
                foreach (var (c, rr) in Dots(r)) p.AddEllipse(c.X - rr, c.Y - rr, rr * 2, rr * 2);
                return;
            }
            double delta = Math.Min(0.35, Math.Max(0.12, 12 / Math.Max(10, Math.Min(a, b))));
            var p1 = E(t0 - delta); var p2 = E(t0 + delta);
            double g1 = Math.Atan2(p1.Y - cy, p1.X - cx) * 180 / Math.PI, g2 = Math.Atan2(p2.Y - cy, p2.X - cx) * 180 / Math.PI;
            double sweep = ((g1 - g2) % 360 + 360) % 360;
            p.AddArc(r, (float)g2, (float)sweep);
            p.AddLine(p1, Tail);
            p.AddLine(Tail, p2);
            p.CloseFigure();
        }

        public override bool Hit(PointF p) =>
            RectangleF.Inflate(Body(), HitTol, HitTol).Contains(p) || DistToSegment(p, Tail, Center(Body())) < HitTol * 2 && Dist(p, Tail) < Dist(Center(Body()), Tail);

        static PointF Center(RectangleF r) => new PointF(r.X + r.Width / 2, r.Y + r.Height / 2);

        public override Rectangle Bounds()
        {
            var e = WithShadow(RectangleF.Inflate(Extent(), Width / 2 + 3, Width / 2 + 3));
            return Rectangle.FromLTRB((int)Math.Floor(e.Left), (int)Math.Floor(e.Top), (int)Math.Ceiling(e.Right) + 1, (int)Math.Ceiling(e.Bottom) + 1);
        }

        public override IList<Handle> Handles()
        {
            var b = Body();
            return new[]
            {
                new Handle(0, new PointF(b.Left, b.Top), Cursors.SizeAll),
                new Handle(1, new PointF(b.Right, b.Top + b.Height / 2), Cursors.SizeWE),
                new Handle(2, Tail, Cursors.Cross),
            };
        }

        public override void Drag(int id, PointF p, Keys mods)
        {
            if (id == 2) { Tail = p; return; }
            if (id == 0) { var b = Body(); Move(p.X - b.Left, p.Y - b.Top); return; }
            Wrap = Math.Max(Px * 3, p.X - Pos.X - Pad);
        }
    }
}
