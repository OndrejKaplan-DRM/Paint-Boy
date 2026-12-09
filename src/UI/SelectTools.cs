// Výběr obdélníkem nebo lasem (přesun, kopie, otočení, díra vyplněná barvou okolí) a ořez.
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
    /// <summary>Výběr: obdélník nebo laso, přesun (Ctrl = kopie), velikost táhly, šipky po 1 px (Shift 10 px).
    /// Díra po přesunu a smazání se vyplní barvou okolí (volba „díra barvou 2“ ji vrátí na barvu 2).</summary>
    sealed class SelectTool : Tool
    {
        public Rectangle Sel;
        PointF[] shape;                 // obrys lasa v souřadnicích obrazu; null = obdélník
        List<PointF> trail;             // laso během tažení
        readonly bool lasso;
        FloatObj fl; Step step; bool transformed;
        enum Mode { None, Marquee, Move, Handle }
        Mode mode; int handle; PointF start, dragStart; RectangleF destStart;

        public SelectTool(IHost h, bool lasso = false) : base(h) { this.lasso = lasso; }
        public override string Id => lasso ? "lasso" : "select";
        public override string Name => lasso ? "Laso" : "Výběr";
        public override Keys Key => lasso ? Keys.Shift | Keys.S : Keys.S;
        public override bool Busy => mode != Mode.None;
        public override string Hint => lasso
            ? "Obtáhni oblast myší · táhni uvnitř = přesun, s Ctrl kopie · díra se vyplní barvou okolí · Del = smazat"
            : "Táhni výběr · táhni uvnitř = přesun, s Ctrl kopie · táhla = velikost · šipky = posun · Del = smazat · dvojklik = upravit objekt";
        public FloatObj Float => fl;
        public bool HasSelection => fl != null || !Sel.IsEmpty;
        public bool IsLasso => shape != null;
        public Rectangle Region => fl != null ? Rectangle.Round(fl.Dest) : Sel;

        bool InSel(PointF p)
        {
            if (Sel.IsEmpty || !Sel.Contains(Point.Truncate(p))) return false;
            if (shape == null) return true;
            using (var gp = new GraphicsPath(FillMode.Winding)) { gp.AddPolygon(shape); return gp.IsVisible(p); }
        }

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (e.Button == MouseButtons.Right) { if (HasSelection) H.ShowSelectionMenu(e.Location); return; }
            if (e.Button != MouseButtons.Left) return;
            if (fl != null)
            {
                int hnd = C.HandleAt(fl.Handles(), e.Location);
                if (hnd >= 0) { mode = Mode.Handle; handle = hnd; transformed = true; return; }
                if (fl.Hit(p)) { BeginMove(p); return; }
                Commit(); Sel = Rectangle.Empty; shape = null;
            }
            else if (InSel(p))
            {
                Lift((Control.ModifierKeys & Keys.Control) != 0);
                BeginMove(p); return;
            }
            mode = Mode.Marquee; Sel = Rectangle.Empty; shape = null;
            start = lasso ? ClampF(p) : Clamp(p);
            trail = lasso ? new List<PointF> { start } : null;
            C.Invalidate();
        }

        void BeginMove(PointF p) { mode = Mode.Move; dragStart = p; destStart = fl.Dest; }

        PointF Clamp(PointF p) => new PointF(Math.Max(0, Math.Min(D.Width, (float)Math.Round(p.X))), Math.Max(0, Math.Min(D.Height, (float)Math.Round(p.Y))));
        PointF ClampF(PointF p) => new PointF(Math.Max(0, Math.Min(D.Width, p.X)), Math.Max(0, Math.Min(D.Height, p.Y)));

        public override void Move(MouseEventArgs e, PointF p)
        {
            switch (mode)
            {
                case Mode.Marquee:
                    if (trail != null)
                    {
                        var q = ClampF(p); var lastP = trail[trail.Count - 1];
                        if (Math.Abs(q.X - lastP.X) + Math.Abs(q.Y - lastP.Y) >= Math.Max(0.5f, 2 / C.Zoom)) trail.Add(q);
                        var bb = Poly.Bounds(trail);
                        Sel = Rectangle.FromLTRB((int)Math.Floor(bb.Left), (int)Math.Floor(bb.Top), (int)Math.Ceiling(bb.Right), (int)Math.Ceiling(bb.Bottom));
                    }
                    else
                    {
                        var q = Clamp(p);
                        Sel = Rectangle.FromLTRB((int)Math.Min(start.X, q.X), (int)Math.Min(start.Y, q.Y), (int)Math.Max(start.X, q.X), (int)Math.Max(start.Y, q.Y));
                    }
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
                    else C.Cursor = InSel(p) ? Cursors.SizeAll : Cursors.Cross;
                    break;
            }
        }

        public override void Up(MouseEventArgs e, PointF p)
        {
            if (mode == Mode.Marquee)
            {
                if (trail != null)
                {
                    shape = trail.Count >= 3 ? trail.ToArray() : null;
                    trail = null;
                }
                if (Sel.Width < 2 || Sel.Height < 2) { Sel = Rectangle.Empty; shape = null; }
            }
            mode = Mode.None;
            C.Invalidate(); H.RefreshCommands();
        }

        /// <summary>Maska lasa vůči Sel; null u obdélníku.</summary>
        byte[] Mask() => shape == null ? null : Raster.PolygonMask(Sel.Size, shape.Select(q => new PointF(q.X - Sel.X, q.Y - Sel.Y)).ToArray());

        Color HoleColor(byte[] mask) =>
            Settings.Int("select.hole") == 1 ? H.C2 : mask != null ? Raster.MaskBorderColor(D.Bmp, Sel, mask) : Raster.BorderColor(D.Bmp, Sel);

        void Lift(bool copy)
        {
            var mask = Mask();
            var content = Raster.Copy(D.Bmp, Sel);
            if (mask != null) Raster.ClearOutside(content, mask);
            fl = new FloatObj(content, Sel)
            {
                Origin = Sel, Hole = !copy, HoleColor = copy ? H.C2 : HoleColor(mask), HoleMask = mask,
                Transparent = Settings.Bool("select.transparent"), Key = H.C2, What = copy ? "Kopie výběru" : "Přesun výběru"
            };
            transformed = false;
            step = Hist.Begin(fl.What, Icon, fl.Bounds());
            Redraw();
        }

        /// <summary>Vloží obrázek jako plovoucí výběr (pak jde posunout a položit).</summary>
        public void PasteFloat(Bitmap b, PointF at)
        {
            Commit();
            shape = null;
            fl = new FloatObj(b, new RectangleF((float)Math.Round(at.X), (float)Math.Round(at.Y), b.Width, b.Height))
            { Hole = false, What = "Vložení", Transparent = Settings.Bool("select.transparent"), Key = H.C2 };
            transformed = false;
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
            var dest = Rectangle.Round(fl.Dest);
            Sel = Rectangle.Intersect(dest, D.Bounds);
            shape = shape != null && !transformed && !fl.Origin.IsEmpty && Sel == dest
                ? shape.Select(q => new PointF(q.X + dest.X - fl.Origin.X, q.Y + dest.Y - fl.Origin.Y)).ToArray() : null;
            fl.Dispose(); fl = null; step = null;
            Hist.Touched(); C.Invalidate(); H.RefreshCommands();
        }

        public override void Deactivate() { Commit(); Sel = Rectangle.Empty; shape = null; }
        public void Deselect() { Commit(); Sel = Rectangle.Empty; shape = null; C.Invalidate(); H.RefreshCommands(); }
        public void SelectAll() { Commit(); Sel = D.Bounds; shape = null; C.Invalidate(); H.RefreshCommands(); }
        public void Reset() { if (fl != null) { fl.Dispose(); fl = null; } step = null; Sel = Rectangle.Empty; shape = null; trail = null; mode = Mode.None; }

        public override bool Delete()
        {
            if (fl != null)
            {
                if (fl.Origin.IsEmpty || !fl.Hole) Hist.Cancel(step);     // vložení nebo kopie: original zůstane
                else
                {
                    step.Label = "Smazání výběru";
                    Hist.Revert(step);
                    if (fl.HoleMask != null) Raster.FillMask(D.Bmp, fl.Origin, fl.HoleMask, fl.HoleColor);
                    else Raster.Fill(D.Bmp, fl.Origin, fl.HoleColor);
                    D.Touch(step.Area); Hist.Touched();
                }
                fl.Dispose(); fl = null; step = null; Sel = Rectangle.Empty; shape = null;
                C.Invalidate(); H.RefreshCommands(); return true;
            }
            if (Sel.IsEmpty) return false;
            var mask = Mask(); var c = HoleColor(mask);
            Hist.Begin("Smazání výběru", "cut", Sel);
            if (mask != null) Raster.FillMask(D.Bmp, Sel, mask, c); else Raster.Fill(D.Bmp, Sel, c);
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

        /// <summary>Ctrl+D: kopie výběru o kousek vedle, plovoucí (jde hned táhnout).</summary>
        public bool Duplicate()
        {
            var b = CopyContent();
            if (b == null) return false;
            var at = Region.Location;
            PasteFloat(b, new PointF(at.X + 12, at.Y + 12));
            fl.What = "Kopie výběru";
            return true;
        }

        public Bitmap CopyContent()
        {
            if (fl != null)
            {
                int w = (int)Math.Round(fl.Dest.Width), h = (int)Math.Round(fl.Dest.Height);
                return w == fl.Content.Width && h == fl.Content.Height ? Raster.Copy(fl.Content, Raster.Bounds(fl.Content)) : Raster.Resize(fl.Content, w, h, true);
            }
            if (Sel.IsEmpty) return null;
            var b = Raster.Copy(D.Bmp, Sel);
            var mask = Mask();
            if (mask != null) Raster.ClearOutside(b, mask);
            return b;
        }

        public void Rotate90(bool cw) { if (!Ensure()) return; fl.Rotate90(cw); transformed = true; Redraw(); }
        public void Flip(bool horizontal) { if (!Ensure()) return; fl.Flip(horizontal); transformed = true; Redraw(); }
        public void RotateBy(double deg) { if (!Ensure()) return; fl.RotateBy(deg); transformed = true; Redraw(); }
        bool Ensure() { if (fl == null) { if (Sel.IsEmpty) return false; Lift(false); } return true; }

        public override void Overlay(Graphics g)
        {
            if (fl != null) { C.DrawFrame(g, fl.Dest); C.DrawHandles(g, fl.Handles()); return; }
            var outline = trail != null ? trail.ToArray() : shape;
            if (outline != null && outline.Length > 1)
            {
                var v = outline.Select(q => C.ToView(q)).ToArray();
                using (var w = new Pen(Color.White)) using (var b = new Pen(Color.Black) { DashStyle = DashStyle.Dash })
                {
                    if (trail != null) { g.DrawLines(w, v); g.DrawLines(b, v); }
                    else { g.DrawPolygon(w, v); g.DrawPolygon(b, v); }
                }
            }
            else if (!Sel.IsEmpty)
            {
                var r = C.ToView(new RectangleF(Sel.X, Sel.Y, Sel.Width, Sel.Height));
                using (var w = new Pen(Color.White)) using (var b = new Pen(Color.Black) { DashStyle = DashStyle.Dash })
                { g.DrawRectangle(w, r.X, r.Y, r.Width, r.Height); g.DrawRectangle(b, r.X, r.Y, r.Width, r.Height); }
            }
            if (mode == Mode.Marquee && !Sel.IsEmpty)
            {
                var r = C.ToView(new RectangleF(Sel.X, Sel.Y, Sel.Width, Sel.Height));
                C.Label(g, $"{Sel.Width} × {Sel.Height}", new PointF(r.Right + Ui.S(6), r.Bottom + Ui.S(6)));
            }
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
        public override string Hint => Settings.Bool("crop.instant")
            ? "Táhni oblast, která zůstane: ořízne se hned po puštění myši (Ctrl+Z vrátí) · pak se vrátí předchozí nástroj"
            : "Táhni oblast, která zůstane · táhla = úprava · Enter nebo dvojklik = oříznout · Esc = zrušit";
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
            bool made = making;
            if (making && (R.Width < 2 || R.Height < 2)) has = false;
            making = moving = false; handle = -1;
            if (made && has && Settings.Bool("crop.instant"))
            {
                var r = Rect;
                Apply();
                H.RestorePreviousTool();
                H.Status($"Oříznuto na {r.Width} × {r.Height} · Ctrl+Z vrátí");
                return;
            }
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
