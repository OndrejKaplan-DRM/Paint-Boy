// Řada Boy: hledání sourozenců podle společné smlouvy (nastroj.json, známá jména), nabídka „Otevřít v…“, příkazová řádka, víc souborů.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using PaintBoy.App;

namespace PaintBoy.Tests
{
    static partial class T
    {
        static string Folder(params string[] parts) { string p = Path.Combine(new[] { Tmp }.Concat(parts).ToArray()); Directory.CreateDirectory(p); return p; }
        static void Tool(string folder, string exe, string json = null)
        {
            Directory.CreateDirectory(folder);
            if (exe != null) File.WriteAllText(Path.Combine(folder, exe), "");
            if (json != null) File.WriteAllText(Path.Combine(folder, "nastroj.json"), json, new UTF8Encoding(false));
        }

        public static void TestSuiteFindsSiblings()
        {
            string root = Folder("rada");
            Tool(Path.Combine(root, "PDFboy"), "PDFboy.exe",
                "{\"sada\":1,\"id\":\"pdf-boy\",\"nazev\":\"PDF-boy\",\"verze\":\"0.8.0\",\"okno\":\"PDFboy.exe\",\"cli\":\"PDFboy-cli.exe\",\"budoucnost\":{\"x\":[1,2]}," +
                "\"slovesa\":[{\"id\":\"otevrit\",\"popis\":\"Otevřít a prohlížet\",\"pripony\":[\".pdf\",\"PNG\"],\"okno\":true,\"argumenty\":[\"{soubor}\"]}," +
                "{\"id\":\"sloucit\",\"popis\":\"Sloučit\",\"pripony\":[\".png\"],\"okno\":true,\"min\":2,\"argumenty\":[\"--sloucit\",\"{soubory}\"]}," +
                "{\"id\":\"ocr\",\"popis\":\"Bez okna\",\"pripony\":[\".png\"],\"argumenty\":[\"ocr\",\"{soubor}\"]}]}");
            Tool(Path.Combine(root, "OCRboy-win64", "OCRboy"), "OCRboy.exe");                                   // „Extrahovat vše“ přidá složku navíc
            Tool(Path.Combine(root, "PicsViewer"), "PicsViewer.exe", "tohle není json {{{");                     // poškozený popis: pozná se podle programu
            Tool(Path.Combine(root, "NovyBoy"), "Novy.exe", "{\"sada\":9,\"id\":\"novy-boy\",\"nazev\":\"Nový-boy\",\"okno\":\"Novy.exe\"}");
            Tool(Path.Combine(root, "ZlyBoy"), "zly.exe",
                "{\"id\":\"zly\",\"okno\":\"..\\\\..\\\\Windows\\\\cmd.exe\",\"slovesa\":[{\"id\":\"x\",\"okno\":true}]}");
            Tool(Path.Combine(root, "PaintBoy-kopie"), "PaintBoy.exe", "{\"id\":\"paint-boy\",\"okno\":\"PaintBoy.exe\"}");
            Tool(Path.Combine(root, "Dovolená"), "hra.exe");
            var t = Suite.Scan(new[] { root });
            Need(string.Join(",", t.Select(x => x.Id)) == "picsviewer,ocr-boy,pdf-boy,novy-boy,zly", "sourozenci: " + string.Join(",", t.Select(x => x.Id)));
            Need(t[2].Version == "0.8.0" && t[2].Manifest && t[2].Verbs.Count == 3 && t[2].Verbs[0].Exts.SequenceEqual(new[] { ".pdf", ".png" }),
                "popis PDF-boye");
            Need(t[3].Problem != null && t[3].Problem.Contains("aktualizuj"), "novější smlouva se nepoužije a řekne proč");
            Need(t[4].Exe == null && t[4].Problem != null, "popis nesmí ukazovat na program mimo svou složku");

            string old = Environment.GetEnvironmentVariable("PAINTBOY_SADA");
            Environment.SetEnvironmentVariable("PAINTBOY_SADA", root);
            try
            {
                Suite.Tools(true);
                var png = Suite.Offers(@"C:\x\obr.PNG").Select(o => o.tool.Label(o.verb)).ToList();
                Need(string.Join(" | ", png) == "PicsViewer – prohlížet a převádět obrázky | OCR-boy – přečíst text ze skenu a fotky | PDF-boy – otevřít a prohlížet", "nabídka pro PNG: " + string.Join(" | ", png));
                Need(Suite.Offers("x.gif").All(o => o.tool.Id != "pdf-boy"), "sloveso se nabízí jen pro své přípony");
                string started = null; Suite.StartHook = (exe, args) => started = exe + "|" + args;
                var pdf = Suite.Offers("a.png").Last(); Suite.Launch(pdf.tool, pdf.verb, Path.Combine(Tmp, "můj obrázek 1.png"));
                Need(started == Path.Combine(root, "PDFboy", "PDFboy.exe") + "|\"" + Path.Combine(Tmp, "můj obrázek 1.png") + "\"", "příkaz: " + started);
                Environment.SetEnvironmentVariable("PAINTBOY_SADA", Path.Combine(root, "neni"));
                Need(Suite.Offers("a.png").Count == 0, "bez sourozenců prázdná nabídka");
            }
            finally { Environment.SetEnvironmentVariable("PAINTBOY_SADA", old); Suite.StartHook = null; Suite.Tools(true); }
        }

