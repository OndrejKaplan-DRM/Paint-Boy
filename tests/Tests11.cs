// Zkoušky ztráty dat (nezávislá prověrka 2026-12-24, na 0.9.1 padaly): vícestránkový TIFF a animovaný GIF, údaje fotky, soubor změněný
// jiným programem, Uložit jako přes existující jméno, plný disk a svazek bez výměny souborů. Každý test popisuje, co má platit.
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

namespace PaintBoy.Tests
{
    static partial class T
    {
        static int Frames(string path)
        {
            using (var ms = new MemoryStream(File.ReadAllBytes(path)))
            using (var img = Image.FromStream(ms))
                return img.GetFrameCount(new FrameDimension(img.FrameDimensionsList[0]));
        }

        /// <summary>Okno s otevřeným souborem, jedna nakreslená čára a uložení (Ctrl+S, nebo jiný způsob). Vrátí otázky a cestu, kam se uložilo.</summary>
        static (List<string> asked, string saved, string status) OpenDrawSave(string path, DialogResult answer, Action beforeSave = null, Func<MainForm,
            bool> save = null)
        {
            var asked = new List<string>();
            Dialogs.AskHook = (text, buttons) => { asked.Add(text); return buttons == MessageBoxButtons.OK ? DialogResult.OK : answer; };
            Dialogs.CommonHook = d => DialogResult.Cancel;
            Dialogs.ShowHook = d => DialogResult.Cancel;
            Program.Opt = Program.Opt ?? new Options { SelfTestDir = Tmp };
            Ui.Init();
            using (var f = new MainForm(Program.Opt))
                try
                {
                    f.CreateControl();
                    Need(f.Open(path, false), "soubor se neotevřel");
                    f.Doc.History.Begin("Čára", "line", new Rectangle(0, 0, Math.Min(64, f.Doc.Width), Math.Min(64, f.Doc.Height)));
                    using (var g = Graphics.FromImage(f.Doc.Bmp)) g.DrawLine(Pens.Red, 5, 5, 60, 60);
                    Need(f.Doc.Dirty, "zkouška nakreslila čáru, obrázek má být neuložený");
                    beforeSave?.Invoke();
                    bool ok = save != null ? save(f) : f.Save();
                    return (asked, ok ? f.Doc.Path : null, f.StatusText);
                }
                finally { Dialogs.AskHook = null; Dialogs.CommonHook = null; Dialogs.ShowHook = null; f.SkipSavePrompt = true; }
        }

        /// <summary>Všechny cesty, kterými se dá uložit otevřený soubor: Ctrl+S, Ctrl+S s vypnutými verzemi, Ano při zavírání, vlastní příkaz.</summary>
        static IEnumerable<(string name, Action<string, Action<string, List<string>>> run)> SaveWays()
        {
            void Go(string file, DialogResult r, Func<MainForm, bool> how, bool versions, Action<string, List<string>> check)
            {
                Settings.Set("save.version", versions);
                try { var x = OpenDrawSave(file, r, null, how); check(x.saved, x.asked); } finally { Settings.Set("save.version", true); }
            }
            yield return ("Ctrl+S", (f, c) => Go(f, DialogResult.Cancel, null, true, c));
            yield return ("Ctrl+S s vypnutými verzemi", (f, c) => Go(f, DialogResult.Cancel, null, false, c));
            yield return ("Ano při zavírání", (f, c) => Go(f, DialogResult.Yes, w => w.AskSave(), true, c));
            yield return ("Ano při zavírání s vypnutými verzemi", (f, c) => Go(f, DialogResult.Yes, w => w.AskSave(), false, c));
            yield return ("Uložit přes původní soubor", (f, c) => Go(f, DialogResult.Cancel, w =>
            {
                w.Commands["saveover"].Run(); return !w.Doc.Dirty;
            }, true, c));
        }

        static void OriginalSurvives(string file, byte[] content, string what)
        {
            foreach (var way in SaveWays())
            {
                File.WriteAllBytes(file, content);
                way.run(file, (saved, asked) => Need(File.ReadAllBytes(file).SequenceEqual(content),
                    $"{what}: {way.name} změnil původní soubor (uloženo {saved}, dotazů {asked.Count})"));
            }
        }

