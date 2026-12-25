// Zahozené obrázky: když na otázku o uložení odpovíš Ne, obrázek se ještě den drží ve složce obnova\zahozene a jde vrátit
// (Soubor → Vrátit zahozený obrázek). Nejvýš pět kusů, nejvýš 24 hodin, pak se smažou samy; vypíná volba discard.keep.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PaintBoy.App
{
    static class Discarded
    {
        public const int Max = 5, Hours = 24;

        public sealed class Entry
        {
            public string Image, Original, Title; public DateTime Time; public int Width, Height;
            string Meta => System.IO.Path.ChangeExtension(Image, ".txt");
            public void Remove() { TryDelete(Image); TryDelete(Meta); }
            public string Label => $"{Time:HH:mm} · {Title} · {Width} × {Height}";
        }

        public static string Dir => Recovery.Dir == null ? null : Path.Combine(Recovery.Dir, "zahozene");
        public static bool On => Settings.Bool("discard.keep");
        static readonly object gate = new object();
        static Task writing;

        /// <summary>Odloží kopii zahozeného obrázku na pozadí; kopii převezme a uvolní.</summary>
        public static void Keep(Bitmap copy, string original, string title)
        {
            if (!On || Dir == null) { copy.Dispose(); return; }
            var now = DateTime.Now;
            Wait();
            writing = Task.Run(() =>
            {
                try
                {
                    lock (gate) { Write(copy, original, title, now); Clean(now); }
                }
                catch { }       // odložení je služba navíc: plný disk nesmí zdržet zavření
                finally { copy.Dispose(); }
            });
        }

        static string Write(Bitmap b, string original, string title, DateTime now)
        {
            Directory.CreateDirectory(Dir);
            string img = Output.NextPath(Dir, now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + System.Diagnostics.Process.GetCurrentProcess().Id, ".png"), tmp = img + ".tmp";
            b.Save(tmp, ImageFormat.Png);
            File.WriteAllText(Path.ChangeExtension(img, ".txt"), $"original={original}\ntitle={title}\nsize={b.Width}x{b.Height}\n", new UTF8Encoding(false));
            File.Move(tmp, img);
            return img;
        }

        /// <summary>Odloží obrázek pro další okno Paint-Boye (spouští se s --shot jméno) a vrátí jméno souboru. Když ho nikdo nepřevezme,
        /// zůstane mezi zahozenými: jde vrátit a za den zmizí.</summary>
        public static string Hand(Bitmap b, string title)
        {
            if (Dir == null) throw new IOException("složka pro odložený obrázek není");
            Wait();
            lock (gate) return Path.GetFileName(Write(b, null, title, DateTime.Now));
        }

        /// <summary>Odložený obrázek podle jména (jen přímo ve složce zahozených, nikdy cizí soubor); null = není.</summary>
        public static Entry Handed(string name) => List().FirstOrDefault(e => string.Equals(Path.GetFileName(e.Image), name, StringComparison.OrdinalIgnoreCase));

        /// <summary>Počká na rozepsané odložení (konec programu).</summary>
        public static void Wait(int ms = 8000) { try { writing?.Wait(ms); } catch { } writing = null; }      // výsledek zápisu řeší sám zápis, tady se jen čeká

        /// <summary>Co jde vrátit, nejnovější první.</summary>
        public static List<Entry> List()
        {
            Wait();
            var res = new List<Entry>();
            if (Dir == null || !Directory.Exists(Dir)) return res;
            foreach (var img in Files())
            {
                var e = new Entry { Image = img, Title = "Bez názvu", Time = File.GetLastWriteTime(img) };
                if (e.Time < DateTime.Now.AddHours(-Hours)) continue;
                try
                {
                    foreach (var line in File.ReadAllLines(Path.ChangeExtension(img, ".txt"), Encoding.UTF8))
                    {
                        int i = line.IndexOf('='); if (i < 0) continue;
                        string k = line.Substring(0, i), v = line.Substring(i + 1).Trim();
                        if (k == "original" && v.Length > 0) e.Original = v;
                        if (k == "title" && v.Length > 0) e.Title = v;
                        if (k == "size") { var p = v.Split('x'); if (p.Length == 2) { int.TryParse(p[0], out e.Width); int.TryParse(p[1], out e.Height); } }
                    }
                }
                catch { }      // poškozený popis: obrázek se nabídne bez něj
                res.Add(e);
            }
            return res;
        }

        static IEnumerable<string> Files() => Directory.GetFiles(Dir, "*.png").OrderByDescending(File.GetLastWriteTime).ThenByDescending(f => f, StringComparer.Ordinal);

        /// <summary>Smaže, co je starší než den nebo nad pět nejnovějších; prázdnou složku taky.</summary>
        public static void Clean(DateTime now)
        {
            if (Dir == null || !Directory.Exists(Dir)) return;
            try
            {
                int k = 0;
                foreach (var img in Files().ToList())
                    if (++k > Max || File.GetLastWriteTime(img) < now.AddHours(-Hours)) { TryDelete(img); TryDelete(Path.ChangeExtension(img, ".txt")); }
                foreach (var meta in Directory.GetFiles(Dir, "*.txt")) if (!File.Exists(Path.ChangeExtension(meta, ".png")) && File.GetLastWriteTime(meta) < now.AddMinutes(-5)) TryDelete(meta);
                foreach (var tmp in Directory.GetFiles(Dir, "*.tmp")) if (File.GetLastWriteTime(tmp) < now.AddMinutes(-5)) TryDelete(tmp);
                if (!Directory.EnumerateFileSystemEntries(Dir).Any()) Directory.Delete(Dir);
            }
            catch { }      // úklid starých odložených obrázků počká na příště
        }

        static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }      // zamčený soubor uklidí příští start
    }
}
