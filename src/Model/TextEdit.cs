// Psaní textu v objektu: kurzor, označení (Shift+šipky, myš, Ctrl+A), skoky a mazání po slovech, Zpět a Znovu po slovech.
// Kreslení a zalomení řádků je v Text.cs, klávesy a myš v UI/ObjTools.cs (TextTool).
using System;
using System.Collections.Generic;
using System.Drawing;

namespace PaintBoy.Model
{
    partial class TextObj
    {
        public int Caret;
        /// <summary>Druhý konec označení; −1 = nic není označené.</summary>
        public int Mark = -1;
        public bool Editing;

        int Clamp(int i) => Math.Max(0, Math.Min(Text.Length, i));
        public bool HasSelection => Mark >= 0 && Clamp(Mark) != Clamp(Caret);
        public int SelStart => HasSelection ? Math.Min(Clamp(Mark), Clamp(Caret)) : Clamp(Caret);
        public int SelEnd => HasSelection ? Math.Max(Clamp(Mark), Clamp(Caret)) : Clamp(Caret);
        public string Selected => Text.Substring(SelStart, SelEnd - SelStart);

        /// <summary>Přesune kurzor. extend = se Shiftem nebo tažením myší: označení se natahuje od místa, kde začalo.</summary>
        public void MoveCaret(int to, bool extend)
        {
            if (!extend) Mark = -1; else if (Mark < 0) Mark = Clamp(Caret);
            to = Clamp(to);
            if (to > 0 && to < Text.Length && char.IsLowSurrogate(Text[to]) && char.IsHighSurrogate(Text[to - 1])) to--;       // ne doprostřed emoji
            Caret = to; group = null;
        }

        public void SelectAll() { Mark = 0; Caret = Text.Length; group = null; }

        /// <summary>Označí slovo na místě (dvojklik); na mezeře slovo před ní.</summary>
        public void SelectWord(int at)
        {
            at = Clamp(at);
            if ((at == Text.Length || Sort(Text[at]) == 0) && at > 0) at--;
            int a = at, b = at;
            while (a > 0 && Sort(Text[a - 1]) == Sort(Text[at])) a--;
            while (b < Text.Length && Sort(Text[b]) == Sort(Text[at])) b++;
            Mark = a; Caret = b; group = null;
        }

        /// <summary>Druh znaku pro hranice slov: 0 mezera a konec řádku, 1 písmeno a číslice, 2 ostatní.</summary>
        static int Sort(char c) => char.IsWhiteSpace(c) ? 0 : char.IsLetterOrDigit(c) || char.IsSurrogate(c) || c == '_' ? 1 : 2;

        /// <summary>Sousední místo; dvojici, ze které se skládá jeden znak (emoji), nerozdělí.</summary>
        int Next(int i) => i >= Text.Length ? Text.Length : i + (char.IsHighSurrogate(Text[i]) && i + 1 < Text.Length && char.IsLowSurrogate(Text[i + 1]) ? 2 : 1);
        int Prev(int i) => i <= 0 ? 0 : i - (i > 1 && char.IsLowSurrogate(Text[i - 1]) && char.IsHighSurrogate(Text[i - 2]) ? 2 : 1);

        /// <summary>Začátek dalšího (d = 1) nebo tohoto a předchozího (d = −1) slova, jako ve Wordu.</summary>
        int Word(int i, int d)
        {
            if (d > 0)
            {
                if (i < Text.Length) { int k = Sort(Text[i]); while (k != 0 && i < Text.Length && Sort(Text[i]) == k) i++; }
                while (i < Text.Length && Sort(Text[i]) == 0) i++;
                return i;
            }
            while (i > 0 && Sort(Text[i - 1]) == 0) i--;
            if (i > 0) { int k = Sort(Text[i - 1]); while (i > 0 && Sort(Text[i - 1]) == k) i--; }
            return i;
        }

        public void CaretBy(int d, bool word = false, bool extend = false)
        {
            if (HasSelection && !extend && !word) { MoveCaret(d < 0 ? SelStart : SelEnd, false); return; }     // šipka označení zruší a kurzor dá na jeho kraj
            int i = Clamp(Caret);
            MoveCaret(word ? Word(i, d) : d < 0 ? Prev(i) : Next(i), extend);
        }