        public static void TestDataMultiFrameOriginalSurvivesEverySave()
        {
            string tif = Path.Combine(Tmp, "smlouva.tif"), gif = Path.Combine(Tmp, "animace.gif");
            File.WriteAllBytes(tif, ThreePageTiff); File.WriteAllBytes(gif, AnimatedGif);
            Need(Frames(tif) == 3 && Frames(gif) == 3, "zkušební soubory mají mít 3 snímky");
            OriginalSurvives(tif, ThreePageTiff, "třístránkový TIFF");
            OriginalSurvives(gif, AnimatedGif, "animovaný GIF");
        }

        public static void TestDataDeepOriginalSurvivesEverySave()
        {
            string png = Path.Combine(Tmp, "hluboky.png");
            File.WriteAllBytes(png, DeepPng(70, 66));
            Need(PhotoInfo.Read(File.ReadAllBytes(png)).Deep, "16bitový PNG se má poznat");
            Need(!PhotoInfo.Read(File.ReadAllBytes(SaveNoise("melky.png", 61))).Deep, "běžný PNG není 16bitový");
            OriginalSurvives(png, File.ReadAllBytes(png), "16bitový PNG");
        }

        public static void TestDataForeignChangeIsNotLost()
        {
            foreach (var way in SaveWays())
            {
                foreach (var old in Directory.GetFiles(Tmp, "spolecny*")) File.Delete(old);
                string png = SaveNoise("spolecny.png", 41);
                byte[] foreign = null;
                Settings.Set("save.version", !way.name.Contains("vypnutými"));
                try
                {
                    OpenDrawSave(png, way.name.StartsWith("Ano") ? DialogResult.Yes : DialogResult.Cancel, () =>
                    {   // mezitím soubor uložil jiný program
                        SaveNoise("spolecny.png", 42);
                        File.SetLastWriteTimeUtc(png, DateTime.UtcNow.AddSeconds(5));
                        foreign = File.ReadAllBytes(png);
                    }, way.name.StartsWith("Ano") ? f => f.AskSave() : way.name.StartsWith("Uložit přes") ? f => { f.Commands["saveover"].Run(); return true;
                    } : (Func<MainForm, bool>)null);
                }
                finally { Settings.Set("save.version", true); }
                bool untouched = File.ReadAllBytes(png).SequenceEqual(foreign);
                bool beside = Directory.GetFiles(Tmp, "spolecny_puvodni-*.png").Any(p => File.ReadAllBytes(p).SequenceEqual(foreign));
                bool win = Environment.OSVersion.Platform == PlatformID.Win32NT;
                Need(untouched || beside || win, $"{way.name}: práce jiného programu zmizela");        // ve Windows je v Koši (hlídá zkouška v okně)
                Need(untouched == !(way.name.Contains("vypnutými") || way.name.StartsWith("Uložit přes")),
                    $"{way.name}: původní soubor {(untouched ? "zůstal" : "se přepsal")}");
            }
        }

        public static void TestDataSaveAsAsksForTheRealName()
        {
            string taken = SaveNoise("foto 24.12.2026.png", 51);
            var before = File.ReadAllBytes(taken);
            var asked = new List<string>(); var answer = DialogResult.No;
            Dialogs.AskHook = (text, buttons) => { asked.Add(text); return buttons == MessageBoxButtons.YesNo ? answer : DialogResult.Cancel; };
            Dialogs.CommonHook = d => { if (d is FileDialog fd) fd.FileName = Path.Combine(Tmp, "foto 24.12.2026"); return DialogResult.OK; };
            Program.Opt = Program.Opt ?? new Options { SelfTestDir = Tmp };
            Ui.Init();
            using (var f = new MainForm(Program.Opt))
                try
                {
                    f.CreateControl(); f.NewBlank(60, 40, Color.White);
                    Need(!f.SaveAs() && File.ReadAllBytes(taken).SequenceEqual(before) && asked.Count == 1 && asked[0].Contains("foto 24.12.2026.png"),
                        $"Uložit jako „foto 24.12.2026“ bez dotazu přepsalo „foto 24.12.2026.png“ (dotazů {asked.Count})");
                    answer = DialogResult.Yes; asked.Clear();
                    Need(f.SaveAs() && asked.Count == 1 && f.Doc.Path == taken && !File.ReadAllBytes(taken).SequenceEqual(before),
                        "Ano = nahradit, s jednou otázkou");
                    bool win = Environment.OSVersion.Platform == PlatformID.Win32NT;
                    Need(win || Directory.GetFiles(Tmp, "foto 24.12.2026_puvodni-*.png").Any(p => File.ReadAllBytes(p).SequenceEqual(before)),
                        "nahrazený obsah zůstal vedle (ve Windows je v Koši)");
                }
                finally { Dialogs.AskHook = null; Dialogs.CommonHook = null; f.SkipSavePrompt = true; }
        }

