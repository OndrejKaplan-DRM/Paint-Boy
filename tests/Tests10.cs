// Testy 1.0: jména verzí (stejné pravidlo jako PicsViewer), otisk souboru, záloha přepisovaného obsahu, zahozené obrázky,
// složky pro dočasné soubory a hledání příkazů.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy.Tests
{
    static partial class T
    {
        public static void TestVersionNames()
        {
            string N(string stem, params string[] there) => Versions.NextStem(stem, there);
            Need(N("Foto") == "Foto_v02.0", "první verze originálu: " + N("Foto"));
            Need(N("Foto", "Foto", "Foto_v02.0") == "Foto_v03.0", "druhá verze originálu: " + N("Foto", "Foto", "Foto_v02.0"));
            Need(N("Foto_v02.0", "Foto", "Foto_v02.0") == "Foto_v02.1", "úprava verze = další iterace");
            Need(N("Foto_v02.0", "Foto_v02.0", "Foto_v02.4", "Foto_v03.7") == "Foto_v02.5", "iterace o jednu nad nejvyšší ve své řadě");
            Need(N("Foto", "Foto_v07.2", "FOTO_V09.0", "Fotka_v20.0") == "Foto_v10.0",
                "velikost písmen nerozhoduje, cizí jméno ano: " + N("Foto", "Foto_v07.2", "FOTO_V09.0", "Fotka_v20.0"));
            Need(N("Smlouva_v02") == "Smlouva_v02.1", "starší značka _v02 platí jako _v02.0: " + N("Smlouva_v02"));
            Need(N("Foto_v02.0") != "Foto_v02.0_v02.0" && !N("Foto_v02.9", "Foto_v02.9").Contains("_v02.9_"), "verze se neřetězí");
            Need(N("Foto_v02.9", "Foto_v02.9") == "Foto_v02.10", "desátá iterace");
            Need(N("obr_v2") == "obr_v2_v02.0" && N("v02.0") == "v02.0_v02.0", "jméno, které jen podobně vypadá, je originál");
            Need(Versions.IsVersion("C:\\x\\Foto_v02.0.png") && !Versions.IsVersion("Foto.png"), "poznání verze podle jména");

            string dir = Path.Combine(Tmp, "verze-10"); Directory.CreateDirectory(dir);
            string orig = Path.Combine(dir, "účtenka č. 1.jpg");
            File.WriteAllText(orig, "x");
            var seen = new HashSet<string>();
            for (int i = 0; i < 12; i++)
            {
                string p = Versions.NextPath(orig); Need(!File.Exists(p) && seen.Add(p), "cesta se opakuje: " + p); File.WriteAllText(p, "y");
            }
            Need(File.Exists(Path.Combine(dir, "účtenka č. 1_v02.0.jpg")) && File.Exists(Path.Combine(dir, "účtenka č. 1_v13.0.jpg")),
                "dvanáct verzí vedle originálu");
            File.WriteAllText(Path.Combine(dir, "sken_v02.0.png"), "y");
            Need(Path.GetFileName(Versions.NextPath(Path.Combine(dir, "sken.jpg"))) == "sken_v03.0.jpg", "číslo se počítá napříč příponami");
            Need(Path.GetFileName(Versions.NextPath(Path.Combine(dir, "foto.webp"), ".png")) == "foto_v02.0.png", "jiná přípona nové verze");
        }

        public static void TestFileStamp()
        {
            string f = Path.Combine(Tmp, "otisk.bin");
            var data = new byte[300001]; new Random(5).NextBytes(data);
            File.WriteAllBytes(f, data);
            var s = FileStamp.Of(f);
            Need(s.Matches(f), "nezměněný soubor");
            File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddMinutes(-3));
            Need(s.Matches(f), "jiný čas a stejný obsah (síťový disk) = pořád týž soubor");
            data[150000] ^= 1; File.WriteAllBytes(f, data); File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddMinutes(5));
            Need(!s.Matches(f), "jeden změněný bajt uprostřed");
            data[150000] ^= 1; data[300000] ^= 1; File.WriteAllBytes(f, data); File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddMinutes(6));
            Need(!s.Matches(f), "změněný poslední bajt");
            File.Delete(f);
            Need(!s.Matches(f) && !default(FileStamp).Matches(f) && FileStamp.Of(f).Length == 0, "chybějící soubor");
        }

        public static void TestOverwriteKeepsOldContent()
        {
            string f = Path.Combine(Tmp, "prepsat.png"), bak = Path.Combine(Tmp, "prepsat_puvodni.png");
            using (var a = Noise(50, 40, 1)) ImageIO.Save(a, f, 90);
            var before = File.ReadAllBytes(f);
            using (var b = Noise(50, 40, 2)) ImageIO.Save(b, f, 90, bak);
            Need(File.Exists(bak) && File.ReadAllBytes(bak).SequenceEqual(before), "dosavadní obsah zůstal bajt po bajtu v záloze");
            Need(!File.ReadAllBytes(f).SequenceEqual(before) && Directory.GetFiles(Tmp, "*.pbtmp").Length == 0, "cíl má nový obsah a nezbyl dočasný soubor");
            using (var c = Noise(50, 40, 3)) ImageIO.Save(c, f, 90);
            Need(File.ReadAllBytes(bak).SequenceEqual(before), "uložení bez zálohy se starší zálohy nedotkne");
        }

        public static void TestTemporaryFolders()
        {
            Need(Output.IsTemporary(Path.Combine(Path.GetTempPath(), "obrazek.png")) && Output.IsTemporary(Path.Combine(Path.GetTempPath(), "7zO123", "x.png")),
                "složka TEMP i podsložka");
            Need(Output.IsTemporary(@"C:\Profil\x\AppData\Local\Microsoft\Windows\INetCache\Content.Outlook\ABC12345\image001.png"), "příloha otevřená z Outlooku");
            Need(!Output.IsTemporary(@"C:\Profil\x\Downloads\sken.png") && !Output.IsTemporary(@"D:\Temporary\sken.png"), "běžná složka není dočasná");
        }

        public static void TestDiscardedImages()
        {
            string dir = Path.Combine(Tmp, "obnova-10"), old = Recovery.Dir;
            Recovery.Init(dir);
            try
            {
                Need(Discarded.List().Count == 0, "na začátku nic");
                for (int i = 0; i < 7; i++) Discarded.Keep(Noise(40 + i, 30, i), i == 6 ? @"C:\a\smlouva = kopie.png" : null, "obrázek " + i);
                var l = Discarded.List();
                Need(l.Count == Discarded.Max && l[0].Title == "obrázek 6" && l[4].Title == "obrázek 2",
                    "zůstane pět nejnovějších: " + string.Join(", ", l.Select(e => e.Title)));
                Need(l[0].Original == @"C:\a\smlouva = kopie.png" && l[1].Original == null && l[0].Width == 46 && l[0].Height == 30, "původní soubor a rozměr: " + l[0].Original + " " + l[0].Width);
                using (var b = ImageIO.Load(l[0].Image, out _)) using (var want = Noise(46, 30, 6)) Need(Raster.CountDiff(b, want) == 0,
                    "vrácený obrázek je pixel po pixelu stejný");
                l[0].Remove();
                Need(Discarded.List().Count == 4 && Directory.GetFiles(Discarded.Dir).Length == 8, "vrácený obrázek z odložených zmizí i s popisem");
                File.SetLastWriteTime(l[1].Image, DateTime.Now.AddHours(-Discarded.Hours - 1));
                Need(Discarded.List().Count == 3, "starší než den se už nenabízí");
                Discarded.Clean(DateTime.Now);
                Need(!File.Exists(l[1].Image) && Directory.GetFiles(Discarded.Dir).Length == 6, "a úklid ho smaže");
                // výřez pro další okno (--shot): i s vypnutým odkládáním, a převzít jde jen to, co leží přímo ve složce zahozených
                Settings.Set("discard.keep", false); string name; using (var b = Noise(33, 44, 9)) name = Discarded.Hand(b, "Výřez");
                Settings.Set("discard.keep", true);
                string own = Path.Combine(Path.GetDirectoryName(Discarded.Dir), "moje.png"); File.WriteAllText(own, "x");
                Need(Discarded.Handed(name)?.Width == 33 && Discarded.Handed("..\\moje.png") == null && Discarded.Handed("../moje.png") == null &&
                    Discarded.Handed(own) == null && Discarded.Handed("") == null && File.Exists(own), "cizí soubor se jako odložený výřez nevezme");
                Discarded.Handed(name).Remove(); File.Delete(own);
                Settings.Set("discard.keep", false);
                Discarded.Keep(Noise(10, 10, 1), null, "vypnuto");
                Need(Discarded.List().Count == 3, "vypnutá volba nic neodkládá");
                Settings.Set("discard.keep", true);
                Discarded.Clean(DateTime.Now.AddHours(Discarded.Hours + 2));
                Need(!Directory.Exists(Discarded.Dir), "prázdná složka po úklidu zmizí");
                Need(Recovery.Orphans().Count == 0, "odložené obrázky nejsou záloha spadlé instance");
            }
            finally { Settings.Set("discard.keep", true); Recovery.Init(old); }
        }

        public static void TestCommandSearch()
        {
            Need(CommandSearch.Fold("Žluťoučký KŮŇ, č. 5+") == "zlutoucky kun  c  5+", "bez háčků: " + CommandSearch.Fold("Žluťoučký KŮŇ, č. 5+"));
            var all = new List<Cmd>
            {
                new Cmd { Id = "rotr", Group = "Obrázek", Text = "Otočit doprava" }, new Cmd { Id = "rotl", Group = "Obrázek", Text = "Otočit doleva" },
                new Cmd { Id = "resize", Group = "Obrázek", Text = "Změnit velikost…",
                    Default = new[] { System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.W } },
                new Cmd { Id = "t.redact", Group = "Nástroje", Text = "Zakrytí (rozostření, plná barva)" },
                    new Cmd { Id = "capture", Group = "Soubor", Text = "Výřez obrazovky…" },
                new Cmd { Id = "save", Group = "Soubor", Text = "Uložit" }, new Cmd { Id = "saveas", Group = "Soubor", Text = "Uložit jako…" },
            };
            foreach (var c in all) c.Bound.AddRange(c.Default);
            string First(string q) => CommandSearch.Find(all, q).FirstOrDefault()?.Id;
            Need(First("doleva") == "rotl" && First("OTOČIT dol") == "rotl" && First("dol otoc") == "rotl", "začátky slov v libovolném pořadí");
            Need(First("zacernit") == "t.redact" && First("začernění") == "t.redact" && First("screenshot") == "capture",
                "lidová slova: " + First("začernění"));
            Need(First("zmenseni") == "resize" && First("otočení") == "rotr", "jiná koncovka: " + First("zmenseni"));
            Need(First("uložit") == "save" && First("uložit jako") == "saveas" && First("jako") == "saveas", "přesnější shoda první");
            Need(First("ctrl+w") == "resize", "hledání podle klávesy: " + First("ctrl+w"));
            Need(CommandSearch.Find(all, "xyz").Count == 0 && CommandSearch.Find(all, "otočit xyz").Count == 0, "nesmysl nic nenajde");
            Need(CommandSearch.Find(all, "").Count == all.Count && CommandSearch.Find(all, "  , ").Count == all.Count, "prázdný dotaz ukáže všechno");
            Need(CommandSearch.Synonyms.Values.All(v => v == CommandSearch.Fold(v)),
                "slova musí být malými a bez háčků: " + string.Join(", ",
                CommandSearch.Synonyms.Where(k => k.Value != CommandSearch.Fold(k.Value)).Select(k => k.Key)));
        }
    }
}
