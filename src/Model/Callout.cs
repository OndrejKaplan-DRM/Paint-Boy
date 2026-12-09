// Popisek (rámeček kolem místa + bublina s textem, ocas míří k rámečku) a lupa (zvětšený výřez v kroužku).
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

    /// <summary>Lupa: zdrojový kroužek S (poloměr Rs) zvětšený do kruhu D (poloměr Rd); spojnice mezi nimi.</summary>
    sealed class MagnifierObj : Obj
    {
        public PointF S, D;
        public float Rs = 40, Rd = 80;
        Bitmap src; int sx, sy;

        public MagnifierObj() { Width = 3; C2 = Color.White; }
        public float Zoom => Rd / Math.Max(1, Rs);
        public override string Kind => "Lupa";
        public override string Label => $"Lupa {Math.Round(Zoom * 100)} %";
        public override string Icon => "magnifier";
        static RectangleF Circle(PointF c, float r) => new RectangleF(c.X - r, c.Y - r, 2 * r, 2 * r);

        public override RectangleF Extent() => RectangleF.Union(Circle(S, Rs), Circle(D, Rd));

        /// <summary>Spojnice od okraje zdroje k okraji lupy (prázdná, když se kruhy překrývají).</summary>
        (PointF a, PointF b)? Link()
        {
            float dx = D.X - S.X, dy = D.Y - S.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len <= Rs + Rd + 2) return null;
            float ux = dx / len, uy = dy / len;
            return (new PointF(S.X + ux * Rs, S.Y + uy * Rs), new PointF(D.X - ux * Rd, D.Y - uy * Rd));
        }

        /// <summary>Nejdřív si vezme pixely zdroje (pod lupou jsou původní, krok je vrácený), pak kreslí.</summary>
        public override void Paint(Bitmap target)
        {
            int n = (int)Math.Ceiling(2 * Rs) + 4;
            sx = (int)Math.Floor(S.X - Rs) - 2; sy = (int)Math.Floor(S.Y - Rs) - 2;
            src = new Bitmap(Math.Max(1, n), Math.Max(1, n), PixelFormat.Format32bppArgb);
            var part = Rectangle.Intersect(new Rectangle(sx, sy, n, n), Raster.Bounds(target));
            if (part.Width > 0 && part.Height > 0) using (var piece = Raster.Copy(target, part)) Raster.Put(src, piece, part.X - sx, part.Y - sy);
            try { base.Paint(target); }
            finally { src.Dispose(); src = null; }
        }

        protected override void Render(Graphics g, bool sil)
        {
            var dr = Circle(D, Rd);
            if (sil) using (var b = new SolidBrush(Color.Black)) g.FillEllipse(b, dr);
            else
            {
                var state = g.Save();
                using (var clip = new GraphicsPath()) { clip.AddEllipse(dr); g.SetClip(clip); }
                using (var b = new SolidBrush(C2)) g.FillRectangle(b, RectangleF.Inflate(dr, 1, 1));
                if (src != null)
                {
                    bool whole = Math.Abs(Zoom - Math.Round(Zoom)) < 0.01;
                    g.InterpolationMode = whole ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(src, dr, new RectangleF(S.X - Rs - sx, S.Y - Rs - sy, 2 * Rs, 2 * Rs), GraphicsUnit.Pixel);
                }
                g.Restore(state);
            }
            var col = sil ? Color.Black : C1;
            using (var pen = MakePen(col, Width)) g.DrawEllipse(pen, dr);
            using (var pen = MakePen(col, Math.Max(1.5f, Width * 0.6f)))
            {
                g.DrawEllipse(pen, Circle(S, Rs));
                var l = Link();
                if (l.HasValue) g.DrawLine(pen, l.Value.a, l.Value.b);
            }
        }

        public override bool Hit(PointF p)
        {
            if (Dist(p, D) <= Rd + Width / 2 + HitTol) return true;
            if (Math.Abs(Dist(p, S) - Rs) <= Width / 2 + HitTol) return true;
            var l = Link();
            return l.HasValue && DistToSegment(p, l.Value.a, l.Value.b) <= Width / 2 + HitTol;
        }

        public override IList<Handle> Handles() => new[]
        {
            new Handle(0, new PointF(D.X + Rd * 0.7071f, D.Y + Rd * 0.7071f), Cursors.SizeNWSE),
            new Handle(1, new PointF(S.X + Rs * 0.7071f, S.Y + Rs * 0.7071f), Cursors.SizeNWSE),
            new Handle(2, S, Cursors.Cross),
        };

        /// <summary>0 = velikost lupy (zvětšení zůstane), 1 = velikost zdroje (mění zvětšení), 2 = co se zvětšuje.</summary>
        public override void Drag(int id, PointF p, Keys mods)
        {
            if (id == 2) { S = p; return; }
            if (id == 0) { float z = Zoom; Rd = Math.Max(16, Math.Min(1200, Dist(p, D))); Rs = Math.Max(2, Rd / z); return; }
            Rs = Math.Max(Rd / 10, Math.Min(Rd / 1.1f, Dist(p, S)));
        }

        public override void Move(float dx, float dy) => D = new PointF(D.X + dx, D.Y + dy);

        public override Obj Clone() { var o = (MagnifierObj)base.Clone(); o.src = null; return o; }
    }
}