        // ---- výměna souboru, když disk neposlouchá ----
        public static void TestDataVolumeWithoutReplace()
        {
            string f = Path.Combine(Tmp, "svazek.bin"), bak = Path.Combine(Tmp, "svazek-zaloha.bin");
            byte[] one = { 1, 1, 1 }, two = { 2, 2 }, three = { 3 };
            try
            {
                SafeFile.Swap = (a, b, c) => throw new IOException("svazek neumí výměnu");
                SafeFile.Write(f, one); SafeFile.Write(f, two);
                Need(File.ReadAllBytes(f).SequenceEqual(two), "nový obsah i bez výměny souborů");
                SafeFile.Write(f, three, bak);
                Need(File.ReadAllBytes(f).SequenceEqual(three) && File.ReadAllBytes(bak).SequenceEqual(two), "starý obsah v záloze");
                Need(Directory.GetFiles(Tmp, "*svazek*").Length == 2, "nic navíc nezbylo: " + string.Join(", ",
                    Directory.GetFiles(Tmp, "*svazek*").Select(Path.GetFileName)));

                // výměna skončila v půlce: cíl už je odsunutý (chyby 1176 a 1177 funkce ReplaceFile)
                SafeFile.Swap = (tmp, path, backup) => { File.Move(path, path + ".odsunuty"); throw new IOException("půlka"); };
                SafeFile.Write(f, one);
                Need(File.ReadAllBytes(f).SequenceEqual(one) && File.ReadAllBytes(f + ".odsunuty").SequenceEqual(three),
                    "po půlce výměny je na místě nový obsah a starý nezmizel");

                // nový soubor zmizel (odpojený disk): původní se vrátí
                SafeFile.Swap = (tmp, path, backup) => { File.Delete(tmp); throw new IOException("disk pryč"); };
                bool threw = false;
                try { SafeFile.Write(f, two); } catch (IOException) { threw = true; }
                Need(threw && File.ReadAllBytes(f).SequenceEqual(one) && !File.Exists(f + ".puvodni"), "nepovedená výměna vrátí původní soubor na místo");
            }
            finally { SafeFile.Swap = SafeFile.WindowsSwap; }
        }

        /// <summary>Skutečný plný svazek. Potřebuje připravit malý disk, proto běží jen s proměnnou PAINTBOY_MALY_DISK=složka na svazku do 1 MB
        /// (Linux: mount -t tmpfs -o size=400k tmpfs /mnt/maly).</summary>
        public static void TestDataFullDisk()
        {
            string dir = Environment.GetEnvironmentVariable("PAINTBOY_MALY_DISK");
            if (string.IsNullOrEmpty(dir)) return;
            string f = Path.Combine(dir, "plny.png");
            foreach (bool swap in new[] { true, false })
                try
                {
                    if (!swap) SafeFile.Swap = (a, b, c) => throw new IOException("svazek neumí výměnu");
                    File.Delete(f);
                    using (var b = Noise(320, 260, 71)) ImageIO.Save(b, f, 90);                 // asi 250 kB: podruhé se už vedle nevejde
                    var before = File.ReadAllBytes(f); bool threw = false;
                    using (var b = Noise(320, 260, 72)) try
                    {
                        ImageIO.Save(b, f, 90);
                    }
                    catch (IOException e) { threw = true; Console.WriteLine("     " + e.Message); }
                    Need(threw, "plný disk musí ohlásit chybu");
                    Need(File.ReadAllBytes(f).SequenceEqual(before) && Directory.GetFiles(dir).Length == 1,
                        "původní soubor je celý a nic po uložení nezbylo: " + string.Join(", ", Directory.GetFiles(dir)));
                    using (var b = ImageIO.Load(f, out _)) Need(b.Width == 320, "původní obrázek jde otevřít");
                    using (var b = Noise(40, 30, 73)) ImageIO.Save(b, f, 90);
                    Need(File.ReadAllBytes(f).Length < before.Length, "menší obrázek se na stejný disk vejde a uloží");
                }
                finally { SafeFile.Swap = SafeFile.WindowsSwap; }
        }

