// Nástroje upravitelných objektů: šipky a čáry (rovné, prohnuté, zvlněné), obdélník, elipsa, mnohoúhelník, text, bublina, číslo, značka, zakrytí.
// Objekt je v obrázku hned po nakreslení (krok historie), ale dokud nezačneš jinde, jde upravit táhly.
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.Model;

namespace PaintBoy.UI
{
    abstract class ObjTool : Tool
    {
        protected Obj live;
        protected Step step;
        int handle = -1; bool moving; protected bool creating;
        PointF last; protected PointF start;

        protected ObjTool(IHost h) : base(h) { }
        public Obj Live => live;
        public override bool Busy => creating || handle >= 0 || moving;

        protected abstract Obj Create(PointF p, MouseButtons b);
        protected virtual void Shape(PointF from, PointF p, Keys mods) { }
        protected virtual void Created() { }
        /// <summary>Po tažení táhlem: hodnotu (prohnutí, výšku vln, zkosení) si zapamatuje pro příští objekt.</summary>
        protected virtual void Edited(int handle) { }
        protected virtual bool KeepEmpty => false;
        protected virtual bool BodyDown(MouseEventArgs e, PointF p) => false;
        /// <summary>Klik mimo živý objekt ho jen položí (u textu a bublin), jinak rovnou začne nový.</summary>
        protected virtual bool PlaceOnClickOutside => false;
        protected virtual Cursor BodyCursor(PointF p) => Cursors.SizeAll;
        /// <summary>Nastaví vlastnosti objektu z voleb na liště (tloušťka, styl…).</summary>
        protected virtual void Apply(Obj o) { }

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
            if (live != null)
            {
                int hnd = C.HandleAt(live.Handles(), e.Location);
                if (hnd >= 0) { handle = hnd; return; }
                if (live.Hit(p))
                {
                    if (BodyDown(e, p)) return;
                    moving = true; last = p; return;
                }
                bool empty = live.IsEmpty;
                Commit();
                if (PlaceOnClickOutside && !empty) return;      // text: klik vedle ho jen položí, další klik teprve začne nový
            }
            start = p; creating = true;
            live = Create(p, e.Button);
            step = Hist.Begin(live.Kind, live.Icon, live.Bounds(), live);
            Redraw();
        }

        public override void Move(MouseEventArgs e, PointF p)
        {
            if (handle >= 0) { live.Drag(handle, p, Control.ModifierKeys); Redraw(); return; }
            if (moving) { live.Move(p.X - last.X, p.Y - last.Y); last = p; Redraw(); return; }
            if (creating) { Shape(start, p, Control.ModifierKeys); Redraw(); return; }
            if (live != null)
            {
                var hs = live.Handles(); int hnd = C.HandleAt(hs, e.Location);
                if (hnd >= 0) { C.Cursor = hs.First(x => x.Id == hnd).Cursor; return; }
                if (live.Hit(p)) { C.Cursor = BodyCursor(p); return; }
            }
            C.Cursor = Cursor;
        }

        public override void Up(MouseEventArgs e, PointF p)
        {
            if (creating)
            {
                creating = false;
                Created();
                if (live != null && live.IsEmpty && !KeepEmpty) { Cancel(); return; }
            }
            if (handle >= 0 && live != null) Edited(handle);
            handle = -1; moving = false;
            C.Invalidate(); H.RefreshCommands();
        }

        public void Redraw()
        {
            if (live == null || step == null) return;
            var old = step.Area;
            Hist.Revert(step);
            Hist.Grow(step, live.Bounds());
            live.Paint(D.Bmp);
            D.Touch(Rectangle.Union(old, step.Area));
            C.Invalidate();
        }

        public override void Commit()
        {
            if (live == null) return;
            if (live.IsEmpty) { Cancel(); return; }
            BeforeCommit();
            Redraw();
            step.Label = live.Label;
            live = null; step = null; creating = false; handle = -1; moving = false;
            Hist.Touched(); C.Invalidate(); H.RefreshCommands();
        }

        protected virtual void BeforeCommit() { }

        /// <summary>Ctrl+D: položí živý objekt a hned vedle začne jeho kopii.</summary>
        public bool DuplicateLive()
        {
            if (live == null || live.IsEmpty) return false;
            var c = live.Clone();
            Commit();
            c.Move(12, 12);
            live = c;
            step = Hist.Begin(c.Kind, c.Icon, c.Bounds(), c);
            Redraw();
            H.RefreshCommands();
            return true;
        }