        public static void TestSuiteQuoting()
        {
            Need(Suite.Quote("abc") == "abc" && Suite.Quote("a b") == "\"a b\"" && Suite.Quote("") == "\"\"", "běžné argumenty");
            Need(Suite.Quote(@"C:\s mezerou\") == "\"C:\\s mezerou\\\\\"" && Suite.Quote("a\\\"b") == "\"a\\\\\\\"b\"", "zpětná lomítka a uvozovky: " + Suite.Quote(@"C:\s mezerou\") + " " + Suite.Quote("a\\\"b"));
        }

        /// <summary>Vlastní popis čte stejný kód jako popisy sourozenců a jeho slovesa rozumí příkazové řádce Paint-Boye.</summary>
        public static void TestSuiteOwnManifest()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "packaging", "nastroj.json"))) dir = Path.GetDirectoryName(dir);
            Need(dir != null, "packaging/nastroj.json");
            string f = Folder("vlastni");
            File.WriteAllText(Path.Combine(f, "nastroj.json"), File.ReadAllText(Path.Combine(dir, "packaging", "nastroj.json")).Replace("{verze}", "1.2.3"));
            File.WriteAllText(Path.Combine(f, "PaintBoy.exe"), "");
            var t = Suite.Read(f);
            Need(t != null && t.Id == Suite.OwnId && t.Version == "1.2.3" && t.Problem == null && t.Verbs.Count == 1 && t.Verbs[0].Gui, "vlastní popis");
            Need(t.Verbs[0].Exts.All(e => Core.ImageIO.IsImagePath("x" + e)), "jen přípony, které Paint-Boy umí otevřít");
            Need(Options.Parse(new[] { Suite.Arguments(t.Verbs[0], "a.png") }).File == "a.png", "sloveso = otevřít soubor");
        }

        /// <summary>Víc otevřených oken: každé zapíše jen svou změnu, nastavení a klávesy uložené jiným oknem zůstanou.</summary>
        public static void TestDataSettingsTwoWindows()
        {
            string ini = Path.Combine(Tmp, "dve-okna.ini");
            void Other(string text) => File.WriteAllText(ini, text, new UTF8Encoding(false));
            try
            {
                Other("width.arrow=7\r\nkeys.map=undo=Ctrl+Y\r\n");
                Settings.Load(ini);
                Other("width.arrow=7\r\nkeys.map=redo=Ctrl+U\r\nout.dir=C:\\Obr\r\nrecent=b.png|a.png\r\n");      // druhé okno mezitím uložilo své
                Settings.Set("width.line", 12); Settings.AddRecent("c.png");
                Settings.Save(); Settings.Load(ini);
                Need(Settings.Str("keys.map") == "redo=Ctrl+U" && Settings.Str("out.dir") == "C:\\Obr" && Settings.Int("width.arrow") == 7,
                    "nastavení z druhého okna zůstane: " + File.ReadAllText(ini));
                Need(Settings.Int("width.line") == 12 && string.Join(",", Settings.Recent()) == "c.png,b.png,a.png",
                    "vlastní změna se zapíše, naposledy otevřené se spojí: " + Settings.Str("recent"));
                Settings.Set("width.line", 12); File.AppendAllText(ini, "# beze změny se nezapisuje\r\n");
                Settings.Save();
                Need(File.ReadAllText(ini).Contains("beze změny"), "bez změny se soubor nepřepisuje");
                Settings.Set("width.arrow", 4); Settings.ClearRecent(); Settings.Save(); Settings.Load(ini);
                Need(Settings.Int("width.arrow") == 4 && !File.ReadAllText(ini).Contains("width.arrow") && Settings.Recent().Count == 0,
                    "návrat na výchozí a vymazaný seznam se uloží taky");
                using (new FileStream(ini, FileMode.Open, FileAccess.Read, FileShare.None))
                { Settings.Load(ini); Settings.Set("width.pen", 9); Settings.Save(); }                             // soubor zrovna drží jiný program
                Need(File.ReadAllText(ini).Contains("width.line=12"), "soubor, který nejde přečíst, se nenahradí výchozími hodnotami");
            }
            finally { Settings.Load(Path.Combine(Tmp, "test.ini")); }
        }

        public static void TestCommandLineFiles()
        {
            var o = Options.Parse(new[] { "a.png", "--settings", "s.ini", "b.png", "c.jpg" });
            Need(o.File == "a.png" && o.More.SequenceEqual(new[] { "b.png", "c.jpg" }) && o.SettingsPath == "s.ini" && !o.New,
                "víc souborů na příkazové řádce");
            Need(Options.Parse(new[] { "--new" }).New && Options.Parse(new[] { "--new" }).File == null, "--new");
        }
    }
}