        public static void TestDataRecoverySurvivesFailedWrite()
        {
            string dir = Path.Combine(Tmp, "obnova-11"), old = Recovery.Dir;
            Recovery.Init(dir);
            try
            {
                using (var a = Noise(40, 30, 7)) Need(Recovery.Write(a, @"C:\x\a.png", "a.png"), "první záloha");
                string img = Directory.GetFiles(dir, "*.png").Single(); var first = File.ReadAllBytes(img);
                Need(Directory.GetFiles(dir, "*.txt").Length == 1 && !Directory.GetFiles(dir).Any(p => p.EndsWith("tmp")),
                    "obraz i popis, bez dočasných souborů");
                SafeFile.Swap = (tmp, path, backup) => { File.Delete(tmp); throw new IOException("plný disk"); };
                using (var b = Noise(40, 30, 8)) Need(!Recovery.Write(b, @"C:\x\a.png", "a.png"), "druhá záloha se nepovede");
                Need(File.ReadAllBytes(img).SequenceEqual(first), "minulá záloha po pádu pořád platí");
                SafeFile.Swap = SafeFile.WindowsSwap;
                using (var b = Noise(40, 30, 8)) Need(Recovery.Write(b, null, "b"), "další záloha se povede");
                Need(!File.ReadAllBytes(img).SequenceEqual(first) && File.ReadAllText(Directory.GetFiles(dir, "*.txt").Single()).Contains("title=b"),
                    "nový obraz i popis");
            }
            finally { SafeFile.Swap = SafeFile.WindowsSwap; Recovery.Shutdown(); if (old != null) Recovery.Init(old); }
        }

        // ---- údaje fotky ----
        public static void TestDataPhotoInfoSurvivesSaving()
        {
            string jpg = Path.Combine(Tmp, "fotka.jpg");
            using (var b = Noise(200, 150, 31)) ImageIO.Save(b, jpg, 92);
            File.WriteAllBytes(jpg, WithExifDate(File.ReadAllBytes(jpg), "2023:04:17 08:30:00"));
            Need(ExifDate(jpg) == "2023:04:17 08:30:00", "zkušební fotka má mít datum pořízení, má „" + ExifDate(jpg) + "“");
            foreach (var way in SaveWays())
                way.run(jpg, (saved, asked) =>
                {
                    Need(saved != null && ExifDate(saved) == "2023:04:17 08:30:00", $"{way.name}: z fotky zmizelo datum pořízení ({saved})");
                    using (var b = ImageIO.Load(saved, out _)) Need(b.Width == 200 && b.Height == 150, "uložená fotka jde otevřít");
                });
            Settings.Set("save.info", false);
            try { Need(ExifDate(OpenDrawSave(jpg, DialogResult.Cancel).saved) == "", "vypnutá volba: jen obraz"); } finally { Settings.Set("save.info", true); }
        }

        public static void TestDataPhotoInfoInEveryFormat()
        {
            foreach (bool big in new[] { false, true })
            {
                var photo = FullPhoto(big);
                var info = PhotoInfo.Read(photo);
                Need(info.Any && info.HasPlace && info.Taken == "2024:11:24 06:05:04",
                    (big ? "Motorola" : "Intel") + ": údaje ze zkušební fotky, datum „" + info.Taken + "“");
                using (var b = Noise(120, 80, 5))
                    foreach (var ext in new[] { ".jpg", ".png", ".tif" })
                    {
                        string f = Path.Combine(Tmp, "udaje" + ext);
                        ImageIO.Save(b, f, 90, null, info);
                        var data = File.ReadAllBytes(f); var back = PhotoInfo.Read(data);
                        Need(back.HasPlace && back.Taken == info.Taken, ext + ": datum a místo po uložení");
                        Need(!Contains(data, "NAHLED-PRED-UPRAVOU") && !Contains(data, "TAJNA-POZNAMKA-VYROBCE"),
                            ext + ": náhled a poznámky výrobce se nesmí přenést (ukazují obraz před úpravou)");
                        Need(Contains(data, "Canon"), ext + ": výrobce fotoaparátu");
                        using (var c = ImageIO.Load(f, out _)) Need(c.Size == b.Size && (ext == ".jpg" || Raster.CountDiff(b, c) == 0),
                            ext + ": obraz je po vložení údajů v pořádku a neotočený");
                        ImageIO.Save(b, f, 90, null, back);
                        Need(PhotoInfo.Read(File.ReadAllBytes(f)).Taken == info.Taken, ext + ": i po druhém uložení");
                    }
            }
            using (var b = Noise(20, 20, 6)) Need(ImageIO.Encode(b, ".gif",
                90).SequenceEqual(PhotoInfo.Read(FullPhoto(false)).Embed(ImageIO.Encode(b, ".gif", 90), 20, 20)),
                "GIF a BMP údaje nenesou a zůstanou beze změny");
        }

