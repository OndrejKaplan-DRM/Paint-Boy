// Popisek: táhni rámeček, bublina se přidá vedle a hned se píše.
using System;
using System.Drawing;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Model;

namespace PaintBoy.UI
{
    sealed class CalloutTool : BubbleTool
    {
        public CalloutTool(IHost h) : base(h) { }
        public override string Id => "callout";
        public override string Name => "Popisek";
        public override Keys Key => Keys.Shift | Keys.B;
        public override string Hint => "Táhni rámeček kolem místa · bublina se přidá vedle a rovnou píšeš · Esc položí · táhla: rámeček, bublina, šířka řádku";
        CalloutObj Co => live as CalloutObj;

        protected override Obj Create(PointF p, MouseButtons b)
        {
            var o = new CalloutObj { Target = new RectangleF(p, SizeF.Empty), C1 = Col(b), C2 = Back(b), Editing = false };
            Apply(o);
            o.Pos = new PointF(p.X, p.Y);
            return o;
        }

        protected override void Apply(Obj o)
        {
            base.Apply(o);
            var c = (CalloutObj)o;
            c.FrameWidth = Settings.Int("width.shape");
            c.Round = Settings.Bool("shape.round");
        }

        protected override void Shape(PointF from, PointF p, Keys mods) => Co.Target = Norm(from, p);

        static RectangleF Norm(PointF a, PointF b) =>
            RectangleF.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

        /// <summary>Po tažení: bublinu dá vpravo od rámečku, kde je místo (jinak vlevo, pod, nad) a začne psaní.</summary>
        protected override void Created()
        {
            var c = Co;
            if (c == null) return;
            if (c.Target.Width < 6 && c.Target.Height < 6)
                c.Target = new RectangleF(start.X - 80, start.Y - 45, 160, 90);
            c.Editing = true; c.Caret = c.Text.Length;
            Place(c, D.Width, D.Height);
            Redraw();
        }

        public static void Place(CalloutObj c, int w, int h)
        {
            var t = c.Target; var sz = c.TextSize();
            var body0 = c.Body();
            float bw = body0.Width, bh = body0.Height, gap = Math.Max(28, c.Px * 2);
            float midY = t.Y + t.Height / 2 - bh / 2, midX = t.X + t.Width / 2 - bw / 2;
            var tries = new[]
            {
                new PointF(t.Right + gap, Math.Max(4, t.Top - bh * 0.6f)),            // vpravo nahoře
                new PointF(t.Left - gap - bw, Math.Max(4, t.Top - bh * 0.6f)),        // vlevo nahoře
                new PointF(midX, t.Bottom + gap),                                      // pod
                new PointF(midX, t.Top - gap - bh),                                    // nad
                new PointF(t.Right + gap, midY),
            };
            var pick = tries[0];
            foreach (var q in tries)
                if (q.X >= 2 && q.Y >= 2 && q.X + bw <= w - 2 && q.Y + bh <= h - 2) { pick = q; break; }
            // Body() je kolem textu: posun textu tak, aby levý horní roh bubliny byl v pick
            c.Pos = new PointF(c.Pos.X + pick.X - body0.X, c.Pos.Y + pick.Y - body0.Y);
            _ = sz;
        }
    }
}