        public void CaretHomeEnd(bool end, bool extend = false)
        {
            var ls = Layout(); var l = ls[LineOf(Caret)];
            MoveCaret(end ? l.Start + (LineEndsWrapped(l) ? l.S.TrimEnd().Length : l.S.Length) : l.Start, extend);
        }

        public void CaretLine(int d, bool extend = false)
        {
            var ls = Layout(); int k = LineOf(Caret), t = k + d;
            if (t < 0 || t >= ls.Count) { MoveCaret(t < 0 ? 0 : Text.Length, extend); return; }
            float x = CaretRect().X - Pos.X;
            MoveCaret(ls[t].Start + IndexAtX(ls[t], x), extend);
        }

        // ---- změny textu ----
        /// <summary>Vloží text na místo kurzoru; co je označené, nahradí.</summary>
        public void Insert(string s, bool typed = false)
        {
            s = (s ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace('\t', ' ');
            if (s.Length == 0 && !HasSelection) return;
            Remember(typed && !HasSelection ? "psaní" : null);
            Cut(SelStart, SelEnd);
            Text = Text.Insert(Caret, s);
            Caret += s.Length;
            if (typed && s.Trim().Length == 0) group = null;              // mezera nebo Enter uzavře slovo: Zpět vrací po slovech
        }

        public void Backspace(bool word = false) => Erase(word ? Word(Clamp(Caret), -1) : Prev(Clamp(Caret)), Clamp(Caret), "mazání zpět");
        public void DeleteChar(bool word = false) => Erase(Clamp(Caret), word ? Word(Clamp(Caret), 1) : Next(Clamp(Caret)), "mazání vpřed");

        void Erase(int from, int to, string kind)
        {
            if (HasSelection) { kind = null; from = SelStart; to = SelEnd; }
            if (from == to) return;
            Remember(kind); Cut(from, to);
        }

        void Cut(int from, int to) { Text = Text.Remove(from, to - from); Caret = from; Mark = -1; }

        // ---- Zpět a Znovu při psaní ----
        struct Moment { public string Text; public int Caret, Mark; }
        List<Moment> past = new List<Moment>(), future = new List<Moment>();
        string group;                                                      // změny téhož druhu za sebou jsou jeden krok; null = další změna začne nový
        Moment Now => new Moment { Text = Text, Caret = Caret, Mark = Mark };

        void Remember(string kind)
        {
            if (kind == null || kind != group) { past.Add(Now); if (past.Count > 500) past.RemoveAt(0); }
            future.Clear(); group = kind;
        }

        public bool CanRedoTyping => future.Count > 0;
        public bool UndoTyping() => Swap(past, future);
        public bool RedoTyping() => Swap(future, past);

        bool Swap(List<Moment> from, List<Moment> to)
        {
            if (from.Count == 0) return false;
            to.Add(Now);
            var m = from[from.Count - 1]; from.RemoveAt(from.Count - 1);
            Text = m.Text; Caret = m.Caret; Mark = m.Mark; group = null;
            return true;
        }

        /// <summary>Konec psaní: označení zmizí a Zpět od teď vrací celý objekt.</summary>
        public void EndEditing() { Editing = false; Mark = -1; past = new List<Moment>(); future = new List<Moment>(); group = null; }

        /// <summary>Obdélníky označeného textu po řádcích (v bodech obrázku).</summary>
        public List<RectangleF> SelectionRects()
        {
            var res = new List<RectangleF>();
            if (!HasSelection) return res;
            var ls = Layout(); var f = Font; float lh = LineH;
            for (int i = 0; i < ls.Count; i++)
            {
                int from = ls[i].Start, to = from + ls[i].S.Length, a = Math.Max(SelStart, from), b = Math.Min(SelEnd, to);
                bool on = SelEnd > to && !LineEndsWrapped(ls[i]);          // označení pokračuje přes Enter: kousek navíc, ať je vidět i prázdný řádek
                if (a > to || b < from || a >= b && !(on && a <= to)) continue;
                float x = Fonts.Width(ls[i].S.Substring(0, a - from), f), w = Fonts.Width(ls[i].S.Substring(0, Math.Max(a, b) - from), f) - x;
                res.Add(new RectangleF(Pos.X + x, Pos.Y + i * lh, w + (on ? Px * 0.35f : 0), lh));
            }
            return res;
        }
    }
}
