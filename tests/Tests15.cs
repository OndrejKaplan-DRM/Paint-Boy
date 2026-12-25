// Testy psaní textu 1.2: označování, skoky a mazání po slovech, Zpět a Znovu po slovech, emoji, kopie objektu.
using System;
using System.Drawing;
using System.Linq;
using PaintBoy.Model;

namespace PaintBoy.Tests
{
    static partial class T
    {
        static TextObj Writing(string s) => new TextObj { Pos = new PointF(10, 10), Text = s, Caret = s.Length, Editing = true, FontName = "Arial", SizePt = 14,
            C1 = Color.Black };
        static void TypeIn(TextObj t, string s) { foreach (char c in s) t.Insert(c.ToString(), true); }

        public static void TestTextSelection()
        {
            var t = Writing("Klikni zde, prosím.\nDruhý řádek");
            Need(!t.HasSelection && t.Selected == "" && t.SelectionRects().Count == 0, "na začátku není nic označené");
            t.SelectWord(8); Need(t.Selected == "zde", "dvojklik označí slovo bez čárky: " + t.Selected);
            t.SelectWord(10); Need(t.Selected == ",", "dvojklik na čárku: " + t.Selected);
            t.SelectWord(t.Text.Length); Need(t.Selected == "řádek", "dvojklik za konec vezme poslední slovo: " + t.Selected);
            t.SelectAll(); Need(t.Selected == t.Text && t.SelectionRects().Count == 2, "Ctrl+A = všechno, dva řádky");
            t.CaretBy(-1); Need(!t.HasSelection && t.Caret == 0, "šipka vlevo zruší označení a kurzor dá na začátek");
            t.SelectAll(); t.CaretBy(1); Need(!t.HasSelection && t.Caret == t.Text.Length, "šipka vpravo na konec");
            t.MoveCaret(0, false); t.CaretBy(1, extend: true); t.CaretBy(1, extend: true); Need(t.Selected == "Kl", "Shift+šipka po písmenech: " + t.Selected);
            t.CaretBy(1, true, true); Need(t.Selected == "Klikni ", "Ctrl+Shift+šipka přidá slovo: " + t.Selected);
            t.CaretHomeEnd(true, true); Need(t.Selected == "Klikni zde, prosím.", "Shift+End do konce řádku: " + t.Selected);
            t.CaretLine(1, true); Need(t.SelStart == 0 && t.SelEnd > 19 && t.SelectionRects().Count == 2, "Shift+dolů na druhý řádek");
            t.MoveCaret(3, true); Need(t.Selected == "Kli", "označení se umí i zmenšit: " + t.Selected);
            var r = t.SelectionRects().Single(); Need(r.X == 10 && r.Width > 5 && r.Height == t.LineH, "obdélník označení: " + r);
        }

        public static void TestTextSelectionIsReplaced()
        {
            var t = Writing("Tady chybí jméno");
            t.SelectWord(6); t.Insert("je", true); Need(t.Text == "Tady je jméno" && t.Caret == 7 && !t.HasSelection, "psaní nahradí označené: " + t.Text);
            t.SelectWord(0); t.Insert("Zde\r\nuž"); Need(t.Text == "Zde\nuž je jméno", "vložení nahradí označené a sjednotí konce řádků: " + t.Text);
            t.SelectAll(); t.Backspace(); Need(t.Text == "" && t.Caret == 0, "Backspace smaže označené, ne jen znak");
            t.UndoTyping(); Need(t.Text == "Zde\nuž je jméno" && t.Selected == t.Text, "Zpět vrátí i označení");
            t.MoveCaret(3, false); t.DeleteChar(); Need(t.Text == "Zdeuž je jméno", "Delete spojí řádky: " + t.Text);
        }

        public static void TestTextWords()
        {
            var t = Writing("cena 1 250,50 Kč (bez DPH)");
            int[] Stops(int d)
            {
                var res = new System.Collections.Generic.List<int>(); t.MoveCaret(d > 0 ? 0 : t.Text.Length, false);
                for (int i = 0; i < 40; i++) { int was = t.Caret; t.CaretBy(d, true); if (t.Caret == was) break; res.Add(t.Caret); } return res.ToArray();
            }
            Need(Stops(1).SequenceEqual(new[] { 5, 7, 10, 11, 14, 17, 18, 22, 25, 26 }), "Ctrl+vpravo: " + string.Join(" ", Stops(1)));
            Need(Stops(-1).SequenceEqual(new[] { 25, 22, 18, 17, 14, 11, 10, 7, 5, 0 }), "Ctrl+vlevo: " + string.Join(" ", Stops(-1)));
            t = Writing("první druhé  třetí"); t.Backspace(true); Need(t.Text == "první druhé  ", "Ctrl+Backspace smaže slovo: „" + t.Text + "“");
            t.Backspace(true); Need(t.Text == "první ", "mezery i slovo před nimi: „" + t.Text + "“");
            t.MoveCaret(0, false); t.DeleteChar(true); Need(t.Text == "", "Ctrl+Delete: „" + t.Text + "“");
            t.DeleteChar(true); t.Backspace(true); t.Backspace(); t.DeleteChar(); Need(t.Text == "" && t.Caret == 0, "prázdný text");
        }