        /// <summary>Fotka z mobilu má barevný profil (Display P3). Windows při otevření přepočítají barvy do sRGB, takže profil do uloženého
        /// souboru nepatří (barvy by se přepočítaly podruhé); Mono profil přeskočí.</summary>
        public static void TestDataColorProfile()
        {
            string f = Path.Combine(Tmp, "profil.jpg");
            byte[] jpg; using (var b = Raster.New(64, 48, Color.FromArgb(200, 60, 60))) jpg = ImageIO.Encode(b, ".jpg", 100);
            var icc = DisplayP3(); int len = icc.Length + 16;
            File.WriteAllBytes(f, jpg.Take(2).Concat(new byte[] { 0xFF, 0xE2, (byte)(len >> 8),
                (byte)len }).Concat(System.Text.Encoding.ASCII.GetBytes("ICC_PROFILE\0")).Concat(new byte[] { 1,
                1 }).Concat(icc).Concat(jpg.Skip(2)).ToArray());
            using (var b = ImageIO.Load(f, out _))
            {
                var c = b.GetPixel(30, 20);
                Console.WriteLine($"     profil Display P3: 200,60,60 → {c.R},{c.G},{c.B} (přepočet do sRGB má dát asi 218,42,52)");
                Need(Math.Abs(c.R - 200) + Math.Abs(c.G - 60) + Math.Abs(c.B - 60) < 12 || Math.Abs(c.R - 218) + Math.Abs(c.G - 42) + Math.Abs(c.B - 52) < 24,
                    "barvy po otevření: " + c);
                bool converted = Math.Abs(c.R - 218) < 9 && Math.Abs(c.G - 42) < 9;
                ImageIO.Save(b, f, 95, null, PhotoInfo.Read(File.ReadAllBytes(f)));
                Need(!converted || !Contains(File.ReadAllBytes(f), "ICC_PROFILE"), "přepočítané barvy nesmí dostat starý profil");
            }
        }

