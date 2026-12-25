// Zkouška 1.2: psaní textu jako jinde ve Windows – označení myší a klávesami, schránka, Zpět po slovech, tučně, nabídka na pravé tlačítko.
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        /// <summary>Klávesa celou cestou okna: nejdřív zkratky, a co nevyřídí ony, dostane nástroj.</summary>
        static void Press(Keys k) { if (!Key(k)) F.CurrentTool.KeyDown(new KeyEventArgs(k)); }
        static Model.TextObj Text => (F.CurrentTool as ObjTool)?.Live as Model.TextObj;

        static void WritingText()
        {
            const Keys C = Keys.Control, S = Keys.Shift;
            bool bold = Settings.Bool("text.bold");
            F.NewBlank(520, 260, Color.White); Use("rect"); Drag(new PointF(20, 20), new PointF(120, 90)); F.CurrentTool.Commit();
            ulong before = Raster.Hash(D.Bmp); int steps = D.History.Pos;

            Use("text"); Click(new PointF(40, 150)); Type("Klikni zde a potvrď");
            var box = Text.TextRect(); float mid = box.Y + box.Height / 2;
            Drag(new PointF(box.X + 1, mid), new PointF(box.Right + 60, mid + 40));
            string byMouse = Text.Selected; ShotWindow("text-oznaceni.png");
            F.CurrentTool.DoubleClick(new PointF(box.X + 4, mid)); string word = Text.Selected;
            Press(C | S | Keys.Right); string more = Text.Selected; Press(Keys.End); bool cleared = !Text.HasSelection && Text.Caret == Text.Text.Length;
            Need("text: tažení myší, dvojklik a Ctrl+Shift+šipka označují, End označení zruší", byMouse == "Klikni zde a potvrď" && word == "Klikni" &&
                more == "Klikni " && cleared, $"{byMouse} | {word} | {more} | {cleared}");

            Press(C | S | Keys.Left); Press(C | Keys.C); string copied = F.StatusText; string clip = ImageIO.ClipboardText();
            Press(C | Keys.X); string cut = Text?.Text; Press(C | Keys.Z); string undone = Text?.Text;
            Press(Keys.End); Press(C | Keys.V); string pasted = Text?.Text;
            Need("text: Ctrl+C a Ctrl+X berou jen označené slovo, Ctrl+Z ho vrátí a Ctrl+V vloží; text zůstane rozepsaný",
                copied.StartsWith("Zkopírován text (6 ") && cut == "Klikni zde a " && undone == "Klikni zde a potvrď" && F.CurrentTool.Editing &&
                (!IsWin || clip == "potvrď" && pasted == "Klikni zde a potvrďpotvrď"),
                $"{copied} | {clip} | {cut} | {undone} | {pasted}");

            Press(C | Keys.A); Type("Nový text tady"); string typed = Text.Text;
            Press(C | Keys.Z); string z1 = Text.Text; Press(C | Keys.Z); string z2 = Text.Text; Press(C | Keys.Y); string y1 = Text.Text;
            Press(C | Keys.Back); string back = Text.Text; Press(C | Keys.Home); bool home = Text.Caret == 0; Press(C | S | Keys.End);
            bool all = Text.Selected == Text.Text;
            Need("text: Ctrl+A a psaní nahradí všechno, Ctrl+Z a Ctrl+Y chodí po slovech, Ctrl+Backspace smaže slovo", typed == "Nový text tady" &&
                z1 == "Nový text " && z2 == "Nový " && y1 == "Nový text " && back == "Nový " && home && all,
                $"{typed} | {z1} | {z2} | {y1} | {back} | {home} {all}");

            Settings.Set("text.bold", false); F.CurrentTool.OptionsChanged(); Press(C | Keys.B); bool on = Text.Bold && Settings.Bool("text.bold");
            Press(C | Keys.B);
            var acts = F.ObjectActions(new PointF(box.X + 4, mid)); var ids = acts.Where(a => a.Id.StartsWith("text-")).ToList();
            Press(Keys.Home);
            bool none = F.ObjectActions(new PointF(box.X + 4, mid)).Where(a => a.Id == "text-cut" || a.Id == "text-copy").All(a => !a.Enabled && a.Why != null);
            Need("text: Ctrl+B mění rozepsaný text, pravé tlačítko nabídne Vyjmout, Kopírovat, Vložit a Označit", on && !Text.Bold && ids.Count == 4 &&
                ids.All(a => a.Enabled) && none, $"{on} {ids.Count} {none}");

            while (Text != null && Text.Text.Length > 0) Press(C | Keys.Z);
            bool empty = Text != null && D.History.Pos == steps + 1; Press(C | Keys.Z);
            bool closed = Text == null && D.History.Pos == steps && Raster.Hash(D.Bmp) == before;
            Press(C | Keys.Z); bool older = D.History.Pos == steps - 1; Press(C | Keys.Y);
            Need("text: Ctrl+Z až na prázdno rozepsaný text jen zavře, dřívější krok zůstane; další Ctrl+Z vrátí až ten", empty && closed && older &&
                Raster.Hash(D.Bmp) == before, $"{empty} {closed} {older}");

            Click(new PointF(40, 150)); Type("Hotový popisek"); Press(C | Keys.C); string whole = F.StatusText;
            Need("text: Ctrl+C bez označení text položí a zkopíruje celý obrázek", !F.CurrentTool.Editing && D.History.Pos == steps + 1 &&
                whole.StartsWith("Zkopírován celý obrázek") && (!IsWin || ClipHash() == Raster.Hash(D.Bmp)), whole);
            Press(C | Keys.Z);
            Need("text: po položení Ctrl+Z vrátí celý text najednou", Raster.Hash(D.Bmp) == before && D.History.Pos == steps);

            Use("bubble"); Drag(new PointF(200, 200), new PointF(320, 80)); Type("jedna dvě"); var b = Text.TextRect();
            F.CurrentTool.DoubleClick(new PointF(b.X + 3, b.Y + b.Height / 2)); string inBubble = Text.Selected; Type("X"); string changed = Text.Text;
            Need("bublina: označování funguje stejně", inBubble == "jedna" && changed == "X dvě", $"{inBubble} | {changed}");
            F.CurrentTool.Commit(); Settings.Set("text.bold", bold); D.MarkSaved();
        }
    }
}