        public void Cancel()
        {
            if (step != null) Hist.Cancel(step);
            live = null; step = null; creating = false; handle = -1; moving = false;
            C.Invalidate(); H.RefreshCommands();
        }

        /// <summary>Převezme objekt znovu otevřený z historie.</summary>
        public virtual void Adopt(Obj o)
        {
            Commit();
            live = o;
            step = Hist.Begin(o.Kind, o.Icon, o.Bounds(), o);
            Redraw();
            H.RefreshCommands();
        }

        /// <summary>Volby z lišty platí pro příští objekt; živý objekt je převezme, jen když sedí ke stejnému nástroji.</summary>
        public override void OptionsChanged() { if (live == null) return; Apply(live); Redraw(); }

        public void Recolor(Color c1, Color c2) { if (live == null) return; live.C1 = c1; live.C2 = c2; Redraw(); }

        public override bool Delete() { if (live == null) return false; Cancel(); return true; }
        public override bool Escape() { if (live == null) return false; Commit(); return true; }

        public override bool KeyDown(KeyEventArgs e)
        {
            if (live == null) return false;
            if (e.KeyCode == Keys.Enter) { Commit(); return true; }
            int d = (e.Modifiers & Keys.Shift) != 0 ? 10 : 1;
            int dx = e.KeyCode == Keys.Left ? -d : e.KeyCode == Keys.Right ? d : 0, dy = e.KeyCode == Keys.Up ? -d : e.KeyCode == Keys.Down ? d : 0;
            if (dx == 0 && dy == 0) return false;
            live.Move(dx, dy); Redraw();
            return true;
        }

        public override void DoubleClick(PointF p) { if (live == null) H.Reopen(p); }

        public override void Overlay(Graphics g)
        {
            if (live == null || creating) return;
            var f = live.Frame();
            if (!f.IsEmpty) C.DrawFrame(g, f);
            var gl = live.Guides();
            if (gl != null)
                using (var w = new Pen(Color.FromArgb(200, 255, 255, 255), 3)) using (var b = new Pen(Theme.Accent) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
                    foreach (var (a, z) in gl) { var va = C.ToView(a); var vz = C.ToView(z); g.DrawLine(w, va, vz); g.DrawLine(b, va, vz); }
            C.DrawHandles(g, live.Handles());
        }

        public override void Deactivate() { Commit(); }
    }

    /// <summary>Čára a šipka ve třech rodinách: rovná, prohnutá (oblouk, esíčko), zvlněná (vlnovka, klikatice, smyčky).</summary>
    sealed class LineTool : ObjTool
    {
        readonly bool arrow; readonly int family;      // 0 rovná, 1 prohnutá, 2 zvlněná
        static readonly string[] arrowIds = { "arrow", "arrowcurve", "arrowwave" }, lineIds = { "line", "curve", "wave" };
        static readonly string[] arrowNames = { "Šipka", "Prohnutá šipka", "Zvlněná šipka" }, lineNames = { "Čára", "Křivka", "Vlnovka" };
        static readonly Keys[] arrowKeys = { Keys.A, Keys.Shift | Keys.A, Keys.W }, lineKeys = { Keys.L, Keys.Shift | Keys.L, Keys.Shift | Keys.W };

        public LineTool(IHost h, bool arrow, int family = 0) : base(h) { this.arrow = arrow; this.family = family; }
        public override string Id => (arrow ? arrowIds : lineIds)[family];
        public override string Name => (arrow ? arrowNames : lineNames)[family];
        public override Keys Key => (arrow ? arrowKeys : lineKeys)[family];
        public bool IsArrow => arrow;
        public int Family => family;
        public override string Hint => family == 0
            ? "Táhni od začátku ke " + (arrow ? "hrotu" : "konci") + " · prostřední táhlo ji prohne · Shift = po 15° · Enter položí, Del smaže"
            : family == 1 ? "Táhni od začátku ke konci · táhlo prohne oblouk (u volné křivky dvě táhla jako ve starém Malování) · tvar a míra prohnutí v liště nahoře"
            : "Táhni od začátku ke konci · táhlo nad vlnou mění výšku vln, prostřední prohne osu · tvar a délka vln v liště nahoře";

