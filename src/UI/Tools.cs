// Nástroje kreslení do pixelů: tužka, pero, fixa, guma (i jen na jednu barvu), zvýrazňovač, výplň (i všude), kapátko.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.Model;

namespace PaintBoy.UI
{
    /// <summary>Co nástroj potřebuje od okna.</summary>
    interface IHost
    {
        Canvas Canvas { get; }
        Doc Doc { get; }
        Color C1 { get; }
        Color C2 { get; }
        void SetColor(Color c, int which);
        void Status(string msg);
        void RestorePreviousTool();
        bool Reopen(PointF p);
        void RefreshCommands();
        void RefreshOptions();
        void ShowSelectionMenu(Point viewPoint);
    }

    abstract class Tool
    {
        protected readonly IHost H;
        protected Canvas C => H.Canvas;
        protected Doc D => H.Doc;
        protected History Hist => H.Doc.History;
        protected Tool(IHost h) { H = h; }

        public abstract string Id { get; }
        public abstract string Name { get; }
        public abstract Keys Key { get; }
        public virtual string Icon => Id;
        /// <summary>Ikona v sloupci nástrojů (značky kreslí samy sebe barevně).</summary>
        public virtual Bitmap Image(int size) => Glyphs.Get(Icon, size);
        public virtual string Hint => "";
        public virtual Cursor Cursor => Cursors.Cross;
        public virtual bool Editing => false;
        public virtual bool Busy => false;
        public virtual void Activate() { }
        public virtual void Deactivate() => Commit();
        public virtual void Commit() { }
        public virtual void Down(MouseEventArgs e, PointF p) { }
        public virtual void Move(MouseEventArgs e, PointF p) { }
        public virtual void Up(MouseEventArgs e, PointF p) { }
        public virtual void DoubleClick(PointF p) => H.Reopen(p);
        public virtual bool KeyDown(KeyEventArgs e) => false;
        public virtual bool Char(char c) => false;
        public virtual void Overlay(Graphics g) { }
        public virtual void OptionsChanged() { }
        public virtual bool Delete() => false;
        public virtual bool Escape() => false;
        protected Color Col(MouseButtons b) => b == MouseButtons.Right ? H.C2 : H.C1;
        protected Color Back(MouseButtons b) => b == MouseButtons.Right ? H.C1 : H.C2;

        protected static Rectangle Box(PointF a, PointF b, float pad) =>
            Rectangle.FromLTRB((int)Math.Floor(Math.Min(a.X, b.X) - pad), (int)Math.Floor(Math.Min(a.Y, b.Y) - pad),
                               (int)Math.Ceiling(Math.Max(a.X, b.X) + pad) + 1, (int)Math.Ceiling(Math.Max(a.Y, b.Y) + pad) + 1);
    }

    /// <summary>Tužka (1 px bez vyhlazení), pero, fixa, guma (barva 2, hranatá jako v Malování).</summary>
    sealed class BrushTool : Tool
    {
        readonly string kind; readonly string name; readonly Keys key;
        Step step; PointF last; bool down, onlyColor; Color color, from; float width;
        static PointF? lastEnd;

        public BrushTool(IHost h, string kind, string name, Keys key) : base(h) { this.kind = kind; this.name = name; this.key = key; }
        public override string Id => kind;
        public override string Name => name;
        public override Keys Key => key;
        public override bool Busy => down;
        public override string Hint => kind == "eraser" ? "Guma maže barvou 2 · režim „jen barva 1“ smaže jen barvu 1 (pravé tlačítko jen barvu 2) · [ ] tloušťka" :
                                       "Táhni myší · Shift+klik = rovná čára od konce minulé · pravé tlačítko = barva 2 · [ ] tloušťka";

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
            down = true;
            color = kind == "eraser" ? Back(e.Button) : Col(e.Button);
            from = Col(e.Button);
            onlyColor = kind == "eraser" && Settings.Bool("eraser.only");
            width = Settings.Int("width." + kind);
            step = Hist.Begin(name, kind, Rectangle.Empty);
            if (kind == "pencil" || kind == "eraser") p = new PointF((float)Math.Floor(p.X) + 0.5f, (float)Math.Floor(p.Y) + 0.5f);
            if ((Control.ModifierKeys & Keys.Shift) != 0 && lastEnd.HasValue) Segment(lastEnd.Value, p); else Segment(p, p);
            last = p;
        }

