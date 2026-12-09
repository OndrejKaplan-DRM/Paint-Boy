// Nastavení: jediné schéma všech hodnot (výchozí, meze) a přenosný soubor PaintBoy.ini vedle exe.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace PaintBoy.App
{
    static class Settings
    {
        public sealed class Def
        {
            public string Key; public string Default; public double Min = double.MinValue, Max = double.MaxValue; public string Note;
        }

        static Def D(string key, object def, string note, double min = double.MinValue, double max = double.MaxValue) =>
            new Def { Key = key, Default = Convert.ToString(def, CultureInfo.InvariantCulture), Min = min, Max = max, Note = note };

        /// <summary>Jediné místo, kde vzniká nastavitelná hodnota.</summary>
        public static readonly Def[] Schema =
        {
            D("window.bounds", "", "poloha a velikost okna x,y,š,v"),
            D("window.max", true, "okno přes celou obrazovku"),
            D("ui.history", true, "panel historie vpravo"),
            D("tool", "arrow", "naposledy zvolený nástroj"),
            D("folder.open", "", "poslední složka otevírání"),
            D("folder.save", "", "poslední složka ukládání"),
            D("recent", "", "naposledy otevřené soubory, oddělené |"),
            D("color.1", "#E0201B", "barva 1 (levé tlačítko)"),
            D("color.2", "#FFFFFF", "barva 2 (pravé tlačítko, pozadí)"),
            D("palette", "#000000,#7F7F7F,#C3C3C3,#FFFFFF,#E0201B,#880015,#FF7F27,#FFC90E,#22B14C,#0B6623,#00A2E8,#3F48CC,#1A237E,#A349A4,#FF4FA3,#8B5A2B", "pracovní paleta 16 barev"),
            D("colors.custom", "", "vlastní barvy dialogu Barvy"),
            D("width.pencil", 1, "tloušťka tužky", 1, 8),
            D("width.pen", 3, "tloušťka pera", 1, 64),
            D("width.marker", 8, "tloušťka fixy", 2, 96),
            D("width.highlighter", 18, "tloušťka zvýrazňovače", 4, 96),
            D("width.eraser", 16, "tloušťka gumy", 2, 200),
            D("width.shape", 3, "tloušťka obrysu tvarů", 1, 64),
            D("width.arrow", 4, "tloušťka šipky", 1, 64),
            D("width.line", 3, "tloušťka čáry", 1, 64),
            D("width.bubble", 2, "tloušťka obrysu bubliny", 1, 16),
            D("shape.fill", 0, "0 obrys, 1 výplň, 2 obrys s výplní", 0, 2),
            D("shape.round", false, "zaoblené rohy obdélníku"),
            D("shape.shadow", false, "stín pod šipkami, tvary a bublinami"),
            D("arrow.head", 0, "0 plná, 1 otevřená, 2 oboustranná, 3 bloková", 0, 3),
            D("line.dash", 0, "0 plná, 1 čárkovaná, 2 tečkovaná", 0, 2),
            D("text.font", "Segoe UI", "písmo textu a bublin"),
            D("text.size", 14, "velikost písma v bodech (při 96 DPI)", 6, 200),
            D("text.bold", false, "tučné"),
            D("text.italic", false, "kurzíva"),
            D("text.back", 0, "0 bez podkladu, 1 podklad barvou 2, 2 obrys barvou 2", 0, 2),
            D("bubble.kind", 0, "0 zaoblená, 1 ovál, 2 obdélník, 3 myšlenka", 0, 3),
            D("bubble.wrap", 320, "zalomení textu bubliny v px (0 = nezalamovat)", 0, 4000),
            D("number.next", 1, "příští číslo kroku", 0, 9999),
            D("number.size", 28, "průměr čísla kroku v px", 12, 200),
            D("number.shape", 0, "0 kruh, 1 čtverec", 0, 1),
            D("stamp.kind", 0, "značka: 0 fajfka, 1 křížek, 2 pozor, 3 otazník, 4 info, 5 hvězda", 0, 5),
            D("stamp.size", 36, "velikost značky v px", 12, 400),
            D("redact.mode", 0, "zakrytí: 0 černě, 1 okolní barvou, 2 pixelace, 3 rozmazání", 0, 3),
            D("redact.strength", 12, "velikost bloku pixelace / poloměr rozmazání", 2, 64),
            D("fill.tolerance", 10, "tolerance výplně v %", 0, 100),
            D("select.transparent", false, "výběr: barva 2 je průhledná"),
            D("highlighter.color", "#FFE600", "barva zvýrazňovače"),
            D("jpeg.quality", 90, "kvalita JPG", 10, 100),
            D("history.mb", 768, "paměť pro kroky historie v MB", 64, 8192),
            D("capture.hide", true, "při snímku obrazovky skrýt okno"),
            D("capture.delay", 0, "zpoždění snímku v sekundách", 0, 30),
            D("new.width", 1024, "šířka nového obrázku", 1, 30000),
            D("new.height", 768, "výška nového obrázku", 1, 30000),
            D("save.format", "png", "výchozí formát ukládání"),
        };

        static readonly Dictionary<string, Def> defs = Schema.ToDictionary(d => d.Key, StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, string> vals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static string FilePath { get; private set; }
        public static bool Portable { get; private set; }

        /// <summary>Načte nastavení. Přenosně vedle exe, když jde zapisovat; jinak %APPDATA%\PaintBoy.</summary>
        public static void Load(string path = null)
        {
            if (path == null)
            {
                string local = Path.Combine(Program.ExeDir, "PaintBoy.ini");
                if (CanWrite(Program.ExeDir)) { path = local; Portable = true; }
                else path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PaintBoy", "PaintBoy.ini");
            }
            FilePath = path;
            vals.Clear();
            try
            {
                if (File.Exists(path))
                    foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                    {
                        int i = line.IndexOf('=');
                        if (i <= 0 || line.StartsWith("#")) continue;
                        string k = line.Substring(0, i).Trim();
                        if (defs.ContainsKey(k)) vals[k] = line.Substring(i + 1).Trim();
                    }
            }
            catch { vals.Clear(); }
        }

        static bool CanWrite(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, ".paintboy-zapis");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                var sb = new StringBuilder("# Paint-Boy – nastavení (smazáním souboru se vrátí výchozí)\r\n");
                foreach (var d in Schema)
                    if (vals.TryGetValue(d.Key, out var v) && v != d.Default) sb.Append(d.Key).Append('=').Append(v).Append("\r\n");
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch { /* nastavení nesmí shodit program */ }
        }

        public static string Str(string key)
        {
            var d = defs[key];
            return vals.TryGetValue(key, out var v) ? v : d.Default;
        }

        public static int Int(string key)
        {
            var d = defs[key];
            if (!double.TryParse(Str(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var x))
                x = double.Parse(d.Default, CultureInfo.InvariantCulture);
            x = Math.Max(d.Min, Math.Min(d.Max, x));
            return (int)Math.Round(x);
        }

        public static bool Bool(string key) => string.Equals(Str(key), "true", StringComparison.OrdinalIgnoreCase) || Str(key) == "1";

        public static Color Col(string key) => ParseColor(Str(key), ParseColor(defs[key].Default, Color.Black));

        public static void Set(string key, object value)
        {
            if (!defs.ContainsKey(key)) throw new ArgumentException("Neznámé nastavení: " + key);
            string s = value is Color c ? ToHex(c) : value is bool b ? (b ? "true" : "false") : Convert.ToString(value, CultureInfo.InvariantCulture);
            vals[key] = s ?? "";
        }

        public static void Reset() => vals.Clear();

        public static Color ParseColor(string s, Color fallback)
        {
            s = (s ?? "").Trim().TrimStart('#');
            if (s.Length == 6 && int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
                return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
            if (s.Length == 8 && uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint argb))
                return Color.FromArgb((int)argb);
            return fallback;
        }

        public static string ToHex(Color c) => c.A == 255 ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";

        public static List<Color> Palette()
        {
            var list = Str("palette").Split(',').Select(x => ParseColor(x, Color.Empty)).Where(c => !c.IsEmpty).ToList();
            var def = defs["palette"].Default.Split(',').Select(x => ParseColor(x, Color.Black)).ToList();
            while (list.Count < 16) list.Add(def[list.Count]);
            return list.Take(16).ToList();
        }

        public static void SetPalette(IEnumerable<Color> colors) => Set("palette", string.Join(",", colors.Select(ToHex)));

        public static List<string> Recent() =>
            Str("recent").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).Take(10).ToList();

        public static void AddRecent(string path)
        {
            var list = Recent();
            list.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
            list.Insert(0, path);
            Set("recent", string.Join("|", list.Take(10)));
        }

        public static void ClearRecent() => Set("recent", "");
    }
}