        protected override Obj Create(PointF p, MouseButtons b)
        {
            var o = new LineObj { A = p, B = p, Arrow = arrow, C1 = Col(b), C2 = Back(b) };
            Apply(o);
            if (family == 2) o.Bend = 0;
            return o;
        }

        protected override void Apply(Obj o)
        {
            var l = (LineObj)o;
            l.Width = Settings.Int(arrow ? "width.arrow" : "width.line");
            l.Head = Settings.Int("arrow.head");
            l.Dash = Settings.Int("line.dash");
            l.Form = family == 0 ? (l.Form == 1 ? 1 : 0) : family == 1 ? Settings.Int("curve.form") : Settings.Int("wave.form");   // rovná prohnutá táhlem zůstane obloukem
            if (family == 1) l.Bend = Settings.Int("curve.bend") / 100f;
            if (family == 1 && l.Form == 6) { var k = FreeCurve(); l.K1 = k[0]; l.K2 = k[1]; }
            l.Amp = Settings.Int("wave.amp"); l.Wave = Settings.Int("wave.len");
        }

        protected override void Shape(PointF from, PointF p, Keys mods) => ((LineObj)live).B = Obj.Snap(from, p, mods);

        /// <summary>Řídicí body volné křivky z nastavení (procenta délky); naposledy tažený tvar se pamatuje.</summary>
        static PointF[] FreeCurve()
        {
            var v = Settings.Str("curve.free").Split(',').Select(x => int.TryParse(x, out int i) ? i / 100f : float.NaN).ToArray();
            if (v.Length != 4 || v.Any(float.IsNaN)) v = new[] { 0.33f, 0.3f, 0.67f, -0.3f };
            return new[] { new PointF(v[0], v[1]), new PointF(v[2], v[3]) };
        }

        protected override void Edited(int handle)
        {
            var l = (LineObj)live;
            if (handle == 2 && family == 1) Settings.Set("curve.bend", (int)Math.Round(l.Bend * 100));
            if (handle == 4 || handle == 5)
                Settings.Set("curve.free", string.Join(",", new[] { l.K1.X, l.K1.Y, l.K2.X, l.K2.Y }.Select(v => ((int)Math.Round(v * 100)).ToString())));
            if (handle == 3) Settings.Set("wave.amp", (int)Math.Round(l.Amp));
            if (handle >= 2) H.RefreshOptions();
        }
    }

    sealed class BoxTool : ObjTool
    {
        readonly bool ellipse;
        public BoxTool(IHost h, bool ellipse) : base(h) { this.ellipse = ellipse; }
        public override string Id => ellipse ? "ellipse" : "rect";
        public override string Name => ellipse ? "Elipsa" : "Obdélník";
        public override Keys Key => ellipse ? Keys.O : Keys.R;
        public override string Hint => "Táhni · Shift = " + (ellipse ? "kruh" : "čtverec") + " · obrys / výplň v liště nahoře · výplň barvou 2 · Enter položí";

        protected override Obj Create(PointF p, MouseButtons b)
        {
            var o = new BoxObj { R = new RectangleF(p, SizeF.Empty), Ellipse = ellipse, C1 = Col(b), C2 = Back(b) };
            Apply(o); return o;
        }

        protected override void Apply(Obj o)
        {
            var x = (BoxObj)o;
            x.Width = Settings.Int("width.shape");
            x.Fill = Settings.Int("shape.fill");
            x.Round = Settings.Bool("shape.round");
            x.Dash = Settings.Int("line.dash");
        }

        protected override void Shape(PointF from, PointF p, Keys mods)
        {
            if ((mods & Keys.Shift) != 0)
            {
                float s = Math.Max(Math.Abs(p.X - from.X), Math.Abs(p.Y - from.Y));
                p = new PointF(from.X + s * Math.Sign(p.X - from.X + 1e-6f), from.Y + s * Math.Sign(p.Y - from.Y + 1e-6f));
            }
            ((BoxObj)live).R = RectangleF.FromLTRB(Math.Min(from.X, p.X), Math.Min(from.Y, p.Y), Math.Max(from.X, p.X), Math.Max(from.Y, p.Y));
        }
    }

    sealed class RedactTool : ObjTool
    {
        public RedactTool(IHost h) : base(h) { }
        public override string Id => "redact";
        public override string Name => "Zakrytí";
        public override Keys Key => Keys.Z;
        public override string Hint => "Táhni přes citlivé místo · černě je bezpečné; pixelace a rozmazání se dají u textu prolomit · okolní barvou smaže text na jednobarevném podkladu";

