// Nástroje z galerie: tvar (mnohoúhelníky, hvězdy, srdce, mrak…), přímé značky ✓ ✗ ! ?, zvýraznění oblasti, nadpis.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Model;

namespace PaintBoy.UI
{
    sealed class ShapeTool : ObjTool
    {
        public ShapeTool(IHost h) : base(h) { }
        public override string Id => "shape";
        public override string Name => "Tvar";
        public override Keys Key => Keys.Shift | Keys.R;
        public override string Hint => "Táhni · Shift = stejná šířka a výška · ruční táhlo mění zkosení nebo cípy · tvar a počet stran v liště nahoře nebo v galerii vpravo";

        protected override Obj Create(PointF p, MouseButtons b)
        {
            var o = new ShapeObj { R = new RectangleF(p, SizeF.Empty), C1 = Col(b), C2 = Back(b) };
            Apply(o); return o;
        }

        protected override void Apply(Obj o)
        {
            var x = (ShapeObj)o;
            x.Type = Settings.Int("shape.kind"); x.Sides = Settings.Int("shape.sides"); x.Adjust = Settings.Int("shape.adjust") / 100f;
            x.Width = Settings.Int("width.shape"); x.Fill = Settings.Int("shape.fill"); x.Dash = Settings.Int("line.dash"); x.Shadow = Settings.Bool("shape.shadow");
        }

        protected override void Shape(PointF from, PointF p, Keys mods)
        {
            if ((mods & Keys.Shift) != 0)
            {
                float s = Math.Max(Math.Abs(p.X - from.X), Math.Abs(p.Y - from.Y));
                p = new PointF(from.X + s * Math.Sign(p.X - from.X + 1e-6f), from.Y + s * Math.Sign(p.Y - from.Y + 1e-6f));
            }
            ((ShapeObj)live).R = RectangleF.FromLTRB(Math.Min(from.X, p.X), Math.Min(from.Y, p.Y), Math.Max(from.X, p.X), Math.Max(from.Y, p.Y));
        }

        protected override void Edited(int handle)
        {
            if (handle != 20) return;
            Settings.Set("shape.adjust", (int)Math.Round(((ShapeObj)live).Adjust * 100));
            H.RefreshOptions();
        }

        /// <summary>Volba tvaru z lišty nebo galerie: tvar, počet stran a výchozí zkosení.</summary>
        public static void Choose(int kind, int sides = 0, float? adjust = null)
        {
            Settings.Set("shape.kind", kind);
            if (sides > 0) Settings.Set("shape.sides", sides);
            Settings.Set("shape.adjust", (int)Math.Round((adjust ?? ShapeObj.DefaultAdjust(kind)) * 100));
        }
    }

    /// <summary>Přímá značka: ✓ v pořádku, ✗ špatně, ! upozornění, ? dotaz. Volba „v kroužku“ ji dá do barevného kolečka.</summary>
    sealed class MarkTool : ObjTool
    {
        readonly string id, name, hint; readonly Keys key; readonly int stroke;
        static readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>();

        public MarkTool(IHost h, string id, string name, Keys key, int strokeType, string hint) : base(h)
        { this.id = id; this.name = name; this.key = key; stroke = strokeType; this.hint = hint; }
        public override string Id => id;
        public override string Name => name;
        public override Keys Key => key;
        public int Stroke => stroke;
        public override string Hint => "Klikni = " + hint + " · táhnutím zvětšíš · „v kroužku“ a velikost v liště nahoře";

        public override Bitmap Image(int size)
        {
            string k = id + size;
            if (!icons.TryGetValue(k, out var b))
            {
                b = new Bitmap(size, size);
                new StampObj { R = new RectangleF(0.5f, 0.5f, size - 1, size - 1), Type = stroke }.Paint(b);
                icons[k] = b;
            }
            return b;
        }

        protected override Obj Create(PointF p, MouseButtons b)
        {
            float s = Settings.Int("stamp.size");
            var o = new StampObj { R = new RectangleF(p.X - s / 2, p.Y - s / 2, s, s) };
            Apply(o); return o;
        }

        protected override void Apply(Obj o)
        {
            var s = (StampObj)o;
            s.Type = StampObj.Badge(stroke, Settings.Bool("mark.badge"));
            s.Shadow = Settings.Bool("shape.shadow");
        }

        protected override void Shape(PointF from, PointF p, Keys mods)
        {
            float d = Math.Max(Math.Abs(p.X - from.X), Math.Abs(p.Y - from.Y));
            if (d < 8) return;
            ((StampObj)live).R = new RectangleF(Math.Min(from.X, from.X + Math.Sign(p.X - from.X) * d), Math.Min(from.Y, from.Y + Math.Sign(p.Y - from.Y) * d), d, d);
        }
    }

    sealed class SpotlightTool : ObjTool
    {
        public SpotlightTool(IHost h) : base(h) { }
        public override string Id => "spotlight";
        public override string Name => "Zvýraznění oblasti";
        public override Keys Key => Keys.None;
        public override string Hint => "Táhni přes to, co má vyniknout · okolí se ztmaví · obdélník nebo elipsa a míra ztmavení v liště nahoře";

        protected override Obj Create(PointF p, MouseButtons b) { var o = new SpotlightObj { R = new RectangleF(p, SizeF.Empty) }; Apply(o); return o; }
        protected override void Apply(Obj o) { var s = (SpotlightObj)o; s.Ellipse = Settings.Bool("spot.ellipse"); s.Dim = Settings.Int("spot.dim"); }
        protected override void Shape(PointF from, PointF p, Keys mods)
        {
            if ((mods & Keys.Shift) != 0)
            {
                float s = Math.Max(Math.Abs(p.X - from.X), Math.Abs(p.Y - from.Y));
                p = new PointF(from.X + s * Math.Sign(p.X - from.X + 1e-6f), from.Y + s * Math.Sign(p.Y - from.Y + 1e-6f));
            }
            ((SpotlightObj)live).R = RectangleF.FromLTRB(Math.Min(from.X, p.X), Math.Min(from.Y, p.Y), Math.Max(from.X, p.X), Math.Max(from.Y, p.Y));
        }
    }

    /// <summary>Nadpis: píše se jako text, vzhled dává styl (plakát, neon, razítko…). Barva 1 = písmo, barva 2 = obrys.</summary>
    sealed class TitleTool : TextTool
    {
        public TitleTool(IHost h) : base(h) { }
        public override string Id => "title";
        public override string Name => "Nadpis";
        public override Keys Key => Keys.Shift | Keys.T;
        public override string Hint => "Klikni a piš · styl, písmo a velikost v liště nahoře nebo v galerii vpravo · barva 1 = písmo, barva 2 = obrys · Esc položí";

        protected override Obj Create(PointF p, MouseButtons b)
        {
            var t = new TitleObj { Pos = p, C1 = Col(b), C2 = Back(b), Editing = true };
            Apply(t);
            t.Pos = new PointF(p.X, p.Y - t.LineH / 2);
            return t;
        }

        protected override void Apply(Obj o)
        {
            var t = (TitleObj)o;
            t.FontName = Settings.Str("title.font"); t.SizePt = Settings.Int("title.size");
            t.Bold = true; t.Italic = false; t.Style = Settings.Int("title.style");
        }
    }
}
