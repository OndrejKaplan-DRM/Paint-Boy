// Popisek: rámeček kolem místa + bublina s textem, ocas míří k rámečku.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using PaintBoy.Core;

namespace PaintBoy.Model
{
    /// <summary>Popisek: rámeček Target a bublina; ocas bubliny vede k nejbližšímu bodu rámečku.</summary>
    sealed class CalloutObj : BubbleObj
    {
        public RectangleF Target;
        public float FrameWidth = 3;
        public bool Round;

        public override string Kind => "Popisek";
        public override string Icon => "callout";
        bool HasBubble => !string.IsNullOrWhiteSpace(Text) || Editing;
        public override bool IsEmpty => Target.Width < 3 && Target.Height < 3 && string.IsNullOrWhiteSpace(Text);

        /// <summary>Kam míří ocas: bod rámečku nejblíž středu bubliny (je-li střed uvnitř, nejbližší hrana).</summary>
        public PointF Anchor()
        {
            var b = Body();
            var c = new PointF(b.X + b.Width / 2, b.Y + b.Height / 2);
            var r = Target;
            if (!r.Contains(c)) return new PointF(Math.Max(r.Left, Math.Min(r.Right, c.X)), Math.Max(r.Top, Math.Min(r.Bottom, c.Y)));
            float dl = c.X - r.Left, dr = r.Right - c.X, dt = c.Y - r.Top, db = r.Bottom - c.Y, m = Math.Min(Math.Min(dl, dr), Math.Min(dt, db));
            return m == dl ? new PointF(r.Left, c.Y) : m == dr ? new PointF(r.Right, c.Y) : m == dt ? new PointF(c.X, r.Top) : new PointF(c.X, r.Bottom);
        }

        void Sync() => Tail = Anchor();

        public override RectangleF Extent()
        {
            Sync();
            return RectangleF.Union(base.Extent(), Target);
        }

        public override Rectangle Bounds()
        {
            Sync();
            var e = WithShadow(RectangleF.Union(RectangleF.Inflate(base.Extent(), Width / 2 + 3, Width / 2 + 3), RectangleF.Inflate(Target, FrameWidth / 2 + 3, FrameWidth / 2 + 3)));
            return Rectangle.FromLTRB((int)Math.Floor(e.Left), (int)Math.Floor(e.Top), (int)Math.Ceiling(e.Right) + 1, (int)Math.Ceiling(e.Bottom) + 1);
        }

        protected override void Render(Graphics g, bool sil)
        {
            Sync();
            if (Target.Width >= 1 && Target.Height >= 1)
                using (var pen = MakePen(sil ? Color.Black : C1, FrameWidth, 0, Round))
                {
                    if (Round) using (var p = RoundRect(Target, Math.Min(12, Math.Min(Target.Width, Target.Height) / 3))) g.DrawPath(pen, p);
                    else g.DrawRectangle(pen, Target.X, Target.Y, Target.Width, Target.Height);
                }
            if (HasBubble) base.Render(g, sil);
        }

        static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Max(1, rad * 2);
            p.AddArc(r.Left, r.Top, d, d, 180, 90); p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public override bool Hit(PointF p)
        {
            Sync();
            if (HasBubble && base.Hit(p)) return true;
            float t = FrameWidth / 2 + HitTol;
            var o = RectangleF.Inflate(Target, t, t); var i = RectangleF.Inflate(Target, -t, -t);
            return o.Contains(p) && !(i.Width > 0 && i.Height > 0 && i.Contains(p));
        }

        public override IList<Handle> Handles()
        {
            var list = new List<Handle>();
            if (HasBubble) foreach (var h in base.Handles()) if (h.Id != 2) list.Add(h);     // ocas se řídí rámečkem
            foreach (var h in BoxHandles(Target)) list.Add(new Handle(20 + h.Id, h.P, h.Cursor));
            return list;
        }

        public override void Drag(int id, PointF p, Keys mods)
        {
            if (id >= 20) { Target = DragBox(Target, id - 20, p, mods); return; }
            base.Drag(id, p, mods);
        }

        public override void Move(float dx, float dy) { base.Move(dx, dy); Target.Offset(dx, dy); }
        public override string Label => string.IsNullOrWhiteSpace(Text) ? "Rámeček" : base.Label.Replace(base.Kind, Kind);
    }
}