        protected override Obj Create(PointF p, MouseButtons b) { var o = new RedactObj { R = new RectangleF(p, SizeF.Empty) }; Apply(o); return o; }
        protected override void Apply(Obj o) { var r = (RedactObj)o; r.Mode = Settings.Int("redact.mode"); r.Strength = Settings.Int("redact.strength"); }
        protected override void Shape(PointF from, PointF p, Keys mods) =>
            ((RedactObj)live).R = RectangleF.FromLTRB((float)Math.Floor(Math.Min(from.X, p.X)), (float)Math.Floor(Math.Min(from.Y, p.Y)), (float)Math.Ceiling(Math.Max(from.X, p.X)), (float)Math.Ceiling(Math.Max(from.Y, p.Y)));
    }

    sealed class NumberTool : ObjTool
    {
        DateTime lastDigit;
        public NumberTool(IHost h) : base(h) { }
        public override string Id => "number";
        public override string Name => "Číslo kroku";
        public override Keys Key => Keys.N;
        public override string Hint => "Klikni = další číslo (①②③…) · číslice na klávesnici změní číslo · počáteční číslo v liště nahoře";

        protected override Obj Create(PointF p, MouseButtons b)
        {
            var o = new NumberObj { Center = p, N = Settings.Int("number.next"), C1 = Col(b) };
            Apply(o); return o;
        }

        protected override void Apply(Obj o)
        {
            var n = (NumberObj)o;
            n.D = NumberObj.DiameterFor(Settings.Int("number.pt")); n.Square = Settings.Int("number.shape") == 1;
        }

        protected override void Shape(PointF from, PointF p, Keys mods) => ((NumberObj)live).Center = p;
        protected override void Created() { Settings.Set("number.next", ((NumberObj)live).N + 1); H.RefreshOptions(); }
        protected override void Edited(int handle) { if (live is NumberObj n) { Settings.Set("number.pt", NumberObj.PtFor(n.D)); H.RefreshOptions(); } }

        public override bool KeyDown(KeyEventArgs e)
        {
            bool digit = e.KeyCode >= Keys.D0 && e.KeyCode <= Keys.D9 || e.KeyCode >= Keys.NumPad0 && e.KeyCode <= Keys.NumPad9;
            if (live is NumberObj && digit && e.Modifiers == Keys.None)
            {
                var o = (NumberObj)live;
                int d = e.KeyCode >= Keys.NumPad0 ? e.KeyCode - Keys.NumPad0 : e.KeyCode - Keys.D0;
                o.N = (DateTime.Now - lastDigit).TotalSeconds < 1.2 && o.N < 1000 ? o.N * 10 + d : d;
                lastDigit = DateTime.Now;
                Settings.Set("number.next", o.N + 1); H.RefreshOptions(); Redraw();
                return true;
            }
            return base.KeyDown(e);
        }
    }

    sealed class StampTool : ObjTool
    {
        public StampTool(IHost h) : base(h) { }
        public override string Id => "stamp";
        public override string Name => "Značka";
        public override Keys Key => Keys.Shift | Keys.Z;
        public override string Hint => "Klikni = značka (vyber v liště nahoře nebo v galerii vpravo: pozor, info, hvězda, zákaz…) · táhnutím zvětšíš";
        static readonly System.Collections.Generic.Dictionary<string, Bitmap> icons = new System.Collections.Generic.Dictionary<string, Bitmap>();

