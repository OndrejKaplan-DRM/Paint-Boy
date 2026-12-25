// Řada Boy: sourozenecké programy ve společné složce a jejich popis nastroj.json. Tvar a pravidla hledání jsou společné pro celou
// řadu (PDF-boy docs/SADA_BOY.md, core/suite.py): nic se neinstaluje, program je „v řadě“, když leží ve vedlejší složce.
//     Boy\PDFboy\ · Boy\OCRboy\ · Boy\PicsViewer\ · Boy\PaintBoy\
// Hledá se až při použití, nikdy při startu; čtečka JSON (System.Web.Extensions) se proto také načte až tady.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace PaintBoy.App
{
    static class Suite
    {
        public const int Format = 1;
        public const string OwnId = "paint-boy";
        static readonly string[] hints = { "boy", "ocr", "pics", "paint", "pdf" };      // o patro níž jen do složek s takovým jménem
        const int MaxDirs = 300, MaxDeep = 20, MaxBytes = 256 * 1024;

        /// <summary>Co program umí se souborem a jak ho zavolat.</summary>
        public sealed class Verb { public string Id, Title; public string[] Exts, Args; public bool Gui; public int Min = 1; }

        public sealed class Tool
        {
            public string Id, Name, Folder, Exe, Version = "", Problem; public bool Manifest;
            public readonly List<Verb> Verbs = new List<Verb>();
            public string Label(Verb v) => string.IsNullOrEmpty(v.Title) ? Name : $"{Name} – {char.ToLower(v.Title[0])}{v.Title.Substring(1)}";
        }

        static readonly string[] images = { ".png", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp", ".gif", ".webp" };
        // programy, které svůj popis ještě nemají: poznají se podle jména souboru; vlastní nastroj.json má přednost
        static readonly (string id, string name, string exe, string title)[] known =
        {
            ("picsviewer", "PicsViewer", "PicsViewer.exe", "Prohlížet a převádět obrázky"),
            ("ocr-boy", "OCR-boy", "OCRboy.exe", "Přečíst text ze skenu a fotky"),
            ("pdf-boy", "PDF-boy", "PDFboy.exe", "Otevřít jako dokument"),
        };

        // ---- čtení popisu ----
        static string Str(IDictionary<string, object> d, string k) => d.TryGetValue(k, out var v) && v is string s ? s.Trim() : "";
        static int Int(IDictionary<string, object> d, string k, int def) { try { return d.TryGetValue(k, out var v) && v != null ? Convert.ToInt32(v) : def; } catch { return 0; } }
        static string[] List(IDictionary<string, object> d, string k) =>
            d.TryGetValue(k, out var v) && v is IEnumerable e && !(v is string) ? e.OfType<string>().Where(x => x.Trim().Length > 0).ToArray() : new string[0];
        static string[] Exts(string[] l) => l.Select(e => e.Trim().ToLowerInvariant()).Select(e => e.StartsWith(".") ? e : "." + e).Distinct().ToArray();

        /// <summary>nastroj.json ve složce; poškozený nebo cizí soubor = null.</summary>
        public static Tool Read(string folder)
        {
            IDictionary<string, object> d;
            try
            {
                var f = new FileInfo(Path.Combine(folder, "nastroj.json"));
                if (!f.Exists || f.Length > MaxBytes) return null;
                d = Json(File.ReadAllText(f.FullName, Encoding.UTF8)) as IDictionary<string, object>;
            }
            catch { return null; }
            if (d == null || Str(d, "id") == "") return null;
            var t = new Tool { Id = Str(d, "id").ToLowerInvariant(), Name = Str(d, "nazev"), Folder = folder, Version = Str(d, "verze"), Manifest = true };
            if (t.Name == "") t.Name = t.Id;
            int fmt = Int(d, "sada", Format);
            if (fmt != Format) { t.Problem = fmt > Format ? "má novější popis, než tenhle Paint-Boy umí – aktualizuj Paint-Boy" : "má poškozený popis"; return t; }
            t.Exe = ExeIn(folder, Str(d, "okno"));
            if (d.TryGetValue("slovesa", out var vs) && vs is IEnumerable list && !(vs is string))
                foreach (var a in list.OfType<IDictionary<string, object>>())
                {
                    if (Str(a, "id") == "") continue;
                    var args = List(a, "argumenty");
                    t.Verbs.Add(new Verb { Id = Str(a, "id"), Title = Str(a, "popis"), Exts = Exts(List(a, "pripony")), Args = args.Length > 0 ? args : new[] { "{soubor}" },
                        Gui = a.TryGetValue("okno", out var o) && o is bool b && b, Min = Math.Max(1, Int(a, "min", 1)) });
                }
            var takes = Exts(List(d, "prijima"));
            foreach (var v in t.Verbs) if (v.Exts.Length == 0) v.Exts = takes;
            if (t.Exe != null && !t.Verbs.Any(v => v.Gui))
                t.Verbs.Add(new Verb { Id = "otevrit", Title = "Otevřít", Gui = true, Exts = takes.Length > 0 ? takes : t.Verbs.SelectMany(v => v.Exts).Distinct().ToArray(), Args = new[] { "{soubor}" } });
            if (t.Exe == null) t.Problem = "ve složce chybí program uvedený v nastroj.json";
            return t;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static object Json(string text) => new System.Web.Script.Serialization.JavaScriptSerializer { RecursionLimit = 32, MaxJsonLength = MaxBytes }.DeserializeObject(text);

        static string ExeIn(string folder, string name)
        {
            // jen jméno souboru ve složce programu: popis nesmí ukazovat jinam
            if (string.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name != Path.GetFileName(name)) return null;
            foreach (var n in new[] { name, name + ".exe" }) { string p = Path.Combine(folder, n); if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(p)) return p; }
            return null;
        }

        static Tool Identify(string folder)
        {
            var t = Read(folder);
            if (t != null) return t;
            foreach (var k in known)
            {
                string exe = Path.Combine(folder, k.exe);
                if (!File.Exists(exe)) continue;
                t = new Tool { Id = k.id, Name = k.name, Folder = folder, Exe = exe };
                t.Verbs.Add(new Verb { Id = "otevrit", Title = k.title, Gui = true, Exts = images, Args = new[] { "{soubor}" } });
                return t;
            }
            return null;
        }

        // ---- hledání ----
        /// <summary>Kde se hledá: složka nad Paint-Boyem a o patro výš (Průzkumník zabalí každý zip do složky navíc). Proměnná PAINTBOY_SADA ji nahradí.</summary>
        public static List<string> Roots()
        {
            string env = Environment.GetEnvironmentVariable("PAINTBOY_SADA");
            if (env != null) return Directory.Exists(env) ? new List<string> { env } : new List<string>();
            var res = new List<string>();
            var d = new DirectoryInfo(Program.ExeDir.TrimEnd('\\', '/')).Parent;
            for (int i = 0; i < 2 && d != null; i++, d = d.Parent) res.Add(d.FullName);
            return res;
        }

        static string[] Sub(string dir)
        {
            try { return Directory.GetDirectories(dir).Where(p => !Path.GetFileName(p).StartsWith(".")).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray(); }
            catch { return new string[0]; }
        }
        static bool Hinted(string dir) { string n = Path.GetFileName(dir).ToLowerInvariant(); return hints.Any(n.Contains); }
        static bool Same(string a, string b) => string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

        /// <summary>Sourozenci bez Paint-Boye, každý jednou: bližší složka a vlastní popis mají přednost.</summary>
        public static List<Tool> Scan(IEnumerable<string> roots)
        {
            var found = new Dictionary<string, Tool>(); int seen = 0; string own = Program.ExeDir;
            foreach (var root in roots)
                foreach (var sub in Sub(root).OrderBy(p => Hinted(p) ? 0 : 1))
                {
                    if (++seen > MaxDirs) break;
                    if (Same(sub, own)) continue;
                    var t = Identify(sub);
                    if (t == null && Hinted(sub)) t = Sub(sub).Take(MaxDeep).Where(p => !Same(p, own)).Select(Identify).FirstOrDefault(x => x != null);
                    if (t == null || t.Id == OwnId) continue;
                    if (!found.TryGetValue(t.Id, out var old) || old.Problem != null && t.Problem == null || t.Manifest && !old.Manifest && t.Problem == null) found[t.Id] = t;
                }
            int Order(Tool t) { int i = Array.FindIndex(known, k => k.id == t.Id); return i < 0 ? 99 : i; }
            return found.Values.OrderBy(Order).ThenBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        static List<Tool> cache; static string cacheKey; static readonly Stopwatch age = new Stopwatch();

        public static List<Tool> Tools(bool refresh = false)
        {
            string key = string.Join("|", Roots());
            if (refresh || cache == null || cacheKey != key || age.ElapsedMilliseconds > 5000) { cache = Scan(Roots()); cacheKey = key; age.Restart(); }
            return cache;
        }

        /// <summary>Co jde s uloženým obrázkem udělat v oknech sourozenců; slovesa bez okna se nenabízejí (nebylo by vidět, že něco běží).</summary>
        public static List<(Tool tool, Verb verb)> Offers(string path)
        {
            string ext = Path.GetExtension(path ?? "").ToLowerInvariant();
            return Tools().Where(t => t.Problem == null && t.Exe != null)
                .SelectMany(t => t.Verbs.Where(v => v.Gui && v.Min <= 1 && (v.Exts.Length == 0 || v.Exts.Contains(ext))).Select(v => (t, v))).ToList();
        }

        // ---- spuštění ----
        /// <summary>Zkoušky: místo spuštění jen zapsat, co by se spustilo.</summary>
        internal static Action<string, string> StartHook;

        public static string Arguments(Verb v, string file)
        {
            var l = new List<string>();
            foreach (var a in v.Args)
                if (a == "{soubor}" || a == "{soubory}") l.Add(file); else if (a != "{vystup}") l.Add(a);
            return string.Join(" ", l.Select(Quote));
        }

        /// <summary>Argument pro příkazovou řádku Windows (uvozovky a zpětná lomítka před nimi podle CommandLineToArgvW).</summary>
        public static string Quote(string a)
        {
            if (a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return a;
            var sb = new StringBuilder("\""); int slashes = 0;
            foreach (char c in a)
            {
                if (c == '\\') { slashes++; continue; }
                sb.Append('\\', c == '"' ? 2 * slashes + 1 : slashes); slashes = 0; sb.Append(c);
            }
            return sb.Append('\\', 2 * slashes).Append('"').ToString();
        }

        public static void Launch(Tool t, Verb v, string file) => Start(t.Exe, Arguments(v, Path.GetFullPath(file)), t.Folder);

        /// <summary>Spustí program samostatně: zavření Paint-Boye ho neukončí.</summary>
        public static void Start(string exe, string args, string folder)
        {
            if (StartHook != null) { StartHook(exe, args); return; }
            using (Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, WorkingDirectory = folder })) { }
        }
    }
}
