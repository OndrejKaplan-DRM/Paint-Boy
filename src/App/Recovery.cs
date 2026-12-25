// Obnova po pádu: rozdělaná práce se průběžně ukládá do složky „obnova“ vedle nastavení; po uložení a při čistém konci se smaže.
// Každá běžící instance drží zamčený soubor .lock, takže záznam bez živého zámku patří instanci, která skončila bez úklidu.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace PaintBoy.App
{
    static class Recovery
    {
        public sealed class Entry
        {
            public string Id, Image, Meta, Original, Title;
            public DateTime Time;
        }

        public static string Dir { get; private set; }
        public static string Id { get; private set; }
        /// <summary>Poslední záloha se nezapsala; další pokus přijde i bez nové změny obrázku.</summary>
        public static bool Failed { get; private set; }
        static FileStream lockFile;
        static readonly object gate = new object();
        static int busy;
        static string lastMeta;

        /// <summary>Složka a jméno záznamu této instance; nic nezapisuje (start musí být rychlý).</summary>
        public static void Init(string dir)
        {
            Dir = dir;
            Id = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Process.GetCurrentProcess().Id;
        }

        static string File_(string ext) => Path.Combine(Dir, Id + ext);

        static void EnsureLock()
        {
            if (lockFile != null) return;
            Directory.CreateDirectory(Dir);
            lockFile = new FileStream(File_(".lock"), FileMode.Create, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        }

        /// <summary>Zapíše kopii obrazu na pozadí; kopii převezme a uvolní. False = minulý zápis ještě běží.</summary>
        public static bool SaveAsync(Bitmap copy, string original, string title)
        {
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) { copy.Dispose(); return false; }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { Write(copy, original, title); }
                finally { copy.Dispose(); Interlocked.Exchange(ref busy, 0); }
            });
            return true;
        }

        /// <summary>Zapíše obraz hned (při pádu, v testu). Minulá záloha platí až do chvíle, kdy je nová celá na disku.</summary>
        public static bool Write(Bitmap bmp, string original, string title)
        {
            if (Dir == null || bmp == null) return false;
            lock (gate)
            {
                try
                {
                    EnsureLock();
                    string meta = "original=" + (original ?? "") + "\ntitle=" + (title ?? "") + "\n";
                    // popis dřív než obraz: záloha bez popisu by se při dalším startu nenašla
                    if (meta != lastMeta || !File.Exists(File_(".txt"))) Core.SafeFile.Write(File_(".txt"), new UTF8Encoding(false).GetBytes(meta));
                    lastMeta = meta;
                    using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); Core.SafeFile.Write(File_(".png"), ms.ToArray()); }
                    Failed = false; Trouble.Over("záloha");
                    return true;
                }
                catch (Exception ex)
                {
                    Failed = true;
                    Trouble.Say("záloha", $"Průběžná záloha se nedaří zapsat, raději práci ulož (Ctrl+S): {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>Smaže záznam této instance (obrázek uložen nebo zahozen).</summary>
        public static void Discard()
        {
            if (Dir == null) return;
            lock (gate) { TryDelete(File_(".png")); TryDelete(File_(".txt")); }
        }

        /// <summary>Čistý konec: záznam pryč, zámek pryč, prázdná složka pryč.</summary>
        public static void Shutdown()
        {
            if (Dir == null) return;
            for (int i = 0; i < 50 && Volatile.Read(ref busy) != 0; i++) Thread.Sleep(40);
            Discard();
            lock (gate) { lockFile?.Dispose(); lockFile = null; TryDelete(File_(".lock")); }
            try { if (Directory.Exists(Dir) && !Directory.EnumerateFileSystemEntries(Dir).Any()) Directory.Delete(Dir); } catch { }      // prázdná složka nikomu nevadí
        }

        /// <summary>Záznamy instancí, které skončily bez úklidu (pád, vypnutý počítač); nejnovější první.</summary>
        public static List<Entry> Orphans()
        {
            var res = new List<Entry>();
            if (Dir == null || !Directory.Exists(Dir)) return res;
            foreach (var meta in Directory.GetFiles(Dir, "*.txt"))
            {
                string id = Path.GetFileNameWithoutExtension(meta), img = Path.Combine(Dir, id + ".png");
                if (id == Id || !File.Exists(img) || IsLocked(Path.Combine(Dir, id + ".lock"))) continue;
                var e = new Entry { Id = id, Image = img, Meta = meta, Time = File.GetLastWriteTime(img) };
                try
                {
                    foreach (var line in File.ReadAllLines(meta, Encoding.UTF8))
                    {
                        if (line.StartsWith("original=")) e.Original = line.Substring(9).Trim();
                        if (line.StartsWith("title=")) e.Title = line.Substring(6).Trim();
                    }
                }
                catch { }      // popis nejde přečíst: záloha se nabídne beze jména
                if (string.IsNullOrEmpty(e.Original)) e.Original = null;
                res.Add(e);
            }
            return res.OrderByDescending(e => e.Time).ToList();
        }

        public static void Remove(Entry e)
        {
            TryDelete(e.Image); TryDelete(e.Meta); TryDelete(Path.Combine(Dir, e.Id + ".lock"));
        }

        static bool IsLocked(string path)
        {
            if (!File.Exists(path)) return false;
            try { using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return false; }
            catch (IOException) { return true; }
            catch { return false; }
        }

        static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }      // zamčený soubor uklidí příští start
    }
}
