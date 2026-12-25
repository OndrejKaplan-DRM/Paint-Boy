// Zkouška 0.7 ve skutečném okně: každý nástroj si pamatuje svou barvu (i přes kapátko a výběr), Výřez a Vložit s textem
// na liště, pravé tlačítko na objektu (Upravit, Kopie vedle, Do popředí, Smazat), nová ikona aplikace.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        static bool SameColor(Color a, Color b) => a.ToArgb() == b.ToArgb();

        static void Steps07()
        {
            var red = Settings.DefaultCol("color.1");
            // barva pro každý nástroj
            Use("arrow"); F.SetColor(Color.Black, 1);
            Use("text");
            Need("text má svou barvu (výchozí červenou), i když šipka je černá", SameColor(F.C1, red), Settings.ToHex(F.C1));
            Use("arrow");
            Need("šipka si černou pamatuje", SameColor(F.C1, Color.Black), Settings.ToHex(F.C1));
            Use("select"); F.SetColor(Color.Green, 1); Use("rect");
            Need("barva zvolená ve výběru přejde na další nástroj (obdélník)", SameColor(F.C1, Color.Green), Settings.ToHex(F.C1));
            Use("text"); Use("picker"); F.SetColor(Color.Blue, 1); F.RestorePreviousTool(); Pump();
            Need("kapátko: nabraná barva patří nástroji, ke kterému se vrátí", F.CurrentTool.Id == "text" && SameColor(F.C1, Color.Blue),
                F.CurrentTool.Id + " " + Settings.ToHex(F.C1));
            Need("barvy nástrojů se ukládají do nastavení", Settings.Str("tool.colors").Contains("arrow=#000000") &&
                Settings.Str("tool.colors").Contains("text=#0000FF"), Settings.Str("tool.colors"));

            // lišta: Výřez a Vložit s textem
            var items = F.Bar.Items.Cast<ToolStripItem>().ToList();
            var cap = items.FirstOrDefault(i => (i.Tag as Cmd)?.Id == "capture"); var paste = items.FirstOrDefault(i => (i.Tag as Cmd)?.Id == "paste");
            Need("na liště je Výřez a Vložit i s textem", cap?.Text == "Výřez" && paste?.Text == "Vložit" &&
                cap.DisplayStyle == ToolStripItemDisplayStyle.ImageAndText,
                (cap?.Text ?? "–") + " / " + (paste?.Text ?? "–"));

            // pravé tlačítko na objektu
            F.NewBlank(800, 500, Color.White); D.MarkSaved();
            Use("rect"); F.SetColor(Color.Black, 1); Drag(new PointF(200, 150), new PointF(400, 300)); F.CurrentTool.Commit();
            Use("arrow"); F.SetColor(red, 1); Drag(new PointF(150, 220), new PointF(450, 220)); F.CurrentTool.Commit(); Pump();
            var onArrow = new PointF(300, 220); var onRect = new PointF(200, 180); var cross = new Point(200, 220);
            var a = F.ObjectActions(onArrow);
            Need("pravé tlačítko na šipce: Upravit, Kopie, Do popředí (už je navrchu), Smazat",
                a.Select(x => x.Id).SequenceEqual(new[] { "edit", "dup", "front", "delete" }) && a.First(x => x.Id == "delete").Enabled &&
                    !a.First(x => x.Id == "front").Enabled,
                string.Join(" ", a.Select(x => x.Id + (x.Enabled ? "+" : "-"))));
            var r = F.ObjectActions(onRect);
            Need("na obdélníku pod šipkou: Do popředí jde, smazat ne (přes něj se kreslilo)",
                r.Count == 4 && r.First(x => x.Id == "front").Enabled && !r.First(x => x.Id == "delete").Enabled && !r.First(x => x.Id == "edit").Enabled,
                string.Join(" ", r.Select(x => x.Id + (x.Enabled ? "+" : "-"))));
            bool arrowOnTop = Raster.Pixel(D.Bmp, cross.X, cross.Y).R > 150;
            r.First(x => x.Id == "front").Run(); Pump();
            var px = Raster.Pixel(D.Bmp, cross.X, cross.Y);
            Need("Do popředí: obdélník je přes šipku", arrowOnTop && px.R < 80 && px.G < 80 && D.History.Steps[D.History.Pos - 1].Label == "Obdélník",
                Settings.ToHex(px));
            if (F.Canvas.ObjectMenu != null && F.Canvas.ObjectMenu(onRect, Point.Round(F.Canvas.ToView(onRect))))
            {
                Pump(); ShotWindow("nabidka-objekt.png", false); F.LastObjectMenu?.Close(); Pump();
            }
            F.Commands["undo"].Run(); Pump();
            Need("Ctrl+Z vrátí šipku navrch", Raster.Pixel(D.Bmp, cross.X, cross.Y).R > 150);
            F.ObjectActions(onArrow).First(x => x.Id == "delete").Run(); Pump();
            var gone = Raster.Pixel(D.Bmp, 300, 220);
            Need("Smazat z nabídky odstraní šipku (pod ní bílá)", gone.R > 240 && gone.G > 240 && gone.B > 240, Settings.ToHex(gone));
            Use("arrow"); Drag(new PointF(500, 400), new PointF(700, 400));
            var live = (F.CurrentTool as ObjTool).Live as Model.LineObj;
            var l = F.ObjectActions(new PointF(600, 400));
            l.First(x => x.Id == "dup").Run(); Pump();
            var copy = (F.CurrentTool as ObjTool).Live as Model.LineObj;
            Need("Kopie vedle u rozdělané šipky: nová živá šipka o 12 px vedle", copy != null && copy != live && Math.Abs(copy.A.X - 512) < 0.5f,
                copy?.A.ToString());
            F.CurrentTool.Commit();
            Use("pencil");
            Need("u tužky pravé tlačítko zůstává barvou 2 (žádná nabídka)", F.ObjectActions(new PointF(600, 400)).Count == 0);
            D.MarkSaved();
            Use("arrow"); F.SetColor(red, 1);

            // ikona aplikace: velké náhledy pro kontrolu vzhledu
            using (var sheet = new Bitmap(256 + 64 + 48 + 32 + 24 + 20 + 16 + 90, 262, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Color.White); int x = 6;
                    foreach (int s in new[] { 256, 64, 48, 32, 24, 20, 16 }) { g.DrawImage(Glyphs.Get("app", s), x, 3); x += s + 12; }
                }
                sheet.Save(Path.Combine(dir, "ikona-aplikace.png"), ImageFormat.Png);
            }
        }
    }
}