        /// <summary>Ikona ukazuje právě zvolenou značku.</summary>
        public override Bitmap Image(int size)
        {
            int kind = Settings.Int("stamp.kind");
            string k = kind + "|" + size;
            if (!icons.TryGetValue(k, out var b))
            {
                b = new Bitmap(size, size);
                new StampObj { R = new RectangleF(0.5f, 0.5f, size - 1, size - 1), Type = kind }.Paint(b);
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

        protected override void Apply(Obj o) { var s = (StampObj)o; s.Type = Settings.Int("stamp.kind"); }

        protected override void Shape(PointF from, PointF p, Keys mods)
        {
            float d = Math.Max(Math.Abs(p.X - from.X), Math.Abs(p.Y - from.Y));
            if (d < 8) return;
            ((StampObj)live).R = new RectangleF(Math.Min(from.X, from.X + Math.Sign(p.X - from.X) * d), Math.Min(from.Y, from.Y + Math.Sign(p.Y - from.Y) * d), d, d);
        }
    }

    sealed class PolygonTool : ObjTool
    {
        bool building;
        public PolygonTool(IHost h) : base(h) { }
        public override string Id => "polygon";
        public override string Name => "Mnohoúhelník";
        public override Keys Key => Keys.Y;
        public override bool Busy => building || base.Busy;
        public override string Hint => "Klikej body · klik na první bod uzavře · dvojklik nebo Enter dokončí · Shift = po 15°";

        protected override Obj Create(PointF p, MouseButtons b)
        {
            var o = new PolyObj { C1 = Col(b), C2 = Back(b) };
            o.Pts.Add(p); o.Pts.Add(p);
            Apply(o); return o;
        }

        protected override void Apply(Obj o)
        {
            var x = (PolyObj)o;
            x.Width = Settings.Int("width.shape"); x.Fill = Settings.Int("shape.fill"); x.Dash = Settings.Int("line.dash");
        }

        protected override void Created() { building = true; }

        public override void Down(MouseEventArgs e, PointF p)
        {
            if (!building) { base.Down(e, p); return; }
            var po = (PolyObj)live;
            if (po.Pts.Count >= 4 && C.Near(po.Pts[0], e.Location, 8)) { po.Pts.RemoveAt(po.Pts.Count - 1); po.Closed = true; Finish(); return; }
            po.Pts[po.Pts.Count - 1] = Obj.Snap(po.Pts[po.Pts.Count - 2], p, Control.ModifierKeys);
            po.Pts.Add(po.Pts[po.Pts.Count - 1]);
            Redraw();
        }

        public override void Move(MouseEventArgs e, PointF p)
        {
            if (!building) { base.Move(e, p); return; }
            var po = (PolyObj)live;
            po.Pts[po.Pts.Count - 1] = Obj.Snap(po.Pts[po.Pts.Count - 2], p, Control.ModifierKeys);
            Redraw();
        }

        public override void Up(MouseEventArgs e, PointF p) { if (!building || creating) base.Up(e, p); }

        void Finish()
        {
            building = false;
            var po = (PolyObj)live;
            while (po.Pts.Count > 2 && po.Pts[po.Pts.Count - 1] == po.Pts[po.Pts.Count - 2]) po.Pts.RemoveAt(po.Pts.Count - 1);
            if (po.Pts.Count < 2 || po.Pts[0] == po.Pts[po.Pts.Count - 1] && po.Pts.Count == 2) { Cancel(); return; }
            Redraw(); C.Invalidate(); H.RefreshCommands();
        }

        public override void DoubleClick(PointF p) { if (building) { var po = (PolyObj)live; if (po.Pts.Count > 2) po.Pts.RemoveAt(po.Pts.Count - 1); Finish(); } else base.DoubleClick(p); }
        public override bool KeyDown(KeyEventArgs e) { if (building && e.KeyCode == Keys.Enter) { ((PolyObj)live).Pts.RemoveAt(((PolyObj)live).Pts.Count - 1); Finish(); return true; } return base.KeyDown(e); }
        public override bool Escape() { if (building) { ((PolyObj)live).Pts.RemoveAt(((PolyObj)live).Pts.Count - 1); Finish(); return true; } return base.Escape(); }
        public override void Commit() { if (building) { ((PolyObj)live).Pts.RemoveAt(((PolyObj)live).Pts.Count - 1); building = false; } base.Commit(); }
        public override void Overlay(Graphics g) { if (!building) base.Overlay(g); }
    }

    /// <summary>Text: klikni a piš; táhnutím určíš šířku zalomení. Dvojklik na položený text ho otevře znovu.</summary>
    class TextTool : ObjTool
    {
        public TextTool(IHost h) : base(h) { }
        public override string Id => "text";
        public override string Name => "Text";
        public override Keys Key => Keys.T;
        public override Cursor Cursor => Cursors.IBeam;
        public override string Hint => "Klikni a piš · táhnutím zvolíš šířku řádku · Esc nebo klik vedle = položit · dvojklik = upravit znovu · Ω symbol · x² x₂ index";
        protected TextObj T => live as TextObj;
        public override bool Editing => T != null && T.Editing;
        bool selecting;                                                    // tažení myší označuje text
        public override bool Busy => base.Busy || selecting;
        public bool HasTextSelection => Editing && T.HasSelection;
        protected override bool KeepEmpty => true;
        protected override bool PlaceOnClickOutside => true;

        protected override Obj Create(PointF p, MouseButtons b)
        {
            var t = new TextObj { Pos = p, C1 = Col(b), C2 = Back(b), Editing = true };
            Apply(t);
            t.Pos = new PointF(p.X, p.Y - t.LineH / 2);
            return t;
        }

        protected override void Apply(Obj o)
        {
            var t = (TextObj)o;
            t.FontName = Settings.Str("text.font"); t.SizePt = Settings.Int("text.size");
            t.Bold = Settings.Bool("text.bold"); t.Italic = Settings.Bool("text.italic");
            if (!(t is BubbleObj)) { t.Back = Settings.Int("text.back"); }
        }

        protected override void Shape(PointF from, PointF p, Keys mods)
        {
            if (Math.Abs(p.X - from.X) < 12) return;
            T.Wrap = Math.Abs(p.X - from.X);
            T.Pos = new PointF(Math.Min(from.X, p.X), Math.Min(from.Y, p.Y));
        }

        protected override bool BodyDown(MouseEventArgs e, PointF p)
        {
            if (!T.Editing || !T.TextRect().Contains(p)) return false;
            T.MoveCaret(T.CaretFromPoint(p), (Control.ModifierKeys & Keys.Shift) != 0); selecting = true;
            C.ResetCaret(); C.Invalidate();
            return true;
        }

        public override void Move(MouseEventArgs e, PointF p)
        {
            if (!selecting) { base.Move(e, p); return; }
            T.MoveCaret(T.CaretFromPoint(p), true); C.ResetCaret(); C.Invalidate();
        }

        public override void Up(MouseEventArgs e, PointF p)
        {
            if (!selecting) { base.Up(e, p); return; }
            selecting = false; H.RefreshCommands();
        }

        protected override Cursor BodyCursor(PointF p) => T.Editing && T.TextRect().Contains(p) ? Cursors.IBeam : Cursors.SizeAll;

        public override bool Char(char c)
        {
            if (!Editing) return false;
            if (c == '\b') T.Backspace();
            else if (c == '\r' || c == '\n') T.Insert("\n", true);
            else if (c >= ' ' && c != '\u007f') T.Insert(Script(c, Settings.Int("text.script")).ToString(), true);
            else return false;
            Redraw();
            return true;
        }

        /// <summary>Klávesy, které při psaní i s Ctrl patří kurzoru.</summary>
        public static bool Moves(Keys key) => key >= Keys.End && key <= Keys.Down || key == Keys.Delete || key == Keys.Back;

        public override bool KeyDown(KeyEventArgs e)
        {
            if (!Editing) return base.KeyDown(e);
            bool word = e.Control, sel = e.Shift;
            switch (e.KeyCode)
            {
                case Keys.Left: T.CaretBy(-1, word, sel); break;
                case Keys.Right: T.CaretBy(1, word, sel); break;
                case Keys.Up: T.CaretLine(-1, sel); break;
                case Keys.Down: T.CaretLine(1, sel); break;
                case Keys.Home: if (word) T.MoveCaret(0, sel); else T.CaretHomeEnd(false, sel); break;
                case Keys.End: if (word) T.MoveCaret(T.Text.Length, sel); else T.CaretHomeEnd(true, sel); break;
                case Keys.Delete: T.DeleteChar(word); Redraw(); break;
                case Keys.Back when word: T.Backspace(true); Redraw(); break;
                case Keys.Enter when (e.Modifiers & Keys.Control) != 0: Commit(); break;
                case Keys.Escape: Commit(); break;
                default: return false;
            }
            C.Invalidate(); H.RefreshCommands();
            return true;
        }

        public void InsertText(string s) { if (!Editing) return; T.Insert(s); Redraw(); C.ResetCaret(); }

        /// <summary>Označený text pro schránku (řádky jako ve Windows).</summary>
        public string SelectedText => HasTextSelection ? T.Selected.Replace("\n", "\r\n") : "";
        public void SelectAllText() { if (!Editing) return; T.SelectAll(); C.Invalidate(); H.RefreshCommands(); }

        /// <summary>Zpět a Znovu při psaní vrací po slovech; false = v textu už není co vrátit.</summary>
        public bool UndoText(bool redo = false)
        {
            if (!Editing || !(redo ? T.RedoTyping() : T.UndoTyping())) return false;
            Redraw(); C.ResetCaret(); H.RefreshCommands();
            return true;
        }
        public bool CanRedoText => Editing && T.CanRedoTyping;

        /// <summary>Smaže jen označený text; bez označení celý objekt.</summary>
        public override bool Delete()
        {
            if (!HasTextSelection) return base.Delete();
            T.DeleteChar(); Redraw(); H.RefreshCommands();
            return true;
        }

        const string Plain = "0123456789+-=()", Sup = "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾", Sub = "₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎";
        const string SupL = "ni", SupLs = "ⁿⁱ", SubL = "aeoxhklmnpst", SubLs = "ₐₑₒₓₕₖₗₘₙₚₛₜ";
        /// <summary>Horní a dolní index jako ve Wordu (H₂O, m²): znaky z Unicode; co tam není, zůstane normálně.</summary>
        public static char Script(char c, int mode)
        {
            if (mode == 0) return c;
            int i = Plain.IndexOf(c);
            if (i >= 0) return (mode == 1 ? Sup : Sub)[i];
            int j = (mode == 1 ? SupL : SubL).IndexOf(c);
            return j >= 0 ? (mode == 1 ? SupLs : SubLs)[j] : c;
        }

        public override void DoubleClick(PointF p)
        {
            if (T != null && !T.Editing && T.Hit(p)) { T.Editing = true; T.Caret = T.Text.Length; C.Invalidate(); return; }
            if (Editing && T.TextRect().Contains(p)) { selecting = false; T.SelectWord(T.CaretFromPoint(p)); C.Invalidate(); H.RefreshCommands(); return; }
            base.DoubleClick(p);
        }

        public override void Adopt(Obj o)
        {
            base.Adopt(o);
            if (T != null) { T.Editing = true; T.Caret = T.Text.Length; Redraw(); }
        }

        protected override void BeforeCommit()
        {
            selecting = false;
            if (T != null) T.EndEditing();
            if (Settings.Int("text.script") != 0) { Settings.Set("text.script", 0); H.RefreshOptions(); }      // index platí jen pro rozepsaný text
        }
        public override bool Escape() { if (live == null) return false; Commit(); return true; }

        public override void Overlay(Graphics g)
        {
            base.Overlay(g);
            if (!Editing) return;
            if (T.HasSelection) using (var br = new SolidBrush(Color.FromArgb(90, Theme.Accent))) foreach (var r in T.SelectionRects()) g.FillRectangle(br, C.ToView(r));
            C.DrawCaret(g, T.CaretRect());
        }
    }

    /// <summary>Bublina: klikni tam, kam má ukazovat, a táhni, kde má být; velikost se řídí textem.</summary>
    class BubbleTool : TextTool
    {
        public BubbleTool(IHost h) : base(h) { }
        public override string Id => "bubble";
        public override string Name => "Bublina";
        public override Keys Key => Keys.B;
        public override Cursor Cursor => Cursors.Cross;
        public override string Hint => "Klikni, kam má bublina ukazovat, a táhni na místo bubliny · piš · velikost se řídí textem · táhla: ocas, šířka řádku, přesun";
        protected BubbleObj Bb => live as BubbleObj;

        protected override Obj Create(PointF p, MouseButtons b)
        {
            var o = new BubbleObj { Tail = p, C1 = Col(b), C2 = Back(b), Editing = true };
            Apply(o);
            var sz = o.TextSize();
            o.Pos = new PointF(p.X + o.Px * 2, p.Y - o.Px * 4 - sz.Height);
            return o;
        }

        protected override void Apply(Obj o)
        {
            base.Apply(o);
            var bb = (BubbleObj)o;
            bb.Style = Settings.Int("bubble.kind"); bb.Wrap = Settings.Int("bubble.wrap");
            bb.Width = Settings.Int("width.bubble");
        }

        protected override void Shape(PointF from, PointF p, Keys mods)
        {
            if (Math.Abs(p.X - from.X) + Math.Abs(p.Y - from.Y) < 10) return;
            var sz = Bb.TextSize();
            Bb.Pos = new PointF(p.X - sz.Width / 2, p.Y - sz.Height / 2);
        }
    }
}