        public override void Move(MouseEventArgs e, PointF p)
        {
            if (!down) return;
            if (kind == "pencil" || kind == "eraser") p = new PointF((float)Math.Floor(p.X) + 0.5f, (float)Math.Floor(p.Y) + 0.5f);
            if (p == last) return;
            Segment(last, p);
            last = p;
        }

        public override void Up(MouseEventArgs e, PointF p)
        {
            if (!down) return;
            down = false; lastEnd = last; step = null;
            H.RefreshCommands();
        }

        void Segment(PointF a, PointF b)
        {
            var r = Box(a, b, width / 2 + 2);
            Hist.Grow(step, r);
            if (onlyColor)
            {
                Raster.ReplaceInStroke(D.Bmp, a, b, width, from, color, Settings.Int("eraser.tol"), out _);
                D.Touch(r);
                return;
            }
            using (var g = Graphics.FromImage(D.Bmp))
            {
                g.PixelOffsetMode = PixelOffsetMode.Half;
                bool aa = kind == "pen" || kind == "marker";
                g.SmoothingMode = aa ? SmoothingMode.AntiAlias : SmoothingMode.None;
                using (var pen = new Pen(color, width))
                {
                    if (kind == "eraser")
                    {
                        // ploché konce: čtvercové by u šikmého tahu přesáhly uloženou oblast kroku (rohy o 0,2 × šířka dál) a po Zpět
                        // by zůstaly smazané tečky; čtverce na obou koncích tah uzavřou
                        pen.StartCap = pen.EndCap = LineCap.Flat;
                        using (var br = new SolidBrush(color))
                        {
                            float hw = width / 2;
                            g.FillRectangle(br, (float)Math.Floor(a.X - hw), (float)Math.Floor(a.Y - hw), width, width);
                            g.FillRectangle(br, (float)Math.Floor(b.X - hw), (float)Math.Floor(b.Y - hw), width, width);
                        }
                        if (a != b) g.DrawLine(pen, a, b);
                    }
                    else if (a == b)
                    {
                        using (var br = new SolidBrush(color))
                            if (aa) g.FillEllipse(br, a.X - width / 2, a.Y - width / 2, width, width);
                            else g.FillRectangle(br, (float)Math.Floor(a.X - width / 2 + 0.5f), (float)Math.Floor(a.Y - width / 2 + 0.5f), Math.Max(1, width), Math.Max(1, width));
                    }
                    else
                    {
                        pen.StartCap = pen.EndCap = aa ? LineCap.Round : LineCap.Square;
                        pen.LineJoin = LineJoin.Round;
                        g.DrawLine(pen, a, b);
                    }
                }
            }
            D.Touch(r);
        }
    }

    /// <summary>Zvýrazňovač: šikmá plochá špička, násobení barvou přes masku celého tahu (žádné tmavší překryvy).</summary>
    sealed class HighlighterTool : Tool
    {
        Bitmap mask; Step step; PointF last; bool down; Color color; float width;
        public HighlighterTool(IHost h) : base(h) { }
        public override string Id => "highlighter";
        public override string Name => "Zvýrazňovač";
        public override Keys Key => Keys.H;
        public override bool Busy => down;
        public override string Hint => "Táhni přes text · text pod ním zůstane čitelný · barvu zvol v liště nahoře nebo v paletě";

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
            down = true;
            color = e.Button == MouseButtons.Right ? H.C1 : Settings.Col("highlighter.color");
            width = Settings.Int("width.highlighter");
            mask?.Dispose();
            mask = new Bitmap(D.Width, D.Height, Raster.Fmt);
            step = Hist.Begin(Name, Id, Rectangle.Empty);
            Segment(p, p); last = p;
        }

        public override void Move(MouseEventArgs e, PointF p)
        {
            if (!down || p == last) return;
            Segment(last, p); last = p;
        }

        public override void Up(MouseEventArgs e, PointF p)
        {
            if (!down) return;
            down = false; mask?.Dispose(); mask = null; step = null;
            H.RefreshCommands();
        }

        void Segment(PointF a, PointF b)
        {
            float w = width, t = Math.Max(2, width / 3.2f);
            double ang = 15 * Math.PI / 180;
            var v = new PointF((float)-Math.Sin(ang), (float)Math.Cos(ang));     // dlouhá osa špičky
            var u = new PointF(v.Y, -v.X);                                        // krátká osa
            var pts = new List<PointF>();
            foreach (var c in new[] { a, b })
                foreach (var s in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                    pts.Add(new PointF(c.X + u.X * t / 2 * s.Item1 + v.X * w / 2 * s.Item2, c.Y + u.Y * t / 2 * s.Item1 + v.Y * w / 2 * s.Item2));
            var hull = Hull(pts);
            var r = Box(a, b, w / 2 + 3);
            Hist.Grow(step, r);
            using (var g = Graphics.FromImage(mask))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.FillPolygon(Brushes.White, hull);
            }
            r.Intersect(D.Bounds);
            Raster.MultiplyMask(D.Bmp, r, step.Other, step.Area.Location, mask, color);
            D.Touch(r);
        }

        static PointF[] Hull(List<PointF> p)
        {
            var s = p.OrderBy(q => q.X).ThenBy(q => q.Y).ToList();
            float Cross(PointF o, PointF a, PointF b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
            var h = new List<PointF>();
            for (int pass = 0; pass < 2; pass++)
            {
                int start = h.Count;
                foreach (var q in s)
                {
                    while (h.Count >= start + 2 && Cross(h[h.Count - 2], h[h.Count - 1], q) <= 0) h.RemoveAt(h.Count - 1);
                    h.Add(q);
                }
                h.RemoveAt(h.Count - 1);
                s.Reverse();
            }
            return h.Count >= 3 ? h.ToArray() : p.ToArray();
        }
    }

    sealed class FillTool : Tool
    {
        public FillTool(IHost h) : base(h) { }
        public override string Id => "fill";
        public override string Name => "Výplň";
        public override Keys Key => Keys.F;
        public override string Hint => "Klikni do plochy · „všude“ nahradí tu barvu v celém obrázku · tolerance v liště nahoře · pravé tlačítko = barva 2";

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
            bool all = Settings.Bool("fill.global");
            int tol = Settings.Int("fill.tolerance");
            byte[] mask; Rectangle bbox;
            if (all)
            {
                var seed = Raster.Pixel(D.Bmp, (int)Math.Floor(p.X), (int)Math.Floor(p.Y));
                if (seed.IsEmpty) return;
                mask = Raster.ColorMask(D.Bmp, seed, tol, out bbox);
            }
            else mask = Raster.FloodMask(D.Bmp, Point.Truncate(p), tol, out bbox);
            if (mask == null) return;
            Hist.Begin(all ? "Nahrazení barvy" : Name, Id, bbox);
            Raster.ApplyMask(D.Bmp, mask, bbox, Col(e.Button));
            D.Touch(bbox);
            H.RefreshCommands();
        }
    }

    sealed class PickerTool : Tool
    {
        Color hover = Color.Empty; PointF at;
        public PickerTool(IHost h) : base(h) { }
        public override string Id => "picker";
        public override string Name => "Kapátko";
        public override Keys Key => Keys.K;
        public override string Hint => "Klikni = barva 1, pravé tlačítko = barva 2; potom se vrátí předchozí nástroj";

        public override void Down(MouseEventArgs e, PointF p)
        {
            var c = Raster.Pixel(D.Bmp, (int)Math.Floor(p.X), (int)Math.Floor(p.Y));
            if (c.IsEmpty) return;
            H.SetColor(Color.FromArgb(255, c), e.Button == MouseButtons.Right ? 2 : 1);
            H.RestorePreviousTool();
        }

        public override void Move(MouseEventArgs e, PointF p)
        {
            hover = Raster.Pixel(D.Bmp, (int)Math.Floor(p.X), (int)Math.Floor(p.Y)); at = p;
            C.Invalidate(new Rectangle(Point.Round(C.ToView(p)), Ui.Sz(140, 60)));
            C.Invalidate();
        }

        public override void Overlay(Graphics g)
        {
            if (hover.IsEmpty) return;
            var v = C.ToView(at);
            var r = new Rectangle((int)v.X + Ui.S(16), (int)v.Y + Ui.S(16), Ui.S(26), Ui.S(26));
            using (var b = new SolidBrush(Color.FromArgb(255, hover))) g.FillRectangle(b, r);
            g.DrawRectangle(Pens.Black, r);
            C.Label(g, Settings.ToHex(Color.FromArgb(255, hover)), new PointF(r.Right + Ui.S(4), r.Y + Ui.S(4)));
        }
    }
}