        /// <summary>Barevný profil Display P3 (ICC 2.1, matice a gama 2,2).</summary>
        static byte[] DisplayP3()
        {
            var o = new List<byte>();
            byte[] Be(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
            byte[] Fix(double v) => Be((uint)(int)Math.Round(v * 65536));
            byte[] A(string s) => System.Text.Encoding.ASCII.GetBytes(s);
            byte[] Xyz(double x, double y, double z) => A("XYZ ").Concat(new byte[4]).Concat(Fix(x)).Concat(Fix(y)).Concat(Fix(z)).ToArray();
            var curve = A("curv").Concat(new byte[4]).Concat(Be(1)).Concat(new byte[] { 0x02, 0x33, 0, 0 }).ToArray();
            var desc = A("desc").Concat(new byte[4]).Concat(Be(11)).Concat(A("Display P3\0")).Concat(new byte[4 + 4 + 2 + 1 + 67 + 2]).ToArray();
            var tags = new List<(string, byte[])>
            {
                ("desc", desc), ("cprt", A("text").Concat(new byte[4]).Concat(A("CC0\0")).ToArray()), ("wtpt", Xyz(0.9505, 1, 1.0891)),
                ("rXYZ", Xyz(0.51512, 0.24120, -0.00105)), ("gXYZ", Xyz(0.29198, 0.69225, 0.04189)), ("bXYZ", Xyz(0.15710, 0.06657, 0.78407)),
                ("rTRC", curve), ("gTRC", curve), ("bTRC", curve),
            };
            int data = 128 + 4 + 12 * tags.Count, at = data; var table = new List<byte>(Be((uint)tags.Count)); var body = new List<byte>();
            foreach (var (id, v) in tags)
            {
                table.AddRange(A(id)); table.AddRange(Be((uint)at)); table.AddRange(Be((uint)v.Length));
                body.AddRange(v); while (body.Count % 4 != 0) body.Add(0); at = data + body.Count;
            }
            o.AddRange(Be((uint)at)); o.AddRange(new byte[4]); o.AddRange(Be(0x02100000)); o.AddRange(A("mntrRGB XYZ "));
            o.AddRange(new byte[] { 7, 0xE6, 0, 1, 0, 1, 0, 0, 0, 0, 0, 0 });
            o.AddRange(A("acspMSFT")); o.AddRange(new byte[4 + 4 + 4 + 8 + 4]); o.AddRange(Fix(0.9642)); o.AddRange(Fix(1)); o.AddRange(Fix(0.8249));
            o.AddRange(new byte[128 - o.Count]);
            return o.Concat(table).Concat(body).ToArray();
        }

        public static void TestDataPhotoInfoDamaged()
        {
            var good = FullPhoto(true); var r = new Random(4);
            using (var b = Noise(30, 20, 9))
                for (int n = 0; n < 600; n++)
                {
                    var d = (byte[])good.Clone();
                    for (int k = 0; k < 1 + n % 12; k++) d[2 + r.Next(Math.Min(d.Length, 700) - 2)] = (byte)r.Next(256);
                    if (n % 5 == 0) Array.Resize(ref d, r.Next(4, d.Length));
                    var info = PhotoInfo.Read(d);                                       // poškozené údaje nesmí nic shodit ani zkazit uložený obraz
                    foreach (var ext in new[] { ".png", ".jpg" })
                        using (var ms = new MemoryStream(info.Embed(ImageIO.Encode(b, ext, 90), 30,
                            20))) using (var img = Image.FromStream(ms)) Need(img.Width == 30, "obraz s poškozenými údaji");
                }
        }

        // ---- zkušební soubory po bajtech (GDI+ v Mono je zapsat neumí) ----

        /// <summary>Třístránkový TIFF 120×160 (G4), jako sken smlouvy ze skeneru.</summary>
        static readonly byte[] ThreePageTiff = Convert.FromBase64String(
            "SUkqAGoAAAAmoHgUf//yE2k/H///ITaT8f//8hNpPx///yE2k/H///ITaT8f//8hNpPx///yE2k/H///ITaT8f//8hNpPx///yE2k/H///ITaT8f//IHhlf+Qm0n5A8Mr////8f//gAgAgwAAAEDAA" +
            "EAAAB4AAAAAQEDAAEAAACgAAAAAgEDAAEAAAABAAAAAwEDAAEAAAAEAAAABgEDAAEAAAABAAAAEQEEAAEAAAAIAAAAFgEDAAEAAACgAAAAFwEEAAEAAABiAAAAGgEFAAEAAAAAAQAAGwEFAAEAAAAI" +
            "AQAAHAEDAAEAAAABAAAAKAEDAAEAAAACAAAAfAEAAMgAAAABAAAAyAAAAAEAAABJSSoAbAAAACageBR///ITYj8f//8hNiPx///yE2I/H///ITYj8f//8hNiPx///yE2I/H///ITYj8f//8hNiPx//" +
            "/yE2I/H///ITYj8f//8hNiPx//8geGUR+QmzH5A8Moj////H//4AIAIAAMAAABAwABAAAAeAAAAAEBAwABAAAAoAAAAAIBAwABAAAAAQAAAAMBAwABAAAABAAAAAYBAwABAAAAAQAAABEBBAABAAAA" +
            "GAEAABYBAwABAAAAoAAAABcBBAABAAAAYwAAABoBBQABAAAAEgIAABsBBQABAAAAGgIAABwBAwABAAAAAQAAACgBAwABAAAAAgAAAJgCAADIAAAAAQAAAMgAAAABAAAAAAAAAAAAAAAAAAAAAABJSS" +
            "oAaAAAACageBR///ITYf4///5CbD/H///ITYf4///5CbD/H///ITYf4///5CbD/H///ITYf4///5CbD/H///ITYf4///5CbD/H///ITYf4//+QPDKr/ITYf/j////4///ABABAAAwAAAEDAAEAAAB4" +
            "AAAAAQEDAAEAAACgAAAAAgEDAAEAAAABAAAAAwEDAAEAAAAEAAAABgEDAAEAAAABAAAAEQEEAAEAAAA4AgAAFgEDAAEAAACgAAAAFwEEAAEAAABfAAAAGgEFAAEAAAAuAwAAGwEFAAEAAAA2AwAAHA" +
            "EDAAEAAAABAAAAKAEDAAEAAAACAAAAAAAAAMgAAAABAAAAyAAAAAEAAAAAAA==");

        /// <summary>Animovaný GIF 64×64, tři snímky.</summary>
        static readonly byte[] AnimatedGif = Convert.FromBase64String(
            "R0lGODlhQABAAIEAAP///9weHgAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQAFAAAACwAAAAAQABAAAAIkwABCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLFixgzatzIsaPHjyBDihxJsqTJkyhTql" +
            "zJsqXLlzBjymwYoKbNmzZn4txZUydPnD5/5pQp9GbQokeFJv25lGfTnU+BEi3acyrVqEatItWqlCtTr07BQhUrNSbVqjPTql3Ltq3bt3Djyp1Lt67du3jz6t3Lt6/fvw0DAgAh+QQBFAACACwIABQA" +
            "HQAVAIH///8eHtwAAAAAAAAIYgABCBxIcKCAgwESKlyosKBDgQcFMJyY8KHDiBQnWiyIMePCjQQ7eqwIEiLCkSRLihxZ0qRElAFaAljpUSbNjDZPosz5cmfLmxR5woz5UyfLoj2PqjRaE+lQoTCh+l" +
            "ya1GNAACH5BAEUAAIALBgAFAAdABUAgf///9weHgAAAAAAAAhiAAEIHEhwoICDARIqXKiwoEOBBwUwnJjwocOIFCdaLIgx48KNBDt6rAgSIsKRJEuKHFnSpESUAVoCWOlRJs2MNk+izPlyZ8ubFHnC" +
            "jPlTJ8uiPY+qNFoT6VChMKH6XJrUY0AAOw==");

        /// <summary>Vloží do JPEG segment EXIF s datem pořízení (DateTimeOriginal).</summary>
        static byte[] WithExifDate(byte[] jpg, string date)
        {
            var t = new List<byte>();
            void U16(int v) { t.Add((byte)v); t.Add((byte)(v >> 8)); }
            void U32(int v) { U16(v & 0xFFFF); U16(v >> 16); }
            t.AddRange(new byte[] { 0x49, 0x49, 0x2A, 0 }); U32(8);
            U16(1); U16(0x8769); U16(4); U32(1); U32(26); U32(0);                 // IFD0: odkaz na EXIF
            U16(1); U16(0x9003); U16(2); U32(20); U32(44); U32(0);                // EXIF: DateTimeOriginal
            t.AddRange(System.Text.Encoding.ASCII.GetBytes(date + "\0"));
            var seg = new List<byte> { 0xFF, 0xE1, (byte)((t.Count + 8) >> 8), (byte)((t.Count + 8) & 0xFF) };
            seg.AddRange(System.Text.Encoding.ASCII.GetBytes("Exif\0\0")); seg.AddRange(t);
            return jpg.Take(2).Concat(seg).Concat(jpg.Skip(2)).ToArray();
        }

        static string SaveNoise(string name, int seed)
        {
            string p = Path.Combine(Tmp, name);
            using (var b = Noise(90, 70, seed)) File.WriteAllBytes(p, ImageIO.Encode(b, Path.GetExtension(name), 90));
            return p;
        }

        static bool Contains(byte[] d, string s)
        {
            var w = System.Text.Encoding.ASCII.GetBytes(s);
            for (int i = 0; i + w.Length <= d.Length; i++) { int k = 0; while (k < w.Length && d[i + k] == w[k]) k++; if (k == w.Length) return true; }
            return false;
        }

        /// <summary>16bitový PNG (šedý přechod) po bajtech: GDI+ ho zapsat neumí.</summary>
        static byte[] DeepPng(int w, int h)
        {
            var raw = new MemoryStream();
            for (int y = 0; y < h; y++)
            {
                raw.WriteByte(0);
                for (int x = 0; x < w; x++) for (int c = 0; c < 3; c++)
                {
                    int v = (x * 65535 / w + y * 37) & 0xFFFF; raw.WriteByte((byte)(v >> 8)); raw.WriteByte((byte)v);
                }
            }
            var z = new MemoryStream(); z.WriteByte(0x78); z.WriteByte(0x01);
            using (var df = new System.IO.Compression.DeflateStream(z, System.IO.Compression.CompressionMode.Compress, true)) raw.WriteTo(df);
            uint a = 1, b = 0; foreach (byte v in raw.ToArray()) { a = (a + v) % 65521; b = (b + a) % 65521; }
            void Be(Stream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
            Be(z, b << 16 | a);
            var o = new MemoryStream(); o.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 13, 10, 26, 10 }, 0, 8);
            void Chunk(string t, byte[] d)
            {
                var body = System.Text.Encoding.ASCII.GetBytes(t).Concat(d).ToArray(); uint c = 0xFFFFFFFF;
                foreach (byte v in body) { c ^= v; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; }
                Be(o, (uint)d.Length); o.Write(body, 0, body.Length); Be(o, ~c);
            }
            Chunk("IHDR", new byte[] { 0, 0, (byte)(w >> 8), (byte)w, 0, 0, (byte)(h >> 8), (byte)h, 16, 2, 0, 0, 0 });
            Chunk("IDAT", z.ToArray()); Chunk("IEND", new byte[0]);
            return o.ToArray();
        }

