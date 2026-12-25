// Testy 0.9 (celková kontrola): poškozené a podvržené soubory, uložení přes zamčený soubor, nastavení plné nesmyslů,
// jména výstupů z divných šablon, náhodná práce s historií.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy.Tests
{
    static partial class T
    {
        public static void TestLoadBrokenFiles()
        {
            string P(string n) => Path.Combine(Tmp, n);
            using (var b = Noise(64, 48, 5)) { ImageIO.Save(b, P("dobry.png"), 90); ImageIO.Save(b, P("dobry.jpg"), 90); ImageIO.Save(b, P("dobry.bmp"), 90); }
            var good = File.ReadAllBytes(P("dobry.png"));
            File.WriteAllBytes(P("prazdny.png"), new byte[0]);
            File.WriteAllBytes(P("pulka.png"), good.Take(good.Length / 2).ToArray());
            File.WriteAllBytes(P("hlavicka.png"), good.Take(20).ToArray());
            var rnd = new Random(7); var junk = new byte[5000]; rnd.NextBytes(junk);
            File.WriteAllBytes(P("sum.jpg"), junk);
            File.WriteAllText(P("text.bmp"), "tohle není obrázek, jen text\r\n");
            File.WriteAllText(P("web.gif"), "<html><body>chyba 404</body></html>");
            File.Copy(P("dobry.png"), P("png-jako.jpg"), true);            // špatná přípona: rozhoduje obsah
            File.Copy(P("dobry.jpg"), P("jpg-jako.png"), true);
            foreach (var bad in new[] { "prazdny.png", "pulka.png", "hlavicka.png", "sum.jpg", "text.bmp", "web.gif", "neexistuje.png" })
            {
                bool threw = false; Bitmap got = null;
                try { got = ImageIO.Load(P(bad), out _); }
                catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException || e is OutOfMemoryException ||
                    e is UnauthorizedAccessException)
                {
                    threw = true;
                }
                // napůl uložený PNG smí GDI+ přečíst částečně; nesmí ale spadnout jinou výjimkou ani vrátit nesmysl
                Need(threw || bad == "pulka.png" && got != null && got.Width == 64, bad + ": čekala jsem čistou chybu čtení");
                got?.Dispose();
            }
            foreach (var ok in new[] { "png-jako.jpg", "jpg-jako.png", "dobry.bmp" })
                using (var b = ImageIO.Load(P(ok), out _)) Need(b.Width == 64 && b.Height == 48 && b.PixelFormat == Raster.Fmt, ok + ": " + b.Size);
        }

        public static void TestSaveFailureKeepsOriginal()
        {
            string file = Path.Combine(Tmp, "original-09.png");
            using (var a = Noise(80, 60, 11)) ImageIO.Save(a, file, 90);
            var before = File.ReadAllBytes(file);
            // cíl je složka: uložení selže, nic po něm nezůstane
            string asDir = Path.Combine(Tmp, "slozka-09.png");
            Directory.CreateDirectory(asDir);
            bool threw = false;
            using (var b = Noise(80, 60, 12)) try { ImageIO.Save(b, asDir, 90); } catch (Exception) { threw = true; }
            Need(threw && Directory.Exists(asDir) && Directory.GetFiles(Tmp, "*.pbtmp").Length == 0, "uložení do složky musí selhat čistě");
            // zamčený originál (jiný program ho má otevřený): jen Windows, v Linuxu zámky souborů nebrání přepsání
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                threw = false;
                using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
                using (var b = Noise(80, 60, 13))
                    try { ImageIO.Save(b, file, 90); } catch (Exception) { threw = true; }
                Need(threw, "uložení přes zamčený soubor musí ohlásit chybu");
                Need(File.ReadAllBytes(file).SequenceEqual(before), "zamčený originál musí zůstat bajt po bajtu");
                Need(Directory.GetFiles(Tmp, "*.pbtmp").Length == 0, "po nepovedeném uložení nesmí zůstat dočasný soubor");
            }
            // úspěšné přepsání: nový obsah, žádný dočasný soubor
            using (var b = Noise(80, 60, 14)) ImageIO.Save(b, file, 90);
            Need(!File.ReadAllBytes(file).SequenceEqual(before) && Directory.GetFiles(Tmp, "*.pbtmp").Length == 0, "přepsání přes dočasný soubor");
        }

        public static void TestPaletteGridIndex()
        {
            int s = 15, n = 16, count = 256;                                  // mřížka 256 barev: 16 × 16 políček po 15 px, kolem 1 px okraj
            Need(Palette.GridIndex(1, 1, s, n, count) == 0 && Palette.GridIndex(0, 0, s, n, count) == 0, "levý horní roh i jeho okraj = první barva");
            Need(Palette.GridIndex(1 + 3 * s, 1 + 5 * s, s, n, count) == 5 * n + 3 && Palette.GridIndex(3 * s + s, 5 * s + s, s, n, count) == 5 * n + 3,
                "políčko 3, 5 od prvního do posledního pixelu");
            Need(Palette.GridIndex(n * s + 1, 1 + 2 * s, s, n, count) == 2 * n + 15,
                "pravý okraj patří poslednímu sloupci téže řady (dřív první barva další řady)");
            Need(Palette.GridIndex(n * s, 16 * s, s, n, count) == 255, "poslední políčko");
            Need(Palette.GridIndex(5, 16 * s + 1, s, n, count) == -1, "pod poslední řadou nic");
            Need(Palette.Colors256().Count == count && Palette.Colors256().Distinct().Count() > 200, "256 barev, většina různých");
        }

        public static void TestSettingsGarbage()
        {
            string ini = Path.Combine(Tmp, "nesmysly.ini");
            var rnd = new Random(3); var junk = new byte[300]; rnd.NextBytes(junk);
            var sb = new StringBuilder();
            sb.Append("\uFEFF# hlavička\r\n=bez klíče\r\nbez rovnítka\r\n[sekce]\r\n");
            sb.Append("width.arrow=999999\r\nwidth.pen=-5\r\nwidth.shape=abc\r\nwidth.line=3.7\r\nwidth.eraser=1e9\r\njpeg.quality=NaN\r\n");
            sb.Append("color.1=#GGHHII\r\ncolor.2=modrá\r\npalette=#FFF,#12,nic\r\ncrop.instant=ano\r\nstart.windows=TRUE\r\nout.keep.days=-3\r\n");
            sb.Append("neznamy.klic=1\r\nkeys.map=undo=Ctrl+;redo==;==;x=Ctrl+Shift+Alt+Nic;copy=Ctrl+C;;;\r\ntool.colors=arrow=#zz;;=#FFFFFF;text\r\n");
            sb.Append("recent=|||C:\\\\neexistuje.png|\r\nwindow.bounds=1,2,3\r\nout.name=\r\ntool=nástroj, který není\r\n");
            sb.Append("width.arrow=7\r\n");                                                       // druhý výskyt téhož klíče: platí poslední
            sb.Append(Encoding.GetEncoding(1250).GetString(junk)).Append("\r\n");
            File.WriteAllText(ini, sb.ToString(), new UTF8Encoding(true));
            Settings.Load(ini);
            try
            {
                Need(Settings.Int("width.arrow") == 7, "poslední výskyt klíče: " + Settings.Int("width.arrow"));
                Need(Settings.Int("width.pen") == 1 && Settings.Int("width.eraser") == 200 && Settings.Int("width.line") == 4, "hodnoty mimo meze se oříznou");
                Need(Settings.Int("width.shape") == 3, "nečíslo = výchozí");
                int q = Settings.Int("jpeg.quality"); Need(q >= 1 && q <= 100, "NaN nesmí projít: " + q);
                Need(Settings.Col("color.1").ToArgb() == Settings.DefaultCol("color.1").ToArgb(), "neplatná barva = výchozí");
                Need(Settings.Palette().Count == Settings.PaletteSize, "neplatná paleta = výchozí 32 barev");
                Need(!Settings.Bool("crop.instant") && Settings.Bool("start.windows"), "ano není true; TRUE je true");
                Need(Settings.Int("out.keep.days") == 0, "záporné dny = 0 (vypnuto)");
                Need(Output.Name(Settings.Str("out.name"), new DateTime(2026, 1, 2, 3, 4, 5)) == "PaintBoyPic-20260102-030405",
                    "prázdná šablona = výchozí jméno");
                Need(Settings.Recent().Count <= 10, "naposledy otevřené");
                var cmds = new Dictionary<string, Cmd> { ["undo"] = new Cmd { Id = "undo",
                    Default = new[] { System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Z } }, ["copy"] = new Cmd { Id = "copy" } };
                KeyMap.Load(cmds, Settings.Str("keys.map"));                                // nesmí spadnout; platné zůstane, neplatné se přeskočí
                Need(cmds["copy"].Keys == (System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.C),
                    "platná položka mapy kláves se načte: " + cmds["copy"].KeyText);
                Settings.Save();
                Settings.Load(ini);
                Need(Settings.Int("width.arrow") == 7 && !File.Exists(ini + ".tmp"), "uložení a nové načtení");
                // ukládání přerušené v půlce: zbyl jen dočasný soubor → načte se
                File.Move(ini, ini + ".tmp");
                Settings.Load(ini);
                Need(Settings.Int("width.arrow") == 7 && File.Exists(ini), "po přerušeném ukládání se vezme dočasný soubor");
            }
            finally { Settings.Load(Path.Combine(Tmp, "test.ini")); }
        }

        public static void TestOutputNamesFromOddTemplates()
        {
            var t = new DateTime(2026, 12, 11, 9, 8, 7);
            foreach (var template in new[] { "..\\..\\Windows\\x{yyyy}", "a/b:c*d?e\"f<g>h|i", "   ", "{}", "{{yyyy}}", "{nesmysl %% \\}",
                new string('x', 400) + "{yyyyMMdd}", "Žluťoučký kůň {d.M.yyyy H:mm}",
                                              "con", "NUL.{yyyy}", "com1", "lpt9.png", "{yyyyMMdd}", "...", "---", "Foto (kopie) #2 {HHmmss}" })
            {
                string n = Output.Name(template, t);
                Need(n.Length > 0 && n.Length <= 130, $"„{template}“: délka {n.Length}");
                Need(n.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !n.Contains("/") && !n.Contains("\\") && !n.Contains(".."),
                    $"„{template}“ → „{n}“: nebezpečné znaky");
                Need(n.All(c => c < 128), $"„{template}“ → „{n}“: jen ASCII");
                Need(!System.Text.RegularExpressions.Regex.IsMatch(n, @"^(con|prn|aux|nul|com\d|lpt\d)(\..*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), $"„{template}“ → „{n}“: jméno zařízení");
                string p = Path.Combine(Tmp, n + ".png");
                using (var b = Raster.New(4, 4, Color.White)) ImageIO.Save(b, p, 90);        // jméno musí jít opravdu uložit
                Need(File.Exists(p), $"„{template}“ → „{n}“ nejde uložit");
            }
            Need(Output.Name("Žluťoučký kůň {d.M.yyyy H:mm}", t) == "Zlutoucky-kun-11.12.2026-9-08", Output.Name("Žluťoučký kůň {d.M.yyyy H:mm}", t));
        }

        public static void TestHistoryRandomWalk()
        {
            var rnd = new Random(20261211);
            using (var doc = new Doc(Noise(160, 120, 21)))
            {
                var h = doc.History;
                var states = new List<ulong> { Raster.Hash(doc.Bmp) };      // otisk obrazu po každém kroku (index = poloha v historii)
                for (int i = 0; i < 600; i++)
                {
                    int k = rnd.Next(10);
                    if (k < 5)
                    {   // nový krok: obdélník náhodné barvy, občas přes okraj
                        var r = new Rectangle(rnd.Next(-20, 150), rnd.Next(-20, 110), rnd.Next(1, 80), rnd.Next(1, 60));
                        var clip = Rectangle.Intersect(r, doc.Bounds);
                        if (clip.IsEmpty) continue;
                        var s = h.Begin("krok " + i, "rect", clip);
                        using (var g = Graphics.FromImage(doc.Bmp)) using (var br = new SolidBrush(Color.FromArgb(255, rnd.Next(256), rnd.Next(256),
                            rnd.Next(256)))) g.FillRectangle(br, clip);
                        doc.Touch(clip);
                        states.RemoveRange(h.Pos, states.Count - h.Pos);
                        states.Add(Raster.Hash(doc.Bmp));
                    }
                    else if (k < 7) { if (h.CanUndo) h.Undo(); }
                    else if (k < 9) { if (h.CanRedo) h.Redo(); }
                    else h.JumpTo(rnd.Next(h.Steps.Count + 1));
                    Need(h.Pos >= 0 && h.Pos <= h.Steps.Count, $"krok {i}: poloha {h.Pos} mimo 0..{h.Steps.Count}");
                    Need(states.Count == h.Steps.Count + 1, $"krok {i}: {states.Count} stavů a {h.Steps.Count} kroků");
                    Need(Raster.Hash(doc.Bmp) == states[h.Pos], $"krok {i}: obraz neodpovídá poloze {h.Pos} v historii");
                }
                h.JumpTo(0);
                Need(Raster.Hash(doc.Bmp) == states[0], "Zpět všeho vrátí původní obraz");
            }
        }
    }
}
