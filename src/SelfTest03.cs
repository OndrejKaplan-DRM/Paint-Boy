// Zkouška 0.3 ve skutečném okně: klávesy (jedinečné, přemapování v panelu, střety, AltGr), popisek, lupa, Ctrl+D,
// rychlý ořez, Hotovo, samo-ukládání nového obrázku do složky výstupů (otevřený soubor nikdy), vložení při startu.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        static bool SameAsFile(string path)
        {
            if (!File.Exists(path)) return false;
            using (var b = ImageIO.Load(path, out _)) return b.Size == D.Bmp.Size && Raster.CountDiff(b, D.Bmp) == 0;
        }

        static void Steps03()
        {
            var cmds = F.Commands;
            var dup = cmds.Values.SelectMany(c => c.Default.Select(k => (k, c.Id))).GroupBy(x => x.k).Where(g => g.Count() > 1)
                .Select(g => Cmd.KeyName(g.Key) + ": " + string.Join("/", g.Select(x => x.Id))).ToList();
            Need($"výchozí klávesy jsou jedinečné ({cmds.Count} příkazů a nástrojů)", dup.Count == 0, string.Join(", ", dup));
            var reserved = cmds.Values.SelectMany(c => c.Default.Where(k => KeyMap.Reserved(k) != null).Select(k => c.Id + " " + Cmd.KeyName(k))).ToList();
            Need("žádná výchozí klávesa není vyhrazená (AltGr, Esc, mezerník…)", reserved.Count == 0, string.Join(", ", reserved));

            // popisek z lišty: rámeček kolem pole, bublina vedle, rovnou se píše
            F.NewBlank(960, 600, Color.White);
            FakeScreen(D.Bmp);
            D.MarkSaved();
            F.Canvas.SetZoom(1);
            F.SetColor(Color.Black, 1);
            cmds["quickcallout"].Run(); Pump();
            Need("Popisek na liště zvolí nástroj a červenou", F.CurrentTool.Id == "callout" && F.C1.ToArgb() == MainForm.QuickRed.ToArgb(), F.CurrentTool.Id + " " + F.C1);
            Drag(new PointF(104, 112), new PointF(416, 150));
            Type("Tady chybí jméno");
            var co = (F.CurrentTool as ObjTool)?.Live as Model.CalloutObj;
            Need("popisek: rámeček kolem pole, bublina vpravo a rovnou se píše", co != null && co.Editing && co.Text == "Tady chybí jméno" && co.Body().Left > co.Target.Right,
                co == null ? "nic" : co.Target + " " + co.Body());
            ShotWindow("okno-popisek.png");
            F.CurrentTool.Commit();
            var fr = Raster.Pixel(D.Bmp, 104, 131);
            Need("popisek: červený rámeček v obrázku a krok „Popisek“", fr.R > 200 && fr.G < 90 && D.History.Top.Label.StartsWith("Popisek"), fr + " " + D.History.Top.Label);

            // lupa: modré tlačítko zvětšené vedle
            Use("magnifier");
            Drag(new PointF(130, 460), new PointF(340, 470));
            F.CurrentTool.Commit();
            var lc = Raster.Pixel(D.Bmp, 340, 470);
            Need("lupa: uprostřed kruhu je zvětšený zdroj (modré tlačítko)", lc.B > 150 && lc.R < 90 && D.History.Top.Label.StartsWith("Lupa"), lc + " " + D.History.Top.Label);
            ShotWindow("okno-lupa.png");

            // Ctrl+D: živý objekt, pak poslední objekt, pak výběr
            Use("arrow"); Drag(new PointF(600, 220), new PointF(700, 170));
            int n0 = D.History.Steps.Count;
            Key(Keys.Control | Keys.D);
            var a1 = (F.CurrentTool as ObjTool)?.Live as Model.LineObj;
            Need("Ctrl+D: kopie živé šipky o 12 px vedle", a1 != null && Math.Abs(a1.A.X - 612) < 0.1 && D.History.Steps.Count == n0 + 1, a1?.A + " kroků " + D.History.Steps.Count);
            F.CurrentTool.Commit();
            Key(Keys.Control | Keys.D);
            var a2 = (F.CurrentTool as ObjTool)?.Live as Model.LineObj;
            Need("Ctrl+D bez živého objektu zkopíruje poslední položený", a2 != null && Math.Abs(a2.A.X - 624) < 0.1, a2?.A.ToString() ?? "nic");
            F.CurrentTool.Commit();
            Use("select"); Drag(new PointF(600, 40), new PointF(700, 100));
            Key(Keys.Control | Keys.D);
            var st = F.CurrentTool as SelectTool;
            Need("Ctrl+D na výběru: plovoucí kopie o 12 px vedle", st?.Float != null && st.Float.Dest.X == 612 && st.Float.Dest.Y == 52, st?.Float?.Dest.ToString() ?? "nic");
            st?.Deselect();

            // rychlý ořez a návrat k předchozímu nástroji
            Settings.Set("crop.instant", true);
            Use("arrow"); Use("crop");
            Drag(new PointF(40, 40), new PointF(840, 540));
            Need("rychlý ořez hned po puštění myši, pak zase šipka", D.Width == 800 && D.Height == 500 && F.CurrentTool.Id == "arrow", D.Bmp.Size + " " + F.CurrentTool.Id);

            // Hotovo: zkopíruje a uloží nový obrázek do Stažené soubory\PaintBoyOut (tady do složky zkoušky)
            string outDir = Path.Combine(dir, "vystupy");
            F.DoneCmd(); Pump();
            Need("Hotovo uloží nový obrázek jako PaintBoyPic-datum.png do složky výstupů", D.AutoNamed && D.Path != null && Path.GetDirectoryName(D.Path) == outDir &&
                Regex.IsMatch(Path.GetFileName(D.Path), @"^PaintBoyPic-\d{8}-\d{6}(-\d+)?\.png$") && SameAsFile(D.Path) && !D.Dirty, D.Path + " neuloženo " + D.Dirty);
            try
            {
                using (var back = ImageIO.FromClipboard(out _))
                    Need("Hotovo zkopíruje celý obrázek", back != null && back.Size == D.Bmp.Size, back == null ? "nic" : back.Size.ToString());
            }
            catch (Exception ex) { Need("Hotovo zkopíruje celý obrázek", Environment.OSVersion.Platform != PlatformID.Win32NT, "bez schránky: " + ex.Message); }

            // samo-ukládání po další úpravě (v pozadí)
            string first = D.Path;
            Use("rect"); Drag(new PointF(300, 300), new PointF(420, 380)); F.CurrentTool.Commit();
            bool dirty = D.Dirty, started = F.OutTick(true);
            for (int i = 0; i < 100 && D.Dirty; i++) { Thread.Sleep(50); Pump(); }
            Need("upravený nový obrázek se v pozadí sám uloží do stejného souboru", dirty && started && !D.Dirty && D.Path == first && SameAsFile(first), $"před {dirty}, začalo {started}, po {D.Dirty}");

            // Ctrl+S nového obrázku bez dialogu; nový obrázek se před zavřením uloží sám
            F.NewBlank(300, 200, Color.White);
            Use("rect"); Drag(new PointF(20, 20), new PointF(120, 90)); F.CurrentTool.Commit();
            Need("Ctrl+S nového obrázku uloží hned do složky výstupů (bez dialogu)", F.Save() && D.AutoNamed && Path.GetDirectoryName(D.Path) == outDir && D.Path != first && SameAsFile(D.Path), D.Path);
            Use("ellipse"); Drag(new PointF(150, 40), new PointF(260, 150)); F.CurrentTool.Commit();
            Need("nový obrázek se před zavřením nebo novým obrázkem uloží sám, bez otázky", D.Dirty && F.AskSave() && !D.Dirty && SameAsFile(D.Path));
            int files = Directory.GetFiles(outDir).Length;
            Need("ve složce výstupů jsou jen hotové obrázky (žádné dočasné soubory)", files == 2 && Directory.GetFiles(outDir, "*.pbtmp").Length == 0,
                string.Join(", ", Directory.GetFiles(outDir).Select(Path.GetFileName)));

            // otevřený soubor se sám nikdy nepřepíše
            string orig = Path.Combine(dir, "otevreny.png");
            using (var b = Raster.New(200, 120, Color.LightYellow)) b.Save(orig, ImageFormat.Png);
            var hash0 = File.ReadAllBytes(orig);
            F.Open(orig, false);
            Use("rect"); Drag(new PointF(10, 10), new PointF(90, 60)); F.CurrentTool.Commit();
            bool tick = F.OutTick(true);
            F.DoneCmd(); Pump();
            Need("otevřený soubor se sám nikdy nepřepíše (ani Hotovo)", !tick && !D.AutoNamed && File.ReadAllBytes(orig).SequenceEqual(hash0) && D.Dirty, $"tick {tick}, auto {D.AutoNamed}");
            D.MarkSaved();

            // panel zkratek: přemapování, střet, vyhrazená klávesa, výchozí vše
            F.ShowShortcuts(); Pump();
            var p = F.ShortcutsPanel;
            Need("panel Zkratky ukáže příkazy a nástroje po skupinách", p != null && p.List.RowCount > 60, p == null ? "nic" : p.List.RowCount + " řádků");
            ShotWindow("okno-zkratky.png", false);
            p.List.Start(cmds["quickframe"], -1); p.List.Feed(Keys.Control | Keys.Shift | Keys.H);
            Need("přemapování: nová klávesa se uloží do nastavení", cmds["quickframe"].Bound.Contains(Keys.Control | Keys.Shift | Keys.H) && Settings.Str("keys.map").Contains("quickframe=Ctrl+Shift+H"), Settings.Str("keys.map"));
            F.NewBlank(400, 300, Color.White);
            Use("select"); Key(Keys.Control | Keys.Shift | Keys.H);
            Need("nová klávesa hned funguje (Ctrl+Shift+H = červený rámeček)", F.CurrentTool.Id == "rect" && F.C1.ToArgb() == MainForm.QuickRed.ToArgb(), F.CurrentTool.Id);
            p.List.Start(cmds["quickarrow"], -1); p.List.Feed(Keys.B);
            var bubbleItem = cmds["t.bubble"].Items.OfType<ToolStripMenuItem>().FirstOrDefault();
            Key(Keys.B);
            Need("střet: B si vezme šipka, bublina ho ztratí (i v nabídce)", F.CurrentTool.Id == "arrow" && !cmds["t.bubble"].Bound.Contains(Keys.B) && bubbleItem?.ShortcutKeyDisplayString == "" && p.Note.Contains("ztratil"), p.Note);
            p.List.Start(cmds["done"], 0); p.List.Feed(Keys.Control | Keys.Alt | Keys.E);
            Need("AltGr (Ctrl+Alt) se nepřiřadí, Hotovo zůstane na Ctrl+Enter", cmds["done"].Keys == (Keys.Control | Keys.Enter) && p.Note.Contains("nejde"), p.Note);
            p.List.Feed(Keys.Escape);
            p.ShowTab(1); Pump();
            ShotWindow("okno-vystup.png", false);
            p.ShowTab(0);
            KeyMap.ResetAll(cmds.Values); F.SaveKeys();
            Key(Keys.B);
            Need("Výchozí vše vrátí B bublině", F.CurrentTool.Id == "bubble" && Settings.Str("keys.map") == "", Settings.Str("keys.map"));
            F.LastDropDown?.Close(); Pump();

            // vložení ze schránky při startu
            F.NewBlank(640, 480, Color.White); D.Scratch = true;
            try
            {
                using (var b = Raster.New(321, 123, Color.Orange)) ImageIO.ToClipboard(b);
                Pump();
                F.StartPaste(true);
                Need("při startu se obrázek ze schránky vloží sám", D.Width == 321 && D.Height == 123, D.Bmp.Size.ToString());
            }
            catch (Exception ex) { Need("při startu se obrázek ze schránky vloží sám", Environment.OSVersion.Platform != PlatformID.Win32NT, "bez schránky: " + ex.Message); }
        }
    }
}