        /// <summary>JPEG s úplnými údaji fotoaparátu: výrobce, datum, otočení, místo, poznámky výrobce a náhled v druhém bloku (jako z mobilu).</summary>
        static byte[] FullPhoto(bool big)
        {
            var t = new List<byte>();
            void U16(int v) { if (big) { t.Add((byte)(v >> 8)); t.Add((byte)v); } else { t.Add((byte)v); t.Add((byte)(v >> 8)); } }
            void U32(int v) { if (big) { U16(v >> 16 & 0xFFFF); U16(v & 0xFFFF); } else { U16(v & 0xFFFF); U16(v >> 16 & 0xFFFF); } }
            void Entry(int id, int type, int count, int value)
            {
                U16(id); U16(type); U32(count); if (type == 3 && count == 1) { U16(value); U16(0); } else U32(value);
            }
            byte[] A(string s) => System.Text.Encoding.ASCII.GetBytes(s + "\0");
            byte[] make = A("Canon 5D"), date = A("2024:11:24 06:05:04"), note = A("TAJNA-POZNAMKA-VYROBCE"), thumb = A("NAHLED-PRED-UPRAVOU");
            int zero = 8, exif = zero + 2 + 12 * 4 + 4, gps = exif + 2 + 12 * 3 + 4, one = gps + 2 + 12 * 2 + 4, data = one + 2 + 12 * 2 + 4;
            int pMake = data, pDate = pMake + make.Length + (make.Length & 1), pNote = pDate + date.Length, pLat = pNote + note.Length + (note.Length & 1),
                pThumb = pLat + 24;
            t.AddRange(big ? new byte[] { 0x4D, 0x4D, 0, 42 } : new byte[] { 0x49, 0x49, 42, 0 }); U32(zero);
            U16(4); Entry(0x010F, 2, make.Length, pMake); Entry(0x0112, 3, 1, 1); Entry(0x8769, 4, 1, exif); Entry(0x8825, 4, 1, gps); U32(one);
            U16(3); Entry(0x9003, 2, date.Length, pDate); Entry(0x927C, 7, note.Length, pNote); Entry(0xA002, 3, 1, 4000); U32(0);
            U16(2); U16(1); U16(2); U32(2); t.AddRange(new byte[] { (byte)'N', 0, 0, 0 }); Entry(2, 5, 3, pLat); U32(0);
            U16(2); Entry(0x0201, 4, 1, pThumb); Entry(0x0202, 4, 1, thumb.Length); U32(0);
            void Put(byte[] v) { t.AddRange(v); if ((v.Length & 1) != 0) t.Add(0); }
            Put(make); Put(date); Put(note); foreach (int v in new[] { 50, 1, 4, 1, 30, 1 }) U32(v); Put(thumb);
            byte[] jpg; using (var b = Noise(120, 80, 5)) jpg = ImageIO.Encode(b, ".jpg", 90);
            int len = t.Count + 8;
            return jpg.Take(2).Concat(new byte[] { 0xFF, 0xE1, (byte)(len >> 8),
                (byte)len }).Concat(System.Text.Encoding.ASCII.GetBytes("Exif\0\0")).Concat(t).Concat(jpg.Skip(2)).ToArray();
        }

        static string ExifDate(string path)
        {
            var data = File.ReadAllBytes(path);
            var want = System.Text.Encoding.ASCII.GetBytes("Exif\0\0");
            for (int i = 0; i + want.Length < data.Length && i < 70000; i++)
                if (data.Skip(i).Take(want.Length).SequenceEqual(want))
                {
                    string s = System.Text.Encoding.ASCII.GetString(data, i, Math.Min(2000, data.Length - i));
                    var m = System.Text.RegularExpressions.Regex.Match(s, @"\d{4}:\d\d:\d\d \d\d:\d\d:\d\d");
                    return m.Success ? m.Value : "";
                }
            return "";
        }
    }
}
