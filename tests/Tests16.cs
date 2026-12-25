// Testy výstupů: tisk 1.3 (velikost a místo na stránce, rozdělení dlouhého obrázku v mezeře mezi řádky), jména výstupů,
// obnova po pádu, klávesy a nastavení.
using System;
using System.Collections.Generic;
using System.Drawing;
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
        public static void TestPrintFitsPage()
        {
            var room = new RectangleF(50, 50, 650, 900);
            using (var full = new Bitmap(1920, 1080)) using (var small = new Bitmap(300, 200))
            {
                var big = PrintLayout.Pages(full, 96, room);
                Need(big.Count == 1 && Math.Abs(big[0].Place.Width - 650) < 0.5f && Math.Abs(big[0].Place.Height - 365.6f) < 0.5f && big[0].Place.Y == 50,
                    "velký snímek se zmenší na šířku stránky: " + big[0].Place);
                var one = PrintLayout.Pages(small, 96, room);
                Need(one.Count == 1 && Math.Abs(one[0].Place.Width - 312.5f) < 0.5f && Math.Abs(one[0].Place.X - (50 + (650 - 312.5f) / 2)) < 0.5f,
                    "malý obrázek ve skutečné velikosti, uprostřed: " + one[0].Place);
            }
        }

        public static void TestPrintSplitsLongPage()
        {
            var room = new RectangleF(50, 50, 727, 1069);      // A4 na výšku
            // dlouhá stránka s řádky textu: 14 px písmo, 8 px mezera
            using (var page = Raster.New(1000, 6000, Color.White))
            {
                var rnd = new Random(3);
                using (var g = Graphics.FromImage(page))
                    for (int y = 0; y + 14 < 6000; y += 22) for (int x = 20; x < 960; x += 9) if (rnd.Next(6) > 0) g.FillRectangle(Brushes.Black, x,
                        y + rnd.Next(3), 5, 11);
                var l = PrintLayout.Pages(page, 96, room); int at = 0;
                foreach (var p in l)
                {
                    Need(p.Part.X == 0 && p.Part.Width == 1000 && p.Part.Y == at && p.Part.Height > 0, $"stránky na sebe navazují: {p.Part}, má začít na {at}");
                    at = p.Part.Bottom;
                    Need(p.Place.Height <= room.Height + 0.01f && Math.Abs(p.Place.Width - l[0].Place.Width) < 0.01f &&
                        Math.Abs(p.Place.Height / p.Part.Height - p.Place.Width / 1000) < 0.0001f, "stejné měřítko a na výšku se vejde: " + p.Place);
                    if (at < 6000)
                    {
                        var row = Raster.Read(page, new Rectangle(0, at - 1, 1000, 1), out _);
                        Need(row.All(c => c == row[0]), $"řez na řádku {at} vede skrz text");
                    }
                }
                Need(at == 6000 && l.Count == 5, $"celá stránka, {l.Count} stran");
            }
            using (var noise = Noise(400, 5000, 7))
            {
                var l = PrintLayout.Pages(noise, 96, room);
                Need(l.Sum(p => p.Part.Height) == 5000 && l.Count >= 4, "bez klidného místa se řízne natvrdo: " + l.Count);
            }
            using (var thin = Raster.New(1, 30000, Color.Red)) Need(PrintLayout.Pages(thin, 96, room).Sum(p => p.Part.Height) == 30000,
                "nejužší a nejvyšší obrázek");
            using (var a4 = Raster.New(1000, 1700, Color.White)) Need(PrintLayout.Pages(a4, 96, room).Count == 1, "o kousek delší než stránka se jen zmenší");
        }

        public static void TestRecoveryFindsOrphans()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pb-obnova-" + Guid.NewGuid().ToString("N"));
            Recovery.Init(dir);
            using (var b = Raster.New(20, 10, Color.Red)) Need(Recovery.Write(b, @"C:\x\a.png", "a.png"), "zápis zálohy");
            Need(Recovery.Orphans().Count == 0, "vlastní záloha není sirotek");
            File.Copy(Path.Combine(dir, Recovery.Id + ".png"), Path.Combine(dir, "20000101-000000-7.png"));
            File.WriteAllText(Path.Combine(dir, "20000101-000000-7.txt"), "original=C:\\data\\b.png\ntitle=b.png\n");
            var o = Recovery.Orphans();
            Need(o.Count == 1 && o[0].Original == @"C:\data\b.png" && o[0].Title == "b.png", "sirotek nalezen s cestou: " + string.Join(";", o.Select(x => x.Original)));
            Recovery.Remove(o[0]);
            Recovery.Shutdown();
            Need(!Directory.Exists(dir), "čistý konec smaže zálohu i prázdnou složku");
        }

        public static void TestOutputNames()
        {
            var t = new DateTime(2026, 12, 9, 19, 6, 12);
            Need(Output.Name(Output.DefaultName, t) == "PaintBoyPic-20261209-190612", "výchozí jméno: " + Output.Name(Output.DefaultName, t));
            Need(Output.Name("Snímek obrazovky {yyyy-MM-dd}", t) == "Snimek-obrazovky-2026-12-09",
                "bez diakritiky a mezer: " + Output.Name("Snímek obrazovky {yyyy-MM-dd}", t));
            Need(Output.Name("  ", t).StartsWith("PaintBoyPic-2026"), "prázdná šablona = výchozí");
            Need(Output.Clean("Žluťoučký kůň: \"úpěl\" / ďábelské ódy?") == "Zlutoucky-kun-upel-dabelske-ody",
                "čištění: " + Output.Clean("Žluťoučký kůň: \"úpěl\" / ďábelské ódy?"));
            Need(Output.Clean("///") == "PaintBoyPic", "nic nezbude = výchozí");
            string dir = Path.Combine(Tmp, "vystup");
            Directory.CreateDirectory(dir);
            var p1 = Output.NextPath(dir, "a", ".png"); File.WriteAllText(p1, "x");
            var p2 = Output.NextPath(dir, "a", ".png"); File.WriteAllText(p2, "x");
            Need(Path.GetFileName(p1) == "a.png" && Path.GetFileName(p2) == "a-2.png" && Path.GetFileName(Output.NextPath(dir, "a", ".png")) == "a-3.png",
                "volné jméno a, a-2, a-3");
            Need(Output.Downloads().Length > 3 && Output.Dir.EndsWith(Output.FolderName), "složka výstupů ve Stažených souborech: " + Output.Dir);
            Settings.Set("out.dir", dir);
            Need(Output.Dir == dir, "vlastní složka výstupů");
            Settings.Set("out.dir", "");
        }

        public static void TestKeyMap()
        {
            foreach (var k in new[] { Keys.Control | Keys.Shift | Keys.A, Keys.Alt | Keys.D3, Keys.OemOpenBrackets, Keys.Control | Keys.Return, Keys.F2,
                Keys.Shift | Keys.B, Keys.Tab })
                Need(KeyMap.Parse(KeyMap.Format(k)) == k, "zápis a čtení klávesy " + KeyMap.Format(k));
            Need(KeyMap.Parse("Ctrl+Nesmysl") == Keys.None && KeyMap.Parse("") == Keys.None && KeyMap.Parse("Ctrl+") == Keys.None,
                "neplatný zápis = žádná klávesa");
            Need(KeyMap.Reserved(Keys.Control | Keys.Alt | Keys.E) != null, "Ctrl+Alt je AltGr");
            Need(KeyMap.Reserved(Keys.Escape) != null && KeyMap.Reserved(Keys.Space) != null && KeyMap.Reserved(Keys.Alt | Keys.S) != null &&
                KeyMap.Reserved(Keys.ControlKey) != null, "vyhrazené klávesy");
            Need(KeyMap.Reserved(Keys.Control | Keys.Enter) == null && KeyMap.Reserved(Keys.Alt | Keys.D1) == null && KeyMap.Reserved(Keys.D) == null,
                "běžné klávesy jdou");
            Cmd C(string id, params Keys[] d) { var c = new Cmd { Id = id, Text = id, Default = d }; c.Bound.AddRange(d); return c; }
            var cmds = new Dictionary<string, Cmd> { ["a"] = C("a", Keys.Control | Keys.A), ["b"] = C("b", Keys.B, Keys.Shift | Keys.B), ["c"] = C("c") };
            var had = KeyMap.Assign(cmds.Values, cmds["c"], Keys.B, -1);
            Need(had == cmds["b"] && cmds["c"].Bound.SequenceEqual(new[] { Keys.B }) && cmds["b"].Bound.SequenceEqual(new[] { Keys.Shift | Keys.B }),
                "přiřazení vezme klávesu jinému příkazu");
            string saved = KeyMap.Save(cmds.Values);
            Need(saved.Contains("c=B") && saved.Contains("b=Shift+B") && !saved.Contains("a="), "uloží jen změněné: " + saved);
            KeyMap.ResetAll(cmds.Values);
            Need(cmds["b"].Bound.Count == 2 && cmds["c"].Bound.Count == 0, "výchozí vše");
            KeyMap.Load(cmds, saved);
            Need(cmds["c"].Bound.SequenceEqual(new[] { Keys.B }) && !cmds["b"].Bound.Contains(Keys.B) && KeyMap.Find(cmds.Values, Keys.B) == cmds["c"],
                "načtení vlastních kláves a vyřešení střetu");
            KeyMap.Load(cmds, "a=Ctrl+Alt+Q|F5;neznamy=F6;b=");
            Need(cmds["a"].Bound.SequenceEqual(new[] { Keys.F5 }) && cmds["b"].Bound.Count == 0, "vyhrazené a neznámé se přeskočí, prázdné = bez klávesy");
            KeyMap.Reset(cmds.Values, cmds["b"]);
            Need(cmds["b"].Bound.Count == 2 && cmds["c"].Bound.Count == 0, "výchozí jednoho příkazu si vezme klávesu zpět");
            Need(Cmd.KeyName(Keys.Control | Keys.Shift | Keys.D0) == "Ctrl+Shift+0" && Cmd.KeyName(Keys.Alt | Keys.D1) == "Alt+1" &&
                Cmd.KeyName(Keys.Control | Keys.Return) == "Ctrl+Enter", "jména kláves");
        }

        public static void TestSettingsSchema()
        {
            Need(Settings.Schema.Select(d => d.Key).Distinct().Count() == Settings.Schema.Length, "duplicitní klíč v schématu");
            Settings.Set("width.pen", 9999);
            Need(Settings.Int("width.pen") == 64, "mez tloušťky");
            Settings.Set("width.pen", 3);
            Need(Settings.Palette().Count == Settings.PaletteSize, "paleta 32 barev");
            foreach (var d in Settings.Schema)
                if (d.Min != double.MinValue && double.TryParse(d.Default, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double v))
                    Need(v >= d.Min && v <= d.Max, $"výchozí {d.Key} = {d.Default} leží mimo meze {d.Min}–{d.Max}");
            Settings.AddRecent(@"C:\a.png"); Settings.AddRecent(@"C:\b.png"); Settings.AddRecent(@"C:\A.PNG");
            Need(Settings.Recent().Count == 2 && Settings.Recent()[0] == @"C:\A.PNG", "seznam posledních bez duplicit");
            Settings.Save(); Settings.Load(Settings.FilePath);
            Need(Settings.Recent().Count == 2, "uložení a načtení nastavení");
        }
    }
}
