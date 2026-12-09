// Nástroje kreslení do pixelů: tužka, pero, fixa, guma, zvýrazňovač, výplň, kapátko, výběr, ořez.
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
        Step step; PointF last; bool down; Color color; float width;
        static PointF? lastEnd;

        public BrushTool(IHost h, string kind, string name, Keys key) : base(h) { this.kind = kind; this.name = name; this.key = key; }
        public override string Id => kind;
        public override string Name => name;
        public override Keys Key => key;
        public override bool Busy => down;
        public override string Hint => kind == "eraser" ? "Guma maže barvou 2 (pravé tlačítko barvou 1) · [ ] tloušťka" :
                                       "Táhni myší · Shift+klik = rovná čára od konce minulé · pravé tlačítko = barva 2 · [ ] tloušťka";

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
            down = true;
            color = kind == "eraser" ? Back(e.Button) : Col(e.Button);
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
            using (var g = Graphics.FromImage(D.Bmp))
            {
                g.PixelOffsetMode = PixelOffsetMode.Half;
                bool aa = kind == "pen" || kind == "marker";
                g.SmoothingMode = aa ? SmoothingMode.AntiAlias : SmoothingMode.None;
                using (var pen = new Pen(color, width))
                {
                    if (kind == "eraser")
                    {
                        pen.StartCap = pen.EndCap = LineCap.Square;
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
        public override string Hint => "Klikni do plochy · tolerance v liště nahoře · pravé tlačítko = barva 2";

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
            var mask = Raster.FloodMask(D.Bmp, Point.Truncate(p), Settings.Int("fill.tolerance"), out var bbox);
            if (mask == null) return;
            Hist.Begin(Name, Id, bbox);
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

    /// <summary>Výběr: obdélník, přesun (Ctrl = kopie), změna velikosti táhly, šipky po 1 px (Shift 10 px).</summary>
    sealed class SelectTool : Tool
    {
        public Rectangle Sel;
        FloatObj fl; Step step;
        enum Mode { None, Marquee, Move, Handle }
        Mode mode; int handle; PointF start, dragStart; RectangleF destStart;

        public SelectTool(IHost h) : base(h) { }
        public override string Id => "select";
        public override string Name => "Výběr";
        public override Keys Key => Keys.S;
        public override bool Busy => mode != Mode.None;
        public override string Hint => "Táhni výběr · táhni uvnitř = přesun, s Ctrl kopie · táhla = velikost · šipky = posun · Del = smazat · dvojklik = upravit objekt";
        public FloatObj Float => fl;
        public bool HasSelection => fl != null || !Sel.IsEmpty;
        public Rectangle Region => fl != null ? Rectangle.Round(fl.Dest) : Sel;

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (e.Button == MouseButtons.Right) { if (HasSelection) H.ShowSelectionMenu(e.Location); return; }
            if (e.Button != MouseButtons.Left) return;
            if (fl != null)
            {
                int hnd = C.HandleAt(fl.Handles(), e.Location);
                if (hnd >= 0) { mode = Mode.Handle; handle = hnd; return; }
                if (fl.Hit(p)) { BeginMove(p); return; }
                Commit(); Sel = Rectangle.Empty;
            }
            else if (!Sel.IsEmpty && Sel.Contains(Point.Truncate(p)))
            {
                Lift((Control.ModifierKeys & Keys.Control) != 0);
                BeginMove(p); return;
            }
            mode = Mode.Marquee; start = Clamp(p); Sel = Rectangle.Empty;
            C.Invalidate();
        }

        void BeginMove(PointF p) { mode = Mode.Move; dragStart = p; destStart = fl.Dest; }

        PointF Clamp(PointF p) => new PointF(Math.Max(0, Math.Min(D.Width, (float)Math.Round(p.X))), Math.Max(0, Math.Min(D.Height, (float)Math.Round(p.Y))));

        public override void Move(MouseEventArgs e, PointF p)
        {
            switch (mode)
            {
                case Mode.Marquee:
                    var q = Clamp(p);
                    Sel = Rectangle.FromLTRB((int)Math.Min(start.X, q.X), (int)Math.Min(start.Y, q.Y), (int)Math.Max(start.X, q.X), (int)Math.Max(start.Y, q.Y));
                    C.Invalidate(); H.Status($"Výběr {Sel.Width} × {Sel.Height}"); break;
                case Mode.Move:
                    fl.Dest = new RectangleF((float)Math.Round(destStart.X + p.X - dragStart.X), (float)Math.Round(destStart.Y + p.Y - dragStart.Y), destStart.Width, destStart.Height);
                    Redraw(); break;
                case Mode.Handle:
                    fl.Drag(handle, p, Control.ModifierKeys); Redraw(); break;
                default:
                    if (fl != null)
                    {
                        var hs = fl.Handles(); int hnd = C.HandleAt(hs, e.Location);
                        C.Cursor = hnd >= 0 ? hs.First(x => x.Id == hnd).Cursor : fl.Hit(p) ? Cursors.SizeAll : Cursors.Cross;
                    }
                    else C.Cursor = !Sel.IsEmpty && Sel.Contains(Point.Truncate(p)) ? Cursors.SizeAll : Cursors.Cross;
                    break;
            }
        }

        public override void Up(MouseEventArgs e, PointF p)
        {
            if (mode == Mode.Marquee && (Sel.Width < 2 || Sel.Height < 2)) Sel = Rectangle.Empty;
            mode = Mode.None;
            C.Invalidate(); H.RefreshCommands();
        }

        void Lift(bool copy)
        {
            var content = Raster.Copy(D.Bmp, Sel);
            fl = new FloatObj(content, Sel)
            {
                Origin = Sel, Hole = !copy, HoleColor = H.C2, Transparent = Settings.Bool("select.transparent"), Key = H.C2,
                What = copy ? "Kopie výběru" : "Přesun výběru"
            };
            step = Hist.Begin(fl.What, "select", fl.Bounds());
            Redraw();
        }

        /// <summary>Vloží obrázek jako plovoucí výběr (pak jde posunout a položit).</summary>
        public void PasteFloat(Bitmap b, PointF at)
        {
            Commit();
            fl = new FloatObj(b, new RectangleF((float)Math.Round(at.X), (float)Math.Round(at.Y), b.Width, b.Height))
            { Hole = false, What = "Vložení", Transparent = Settings.Bool("select.transparent"), Key = H.C2 };
            step = Hist.Begin("Vložení", "paste", fl.Bounds());
            Redraw();
            H.RefreshCommands();
        }

        void Redraw()
        {
            if (fl == null) return;
            var old = step.Area;
            Hist.Revert(step);
            Hist.Grow(step, fl.Bounds());
            fl.Paint(D.Bmp);
            D.Touch(Rectangle.Union(old, step.Area));
            H.Status($"Výběr {Math.Round(fl.Dest.Width)} × {Math.Round(fl.Dest.Height)} na {Math.Round(fl.Dest.X)}, {Math.Round(fl.Dest.Y)}");
        }

        public override void Commit()
        {
            if (fl == null) return;
            step.Label = fl.What;
            Sel = Rectangle.Intersect(Rectangle.Round(fl.Dest), D.Bounds);
            fl.Dispose(); fl = null; step = null;
            Hist.Touched(); C.Invalidate(); H.RefreshCommands();
        }

        public override void Deactivate() { Commit(); Sel = Rectangle.Empty; }
        public void Deselect() { Commit(); Sel = Rectangle.Empty; C.Invalidate(); H.RefreshCommands(); }
        public void SelectAll() { Commit(); Sel = D.Bounds; C.Invalidate(); H.RefreshCommands(); }
        public void Reset() { if (fl != null) { fl.Dispose(); fl = null; } step = null; Sel = Rectangle.Empty; mode = Mode.None; }

        public override bool Delete()
        {
            if (fl != null)
            {
                if (fl.Origin.IsEmpty) Hist.Cancel(step);
                else
                {
                    step.Label = "Smazání výběru";
                    Hist.Revert(step);
                    Raster.Fill(D.Bmp, fl.Origin, H.C2);
                    D.Touch(step.Area); Hist.Touched();
                }
                fl.Dispose(); fl = null; step = null; Sel = Rectangle.Empty;
                C.Invalidate(); H.RefreshCommands(); return true;
            }
            if (Sel.IsEmpty) return false;
            Hist.Begin("Smazání výběru", "cut", Sel);
            Raster.Fill(D.Bmp, Sel, H.C2);
            D.Touch(Sel); H.RefreshCommands();
            return true;
        }

        public override bool Escape() { if (!HasSelection) return false; Deselect(); return true; }

        public override bool KeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && fl != null) { Commit(); return true; }
            int d = (e.Modifiers & Keys.Shift) != 0 ? 10 : 1;
            int dx = e.KeyCode == Keys.Left ? -d : e.KeyCode == Keys.Right ? d : 0, dy = e.KeyCode == Keys.Up ? -d : e.KeyCode == Keys.Down ? d : 0;
            if (dx == 0 && dy == 0 || !HasSelection) return false;
            if (fl == null) Lift(false);
            fl.Move(dx, dy); Redraw();
            return true;
        }

        public Bitmap CopyContent()
        {
            if (fl != null)
            {
                int w = (int)Math.Round(fl.Dest.Width), h = (int)Math.Round(fl.Dest.Height);
                return w == fl.Content.Width && h == fl.Content.Height ? Raster.Copy(fl.Content, Raster.Bounds(fl.Content)) : Raster.Resize(fl.Content, w, h, true);
            }
            return Sel.IsEmpty ? null : Raster.Copy(D.Bmp, Sel);
        }

        public void Rotate90(bool cw) { if (!Ensure()) return; fl.Rotate90(cw); Redraw(); }
        public void Flip(bool horizontal) { if (!Ensure()) return; fl.Flip(horizontal); Redraw(); }
        public void RotateBy(double deg) { if (!Ensure()) return; fl.RotateBy(deg); Redraw(); }
        bool Ensure() { if (fl == null) { if (Sel.IsEmpty) return false; Lift(false); } return true; }

        public override void Overlay(Graphics g)
        {
            if (fl != null) { C.DrawFrame(g, fl.Dest); C.DrawHandles(g, fl.Handles()); return; }
            if (Sel.IsEmpty) return;
            var r = C.ToView(new RectangleF(Sel.X, Sel.Y, Sel.Width, Sel.Height));
            using (var w = new Pen(Color.White)) using (var b = new Pen(Color.Black) { DashStyle = DashStyle.Dash })
            { g.DrawRectangle(w, r.X, r.Y, r.Width, r.Height); g.DrawRectangle(b, r.X, r.Y, r.Width, r.Height); }
            if (mode == Mode.Marquee) C.Label(g, $"{Sel.Width} × {Sel.Height}", new PointF(r.Right + Ui.S(6), r.Bottom + Ui.S(6)));
        }
    }

    /// <summary>Ořez: táhni oblast, kterou chceš ponechat; okolí se ztmaví. Enter nebo dvojklik = oříznout.</summary>
    sealed class CropTool : Tool
    {
        RectangleF R; bool has; int handle = -1; bool moving, making; PointF start, last;
        public CropTool(IHost h) : base(h) { }
        public override string Id => "crop";
        public override string Name => "Ořez";
        public override Keys Key => Keys.C;
        public override bool Busy => making || moving || handle >= 0;
        public override string Hint => "Táhni oblast, která zůstane · táhla = úprava · Enter nebo dvojklik = oříznout · Esc = zrušit";
        public bool HasRect => has;
        public Rectangle Rect => Rectangle.Intersect(Rectangle.Round(R), D.Bounds);

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (e.Button != MouseButtons.Left) return;
            if (has)
            {
                int hnd = C.HandleAt(Obj.BoxHandlesOf(R), e.Location);
                if (hnd >= 0) { handle = hnd; return; }
                if (R.Contains(p)) { moving = true; last = p; return; }
            }
            making = true; start = Snap(p); R = new RectangleF(start, SizeF.Empty); has = true;
        }

        PointF Snap(PointF p) => new PointF(Math.Max(0, Math.Min(D.Width, (float)Math.Round(p.X))), Math.Max(0, Math.Min(D.Height, (float)Math.Round(p.Y))));

        public override void Move(MouseEventArgs e, PointF p)
        {
            if (making) { var q = Snap(p); R = RectangleF.FromLTRB(Math.Min(start.X, q.X), Math.Min(start.Y, q.Y), Math.Max(start.X, q.X), Math.Max(start.Y, q.Y)); }
            else if (handle >= 0) { var q = Snap(p); R = Obj.DragBoxOf(R, handle, q, Control.ModifierKeys); }
            else if (moving)
            {
                float dx = (float)Math.Round(p.X - last.X), dy = (float)Math.Round(p.Y - last.Y);
                R.Offset(dx, dy); last = new PointF(last.X + dx, last.Y + dy);
                R.X = Math.Max(0, Math.Min(D.Width - R.Width, R.X)); R.Y = Math.Max(0, Math.Min(D.Height - R.Height, R.Y));
            }
            else
            {
                if (has) { var hs = Obj.BoxHandlesOf(R); int hnd = C.HandleAt(hs, e.Location); C.Cursor = hnd >= 0 ? hs.First(x => x.Id == hnd).Cursor : R.Contains(p) ? Cursors.SizeAll : Cursors.Cross; }
                return;
            }
            C.Invalidate();
            H.Status($"Ořez na {Math.Round(R.Width)} × {Math.Round(R.Height)} · Enter = oříznout");
        }

        public override void Up(MouseEventArgs e, PointF p)
        {
            if (making && (R.Width < 2 || R.Height < 2)) has = false;
            making = moving = false; handle = -1;
            C.Invalidate(); H.RefreshCommands(); H.RefreshOptions();
        }

        public override void DoubleClick(PointF p) { if (has && R.Contains(p)) Apply(); }
        public override bool KeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter && has) { Apply(); return true; } return false; }
        public override bool Escape() { if (!has) return false; has = false; C.Invalidate(); H.RefreshOptions(); return true; }
        public override void Deactivate() { has = false; making = moving = false; handle = -1; }

        public void Apply()
        {
            var r = Rect;
            if (!has || r.Width < 1 || r.Height < 1) return;
            has = false;
            D.Replace(Raster.Copy(D.Bmp, r), $"Ořez na {r.Width} × {r.Height}", "crop");
            H.Status($"Oříznuto na {r.Width} × {r.Height}");
            H.RefreshCommands(); H.RefreshOptions();
        }

        public override void Overlay(Graphics g)
        {
            if (!has) return;
            var img = C.ImageView; var r = C.ToView(R);
            using (var b = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            {
                g.FillRectangle(b, img.X, img.Y, img.Width, r.Y - img.Y);
                g.FillRectangle(b, img.X, r.Bottom, img.Width, img.Bottom - r.Bottom);
                g.FillRectangle(b, img.X, r.Y, r.X - img.X, r.Height);
                g.FillRectangle(b, r.Right, r.Y, img.Right - r.Right, r.Height);
            }
            using (var p = new Pen(Color.FromArgb(110, 255, 255, 255)))
                for (int i = 1; i < 3; i++)
                {
                    g.DrawLine(p, r.X + r.Width * i / 3, r.Y, r.X + r.Width * i / 3, r.Bottom);
                    g.DrawLine(p, r.X, r.Y + r.Height * i / 3, r.Right, r.Y + r.Height * i / 3);
                }
            C.DrawFrame(g, R, false);
            C.DrawHandles(g, Obj.BoxHandlesOf(R));
            C.Label(g, $"{Math.Round(R.Width)} × {Math.Round(R.Height)}", new PointF(r.X, r.Bottom + Ui.S(6)));
        }
    }
}
