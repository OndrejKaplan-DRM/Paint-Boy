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
            new Def { Key = key, Default = Written(def), Min = min, Max = max, Note = note };

        /// <summary>Hodnota tak, jak se píše do souboru nastavení. Ano a ne vždy malými písmeny: podle výchozí hodnoty se pozná i druh nastavení.</summary>
        static string Written(object value) =>
            value is Color c ? ToHex(c) : value is bool b ? (b ? "true" : "false") : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

        /// <summary>Jediné místo, kde vzniká nastavitelná hodnota.</summary>
        public static readonly Def[] Schema =
        {
            D("window.bounds", "", "poloha a velikost okna x,y,š,v"),
            D("window.max", true, "okno přes celou obrazovku"),
            D("ui.history", true, "panel historie vpravo"),
            D("ui.gallery", true, "galerie tvarů vpravo nad historií"),
            D("gallery.last", "", "naposledy zvolený tvar v každé rodině galerie"),
            D("tool", "arrow", "naposledy zvolený nástroj"),
            D("folder.open", "", "poslední složka otevírání"),
            D("folder.save", "", "poslední složka ukládání"),
            D("recent", "", "naposledy otevřené soubory, oddělené |"),
            D("color.1", "#E0201B", "barva 1 (levé tlačítko)"),
            D("color.2", "#FFFFFF", "barva 2 (pravé tlačítko, pozadí)"),
            D("palette", "#FFFFFF,#BFBFBF,#E0201B,#FF7F27,#FFB300,#FFE600,#9BD62D,#22B14C,#00A99D,#00A2E8,#1E6FD9,#3F48CC,#A349A4,#FF4FA3,#8B5A2B,#5F7D8E,#000000,#7F7F7F,#F2A19F,#FFC9A4,#FFDF94,#FFF494,#D5EEA7,#A2DEB4,#94DBD6,#94D8F5,#A0C3EF,#AEB2EA,#D8B3D9,#FFB5D8,#CEBAA6,#BCC8D0", "pracovní paleta 32 barev (2 řady: syté a světlé; vlevo bílá, černá a šedé)"),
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
            D("arrow.head", 0, "0 plná, 1 otevřená, 2 oboustranná, 3 bloková", 0, 3),
            D("line.dash", 0, "0 plná, 1 čárkovaná, 2 tečkovaná", 0, 2),
            D("curve.form", 1, "prohnutá čára: 1 oblouk, 2 esíčko, 6 volná křivka", 1, 6),
            D("curve.free", "33,30,67,-30", "volná křivka: řídicí body v % délky (podél, kolmo; podél, kolmo)"),
            D("curve.bend", 30, "prohnutí v % délky (záporné = na druhou stranu)", -150, 150),
            D("wave.form", 3, "zvlněná čára: 3 vlnovka, 4 klikatice, 5 smyčky", 3, 5),
            D("wave.amp", 6, "výška vln v px (záporná = opačná fáze)", -200, 200),
            D("wave.len", 24, "délka vlny v px", 4, 400),
            D("shape.kind", 5, "tvar z galerie: 0 trojúhelník … 5 hvězda … 10 kříž", 0, 10),
            D("shape.sides", 5, "počet stran mnohoúhelníku nebo cípů hvězdy", 3, 16),
            D("shape.adjust", 45, "zkosení, vrchol nebo vnitřní poloměr tvaru v %", -90, 100),
            D("text.font", "Segoe UI", "písmo textu a bublin"),
            D("text.size", 14, "velikost písma v bodech (při 96 DPI)", 6, 200),
            D("text.bold", false, "tučné"),
            D("text.italic", false, "kurzíva"),
            D("text.back", 0, "0 bez podkladu, 1 podklad barvou 2, 2 obrys barvou 2", 0, 2),
            D("bubble.kind", 0, "0 zaoblená, 1 ovál, 2 obdélník, 3 myšlenka", 0, 3),
            D("title.style", 0, "nadpis: 0 plakát, 1 neon, 2 razítko, 3 komiks, 4 duha, 5 3D, 6 páska, 7 obrys", 0, 7),
            D("title.font", "Impact", "písmo nadpisu"),
            D("title.size", 32, "velikost nadpisu v bodech", 8, 300),
            D("bubble.wrap", 320, "zalomení textu bubliny v px (0 = nezalamovat)", 0, 4000),
            D("text.script", 0, "psaní indexem: 0 normálně, 1 horní (x²), 2 dolní (x₂)", 0, 2),
            D("number.next", 1, "příští číslo kroku", 0, 9999),
            D("number.pt", 14, "velikost čísla kroku v bodech jako písmo (průměr kroužku = 2 × body v px)", 6, 150),
            D("number.shape", 0, "0 kruh, 1 čtverec", 0, 1),
            D("stamp.kind", 2, "značka: 0 fajfka, 1 křížek, 2 pozor, 3 otazník v kroužku, 4 info, 5 hvězda, 6 vykřičník, 7 otazník, 8–10 v kroužku, 11 zákaz", 0, 11),
            D("mark.badge", false, "přímé značky ✓ ✗ ! ? v barevném kroužku"),
            D("stamp.size", 36, "velikost značky v px", 12, 400),
            D("redact.mode", 0, "zakrytí: 0 černě, 1 okolní barvou, 2 pixelace, 3 rozmazání", 0, 3),
            D("redact.strength", 12, "velikost bloku pixelace / poloměr rozmazání", 2, 64),
            D("fill.tolerance", 10, "tolerance výplně v %", 0, 100),
            D("fill.global", false, "výplň nahradí barvu v celém obrázku, ne jen souvislou plochu"),
            D("eraser.only", false, "guma maže jen barvu 1"),
            D("eraser.tol", 20, "tolerance gumy na jednu barvu v %", 0, 100),
            D("select.transparent", false, "výběr: barva 2 je průhledná"),
            D("select.hole", 0, "díra po přesunu a smazání výběru: 0 barva okolí, 1 barva 2", 0, 1),
            D("spot.dim", 55, "zvýraznění oblasti: ztmavení okolí v %", 10, 90),
            D("spot.ellipse", false, "zvýraznění oblasti elipsou"),
            D("symbols.recent", "", "naposledy vložené symboly"),
            D("recovery.sec", 30, "průběžná záloha rozdělané práce po N sekundách (0 = vypnuto)", 0, 3600),
            D("highlighter.color", "#FFE600", "barva zvýrazňovače"),
            D("jpeg.quality", 90, "kvalita JPG", 10, 100),
            D("history.mb", 768, "paměť pro kroky historie v MB", 64, 8192),
            D("capture.hide", true, "při snímku obrazovky skrýt okno"),
            D("capture.delay", 0, "zpoždění každého snímku v sekundách (0 = hned)", 0, 30),
            D("capture.timer", 3, "příkaz Výřez se zpožděním: kolik sekund odpočítávat (stihneš otevřít nabídku)", 1, 60),
            D("capture.long", 20000, "výřez dlouhé stránky: nejvyšší výška v px", 2000, 60000),
            D("capture.last", "", "místo posledního výřezu obrazovky (x,y,šířka,výška)"),
            D("border.width", 2, "rámeček kolem obrázku: tloušťka v px", 1, 200),
            D("border.color", 0, "rámeček kolem obrázku: 0 šedý, 1 černý, 2 bílý okraj, 3 barva 1, 4 barva 2", 0, 4),
            D("new.width", 1024, "šířka nového obrázku", 1, 30000),
            D("new.height", 768, "výška nového obrázku", 1, 30000),
            D("save.format", "png", "výchozí formát ukládání"),
            D("out.dir", "", "složka výstupů (prázdné = Stažené soubory\\PaintBoyOut)"),
            D("out.name", "PaintBoyPic-{yyyyMMdd-HHmmss}", "jméno nového obrázku; ve {…} je formát data a času"),
            D("out.quick", true, "Ctrl+S u nového obrázku uloží hned do složky výstupů, bez dialogu"),
            D("save.version", true, "Ctrl+S u otevřeného souboru uloží vedle něj novou verzi (jméno_v02.0) a původní nechá; ne = přepíše ho a starý obsah dá do Koše"),
            D("save.info", true, "při ukládání zachovat údaje fotky (datum pořízení, přístroj, místo); ne = uložit jen obraz"),
            D("discard.keep", true, "obrázek zahozený odpovědí Ne podržet 24 hodin (nejvýš 5), Soubor → Vrátit zahozený obrázek"),
            D("start.paste", true, "při startu vložit obrázek ze schránky (ne vlastní výsledek z minula)"),
            D("crop.instant", true, "ořez hned po puštění myši (Ctrl+Z vrátí)"),
            D("done.minimize", false, "Hotovo (Ctrl+Enter) po zkopírování schová okno na lištu"),
            D("color.pertool", true, "každý nástroj si pamatuje svou barvu 1 (jako Greenshot a Snagit); ne = jedna barva pro všechny"),
            D("tool.colors", "", "zapamatované barvy nástrojů: šipka=#E0201B;text=#000000 (prázdné = výchozí barva 1)"),
            D("start.windows", false, "spouštět s Windows schovaně (bez okna a ikony), ať Ctrl+PrtSc jde hned; zavření okna ho jen schová"),
            D("out.tidy", true, "úklid složky výstupů: staré obrázky Paint-Boye do Koše (jednou denně při startu)"),
            D("out.keep.days", 256, "úklid: do Koše obrázky starší než tolik dní (0 = podle stáří ne)", 0, 100000),
            D("out.keep.count", 256, "úklid: nechat jen tolik nejnovějších obrázků (0 = podle počtu ne)", 0, 1000000),
            D("out.tidy.last", "", "den posledního úklidu (yyyy-MM-dd)"),
            D("keys.map", "", "vlastní klávesy: příkaz=Ctrl+Shift+A|…; prázdné = výchozí"),
            D("clip.seq", 0, "pořadí schránky po posledním vlastním zkopírování (Windows)"),
        };

        static readonly Dictionary<string, Def> defs = Schema.ToDictionary(d => d.Key, StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, string> vals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> touched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);      // změněné tady, ještě neuložené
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
            vals.Clear(); touched.Clear();
            try
            {
                foreach (var half in new[] { path + ".tmp", path + ".puvodni" })                          // minulé ukládání skončilo v půlce
                    if (!File.Exists(path) && File.Exists(half)) File.Move(half, path);
                foreach (var kv in ReadFile(path)) vals[kv.Key] = kv.Value;
            }
            catch { vals.Clear(); }
        }

        static Dictionary<string, string> ReadFile(string path)
        {
            var res = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(path))
                foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0 || line.StartsWith("#")) continue;
                    string k = line.Substring(0, i).Trim();
                    if (defs.ContainsKey(k)) res[k] = line.Substring(i + 1).Trim();
                }
            return res;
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

        /// <summary>Zapíše jen to, co se změnilo v tomhle okně; ostatní hodnoty zůstanou, jak jsou v souboru. Víc otevřených oken si tak
        /// nastavení a vlastní klávesy navzájem nepřepíše a soubor, který zrovna nejde přečíst, se nenahradí výchozími hodnotami.</summary>
        public static void Save()
        {
            if (touched.Count == 0) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                var now = ReadFile(FilePath);
                now.TryGetValue("recent", out var others);
                foreach (var k in touched) now[k] = Str(k);
                if (touched.Contains("recent") && Str("recent") != "" && !string.IsNullOrEmpty(others))         // co mezitím otevřela jiná okna
                    now["recent"] = string.Join("|", Recent().Concat(others.Split('|')).Where(p => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Take(10));
                var sb = new StringBuilder("# Paint-Boy – nastavení (smazáním souboru se vrátí výchozí)\r\n");
                foreach (var d in Schema)
                    if (now.TryGetValue(d.Key, out var v) && v != d.Default) sb.Append(d.Key).Append('=').Append(v).Append("\r\n");
                Core.SafeFile.Write(FilePath, new UTF8Encoding(false).GetBytes(sb.ToString()), flush: false);
                touched.Clear(); Trouble.Over("nastavení");
            }
            catch (Exception ex) { Trouble.Say("nastavení", $"Nastavení se zatím nepodařilo uložit, zkusí se to znovu při zavření: {ex.Message}"); }     // program tím nespadne
        }

        public static string Str(string key)
        {
            var d = defs[key];
            return vals.TryGetValue(key, out var v) ? v : d.Default;
        }

        public static int Int(string key)
        {
            var d = defs[key];
            if (!double.TryParse(Str(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var x) || double.IsNaN(x))
                x = double.Parse(d.Default, CultureInfo.InvariantCulture);      // „NaN“ projde TryParse a po zaokrouhlení by dalo −2147483648
            x = Math.Max(d.Min, Math.Min(d.Max, x));
            return (int)Math.Round(x);
        }

        public static bool Bool(string key) => string.Equals(Str(key), "true", StringComparison.OrdinalIgnoreCase) || Str(key) == "1";

        public static Color Col(string key) => ParseColor(Str(key), ParseColor(defs[key].Default, Color.Black));
        public static Color DefaultCol(string key) => ParseColor(defs[key].Default, Color.Black);

        public static void Set(string key, object value)
        {
            if (!defs.ContainsKey(key)) throw new ArgumentException("Neznámé nastavení: " + key);
            string s = Written(value);
            if (Str(key) != s) touched.Add(key);
            vals[key] = s;
        }

        public static void Reset() { foreach (var k in vals.Keys) touched.Add(k); vals.Clear(); }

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

        public const int PaletteSize = 32;

        public static List<Color> Palette()
        {
            var list = Str("palette").Split(',').Select(x => ParseColor(x, Color.Empty)).Where(c => !c.IsEmpty).ToList();
            var def = defs["palette"].Default.Split(',').Select(x => ParseColor(x, Color.Black)).ToList();
            if (list.Count != PaletteSize) return def;     // starší paleta 16 nebo 48 barev → nová výchozí 32
            return list.Take(PaletteSize).ToList();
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