        public static void TestTextUndoByWords()
        {
            var t = Writing(""); t.Caret = 0;
            TypeIn(t, "Klikni zde a"); Need(t.Text == "Klikni zde a", t.Text);
            t.UndoTyping(); Need(t.Text == "Klikni zde ", "Zpět vrátí poslední slovo: „" + t.Text + "“");
            t.UndoTyping(); Need(t.Text == "Klikni ", "a další: „" + t.Text + "“");
            Need(t.RedoTyping() && t.Text == "Klikni zde " && t.CanRedoTyping, "Znovu: „" + t.Text + "“");
            TypeIn(t, "tam"); Need(t.Text == "Klikni zde tam" && !t.CanRedoTyping && !t.RedoTyping(), "nové psaní zahodí Znovu");
            for (int i = 0; i < 3; i++) t.Backspace(); Need(t.Text == "Klikni zde ", t.Text);
            t.UndoTyping(); Need(t.Text == "Klikni zde tam", "mazání po znacích se vrátí najednou: " + t.Text);
            t.Insert("vložené slovo"); t.UndoTyping(); Need(t.Text == "Klikni zde tam", "vložení je jeden krok");
            int n = 0; while (t.UndoTyping()) n++; Need(t.Text == "" && n >= 3 && n < 8, $"až na začátek: {n} kroků, „{t.Text}“");
            TypeIn(t, "x"); t.EndEditing(); Need(!t.UndoTyping() && !t.HasSelection && !t.Editing, "po položení textu už Zpět patří obrázku");
        }

        public static void TestTextEmojiStaysWhole()
        {
            var t = Writing("a😀b"); t.CaretBy(-1); t.CaretBy(-1); Need(t.Caret == 1, "šipka přeskočí celý znak: " + t.Caret);
            t.CaretBy(1); Need(t.Caret == 3, "a zpátky: " + t.Caret);
            t.Backspace(); Need(t.Text == "ab" && t.Caret == 1, "Backspace smaže celý znak: " + t.Text.Length);
            t = Writing("a😀b"); t.MoveCaret(2, false); Need(t.Caret == 1, "klik doprostřed znaku: " + t.Caret);
            t.DeleteChar(); Need(t.Text == "ab", "Delete smaže celý znak: " + t.Text.Length);
        }

        public static void TestTextCopyHasOwnHistory()
        {
            var t = Writing(""); t.Caret = 0; TypeIn(t, "jedna dvě"); t.SelectAll();
            var c = (TextObj)t.Clone();
            Need(c.Text == "jedna dvě" && !c.Editing && !c.HasSelection && !c.UndoTyping(), "kopie začíná bez označení a bez vlastní minulosti");
            c.Insert("X"); Need(t.UndoTyping() && t.Text == "jedna " && c.Text.Contains("X"), "Zpět v originálu se kopie netýká: " + t.Text + " / " + c.Text);
        }

        public static void TestTextSelectionInWrappedLines()
        {
            var t = Writing("jedna dva tři čtyři pět šest sedm osm devět deset"); t.Wrap = 90; t.SizePt = 12;
            var ls = t.Layout(); Need(ls.Count >= 3, "text se láme: " + ls.Count);
            t.SelectAll(); var all = t.SelectionRects();
            Need(all.Count == ls.Count && all.All(r => r.Width > 4 && r.Right <= t.Pos.X + 90 + t.Px), "označení na každém řádku: " + all.Count);
            t.MoveCaret(ls[1].Start, false); t.CaretHomeEnd(true, true);
            Need(t.SelectionRects().Count == 1 && !t.Selected.EndsWith(" "), "Shift+End jen po konec zalomeného řádku: „" + t.Selected + "“");
            for (int i = 0; i <= t.Text.Length; i++)
            {
                t.MoveCaret(i, false); t.MoveCaret(Math.Min(t.Text.Length, i + 7), true); var r = t.SelectionRects();
                Need(i == t.Text.Length ? r.Count == 0 : r.Count >= 1, "místo " + i);
            }
        }
    }
}
