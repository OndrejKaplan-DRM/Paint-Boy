// Psaní do obrázku: text (kurzor, označení, slova, schránka, Zpět po slovech) a bublina, která je text s ocáskem.
// Samotné úpravy textu bez okna jsou v Model/TextEdit.cs, tady jsou klávesy a myš.
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.Model;

namespace PaintBoy.UI
{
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
