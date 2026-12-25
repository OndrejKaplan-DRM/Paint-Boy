// Zkouška 1.0 ve skutečném okně: hledání příkazů (každý jde najít podle svého jména), ukládání, které nic nepřepíše (nové verze,
// vlastní příkaz na přepsání originálu, soubor změněný jiným programem, složka jen pro čtení, příloha z mailu, animace),
// zahozený obrázek a okno Všechna nastavení.
using System;
using System.Collections.Generic;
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
        static void Steps12()
        {
            var asked = new List<string>(); var answer = DialogResult.No;
            Dialogs.AskHook = (text, buttons) => { asked.Add(text); return buttons == MessageBoxButtons.OK ? DialogResult.OK : answer; };
            Dialogs.CommonHook = d => DialogResult.Cancel;
            try
            {
                FindCommands();
                SafeSaving(asked, a => answer = a);
                DiscardedImages(asked, a => answer = a);
                AllSettingsWindow(asked, a => answer = a);
                BoyFamily(asked, a => answer = a);
                Captures();
                Borders();
                Menus();
                LongPages();
                PreviewCache();
                SymbolHeights();
            }
            finally { Dialogs.AskHook = null; Dialogs.CommonHook = null; Dialogs.ShowHook = null; }
            F.NewBlank(400, 300, Color.White); D.MarkSaved(); Use("arrow");
        }

        // ---- hledání příkazů ----
        static void FindCommands()
        {
            var all = F.SearchList();
            var lost = all.Where(c => !CommandSearch.Find(all, c.Text, 8).Any(x => x.Text == c.Text)).Select(c => c.Id).ToList();
            Need($"hledání: všech {all.Count} příkazů, nástrojů a tvarů galerie se najde podle vlastního jména", lost.Count == 0 && all.Count > 150, string.Join(", ", lost.Take(12)));
            var unknown = CommandSearch.Synonyms.Keys.Where(id => !F.Commands.ContainsKey(id)).ToList();
            Need("hledání: lidová slova patří ke skutečným příkazům", unknown.Count == 0, string.Join(", ", unknown));
            var want = new[] { ("rozmazat", "t.redact"), ("začernit", "t.redact"), ("screenshot", "capture"), ("zmenšit", "resize"), ("tiskárna", "print"), ("dpi", "props"), ("kybl", "t.fill"), ("kroužek", "t.ellipse"), ("nastavení", "settings") };
            var wrong = want.Where(w => !CommandSearch.Find(all, w.Item1, 5).Any(c => c.Id == w.Item2)).Select(w => w.Item1 + " → " + string.Join("/", CommandSearch.Find(all, w.Item1, 5).Select(c => c.Id))).ToList();
            Need("hledání: běžná slova najdou, co člověk čeká, do pátého místa", wrong.Count == 0, string.Join(" · ", wrong));

            F.NewBlank(400, 300, Color.White); D.MarkSaved(); Use("pencil");
            Action<SearchForm> act = null; bool chose = false;
            Dialogs.ShowHook = d =>
            {
                d.StartPosition = FormStartPosition.Manual; d.Location = new Point(F.Left + 120, F.Top + 90); d.Show(F); Pump();
                try { act((SearchForm)d); Pump(); chose = ((SearchForm)d).Chosen != null; return chose ? DialogResult.OK : DialogResult.Cancel; } finally { d.Hide(); }
            };
            act = d => { d.Query = "otoč"; Pump(); ShotForm(d, "dialog-hledani.png"); d.Query = "zakryti"; Pump(); d.Accept(); };
            F.Commands["findcmd"].Run(); Pump();
            Need("Ctrl+F: „zakryti“ + Enter zvolí nástroj Zakrytí", chose && F.CurrentTool.Id == "redact" && F.Commands["findcmd"].Keys == (Keys.Control | Keys.F), F.CurrentTool.Id);
            act = d => { d.Query = "vlnovka"; Pump(); d.Accept(); };
            F.Commands["findcmd"].Run(); Pump();
            Need("Ctrl+F najde i tvar z galerie a hned ho zvolí", chose && F.CurrentTool.Id == "wave", F.CurrentTool.Id);
            act = d => { d.Query = "přes původní"; Pump(); d.Accept(); };
            F.Commands["findcmd"].Run(); Pump();
            Need("příkaz, který teď nejde (nový obrázek nemá původní soubor), hledání nespustí a okno nechá otevřené", !chose && !F.Commands["saveover"].Enabled());
            act = d => { d.Query = "xyzzy"; Pump(); d.Accept(); };
            F.Commands["findcmd"].Run(); Pump();
            Need("hledání nesmyslu nic nespustí", !chose);
            Dialogs.ShowHook = null;
        }

        // ---- ukládání ----
        static void SafeSaving(List<string> asked, Action<DialogResult> answer)
        {
            string box = Path.Combine(dir, "ukladani-12"); Directory.CreateDirectory(box);
            string file = Path.Combine(box, "smlouva.png"), v2 = Path.Combine(box, "smlouva_v02.0.png"), v3 = Path.Combine(box, "smlouva_v03.0.png");
            using (var b = Raster.New(160, 100, Color.LightYellow)) ImageIO.Save(b, file, 90);
            ulong h0 = FileHash(file);

            F.Open(file, false); asked.Clear();
            Need("Ctrl+S bez úprav nezakládá zbytečnou verzi", F.Save() && !File.Exists(v2) && F.StatusText.Contains("beze změn"), F.StatusText);
            Scribble();
            Need("Ctrl+S u otevřeného souboru: nová verze vedle něj, původní beze změny, bez otázky", F.Save() && File.Exists(v2) && SameAsFile(v2) && FileHash(file) == h0 && asked.Count == 0 && D.Path == v2 && !D.Dirty, D.Path);
            Need("oznámení řekne jméno nové verze i to, že původní zůstal", F.Canvas.ToastText.Contains("smlouva_v02.0.png") && F.Canvas.ToastText.Contains("smlouva.png zůstal"), F.Canvas.ToastText);
            Scribble2();
            Need("další Ctrl+S aktualizuje tutéž verzi (nevzniká hromada souborů)", F.Save() && SameAsFile(v2) && Directory.GetFiles(box).Length == 2, string.Join(", ", Directory.GetFiles(box).Select(Path.GetFileName)));
            F.Open(file, false); Scribble(); F.Save();
            Need("nové otevření originálu a Ctrl+S: další verze, starší verze zůstane", File.Exists(v3) && D.Path == v3 && FileHash(file) == h0, D.Path);
            F.Open(v3, false); Scribble2(); F.Save();
            Need("otevřená verze + Ctrl+S: další iterace (_v03.1), ne řetěz jmen", Path.GetFileName(D.Path) == "smlouva_v03.1.png", D.Path);

            // vlastní verzi mezitím změnil jiný program: jeho obsah se nesmí ztratit
            string mine = D.Path;
            using (var b = Raster.New(20, 20, Color.Red)) ImageIO.Save(b, mine, 90);
            var foreign = File.ReadAllBytes(mine);
            Scribble(); F.Save();
            var kept = Directory.GetFiles(box, "smlouva_v03.1_puvodni-*.png");
            Need("soubor změněný mezitím jiným programem: jeho obsah jde do Koše (nebo zůstane vedle), nic se neztratí",
                SameAsFile(mine) && (IsWin ? kept.Length == 0 && F.StatusText.Contains("Koši") : kept.Length == 1 && File.ReadAllBytes(kept[0]).SequenceEqual(foreign)), F.StatusText);
            foreach (var k in kept) File.Delete(k);

            // přepsat originál jde jen vlastním příkazem; starý obsah do Koše
            F.Open(file, false); Scribble();
            Need("Uložit přes původní soubor jde jen u upraveného otevřeného souboru", F.Commands["saveover"].Enabled());
            F.Commands["saveover"].Run(); Pump();
            kept = Directory.GetFiles(box, "smlouva_puvodni-*.png");
            Need("Uložit přes původní: soubor má nový obsah, starý je v Koši (kde Koš není, zůstane vedle)", SameAsFile(file) && FileHash(file) != h0 && !D.Dirty &&
                (IsWin ? kept.Length == 0 && F.StatusText.Contains("Koši") : kept.Length == 1 && FileHash(kept[0]) == h0), F.StatusText);
            int n = Directory.GetFiles(box).Length;
            Scribble2(); F.Save();
            Need("po vlastním přepsání Ctrl+S aktualizuje týž soubor a nehromadí zálohy", D.Path == file && SameAsFile(file) && Directory.GetFiles(box).Length == n, Directory.GetFiles(box).Length + " z " + n);
            F.NewBlank(50, 50, Color.White);
            Need("Uložit přes původní u nového obrázku nejde", !F.Commands["saveover"].Enabled());

            // animace nebo vícestránkový TIFF: přepsat nejde nikdy
            F.Open(v2, false); D.Frames = 7; Scribble(); asked.Clear(); ulong hv = FileHash(v2);
            F.Commands["saveover"].Run(); Pump();
            Settings.Set("save.version", false);
            bool ok = F.Save();
            Settings.Set("save.version", true);
            Need("soubor s více snímky se nepřepíše ani příkazem, ani s vypnutými verzemi", asked.Count == 1 && asked[0].Contains("7 snímků") && ok && FileHash(v2) == hv && D.Path != v2, D.Path + " " + string.Join(" | ", asked).Replace("\n", " "));

            // kdo chce staré chování: vypnuté verze přepíšou originál, ale starý obsah jde pořád do Koše
            string plain = Path.Combine(box, "prosty.jpg");
            using (var b = Raster.New(90, 60, Color.LightBlue)) ImageIO.Save(b, plain, 90);
            ulong hp = FileHash(plain);
            Settings.Set("save.version", false); F.Open(plain, false); Scribble();
            answer(DialogResult.Cancel); asked.Clear(); F.ConfirmClose();
            ok = F.Save(); Settings.Set("save.version", true);
            kept = Directory.GetFiles(box, "prosty_puvodni-*.jpg");
            Need("vypnuté verze: Ctrl+S přepíše otevřený soubor, starý obsah jde do Koše a otázka to předem říká",
                ok && D.Path == plain && FileHash(plain) != hp && (IsWin ? kept.Length == 0 : kept.Length == 1 && FileHash(kept[0]) == hp) && asked.Count == 1 && asked[0].Contains("Koše"), F.StatusText);

            // příloha otevřená z mailu: složka dočasných souborů, úpravy do výstupů
            string att = Path.Combine(Path.GetTempPath(), "paintboy-priloha-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".png");
            string testRoot = Settings.Str("out.dir");
            using (var b = Raster.New(80, 60, Color.White)) ImageIO.Save(b, att, 90);
            ulong ha = FileHash(att);
            F.Open(att, false); Scribble();
            Need("příloha z dočasné složky: úpravy jdou do složky výstupů, příloha zůstane", F.Save() && Path.GetDirectoryName(D.Path) == Output.Dir && FileHash(att) == ha && File.Exists(D.Path), D.Path + " (výstupy " + testRoot + ")");
            try { File.Delete(att); File.Delete(D.Path); } catch { }      // úklid zkoušky
        }

        static void Scribble2() { Use("pencil"); Drag(new PointF(15, 50), new PointF(75, 20)); Pump(); }

        // ---- zahozený obrázek ----
        static void DiscardedImages(List<string> asked, Action<DialogResult> answer)
        {
            foreach (var e in Discarded.List()) e.Remove();
            F.NewBlank(210, 140, Color.White); Scribble();
            ulong h = Raster.Hash(D.Bmp);
            answer(DialogResult.No); asked.Clear();
            F.ConfirmClose();
            Need("otázka řekne, že Ne jde den vrátit", asked.Count == 1 && asked[0].Contains("Vrátit zahozený obrázek"), string.Join(" | ", asked).Replace("\n", " "));
            F.NewBlank(50, 50, Color.White); D.Scratch = true;
            F.Commands["undiscard"].Run(); Pump();
            Need("Vrátit zahozený obrázek: vrátí ho pixel po pixelu, neuložený, a z odložených zmizí", D.Width == 210 && Raster.Hash(D.Bmp) == h && D.Dirty && Discarded.List().Count == 0, D.Bmp.Size + " " + D.Dirty);
            Settings.Set("discard.keep", false); asked.Clear();
            F.ConfirmClose();
            Need("vypnuté odkládání: nic se neuloží a otázka to neslibuje", Discarded.List().Count == 0 && !asked[0].Contains("vrátit"), string.Join(" | ", asked).Replace("\n", " "));
            Settings.Set("discard.keep", true);
            D.MarkSaved();
            F.Commands["undiscard"].Run(); Pump();
            Need("bez zahozeného obrázku příkaz jen řekne, že tu nic není", F.StatusText.Contains("Žádný zahozený"), F.StatusText);
        }

        // ---- všechna nastavení ----
        static void AllSettingsWindow(List<string> asked, Action<DialogResult> answer)
        {
            var items = AllSettingsForm.Items();
            Need($"Všechna nastavení: {items.Count} hodnot ze schématu ve skupinách, výběry mají jména", items.Count > 55 && items.Where(i => i.Kind == AllSettingsForm.Kind.Choice).All(i => i.Choices.All(c => c.name.Length > 1)) &&
                items.Count(i => i.Kind == AllSettingsForm.Kind.Choice) >= 9, items.Count(i => i.Kind == AllSettingsForm.Kind.Choice) + " výběrů");
            Dialogs.ShowHook = d =>
            {
                var s = (AllSettingsForm)d;
                d.StartPosition = FormStartPosition.Manual; d.Location = new Point(F.Left + 60, F.Top + 60); d.Show(F); Pump();
                try
                {
                    var broken = new List<string>();
                    foreach (var i in items) try { s.Select(i.Key); Pump(); if (s.Input == null) broken.Add(i.Key); } catch (Exception ex) { broken.Add(i.Key + ": " + ex.Message); }
                    Need("Všechna nastavení: každá hodnota má ovládání podle svého druhu", broken.Count == 0, string.Join(", ", broken.Take(8)));
                    var yes = items.Where(i => i.Kind == AllSettingsForm.Kind.Bool).ToList(); bool Raw(string v) => v.Equals("true", StringComparison.OrdinalIgnoreCase) || v.Equals("false", StringComparison.OrdinalIgnoreCase);
                    s.Select("crop.instant"); bool was = Settings.Bool("crop.instant"), box = s.Input is CheckBox; if (box) ((CheckBox)s.Input).Checked = !was; bool turned = Settings.Bool("crop.instant") != was && s.Current.Changed; Settings.Set("crop.instant", was);
                    Need("Všechna nastavení: ano a ne se zaškrtává a nikde není anglické True", yes.Count >= 15 && items.All(i => !Raw(i.Value)) && box && turned && !s.Current.Changed, $"{yes.Count} přepínačů; {string.Join(", ", items.Where(i => Raw(i.Value)).Select(i => i.Key).Take(5))}");
                    s.Select("save.version"); var words = All<Label>(d).First(l => l.Text.Contains("save.version"));
                    Need("Všechna nastavení: i nejdelší popis je pod seznamem celý", items.All(i => TextRenderer.MeasureText(i.Text + "\nx", words.Font, new Size(words.Width, 0), TextFormatFlags.WordBreak).Height <= words.Height), string.Join(", ", items.Where(i => TextRenderer.MeasureText(i.Text + "\nx", words.Font, new Size(words.Width, 0), TextFormatFlags.WordBreak).Height > words.Height).Select(i => i.Key)));
                    s.Query = "šipk"; Pump();
                    s.Select("width.arrow"); ((NumericUpDown)s.Input).Value = 9; Pump();
                    Need("Všechna nastavení: změna čísla se uloží a hned platí", Settings.Int("width.arrow") == 9 && s.Current.Changed, Settings.Str("width.arrow"));
                    ShotForm(d, "dialog-nastaveni.png");
                    s.Query = "neexistuje"; Pump();
                    Need("Všechna nastavení: hledání bez výsledku je prázdné a nespadne", s.RowCount == 0 && s.Current == null);
                    s.Query = ""; s.Select("shape.fill"); ((ComboBox)s.Input).SelectedIndex = 2; Pump();
                    Need("Všechna nastavení: výběr ze jmen", Settings.Int("shape.fill") == 2, Settings.Str("shape.fill"));
                    answer(DialogResult.OK); asked.Clear();
                    All<Button>(d).First(b => b.Text.StartsWith("Všechno")).PerformClick(); Pump();
                    Need("Všechno na výchozí: zeptá se a vrátí i obě změny", asked.Count == 1 && Settings.Int("width.arrow") == 4 && Settings.Int("shape.fill") == 0, string.Join(" | ", asked).Replace("\n", " "));
                }
                finally { d.Hide(); }
                return DialogResult.OK;
            };
            string outDir = Settings.Str("out.dir"); bool quick = Settings.Bool("out.quick");
            F.Commands["allsettings"].Run(); Pump();
            Settings.Set("out.dir", outDir); Settings.Set("out.quick", quick);
            Dialogs.ShowHook = null;
        }

        // ---- řada Boy: Otevřít v…, víc obrázků najednou, Odeslat do ----
        static void BoyFamily(List<string> asked, Action<DialogResult> answer)
        {
            string box = Path.Combine(dir, "rada"), pics = Path.Combine(box, "PicsViewer"), old = Environment.GetEnvironmentVariable("PAINTBOY_SADA");
            Directory.CreateDirectory(pics); File.WriteAllText(Path.Combine(pics, "PicsViewer.exe"), "");
            Directory.CreateDirectory(Path.Combine(box, "OCRboy")); File.WriteAllText(Path.Combine(box, "OCRboy", "OCRboy.exe"), "");
            Environment.SetEnvironmentVariable("PAINTBOY_SADA", box); Suite.Tools(true);
            var file = Path.Combine(box, "můj sken.png"); var v2 = Path.Combine(box, "můj sken_v02.0.png");
            using (var b = Raster.New(200, 120, Color.White)) ImageIO.Save(b, file, 90);
            try
            {
                F.Open(file, false); ulong h = FileHash(file);
                List<ToolStripMenuItem> Menu()
                {
                    F.Commands["openin"].Run(); Pump();
                    return F.LastObjectMenu.Items.OfType<ToolStripMenuItem>().ToList();
                }
                var items = Menu(); ShotForm(F.LastObjectMenu, "nabidka-otevrit-v.png");
                Need("Otevřít v…: nabídne programy ze složky vedle", items.Count(i => i.Enabled) == 3 && items[0].Text.StartsWith("PicsViewer") && items[1].Text.StartsWith("OCR-boy"), string.Join(" · ", items.Select(i => i.Text)));
                started.Clear(); items[0].PerformClick(); Pump(); F.LastObjectMenu.Close(); Pump();
                Need("neupravený soubor se předá tak, jak je, a nic se neukládá", started.Count == 1 && started[0].StartsWith(Path.Combine(pics, "PicsViewer.exe")) && started[0].Contains("můj sken.png\"") && !File.Exists(v2), string.Join(" ", started));
                Scribble2(); started.Clear(); asked.Clear();
                items = Menu(); items[1].PerformClick(); Pump(); F.LastObjectMenu.Close(); Pump();
                Need("s úpravami se nejdřív uloží nová verze a předá se ona; původní soubor zůstane", started.Count == 1 && started[0].Contains("můj sken_v02.0.png") && SameAsFile(v2) && FileHash(file) == h && !D.Dirty && asked.Count == 0,
                    string.Join(" ", started) + " " + string.Join(" | ", asked));
                Suite.StartHook = (exe, args) => throw new System.ComponentModel.Win32Exception("není tu");
                items = Menu(); items[0].PerformClick(); Pump(); F.LastObjectMenu.Close(); Pump();
                Need("program, který nejde spustit: hlášení řekne, že obrázek je uložený", asked.Count == 1 && asked[0].Contains("nepodařilo spustit") && asked[0].Contains("můj sken_v02.0.png"), string.Join(" | ", asked));
                Suite.StartHook = (exe, args) => started.Add(exe + "|" + args);
                Environment.SetEnvironmentVariable("PAINTBOY_SADA", Path.Combine(box, "nic")); Suite.Tools(true);
                items = Menu(); F.LastObjectMenu.Close(); Pump();
                Need("bez dalších programů nabídka řekne, že tu nejsou, a jak je přidat", !items[0].Enabled && items[0].Text.Contains("žádný další") && items.Last().Enabled, string.Join(" · ", items.Select(i => i.Text)));

                // víc obrázků: první sem, další do vlastních oken, nejvýš deset
                var many = Enumerable.Range(1, 12).Select(i => Path.Combine(box, $"m{i}.png")).ToList();
                foreach (var m in many) File.Copy(file, m, true);
                started.Clear(); F.OpenMany(many.Concat(new[] { many[0] }), false); Pump();
                Need("dvanáct obrázků najednou: první v tomhle okně, devět ve vlastních, zbytek se ohlásí", D.Path == many[0] && started.Count == 9 && started[0].EndsWith("m2.png") && F.StatusText.Contains("2 už ne"), started.Count + " · " + F.StatusText);
                started.Clear(); F.Commands["newwin"].Run(); Pump();
                Need("Nové okno spustí další Paint-Boy, i když jeden běží na pozadí", started.Count == 1 && started[0].EndsWith("|--new"), string.Join(" ", started));

                if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
                SendTo.FolderForTests = Path.Combine(box, "SendTo"); Directory.CreateDirectory(SendTo.FolderForTests);
                File.WriteAllText(Path.Combine(SendTo.FolderForTests, "Cizí program.lnk"), "x");
                bool before = SendTo.On; SendTo.Set(true); bool on = SendTo.On; string target = SendTo.Target(); SendTo.Set(false);
                Need("Odeslat do: zástupce vznikne, vede na Paint-Boy a zase zmizí; cizí zástupci zůstanou", !before && on && string.Equals(target, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) && !SendTo.On &&
                    Directory.GetFiles(SendTo.FolderForTests).Length == 1, target);
            }
            finally
            {
                SendTo.FolderForTests = null; Environment.SetEnvironmentVariable("PAINTBOY_SADA", old); Suite.Tools(true);
                Suite.StartHook = (exe, args) => started.Add(exe + "|" + args);
                D.MarkSaved();
            }
        }

        // ---- výřez: okno pod myší, stejné místo znovu, odpočet ----
        static void Captures()
        {
            void Mouse(CaptureForm f, string what, int x, int y, MouseButtons b = MouseButtons.Left) =>
                typeof(CaptureForm).GetMethod(what, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(f, new object[] { new MouseEventArgs(b, 1, x, y, 0) });
            var vs = SystemInformation.VirtualScreen;
            Rectangle top = new Rectangle(vs.X + 60, vs.Y + 50, 300, 200), under = new Rectangle(vs.X + 20, vs.Y + 20, 700, 420);
            Rectangle Rel(Rectangle r) { r.Offset(-vs.X, -vs.Y); return r; }
            using (var shot = Raster.New(vs.Width, vs.Height, Color.White))
            {
                Rectangle Pick(int x, int y, Action<CaptureForm> before = null)
                { using (var f = new CaptureForm(shot, new[] { top, under })) { before?.Invoke(f); Mouse(f, "OnMouseMove", x, y); Mouse(f, "OnMouseDown", x, y); Mouse(f, "OnMouseUp", x + 1, y); return f.Result; } }
                Need("výřez: klik vezme okno pod myší, to horní", Pick(100, 100) == Rel(top) && Pick(500, 300) == Rel(under), Pick(100, 100) + " " + Pick(500, 300));
                var free = Pick(vs.Width - 5, vs.Height - 5);
                Need("výřez: klik mimo okna vezme celý monitor", free.Width >= 640 && free.Contains(vs.Width - 5, vs.Height - 5), free.ToString());
                using (var f = new CaptureForm(shot, new[] { top, under }))
                {
                    Mouse(f, "OnMouseMove", 100, 100); bool lit = f.Hover == Rel(top);
                    Mouse(f, "OnMouseDown", 100, 100); Mouse(f, "OnMouseMove", 180, 170); bool off = f.Hover.IsEmpty; Mouse(f, "OnMouseUp", 180, 170);
                    Need("výřez: okno pod myší je zvýrazněné, tažení uvnitř okna dá přesně taženou oblast", lit && off && f.Result == new Rectangle(100, 100, 80, 70), f.Result.ToString());
                }
                using (var f = new CaptureForm(shot, new[] { new Rectangle(vs.X - 200, vs.Y - 50, 260, 120) }))
                { Mouse(f, "OnMouseDown", 5, 5); Mouse(f, "OnMouseUp", 5, 5); Need("výřez: okno přes okraj obrazovky se vezme jen po okraj", f.Result == new Rectangle(0, 0, 60, 70), f.Result.ToString()); }
            }
            if (IsWin)
            {
                var list = ScreenCapture.Windows(); var b = F.Bounds;
                Need("seznam oken na obrazovce obsahuje okno Paint-Boye se skutečným okrajem", list.Any(r => b.Contains(r) && b.Width - r.Width <= Ui.S(24) && b.Height - r.Height <= Ui.S(24)), b + " · " + string.Join(" ", list.Take(6)));
            }

            // skutečný příkaz: okno se schová, ukáže se překryv, oblast se zapamatuje; podruhé už bez výběru
            string timer = Settings.Str("capture.timer"); int shown = 0;
            F.NewBlank(300, 200, Color.White); D.MarkSaved(); Settings.Set("capture.last", "");
            ScreenCapture.WindowsHook = () => new List<Rectangle> { top, under };
            Dialogs.ShowHook = d =>
            {
                shown++; var f = (CaptureForm)d; f.Show(); Pump();
                Mouse(f, "OnMouseMove", 200, 150); ShotForm(f, "vyrez-okno.png");
                Mouse(f, "OnMouseDown", 200, 150); Mouse(f, "OnMouseMove", 440, 330); ShotForm(f, "vyrez-tazeni.png"); Mouse(f, "OnMouseUp", 440, 330);
                f.Hide(); return f.DialogResult;
            };
            try
            {
                F.Commands["capture"].Run(); Pump();
                Need("Výřez obrazovky: tažená oblast je v okně a místo se zapamatuje", shown == 1 && D.Width == 240 && D.Height == 180 && ScreenCapture.Last == new Rectangle(vs.X + 200, vs.Y + 150, 240, 180) && F.Visible, D.Bmp.Size + " " + Settings.Str("capture.last"));
                D.MarkSaved(); F.Commands["capturelast"].Run(); Pump();
                Need("Zopakovat poslední výřez: stejně velký obrázek bez výběru, neuložený", shown == 1 && D.Width == 240 && D.Height == 180 && D.Fresh && F.StatusText.Contains("ze stejného místa"), D.Bmp.Size + " " + F.StatusText);
                Settings.Set("capture.last", "99999,99999,50,50"); D.MarkSaved(); var doc = F.Doc; F.Commands["capturelast"].Run(); Pump();
                Need("poslední výřez na odpojeném monitoru: obrázek zůstane a stav to řekne", F.Doc == doc && F.StatusText.Contains("na žádném monitoru"), F.StatusText);
                Settings.Set("capture.last", "nesmysl"); Need("poškozené místo výřezu = žádné", ScreenCapture.Last.IsEmpty);

                Settings.Set("capture.timer", 1); F.HotkeyRegion = false;
                var sw = System.Diagnostics.Stopwatch.StartNew(); F.Commands["capturedelay"].Run(); Pump();
                Need("Výřez se zpožděním: odpočítá a vyfotí", sw.ElapsedMilliseconds >= 1000 && D.Width == vs.Width && F.Visible, sw.ElapsedMilliseconds + " ms " + D.Bmp.Size);
                D.MarkSaved(); doc = F.Doc; Countdown.CancelNow = true; F.Commands["capturedelay"].Run(); Pump();
                Need("klik na odpočet výřez zruší a okno se vrátí", F.Doc == doc && F.Visible && F.StatusText.Contains("zrušen"), F.StatusText);
            }
            finally { ScreenCapture.WindowsHook = null; Dialogs.ShowHook = null; F.HotkeyRegion = true; Settings.Set("capture.timer", timer); Settings.Set("capture.last", ""); }
        }

        // ---- dlouhá stránka: posouvá se sama a skládá se pod sebe ----
        static Bitmap TallPage(int w, int h)
        {
            var b = Raster.New(w, h, Color.White); var r = new Random(4);
            using (var g = Graphics.FromImage(b)) using (var f = new Font("Arial", 11))
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                for (int y = 14, i = 1; y < h - 30; i++)
                {
                    if (i % 9 == 0) { g.FillRectangle(Brushes.AliceBlue, 20, y, w - 60, 70); g.DrawRectangle(Pens.SteelBlue, 20, y, w - 60, 70); g.DrawString("Vložený rámeček " + i, f, Brushes.SteelBlue, 34, y + 24); y += 86; continue; }
                    g.DrawString($"{i}. řádek vymyšlené stránky, číslo jednací {r.Next(1000, 9999)}/{r.Next(10, 99)}", f, Brushes.Black, 24, y); y += 24;
                    if (i % 5 == 0) { g.DrawLine(Pens.Silver, 20, y, w - 40, y); y += 10; }
                }
            }
            return b;
        }

        static void LongPages()
        {
            var vs = SystemInformation.VirtualScreen; var area = new Rectangle(40, 60, 640, 480);
            using (var page = TallPage(640, 3300))
            {
                int pos = 0, calls = 0, notch = 110; bool deaf = false, frozen = false, fast = false;
                Bitmap Look(Rectangle r)
                {
                    var v = Raster.Copy(page, new Rectangle(0, pos, r.Width, r.Height));                    // posuvník vpravo a pevná lišta nahoře jako v prohlížeči
                    Raster.Fill(v, new Rectangle(0, 0, r.Width, 36), Color.SlateGray); Raster.Fill(v, new Rectangle(r.Width - 14, 36, 14, r.Height - 36), Color.Gainsboro);
                    Raster.Fill(v, new Rectangle(r.Width - 12, 40 + pos * 340 / 3300, 10, 60), Color.DimGray); return v;
                }
                ScrollCapture.GrabHook = Look; ScrollCapture.StopHook = () => false;
                ScrollCapture.WheelHook = (n, post) => { calls++; if (!frozen && (!deaf || post)) pos = Math.Max(0, Math.Min(page.Height - area.Height, pos + n * notch * (fast && n > 1 ? 9 : 4) / 4)); };
                Dialogs.ShowHook = d =>
                {
                    var f = (CaptureForm)d; f.Show(); Pump(); ShotForm(f, "vyrez-dlouhy.png");
                    foreach (var (what, x, y) in new[] { ("OnMouseDown", area.X, area.Y), ("OnMouseMove", area.Right, area.Bottom), ("OnMouseUp", area.Right, area.Bottom) })
                        typeof(CaptureForm).GetMethod(what, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(f, new object[] { new MouseEventArgs(MouseButtons.Left, 1, x, y, 0) });
                    f.Hide(); return f.DialogResult;
                };
                // proti stránce: obsah vedle posuvníku musí sedět na pixel, lišta je jen jednou nahoře
                bool Exact(int height)
                {
                    if (D.Width != area.Width || D.Height != height) return false;
                    var r = new Rectangle(0, 36, area.Width - 14, height - 36);
                    using (var x = Raster.Copy(D.Bmp, r)) using (var y = Raster.Copy(page, r)) return Raster.CountDiff(x, y) == 0 && Raster.Pixel(D.Bmp, 5, 5).ToArgb() == Color.SlateGray.ToArgb();
                }
                float Fitted() { F.Commands["fit"].Run(); Pump(); return F.Canvas.Zoom; }
                void Go() { pos = 0; calls = 0; F.NewBlank(300, 200, Color.White); D.MarkSaved(); F.Commands["capturelong"].Run(); Pump(); }
                try
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew(); Go();
                    Need("Výřez dlouhé stránky: sjede až dolů a složí ji na pixel přesně, lišta stránky je jen jednou", Exact(3300) && D.Fresh && F.StatusText.Contains("až na konec"), D.Bmp.Size + $", {calls} posunutí, {sw.ElapsedMilliseconds} ms · " + F.StatusText); ShotWindow("okno-dlouha.png");
                    Need("dlouhá stránka se otevře čitelně od začátku, ne jako proužek; Na velikost okna ji ukáže celou", F.Canvas.Zoom == 1f && F.Canvas.ToView(new PointF(0, 0)).Y > 0 && Fitted() < 0.4f, $"{F.Canvas.Zoom}");
                    deaf = true; Go();
                    Need("dlouhá stránka: okno, které na kolečko nereaguje, dostane zprávu přímo", Exact(3300), D.Bmp.Size + $", {calls} posunutí"); deaf = false;
                    frozen = true; Go();
                    Need("dlouhá stránka: nic se neposouvá, zůstane jen viditelná část a stav to řekne", Exact(480) && F.StatusText.Contains("neposunula"), D.Bmp.Size + " " + F.StatusText); frozen = false;
                    int asked = 0; ScrollCapture.StopHook = () => ++asked > 5; Go();
                    Need("dlouhá stránka: Esc zastaví a hotové zůstane", D.Height > 480 && D.Height < 3300 && Exact(D.Height) && F.StatusText.Contains("zastaveno"), D.Bmp.Size + " " + F.StatusText); ScrollCapture.StopHook = () => false;
                    int was = Settings.Int("capture.long"); Settings.Set("capture.long", 2000); Go();
                    Need("dlouhá stránka: nejvyšší výška platí přesně", Exact(2000) && F.StatusText.Contains("nevejde"), D.Bmp.Size + " " + F.StatusText); Settings.Set("capture.long", was);
                    fast = true; Go();
                    Need("dlouhá stránka: zrychlující se kolečko přejede, vrátí se a složí to přesně", Exact(3300) && F.StatusText.Contains("až na konec"), D.Bmp.Size + $", {calls} posunutí · " + F.StatusText); fast = false;
                    notch = 470; Go();
                    Need("dlouhá stránka: posun skoro o celou výšku nic nepokazí (buď přesně, nebo to řekne)", Exact(3300) || Exact(480) && F.StatusText.Contains("nenavazovaly"), D.Bmp.Size + " " + F.StatusText);
                    Dialogs.ShowHook = d => DialogResult.Cancel; var doc = F.Doc; F.Commands["capturelong"].Run(); Pump();
                    Need("dlouhá stránka: Esc při výběru nechá obrázek být", F.Doc == doc && F.StatusText.Contains("zrušen"), F.StatusText);
                }
                finally { ScrollCapture.GrabHook = null; ScrollCapture.WheelHook = null; ScrollCapture.StopHook = null; Dialogs.ShowHook = null; Settings.Set("capture.last", ""); D.MarkSaved(); }
                if (IsWin) { RealScroll(page); BrowserScroll(); }
            }
        }

        /// <summary>Jen Windows: skutečné okno s posuvníkem, skutečné kolečko a skutečné snímky obrazovky.</summary>
        static void RealScroll(Bitmap page)
        {
            using (var w = new Form { Text = "Zkušební stránka", StartPosition = FormStartPosition.Manual, Location = new Point(120, 120), ClientSize = new Size(690, 520), TopMost = true, ShowInTaskbar = false })
            using (var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true })
            using (var pic = new PictureBox { Image = page, Size = page.Size, Location = Point.Empty, SizeMode = PictureBoxSizeMode.Normal })
            {
                panel.Controls.Add(pic); w.Controls.Add(panel); w.Show(); w.Activate(); for (int i = 0; i < 10; i++) { Pump(); System.Threading.Thread.Sleep(30); }
                var r = panel.RectangleToScreen(new Rectangle(0, 0, page.Width, panel.ClientSize.Height)); var mouse = Cursor.Position;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                using (var res = ScrollCapture.Run(r, out var end))
                {
                    long ms = sw.ElapsedMilliseconds; res.Save(System.IO.Path.Combine(dir, "dlouha-stranka.png"));
                    Need("dlouhá stránka ve skutečném okně: kolečko, snímky obrazovky a výsledek na pixel stejný jako stránka", end == ScrollCapture.End.Bottom && Raster.CountDiff(res, page) == 0, $"{res.Size}, {end}, rozdíl {Raster.CountDiff(res, page)} px, {ms} ms");
                    Need("dlouhá stránka: myš se vrátí, kde byla", Cursor.Position == mouse, $"{mouse} → {Cursor.Position}");
                    times["dlouha_stranka_ms"] = ms;
                }
                w.Hide(); pic.Image = null;
            }
            F.Activate(); Pump();
        }

        // ---- rámeček kolem obrázku ----
        static void Borders()
        {
            F.NewBlank(300, 200, Color.White); using (var g = Graphics.FromImage(D.Bmp)) g.FillRectangle(Brushes.SteelBlue, 0, 0, 40, 30);
            D.MarkSaved(); ulong h = Raster.Hash(D.Bmp);
            Dialogs.ShowHook = d =>
            {
                d.StartPosition = FormStartPosition.Manual; d.Location = new Point(F.Left + 120, F.Top + 90); d.Show(F); Pump();
                All<NumericUpDown>(d).First().Value = 6; All<ComboBox>(d).First().SelectedIndex = 1; Pump(); ShotForm(d, "dialog-ramecek.png"); d.Hide(); return DialogResult.OK;
            };
            F.Commands["border"].Run(); Pump(); Dialogs.ShowHook = null;
            using (var inner = Raster.Copy(D.Bmp, new Rectangle(6, 6, 300, 200)))
                Need("Rámeček kolem obrázku: obrázek povyroste, uvnitř se nezmění ani pixel, volba se pamatuje", D.Width == 312 && D.Height == 212 && Raster.Hash(inner) == h && Raster.Pixel(D.Bmp, 0, 0).ToArgb() == Color.Black.ToArgb() &&
                    Raster.Pixel(D.Bmp, 311, 211).ToArgb() == Color.Black.ToArgb() && Settings.Int("border.width") == 6 && Settings.Int("border.color") == 1, D.Bmp.Size.ToString());
            F.Commands["undo"].Run(); Pump();
            Need("rámeček: Zpět vrátí původní rozměr", D.Width == 300 && Raster.Hash(D.Bmp) == h, D.Bmp.Size.ToString());
            Settings.Set("border.width", 2); Settings.Set("border.color", 0); D.MarkSaved();
        }

        // ---- nabídky nahoře: každá se vejde na obrazovku a má u položek text ----
        static void Menus()
        {
            var menu = (MenuStrip)typeof(MainForm).GetField("menu", Hidden).GetValue(F);
            var bad = new List<string>(); var sizes = new List<string>(); int area = Screen.FromControl(F).WorkingArea.Height;
            foreach (var top in menu.Items.OfType<ToolStripMenuItem>().Where(t => t.HasDropDownItems))
            {
                top.ShowDropDown(); Pump();
                var items = top.DropDownItems.OfType<ToolStripMenuItem>().Where(i => i.Available).ToList();
                sizes.Add($"{top.Text.Replace("&", "")} {items.Count} položek, {top.DropDown.Height} px");
                if (top.DropDown.Height > area) bad.Add(top.Text + " je vyšší než obrazovka");
                bad.AddRange(items.Where(i => string.IsNullOrWhiteSpace(i.Text)).Select(i => top.Text + ": položka bez textu"));
                if (items.Any(i => i.Text.Contains("Další výřezy")))
                {
                    var more = items.First(i => i.Text.Contains("Další výřezy")); more.ShowDropDown(); Pump();
                    if (more.DropDownItems.Count < 3) bad.Add("Další výřezy: jen " + more.DropDownItems.Count);
                    ShotWindow("nabidka-soubor.png", false);
                    more.HideDropDown();
                }
                top.HideDropDown(); Pump();
            }
            Need("nabídky nahoře se vejdou na obrazovku a mají všechny texty", bad.Count == 0 && sizes.Count >= 6, bad.Count > 0 ? string.Join(" · ", bad) : string.Join(" · ", sizes));
        }

        // ---- zmenšený náhled (zoom pod 100 %) ----
        static void PreviewCache()
        {
            var bad = new List<string>(); int looks = 0;
            void Look(string what) { F.Canvas.Refresh(); looks++; int n = F.Canvas.Preview.StalePixels(); if (n > 0) bad.Add(what + " (" + n + " px)"); }
            Dialogs.ShowHook = d => DialogResult.Cancel;
            foreach (float zoom in new[] { 0.5f, 0.667f, 0.74f })
            {
                F.NewBlank(700, 460, Color.White); FakeScreen(D.Bmp); D.Touch(Rectangle.Empty); D.MarkSaved(); F.Canvas.SetZoom(zoom);
                Look("začátek");
                foreach (var t in F.Tools)
                {
                    F.SelectTool(t); Gesture(t, new PointF(60, 50), new PointF(330, 240), MouseButtons.Left); Look(t.Id); Settle(); Look(t.Id + " položený");
                    if (D.History.CanUndo) { D.History.Undo(); Look(t.Id + " Zpět"); D.History.Redo(); Look(t.Id + " Znovu"); }
                }
                foreach (var id in new[] { "selectall", "delete", "undo", "rotr", "undo", "fliph", "invert", "undo", "gray", "rot180", "paste", "trim", "undo", "restore" })
                    if (F.Commands[id].Enabled()) { F.Commands[id].Run(); Pump(); Look("příkaz " + id); }
            }
            Dialogs.ShowHook = null;
            Need($"náhled pod 100 %: po každém nástroji, Zpět, Znovu a příkazu odpovídá obrázku ({looks} pohledů)", bad.Count == 0 && looks > 200, string.Join(", ", bad.Take(8)));

            using (var white = Raster.New(333, 217, Color.White)) using (var doc = new Doc(white)) using (var p = new Preview())
            {
                int off = 0;
                foreach (float z in new[] { 0.05f, 0.31f, 0.5f, 0.667f, 0.74f, 0.99f })
                { var b = p.Get(doc, z, new Rectangle(0, 0, 9999, 9999)); for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) if (b.GetPixel(x, y).ToArgb() != Color.White.ToArgb()) off++; }
                Need("náhled: bílá zůstane přesně bílá až do krajů při každém zoomu", off == 0 && !p.Transparent, off + " px");
            }

            // rychlost: celé překreslení 4K snímku, dřív a teď
            F.NewBlank(3840, 2160, Color.White); FakeScreen(D.Bmp); D.Touch(Rectangle.Empty); D.MarkSaved(); F.Canvas.FitOrActual(); Pump();
            double Paint(int n) { var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < n; i++) F.Canvas.Refresh(); return sw.Elapsed.TotalMilliseconds / n; }
            Preview.On = false; Paint(1); double before = Paint(5);
            Preview.On = true; F.Canvas.Preview.Drop(); double first = Paint(1), now = Paint(5);
            times["4k_prekresleni_drive_ms"] = Math.Round(before, 1); times["4k_nahled_prvni_ms"] = Math.Round(first, 1); times["4k_prekresleni_ms"] = Math.Round(now, 1);
            Need("náhled: překreslení 4K snímku je rychlejší než dřív", now < before, $"{before:0.0} → {now:0.0} ms, poprvé {first:0.0} ms při zoomu {F.Canvas.Zoom:0.00}");
            ShotWindow("okno-4k-nahled.png");
            F.NewBlank(1920, 1080, Color.White); FakeScreen(D.Bmp); D.Touch(Rectangle.Empty); D.MarkSaved(); F.Canvas.SetZoom(0.74f); Pump();
            Preview.On = false; Paint(1); times["fhd_prekresleni_drive_ms"] = Math.Round(Paint(5), 1); ShotWindow("okno-fhd-074-drive.png");
            Preview.On = true; Paint(1); times["fhd_prekresleni_ms"] = Math.Round(Paint(5), 1); ShotWindow("okno-fhd-074.png");
        }

        // ---- symboly ----
        /// <summary>Symboly, které písmo nemá: stejná velikost a linka ve všech písmech (dřív je Windows braly z pěti různých písem).
        /// Mimo Windows se chybějící znaky předstírají, měří se jen skládání řádku.</summary>
        static void SymbolHeights()
        {
            const float em = 60;
            Rectangle Ink(string text, string font, bool raw = false)
            {
                using (var b = new Bitmap(260, 160, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(b))
                    {
                        g.Clear(Color.White); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                        var f = Model.Fonts.Get(font, em, false, false);
                        if (raw) g.DrawString(text, f, Brushes.Black, 40, 30, Model.Fonts.Format); else Model.Fonts.Draw(g, text, f, Brushes.Black, new PointF(40, 30));
                    }
                    var a = Raster.Read(b, Raster.Bounds(b), out int s);
                    int x0 = 999, y0 = 999, x1 = -1, y1 = -1;
                    for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) if ((a[y * s + x] & 255) < 128) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
                    return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0 - 40, y0 - 30, x1 - 39, y1 - 29);
                }
            }
            var fonts = new[] { "Segoe UI", "Arial", "Calibri", "Tahoma", "Times New Roman", "Comic Sans MS", "Impact" };
            var chars = new List<string>();
            foreach (var item in Symbols.All)
            {
                var en = System.Globalization.StringInfo.GetTextElementEnumerator(item);
                while (en.MoveNext()) { var c = (string)en.Current; if (!chars.Contains(c) && c[0] >= '\u2010') chars.Add(c); }
            }
            if (!IsWin) Model.Fonts.MissingHook = (font, c) => c >= '\u2190';
            try
            {
                var sb = new System.Text.StringBuilder("znak\tkód\tSegoe UI Symbol"); foreach (var f in fonts) sb.Append("\t" + f + "\tdřív"); sb.Append("\n");
                var bad = new List<string>(); int swapped = 0;
                foreach (var c in chars)
                {
                    var want = Ink(c, "Segoe UI Symbol", true);
                    sb.Append(c + "\t" + string.Join(" ", c.Select(x => ((int)x).ToString("X4"))) + "\t" + want.Width + "x" + want.Height);
                    foreach (var f in fonts)
                    {
                        var font = Model.Fonts.Get(f, em, false, false); var runs = Model.Fonts.Runs(c, font);
                        var r = Ink(c, f); var was = Ink(c, f, true);
                        sb.Append($"\t{r.Width}x{r.Height}{(runs[0].Font != font ? "*" : "")}\t{was.Width}x{was.Height}");
                        if (runs[0].Font == font || want.IsEmpty) continue;
                        swapped++;
                        float k = runs[0].Font.Size / em, line = Ink("H", f, true).Bottom - Ink("H", "Segoe UI Symbol", true).Bottom * k;
                        // stejný tvar jako v Segoe UI Symbol, jen zvětšený na výšku písma, a posazený na jeho linku (mez 3,5 px při písmu 60 px:
                        // tenké hroty hvězd podle polohy na pixelech jednou jsou tmavší než půl, jednou ne)
                        if (Math.Abs(r.Height - want.Height * k) > 3.5f || Math.Abs(r.Width - want.Width * k) > 3.5f || Math.Abs(r.Bottom - (want.Bottom * k + line)) > 3.5f) bad.Add($"{c} {f} {r} místo {want} × {k:0.00}");
                    }
                    sb.Append("\n");
                }
                File.WriteAllText(Path.Combine(dir, "symboly-mereni.txt"), sb.ToString(), new System.Text.UTF8Encoding(false));
                times["symboly_nahrazene"] = swapped;
                Need($"symboly, které písmo nemá, mají ve všech {fonts.Length} písmech stejnou velikost a linku", bad.Count == 0 && swapped > 100, bad.Count + " z " + swapped + ": " + string.Join(" · ", bad.Take(6)));

                var g1 = Model.Fonts.Get("Arial", 40, false, false); string mix = "pH ⊕ 7 ⊖ 3 ⚠ konec";
                float sum = mix.Select((ch, i) => Model.Fonts.Width(mix.Substring(0, i + 1), g1)).Last(), all = Model.Fonts.Width(mix, g1);
                var steps = Enumerable.Range(1, mix.Length).Select(i => Model.Fonts.Width(mix.Substring(0, i), g1)).ToList();
                Need("kurzor v textu se symboly jde pořád doprava a končí na konci řádku", steps.Zip(steps.Skip(1), (p, q) => q >= p).All(v => v) && Math.Abs(sum - all) < 0.5f, string.Join(" ", steps.Select(v => v.ToString("0"))));

                // text, bublina a nadpis se symboly: Zpět nenechá zbytky (symbol nesmí kreslit mimo objekt)
                F.NewBlank(700, 420, Color.White); var h = Raster.Hash(D.Bmp); bad.Clear();
                foreach (var tool in new[] { "text", "bubble", "title" })
                {
                    Use(tool); Drag(new PointF(120, 120), new PointF(tool == "bubble" ? 60 : 420, tool == "bubble" ? 330 : 200)); Type("⊕ ★ ∅ ① ➜ ⚠ ♀"); F.CurrentTool.Commit(); Pump();
                    if (tool == "text") ShotWindow("okno-symboly-text.png");
                    while (D.History.Pos > 0) F.Commands["undo"].Run();
                    if (Raster.Hash(D.Bmp) != h) bad.Add(tool);
                }
                Need("text, bublina a nadpis se symboly: po Zpět nic nezbyde", bad.Count == 0, string.Join(", ", bad.Take(5)));
                D.MarkSaved();
            }
            finally { if (!IsWin) Model.Fonts.MissingHook = null; }
        }
    }
}
