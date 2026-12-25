// Zkouška 0.9 ve skutečném okně, část 1: otázky na uložení při zavření, novém obrázku, otevření a dalším výřezu (Ano / Ne /
// Zrušit, selhané uložení, formát, který nejde uložit), všechny dialogy se snímkem a účinkem, výběr výřezu obrazovky myší.
// Modální okna nahrazují funkce z Dialogs (ShowHook, AskHook, CommonHook), jinak by zkouška čekala na klik.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        static ulong FileHash(string path)
        {
            ulong h = 1469598103934665603UL;
            foreach (byte b in File.ReadAllBytes(path)) { h ^= b; h *= 1099511628211UL; }
            return h;
        }

        static int Leftovers(string folder) => Directory.Exists(folder) ? Directory.GetFiles(folder, "*.pbtmp").Length : 0;

        static void Scribble() { Use("pencil"); Drag(new PointF(10, 10), new PointF(60, 40)); Pump(); }

        /// <summary>Snímek libovolného okna i s rámečkem (dialogy).</summary>
        static void ShotForm(Control f, string name)        // okno nebo rozbalovací panel (obojí má Bounds v souřadnicích obrazovky)
        {
            try
            {
                f.Refresh(); Pump(); System.Threading.Thread.Sleep(40); Pump();
                var r = f.Bounds;
                using (var b = new Bitmap(r.Width, r.Height))
                {
                    using (var g = Graphics.FromImage(b))
                        if (!ScreenBlt(g, r)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                    b.Save(Path.Combine(dir, name), ImageFormat.Png);
                }
            }
            catch (Exception ex) { Need("snímek dialogu " + name, false, ex.Message); }
        }

        static void Steps09()
        {
            var asked = new List<string>(); var answer = DialogResult.Cancel; int common = 0; string pick = null;
            Dialogs.AskHook = (text, buttons) => { asked.Add(text); return buttons == MessageBoxButtons.OK ? DialogResult.OK : answer; };
            Dialogs.CommonHook = d =>
            {
                common++; if (pick == null) return DialogResult.Cancel; if (d is FileDialog fd) fd.FileName = pick; return DialogResult.OK;
            };
            try
            {
                Closing(asked, a => answer = a, () => common, p => { pick = p; common = 0; });
                Replacing(asked, a => answer = a, p => pick = p);
                DialogTour(asked);
                PaletteDialogs();
                CaptureOverlay();
            }
            finally { Dialogs.AskHook = null; Dialogs.CommonHook = null; Dialogs.ShowHook = null; }
            F.NewBlank(400, 300, Color.White); D.MarkSaved(); Use("arrow");
        }

        // ---- zavření okna: Ondřej 2026-12-10 „při zavření se má vždy zeptat“ ----
        static void Closing(List<string> asked, Action<DialogResult> answer, Func<int> common, Action<string> pick)
        {
            string outDir = Output.Dir;
            int Files() => Directory.Exists(outDir) ? Directory.GetFiles(outDir).Length : 0;

            F.NewBlank(300, 200, Color.White); D.Scratch = true;
            asked.Clear();
            Need("zavření: prázdný obrázek po startu se neptá", F.ConfirmClose() && asked.Count == 0);

            Scribble();
            int n0 = Files();
            answer(DialogResult.Cancel); asked.Clear();
            bool go = F.ConfirmClose();
            Need("zavření s neuloženým obrázkem: otázka říká, kam se uloží; Zrušit nechá vše, jak je",
                !go && asked.Count == 1 && asked[0].Contains("není uložený") && asked[0].Contains(Output.FolderName) && D.Dirty && Files() == n0,
                    string.Join(" | ", asked));
            asked.Clear(); F.Close(); Pump();
            Need("křížek okna + Zrušit: okno zůstane otevřené", !F.IsDisposed && F.Visible && asked.Count == 1);
            answer(DialogResult.No); asked.Clear();
            Need("Ne: smí se zavřít a nic se neuloží", F.ConfirmClose() && asked.Count == 1 && Files() == n0);
            answer(DialogResult.Yes); asked.Clear(); pick(null);
            go = F.ConfirmClose();
            Need("Ano u nového obrázku: uloží do složky výstupů bez dialogu", go && Files() == n0 + 1 && common() == 0 && !D.Dirty && D.AutoNamed &&
                File.Exists(D.Path),
                $"souborů {n0}→{Files()}, dialogů {common()}, {D.Path}");
            asked.Clear();
            Need("uložený obrázek se při zavření neptá", F.ConfirmClose() && asked.Count == 0);

            // otevřený soubor: Ne ho nechá být, Ano uloží vedle něj novou verzi (1.0) a původní zůstane bajt po bajtu
            string file = Path.Combine(dir, "otevreny-09.png"), ver = Path.Combine(dir, "otevreny-09_v02.0.png");
            using (var b = Raster.New(120, 80, Color.White)) ImageIO.Save(b, file, 90);
            F.Open(file, false);
            ulong h0 = FileHash(file);
            Scribble();
            answer(DialogResult.No); asked.Clear();
            go = F.ConfirmClose();
            Need("otevřený soubor + Ne: soubor zůstane beze změny", go && FileHash(file) == h0 && !File.Exists(ver) && asked.Count == 1 &&
                asked[0].Contains("otevreny-09.png"), string.Join(" | ", asked));
            answer(DialogResult.Yes); asked.Clear();
            go = F.ConfirmClose();
            Need("otevřený soubor + Ano: otázka řekne jméno nové verze, uloží se vedle a původní zůstane bajt po bajtu", go && FileHash(file) == h0 &&
                File.Exists(ver) && D.Path == ver && SameAsFile(ver) &&
                !D.Dirty && Leftovers(dir) == 0 && asked.Count == 1 && asked[0].Contains("otevreny-09_v02.0.png"),
                    string.Join(" | ", asked).Replace("\n", " "));

            // uložení selže (místo souboru je složka): okno se nesmí zavřít a práce nesmí zmizet
            string blocked = Path.Combine(dir, "slozka-09.png");
            Directory.CreateDirectory(blocked);
            F.NewBlank(100, 60, Color.White); D.Path = blocked; D.Own = true;
            Scribble();
            answer(DialogResult.Yes); asked.Clear();
            go = F.ConfirmClose();
            Need("Ano, ale uložení selže: okno zůstane, hlášení o chybě, obrázek je dál neuložený, žádný dočasný soubor",
                !go && asked.Any(a => a.Contains("Uložení se nepovedlo")) && D.Dirty && Leftovers(dir) == 0,
                    string.Join(" | ", asked.Select(a => a.Replace("\n", " "))));

            // složka výstupů není dostupná (odpojený disk): Hotovo to musí říct, ne tvrdit „zkopírováno“ jako po úspěchu
            string outKeep = Settings.Str("out.dir");
            Settings.Set("out.dir", Path.Combine(file, "pod-souborem"));        // cesta pod existujícím souborem nejde vytvořit nikde
            F.NewBlank(100, 60, Color.White); Scribble();
            asked.Clear();
            F.Commands["done"].Run(); Pump();
            string said = F.StatusText;
            Need("Hotovo s nedostupnou složkou výstupů: řekne, že se uložit nepovedlo, a obrázek zůstane neuložený", said.Contains("NEPOVEDLO") && D.Dirty &&
                D.Path == null, said);
            Settings.Set("out.dir", outKeep);

            // formát, který Windows neumí zapsat (ICO, WebP, HEIC): nová verze vedle něj jako PNG, bez dialogu
            F.NewBlank(100, 60, Color.White); D.Path = Path.Combine(dir, "ikona-09.ico");
            Scribble();
            answer(DialogResult.Yes); pick(null);
            go = F.ConfirmClose();
            Need("Ano u formátu, který nejde uložit: nová verze jako PNG vedle něj, bez dialogu", go && common() == 0 && !D.Dirty &&
                D.Path == Path.Combine(dir, "ikona-09_v02.0.png") && File.Exists(D.Path), D.Path + ", dialogů " + common());

            // nový obrázek bez rychlého ukládání: Uložit jako; Zrušit v něm okno nezavře
            Settings.Set("out.quick", false);
            F.NewBlank(100, 60, Color.White); Scribble();
            answer(DialogResult.Yes); pick(null);
            go = F.ConfirmClose();
            Need("Ano s vypnutým rychlým ukládáním: Uložit jako; Zrušit v něm okno nezavře", !go && common() == 1 && D.Dirty, "dialogů " + common());
            string as_ = Path.Combine(dir, "ikona-09-jako");
            pick(as_);
            go = F.ConfirmClose();
            Need("Uložit jako bez přípony doplní .png a obrázek už není „samo-pojmenovaný“", go && File.Exists(as_ + ".png") && D.Path == as_ + ".png" &&
                !D.AutoNamed && !D.Dirty, D.Path);
            Settings.Set("out.quick", true);
        }

        // ---- nový obrázek, otevření, výřez přes neuložený obrázek ----
        static void Replacing(List<string> asked, Action<DialogResult> answer, Action<string> pick)
        {
            F.NewBlank(200, 120, Color.White);
            Scribble();
            var d0 = F.Doc;
            answer(DialogResult.Cancel); asked.Clear();
            F.Commands["new"].Run(); Pump();
            F.Commands["open"].Run(); Pump();
            F.Commands["pastenew"].Run(); Pump();
            bool pasteAsked = ImageIO.ClipboardHasImage();
            Need("Nový, Otevřít a Vložit jako nový přes neuložený obrázek se ptají; Zrušit nic nezmění", F.Doc == d0 && D.Dirty &&
                asked.Count == (pasteAsked ? 3 : 2), asked.Count + " otázek");

            // výřez obrazovky: neuložený hned, i bez úprav
            D.MarkSaved();
            F.Commands["capturefull"].Run(); Pump();
            Need("výřez obrazovky je neuložený hned po vzniku (tečka v titulku)", D.Fresh && D.Dirty && F.Text.StartsWith("•") && D.Width > 300, F.Text);
            answer(DialogResult.Cancel); asked.Clear();
            Need("zavření s neupraveným výřezem se zeptá", !F.ConfirmClose() && asked.Count == 1);
            var shot0 = D.Bmp; asked.Clear();
            F.HotkeyRegion = false; F.HotkeyCapture(); Pump();
            Need("další výřez přes neuložený výřez: otázka; Zrušit nechá původní (nový je ve schránce)", asked.Count == 1 && D.Bmp == shot0);
            answer(DialogResult.No); asked.Clear();
            F.HotkeyCapture(); Pump(); F.HotkeyRegion = true;
            Need("další výřez + Ne: starý se zahodí, nový je zase neuložený", asked.Count == 1 && D.Bmp != shot0 && D.Fresh);
            F.Commands["done"].Run(); Pump(); asked.Clear();
            Need("po Hotovo je výřez uložený a zavření se neptá", F.ConfirmClose() && asked.Count == 0 && !D.Dirty && !D.Fresh && File.Exists(D.Path));

            // obrázek vložený ze schránky do prázdného obrázku: zůstává ve schránce, takže se bez úprav neptá
            try
            {
                using (var clip = Raster.New(64, 48, Color.Orange)) ImageIO.ToClipboard(clip);
                F.NewBlank(300, 200, Color.White); D.Scratch = true;
                F.Commands["paste"].Run(); Pump(); asked.Clear();
                Need("vložení ze schránky do prázdného obrázku: bez úprav se zavření neptá", D.Width == 64 && F.ConfirmClose() && asked.Count == 0,
                    D.Bmp.Size.ToString());
            }
            catch (Exception ex)
            {
                Need("vložení ze schránky do prázdného obrázku", Environment.OSVersion.Platform != PlatformID.Win32NT, "bez schránky: " + ex.Message);
            }
        }

        // ---- dialogy: každý ukázat, vyfotit, nastavit a potvrdit ----
        static T Find<T>(Control root, int index = 0) where T : Control => All<T>(root).ElementAtOrDefault(index);
        static IEnumerable<T> All<T>(Control root) where T : Control
        {
            foreach (Control c in root.Controls) { if (c is T t) yield return t; foreach (var x in All<T>(c)) yield return x; }
        }

        // ---- okna barev u palety: mřížka 256 barev a Vlastní barva (0.9: jdou přes Dialogs.Common) ----
        static void PaletteDialogs()
        {
            var pal = F.PaletteBar; var cols = Palette.Colors256();
            Color old1 = F.C1, old2 = F.C2; string oldCustom = Settings.Str("colors.custom");
            var hook = Dialogs.CommonHook;
            var down = typeof(Control).GetMethod("OnMouseDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Control Grid() => (pal.GridDrop?.Items[0] as ToolStripControlHost)?.Control;
            try
            {
                F.Commands["more"].Run(); Pump();
                var g = Grid(); int s = g != null ? (g.Width - 2) / 16 : 0;
                Need("256 barev: příkaz otevře mřížku 16 × 16", pal.GridDrop != null && pal.GridDrop.Visible && g != null && s > 0 && g.Height == 16 * s + 2 &&
                    cols.Count == 256,
                    g == null ? "mřížka chybí" : g.Size + ", políčko " + s);
                if (g != null)
                {
                    ShotForm(pal.GridDrop, "dialog-256-barev.png");
                    down.Invoke(g, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 1 + 3 * s + s / 2, 1 + 5 * s + s / 2, 0) }); Pump();
                    Need("256 barev: levé tlačítko nastaví barvu 1 a mřížku zavře", F.C1.ToArgb() == cols[5 * 16 + 3].ToArgb() && pal.GridDrop == null,
                        Settings.ToHex(F.C1) + " čekám " + Settings.ToHex(cols[5 * 16 + 3]));
                    F.Commands["more"].Run(); Pump(); g = Grid();
                    if (g != null) { down.Invoke(g, new object[] { new MouseEventArgs(MouseButtons.Right, 1, 16 * s + 1, 1 + 2 * s + 2, 0) }); Pump(); }
                    Need("256 barev: pravé tlačítko nastaví barvu 2; klik na pravý okraj bere poslední sloupec téže řady", g != null &&
                        F.C2.ToArgb() == cols[2 * 16 + 15].ToArgb() && pal.GridDrop == null,
                        Settings.ToHex(F.C2) + " čekám " + Settings.ToHex(cols[2 * 16 + 15]));
                }

                var want = Color.FromArgb(12, 34, 56); var before = F.C1; int shown = 0;
                Dialogs.CommonHook = d => { shown++; return DialogResult.Cancel; };
                F.Commands["custom"].Run(); Pump();
                Need("Vlastní barva: Zrušit nic nezmění", shown == 1 && F.C1.ToArgb() == before.ToArgb(), shown + " × okno, " + Settings.ToHex(F.C1));
                Dialogs.CommonHook = d => { shown++; if (d is ColorDialog cd) { cd.Color = want; return DialogResult.OK; } return DialogResult.Cancel; };
                F.Commands["custom"].Run(); Pump();
                Need("Vlastní barva: OK nastaví barvu 1 a zapamatuje vlastní barvy okna", shown == 2 && F.C1.ToArgb() == want.ToArgb() &&
                    Settings.Str("colors.custom").Split(',').Length == 16,
                    Settings.ToHex(F.C1) + ", uloženo " + Settings.Str("colors.custom").Split(',').Length + " barev");
            }
            finally
            {
                Dialogs.CommonHook = hook;
                pal.GridDrop?.Close(); Pump();
                F.SetColor(old1, 1); F.SetColor(old2, 2); Settings.Set("colors.custom", oldCustom);
            }
        }

        static void DialogTour(List<string> asked)
        {
            Action<Form> setup = null; string shot = null; int shown = 0;
            Dialogs.ShowHook = d =>
            {
                shown++;
                d.StartPosition = FormStartPosition.Manual; d.Location = new Point(F.Left + 80, F.Top + 90);
                d.Show(F); Pump();
                try { setup?.Invoke(d); Pump(); if (shot != null) ShotForm(d, shot); }
                finally { d.Hide(); }
                return DialogResult.OK;
            };
            void Run(string cmd, string file, Action<Form> set) { setup = set; shot = file; shown = 0; F.Commands[cmd].Run(); Pump(); }

            F.NewBlank(400, 300, Color.White); D.MarkSaved();
            Run("new", "dialog-novy.png", d => { Find<NumericUpDown>(d, 0).Value = 321; Find<NumericUpDown>(d, 1).Value = 123; });
            Need("dialog Nový obrázek: zadaný rozměr", shown == 1 && D.Width == 321 && D.Height == 123, D.Bmp.Size.ToString());

            F.NewBlank(400, 300, Color.White);
            using (var g = Graphics.FromImage(D.Bmp)) g.FillRectangle(Brushes.Red, 0, 0, 40, 30);
            D.MarkSaved();
            Run("resize", "dialog-velikost.png", d => Find<NumericUpDown>(d, 0).Value = 50);
            Need("dialog Velikost obrázku: 50 % zmenší oba rozměry (poměr stran)", shown == 1 && D.Width == 200 && D.Height == 150, D.Bmp.Size.ToString());
            F.Commands["undo"].Run();

            Run("canvas", "dialog-platno.png", d => All<Button>(d).First(b => b.Text.StartsWith("Přidat okraj")).PerformClick());
            Need("dialog Velikost plátna: okraj 20 px kolem, obrázek uprostřed", shown == 1 && D.Width == 440 && D.Height == 340 &&
                Same(Raster.Pixel(D.Bmp, 25, 25), Color.Red) && !Same(Raster.Pixel(D.Bmp, 10, 10), Color.Red),
                D.Bmp.Size + " " + Raster.Pixel(D.Bmp, 25, 25));
            F.Commands["undo"].Run();

            int rows = 0;
            Run("rotangle", "dialog-otoceni.png", d =>
            {
                Find<NumericUpDown>(d, 0).Value = 90; rows = All<Button>(d).Where(b => b.Text.EndsWith("°")).Select(b => b.Top).Distinct().Count();
            });
            Need("dialog Otočit o úhel: 90° prohodí rozměry, rychlá tlačítka jsou v jedné řadě", shown == 1 && D.Width == 300 && D.Height == 400 && rows == 1,
                D.Bmp.Size + $" řad {rows}");
            F.Commands["undo"].Run();
            Need("po dialozích a Zpět je obrázek zase 400 × 300 a čistý", D.Width == 400 && D.Height == 300 && !D.Dirty, D.Bmp.Size + " " + D.Dirty);

            Run("props", "dialog-vlastnosti.png", d => Find<NumericUpDown>(d, 0).Value = 150);
            Need("dialog Vlastnosti: DPI 150 je krok historie", shown == 1 && D.History.Steps.Count > 0 && D.History.Steps.Last().Label.Contains("150"),
                D.History.Steps.LastOrDefault()?.Label + " · " + D.Dpi);
            D.MarkSaved();

            string help = "", found = "", nothing = ""; int width = 0, lineWidth = 0;
            Run("keys", "dialog-napoveda.png", d =>
            {
                var h = (HelpForm)d; help = h.Body;
                var text = Find<RichTextBox>(d); width = text.ClientSize.Width;
                lineWidth = Enumerable.Range(0, text.TextLength).Where(i => i % 7 == 0).Max(i => text.GetPositionFromCharIndex(i).X);
                h.Query = "rozmazat"; Pump(); found = h.Body; ShotForm(d, "dialog-napoveda-hledani.png");
                h.Query = "xyzq"; Pump(); nothing = h.Body;
                h.Query = ""; Pump();
            });
            var missing = F.Tools.Where(t => !help.Contains(t.Name)).Select(t => t.Name).Concat(new[] { "Hotovo",
                "Průvodce (" + Tutorial.Minutes }.Where(x => !help.Contains(x))).ToList();
            Need("nápověda F1 jmenuje všechny nástroje, Hotovo a průvodce", shown == 1 && missing.Count == 0, string.Join(", ", missing));
            Need("nápověda se zalamuje na šířku okna (nic není uříznuté)", lineWidth > 0 && lineWidth < width, $"text končí na {lineWidth} z {width} px");
            Need("hledání v nápovědě nechá jen řádky k věci", found.Contains("Zakrytí") && !found.Contains("Kapátko") && found.Length < help.Length / 5 &&
                nothing.Contains("není"),
                $"{found.Length} z {help.Length} znaků · {nothing.Trim()}");

            asked.Clear();
            F.Commands["about"].Run(); Pump();
            Need("O aplikaci: verze, z čeho je sestavená, a bez sítě", asked.Count == 1 && asked[0].Contains(Program.Version) &&
                asked[0].Contains("(sestavení ") && asked[0].Contains("bez sítě"), asked.FirstOrDefault()?.Split('\n')[0]);
            Dialogs.ShowHook = null;
        }

        // ---- výběr výřezu nad zmraženou obrazovkou: táhnutí, klik, Esc, pravé tlačítko ----
        static void CaptureOverlay()
        {
            void Mouse(CaptureForm f, string what, MouseButtons b, int x, int y) =>
                typeof(CaptureForm).GetMethod(what, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(f,
                    new object[] { new MouseEventArgs(b, 1, x, y, 0) });
            using (var shot = Raster.New(400, 300, Color.White))
            {
                using (var f = new CaptureForm(shot))
                {
                    Mouse(f, "OnMouseDown", MouseButtons.Left, 30, 40); Mouse(f, "OnMouseMove", MouseButtons.Left, 80, 70);
                    Mouse(f, "OnMouseMove", MouseButtons.Left, 230, 160);
                    Mouse(f, "OnMouseUp", MouseButtons.Left, 230, 160);
                    Need("výřez: táhnutí myší dá přesný obdélník", f.DialogResult == DialogResult.OK && f.Result == new Rectangle(30, 40, 200, 120),
                        f.Result.ToString());
                }
                using (var f = new CaptureForm(shot))
                {
                    Mouse(f, "OnMouseDown", MouseButtons.Left, 230, 160); Mouse(f, "OnMouseMove", MouseButtons.Left, 30, 40);
                    Mouse(f, "OnMouseUp", MouseButtons.Left, 30, 40);
                    Need("výřez: táhnutí zprava doleva dá stejný obdélník", f.Result == new Rectangle(30, 40, 200, 120), f.Result.ToString());
                }
                using (var f = new CaptureForm(shot))
                {
                    Mouse(f, "OnMouseDown", MouseButtons.Right, 50, 50);
                    Need("výřez: pravé tlačítko ruší", f.DialogResult == DialogResult.Cancel);
                }
                using (var f = new CaptureForm(shot))
                {
                    typeof(CaptureForm).GetMethod("OnKeyDown", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(f,
                        new object[] { new KeyEventArgs(Keys.Enter) });
                    Need("výřez: Enter vezme všechno", f.DialogResult == DialogResult.OK && f.Result == new Rectangle(0, 0, 400, 300), f.Result.ToString());
                }
            }
        }
    }
}
