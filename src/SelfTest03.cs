// Zkouška 0.3–0.4 ve skutečném okně: klávesy (jedinečné, přemapování v panelu, střety, AltGr), zjednodušený panel a lišta,
// panely vpravo, popisek a text (klik vedle jen položí, index), mnohoúhelník, číslo kroku, Ctrl+D, rychlý ořez, Hotovo,
// Ctrl+S nového obrázku do složky výstupů (otevřený soubor nikdy), žádné tiché ukládání, vložení při startu, arch ikon.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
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

        /// <summary>Porovnání vyhlazení písma (Ondřej: text je rozmazaný a nevýrazný): stejný text v několika nastaveních GDI+.</summary>
        static void TextSharpnessSheet()
        {
            var variants = new (string name, Action<Graphics> set)[]
            {
                ("A teď: posun půl px, AntiAliasGridFit, HQ", g => Model.Obj.Setup(g)),
                ("B bez posunu půl px", g => { Model.Obj.Setup(g); g.PixelOffsetMode = PixelOffsetMode.None; }),
                ("C B + lineární míchání", g =>
                {
                    Model.Obj.Setup(g); g.PixelOffsetMode = PixelOffsetMode.None; g.CompositingQuality = CompositingQuality.AssumeLinear;
                }),
                ("D B + kontrast 0", g => { Model.Obj.Setup(g); g.PixelOffsetMode = PixelOffsetMode.None; g.TextContrast = 0; }),
                ("E B + kontrast 12", g => { Model.Obj.Setup(g); g.PixelOffsetMode = PixelOffsetMode.None; g.TextContrast = 12; }),
                ("F ClearType bez posunu", g =>
                {
                    Model.Obj.Setup(g); g.PixelOffsetMode = PixelOffsetMode.None; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                }),
                ("G AntiAlias bez mřížky", g =>
                {
                    Model.Obj.Setup(g); g.PixelOffsetMode = PixelOffsetMode.None; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                }),
            };
            int rowH = 46, w = 1180;
            using (var b = Raster.New(w, variants.Length * rowH + 10, Color.White))
            {
                using (var lg = Graphics.FromImage(b)) using (var lf = new Font("Segoe UI", 8.5f))
                    for (int i = 0; i < variants.Length; i++) lg.DrawString(variants[i].name, lf, Brushes.DimGray, 4, 8 + i * rowH);
                for (int i = 0; i < variants.Length; i++)
                    using (var g = Graphics.FromImage(b))
                    {
                        variants[i].set(g);
                        float y = 6 + i * rowH;
                        var f1 = Model.Fonts.Get("Arial", 20 * 96f / 72, false, false); var f2 = Model.Fonts.Get("Segoe UI", 14 * 96f / 72, false, false);
                        {
                            g.DrawString("Klikni zde", f1, Brushes.Black, new PointF(250, y), Model.Fonts.Format);
                            g.DrawString("Klikni zde", f1, Brushes.Black, new PointF(420.5f, y + 0.5f), Model.Fonts.Format);
                            using (var red = new SolidBrush(MainForm.QuickRed)) g.DrawString("Tady chybí jméno", f2, red, new PointF(590, y + 6),
                                Model.Fonts.Format);
                            g.DrawString("Tady chybí jméno", f2, Brushes.Black, new PointF(770, y + 6), Model.Fonts.Format);
                            g.DrawString("Tučně", Model.Fonts.Get("Arial", 20 * 96f / 72, true, false), Brushes.Black, new PointF(950, y), Model.Fonts.Format);
                        }
                    }
                b.Save(Path.Combine(dir, "text-ostrost.png"), ImageFormat.Png);
            }
            // skutečný text (TextObj) proti dřívějšímu nastavení A: tmavých pixelů musí být víc (ostřejší, výraznější písmo)
            int Dark(Action<Bitmap> draw)
            {
                using (var b = Raster.New(260, 40, Color.White))
                {
                    draw(b);
                    int n = 0;
                    for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
                    {
                        var c = Raster.Pixel(b, x, y); if (c.R < 60 && c.G < 60 && c.B < 60) n++;
                    }
                    return n;
                }
            }
            var font = Model.Fonts.Get("Segoe UI", 14 * 96f / 72, false, false);
            int before = Dark(b => { using (var g = Graphics.FromImage(b))
            {
                Model.Obj.Setup(g); g.DrawString("Tady chybí jméno", font, Brushes.Black, new PointF(4, 6), Model.Fonts.Format);
            }
            });
            int now = Dark(b => new Model.TextObj { Pos = new PointF(4, 6), Text = "Tady chybí jméno", FontName = "Segoe UI", SizePt = 14,
                C1 = Color.Black }.Paint(b));
            bool win = Environment.OSVersion.Platform == PlatformID.Win32NT;
            Need("písmo textu je výraznější než v 0.4 (tmavé pixely tahů)", !win || now > before * 1.15,
                $"0.4: {before}, teď: {now}" + (win ? "" : " (Mono míchá bez gamy, rozdíl jen ve Windows)"));
        }

        static void Steps03()
        {
            TextSharpnessSheet();
            var cmds = F.Commands;
            var dup = cmds.Values.SelectMany(c => c.Default.Select(k => (k, c.Id))).GroupBy(x => x.k).Where(g => g.Count() > 1)
                .Select(g => Cmd.KeyName(g.Key) + ": " + string.Join("/", g.Select(x => x.Id))).ToList();
            Need($"výchozí klávesy jsou jedinečné ({cmds.Count} příkazů a nástrojů)", dup.Count == 0, string.Join(", ", dup));
            var reserved = cmds.Values.SelectMany(c => c.Default.Where(k => KeyMap.Reserved(k,
                c.Global) != null).Select(k => c.Id + " " + Cmd.KeyName(k))).ToList();
            Need("žádná výchozí klávesa není vyhrazená (AltGr, Esc, mezerník…)", reserved.Count == 0, string.Join(", ", reserved));

            // panel vlevo: jeden sloupec s každodenními nástroji; v nabídce Nástroje jsou všechny
            var panel = F.ToolBox.Tools.Select(t => t.Id).ToList();
            Need($"panel vlevo: jeden sloupec, {panel.Count} nástrojů (bez lupy, vlnovky, zahnuté šipky, mnohoúhelníku)", F.ToolBox.Columns == 1 &&
                panel.Count <= 18 &&
                !panel.Intersect(new[] { "magnifier", "wave", "arrowwave", "arrowcurve", "curve", "polygon", "callout" }).Any() &&
                    !F.Tools.Any(t => t.Id == "magnifier"),
                F.ToolBox.Columns + " sl.: " + string.Join(" ", panel));
            var noMenu = cmds.Values.Where(c => c.Tool != null && !c.Items.OfType<ToolStripMenuItem>().Any()).Select(c => c.Id).ToList();
            Need($"nabídka Nástroje má všech {F.Tools.Count} nástrojů", noMenu.Count == 0, string.Join(", ", noMenu));
            var barIds = F.Bar.Items.Cast<ToolStripItem>().Select(i => (i.Tag as Cmd)?.Id).Where(x => x != null).ToList();
            Need("lišta nahoře bez dvojic s panelem (ořez, šipka, bublina) a s Hotovo", barIds.Contains("done") &&
                !barIds.Intersect(new[] { "cropsel", "quickarrow", "quickbubble", "quickframe", "cut", "rotl" }).Any(),
                string.Join(" ", barIds));
            Need("paleta 32 barev ve 2 řadách", Settings.Palette().Count == 32);

            // panely vpravo jdou vypnout a znovu zapnout (chyba z 0.3: po vypnutí obou se už neukázaly)
            cmds["gallery"].Run(); cmds["history"].Run(); Pump();
            bool off = !F.Gallery.Visible && !F.History.Visible;
            cmds["history"].Run(); cmds["gallery"].Run(); Pump();
            Need("galerie a historie: po vypnutí obou jdou zase zapnout", off && F.Gallery.Visible && F.History.Visible && F.Gallery.Parent.Visible,
                $"vypnuto {off}, galerie {F.Gallery.Visible}, historie {F.History.Visible}");

            // popisek: rámeček kolem pole, bublina vedle, rovnou se píše; klik vedle ho jen položí
            F.NewBlank(960, 600, Color.White);
            FakeScreen(D.Bmp);
            D.MarkSaved();
            F.Canvas.SetZoom(1);
            F.SetColor(MainForm.QuickRed, 1);
            Use("callout");
            Drag(new PointF(104, 112), new PointF(416, 150));
            Type("Tady chybí jméno");
            var co = (F.CurrentTool as ObjTool)?.Live as Model.CalloutObj;
            Need("popisek: rámeček kolem pole, bublina vpravo a rovnou se píše", co != null && co.Editing && co.Text == "Tady chybí jméno" &&
                co.Body().Left > co.Target.Right,
                co == null ? "nic" : co.Target + " " + co.Body());
            ShotWindow("okno-popisek.png");
            int steps = D.History.Steps.Count;
            Click(new PointF(700, 400));
            Need("klik vedle popisek jen položí, nový nevznikne", (F.CurrentTool as ObjTool)?.Live == null && D.History.Steps.Count == steps &&
                D.History.Top.Label.StartsWith("Popisek"),
                D.History.Steps.Count + " " + D.History.Top.Label);
            var fr = Raster.Pixel(D.Bmp, 104, 131);
            Need("popisek: červený rámeček v obrázku", fr.R > 200 && fr.G < 90, fr.ToString());
            Use("text"); Click(new PointF(600, 480)); Type("Klikni zde");
            steps = D.History.Steps.Count;
            Click(new PointF(300, 560));
            Need("text: klik vedle ho jen položí", (F.CurrentTool as ObjTool)?.Live == null && D.History.Steps.Count == steps,
                D.History.Steps.Count.ToString());
            Click(new PointF(300, 560));
            Need("text: další klik začne nový", (F.CurrentTool as ObjTool)?.Live is Model.TextObj);
            Type("H"); F.CurrentTool.OptionsChanged();
            Settings.Set("text.script", 2); Type("2O"); Settings.Set("text.script", 1); Type("2"); Settings.Set("text.script", 0);
            var tx = (F.CurrentTool as ObjTool)?.Live as Model.TextObj;
            Need("dolní a horní index: H₂O²", tx?.Text == "H₂O²", tx?.Text ?? "nic");
            F.CurrentTool.Commit();

            // mnohoúhelník: klávesa jiného nástroje uprostřed kreslení ho položí a přepne
            Use("polygon"); Click(new PointF(500, 300)); Click(new PointF(600, 320)); Click(new PointF(560, 400));
            Key(Keys.A);
            Need("mnohoúhelník nezamrzne: klávesa A uprostřed kreslení přepne na šipku", F.CurrentTool.Id == "arrow" &&
                (D.History.Top.Label.StartsWith("Mnohoúhelník") || D.History.Top.Label.StartsWith("Lomená")), F.CurrentTool.Id + " " + D.History.Top.Label);

            // číslo kroku: velikost v bodech jako písmo, u nového obrázku od 1
            Settings.Set("number.pt", 32); Use("number"); Click(new PointF(800, 100));
            var num = (F.CurrentTool as ObjTool)?.Live as Model.NumberObj;
            Need("číslo kroku: velikost 32 bodů = kroužek 64 px", num != null && Math.Abs(num.D - 64) < 0.1, num?.D.ToString() ?? "nic");
            F.CurrentTool.Commit();
            Settings.Set("number.next", 67);
            F.NewBlank(300, 200, Color.White);
            Need("číslo kroku: nový obrázek čísluje zase od 1", Settings.Int("number.next") == 1, Settings.Int("number.next").ToString());
            F.NewBlank(960, 600, Color.White); FakeScreen(D.Bmp); D.MarkSaved();

            // Ctrl+D: živý objekt, pak poslední objekt, pak výběr
            Use("arrow"); Drag(new PointF(600, 220), new PointF(700, 170));
            int n0 = D.History.Steps.Count;
            Key(Keys.Control | Keys.D);
            var a1 = (F.CurrentTool as ObjTool)?.Live as Model.LineObj;
            Need("Ctrl+D: kopie živé šipky o 12 px vedle", a1 != null && Math.Abs(a1.A.X - 612) < 0.1 && D.History.Steps.Count == n0 + 1,
                a1?.A + " kroků " + D.History.Steps.Count);
            F.CurrentTool.Commit();
            Key(Keys.Control | Keys.D);
            var a2 = (F.CurrentTool as ObjTool)?.Live as Model.LineObj;
            Need("Ctrl+D bez živého objektu zkopíruje poslední položený", a2 != null && Math.Abs(a2.A.X - 624) < 0.1, a2?.A.ToString() ?? "nic");
            F.CurrentTool.Commit();
            Use("select"); Drag(new PointF(600, 40), new PointF(700, 100));
            Key(Keys.Control | Keys.D);
            var st = F.CurrentTool as SelectTool;
            Need("Ctrl+D na výběru: plovoucí kopie o 12 px vedle", st?.Float != null && st.Float.Dest.X == 612 && st.Float.Dest.Y == 52,
                st?.Float?.Dest.ToString() ?? "nic");
            st?.Deselect();

            // rychlý ořez a návrat k předchozímu nástroji
            Settings.Set("crop.instant", true);
            Use("arrow"); Use("crop");
            Drag(new PointF(40, 40), new PointF(840, 540));
            Need("rychlý ořez hned po puštění myši, pak zase šipka", D.Width == 800 && D.Height == 500 && F.CurrentTool.Id == "arrow",
                D.Bmp.Size + " " + F.CurrentTool.Id);

            // Hotovo: zkopíruje a uloží nový obrázek do Stažené soubory\PaintBoyOut (tady do složky zkoušky)
            string outDir = Path.Combine(dir, "vystupy");
            F.DoneCmd(); Pump();
            Need("Hotovo uloží nový obrázek jako PaintBoyPic-datum.png do složky výstupů", D.AutoNamed && D.Path != null &&
                Path.GetDirectoryName(D.Path) == outDir &&
                Regex.IsMatch(Path.GetFileName(D.Path), @"^PaintBoyPic-\d{8}-\d{6}(-\d+)?\.png$") && SameAsFile(D.Path) && !D.Dirty, D.Path + " neuloženo " + D.Dirty);
            try
            {
                using (var back = ImageIO.FromClipboard(out _))
                    Need("Hotovo zkopíruje celý obrázek", back != null && back.Size == D.Bmp.Size, back == null ? "nic" : back.Size.ToString());
            }
            catch (Exception ex) { Need("Hotovo zkopíruje celý obrázek", Environment.OSVersion.Platform != PlatformID.Win32NT, "bez schránky: " + ex.Message); }

            // žádné tiché ukládání: upravený obrázek zůstane neuložený, dokud ho neuloží Hotovo, Ctrl+S nebo Ano při otázce
            string first = D.Path;
            Use("rect"); Drag(new PointF(300, 300), new PointF(420, 380)); F.CurrentTool.Commit();
            for (int i = 0; i < 10; i++) { Thread.Sleep(50); Pump(); }
            Need("po úpravě se nic neuloží samo (při zavření se Paint-Boy zeptá)", D.Dirty && SameAsFile(first) == false, "neuloženo " + D.Dirty);
            Need("oznámení na plátně po Hotovo (Zkopírováno a uloženo)", (F.Canvas.ToastText ?? "").IndexOf("uloženo", StringComparison.OrdinalIgnoreCase) >= 0,
                F.Canvas.ToastText ?? "nic");

            // Ctrl+S nového obrázku bez dialogu; nový obrázek se před zavřením uloží sám
            F.NewBlank(300, 200, Color.White);
            Use("rect"); Drag(new PointF(20, 20), new PointF(120, 90)); F.CurrentTool.Commit();
            Need("Ctrl+S nového obrázku uloží hned do složky výstupů (bez dialogu)", F.Save() && D.AutoNamed && Path.GetDirectoryName(D.Path) == outDir &&
                D.Path != first && SameAsFile(D.Path), D.Path);
            int files = Directory.GetFiles(outDir).Length;
            Need("ve složce výstupů jsou jen hotové obrázky (žádné dočasné soubory)", files == 2 && Directory.GetFiles(outDir, "*.pbtmp").Length == 0,
                string.Join(", ", Directory.GetFiles(outDir).Select(Path.GetFileName)));

            // otevřený soubor se sám nikdy nepřepíše
            string orig = Path.Combine(dir, "otevreny.png");
            using (var b = Raster.New(200, 120, Color.LightYellow)) b.Save(orig, ImageFormat.Png);
            var hash0 = File.ReadAllBytes(orig);
            F.Open(orig, false);
            Use("rect"); Drag(new PointF(10, 10), new PointF(90, 60)); F.CurrentTool.Commit();
            F.DoneCmd(); Pump();
            Need("otevřený soubor se sám nikdy nepřepíše (ani Hotovo)", !D.AutoNamed && File.ReadAllBytes(orig).SequenceEqual(hash0) && D.Dirty,
                $"auto {D.AutoNamed}");
            D.MarkSaved();

            // panel zkratek: přemapování, střet, vyhrazená klávesa, výchozí vše
            F.ShowShortcuts(); Pump();
            var p = F.ShortcutsPanel;
            Need("panel Zkratky ukáže příkazy a nástroje po skupinách", p != null && p.List.RowCount > 60, p == null ? "nic" : p.List.RowCount + " řádků");
            ShotWindow("okno-zkratky.png", false);
            p.List.Start(cmds["t.polygon"], -1); p.List.Feed(Keys.Control | Keys.Shift | Keys.H);
            Need("přemapování: nová klávesa se uloží do nastavení", cmds["t.polygon"].Bound.Contains(Keys.Control | Keys.Shift | Keys.H) &&
                Settings.Str("keys.map").Contains("t.polygon=") && Settings.Str("keys.map").Contains("Ctrl+Shift+H"), Settings.Str("keys.map"));
            F.NewBlank(400, 300, Color.White);
            Use("select"); Key(Keys.Control | Keys.Shift | Keys.H);
            Need("nová klávesa hned funguje (Ctrl+Shift+H = mnohoúhelník)", F.CurrentTool.Id == "polygon", F.CurrentTool.Id);
            p.List.Start(cmds["t.arrow"], -1); p.List.Feed(Keys.B);
            var bubbleItem = cmds["t.bubble"].Items.OfType<ToolStripMenuItem>().FirstOrDefault();
            Key(Keys.B);
            Need("střet: B si vezme šipka, bublina ho ztratí (i v nabídce)", F.CurrentTool.Id == "arrow" && !cmds["t.bubble"].Bound.Contains(Keys.B) &&
                bubbleItem?.ShortcutKeyDisplayString == "" && p.Note.Contains("ztratil"), p.Note);
            p.List.Start(cmds["done"], 0); p.List.Feed(Keys.Control | Keys.Alt | Keys.E);
            Need("AltGr (Ctrl+Alt) se nepřiřadí, Hotovo zůstane na Ctrl+Enter", cmds["done"].Keys == (Keys.Control | Keys.Enter) &&
                p.Note.Contains("nejde"), p.Note);
            p.List.Feed(Keys.Escape);
            p.ShowTab(1); Pump();
            ShotWindow("okno-vystup.png", false);
            p.ShowTab(0);
            KeyMap.ResetAll(cmds.Values); F.SaveKeys();
            Key(Keys.B);
            Need("Výchozí vše vrátí B bublině", F.CurrentTool.Id == "bubble" && Settings.Str("keys.map") == "", Settings.Str("keys.map"));
            F.LastDropDown?.Close(); Pump();

            using (var sheet = Glyphs.Sheet(Color.FromArgb(70, 70, 70))) sheet.Save(Path.Combine(dir, "ikony.png"), ImageFormat.Png);
            ShotWindow("okno-04.png");

            // výřez obrazovky odkudkoli (klávesa v celých Windows): zpráva WM_HOTKEY otevře snímek obrazovky
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                F.RegisterHotkeys();
                Need("výřez odkudkoli: Ctrl+PrtSc zaregistrovaná ve Windows", F.GlobalHotkeyOk &&
                    cmds["globalcapture"].Keys == (Keys.Control | Keys.PrintScreen), cmds["globalcapture"].KeyText);
                F.NewBlank(300, 200, Color.White); D.MarkSaved();
                F.HotkeyRegion = false;
                F.SimulateHotkey();
                for (int i = 0; i < 20 && D.Width == 300; i++) { Thread.Sleep(50); Pump(); }
                var vs = SystemInformation.VirtualScreen;
                Need("výřez odkudkoli: klávesa otevře snímek celé obrazovky v Paint-Boyi", D.Width == vs.Width && D.Height == vs.Height,
                    D.Bmp.Size + " vs " + vs.Size);
                F.HotkeyRegion = true;
            }
            Need("klávesa pro celé Windows smí PrtSc, ale ne samotné písmeno", KeyMap.Reserved(Keys.Control | Keys.PrintScreen, true) == null &&
                KeyMap.Reserved(Keys.D, true) != null && KeyMap.Reserved(Keys.PrintScreen) != null);

            // vložení ze schránky při startu
            F.NewBlank(640, 480, Color.White); D.Scratch = true;
            try
            {
                using (var b = Raster.New(321, 123, Color.Orange)) ImageIO.ToClipboard(b);
                Pump();
                F.StartPaste(true);
                Need("při startu se obrázek ze schránky vloží sám", D.Width == 321 && D.Height == 123, D.Bmp.Size.ToString());
            }
            catch (Exception ex)
            {
                Need("při startu se obrázek ze schránky vloží sám", Environment.OSVersion.Platform != PlatformID.Win32NT, "bez schránky: " + ex.Message);
            }
        }
    }
}
