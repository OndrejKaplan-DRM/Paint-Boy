// Zápis souboru tak, aby v žádném okamžiku nezmizel starý ani nový obsah: plný disk, odpojená síť, výpadek proudu, zamčený soubor.
// Nový obsah vznikne celý vedle cíle a teprve potom se vymění; do cíle samotného se nikdy nezapisuje.
using System;
using System.IO;
using System.Threading;

namespace PaintBoy.Core
{
    static class SafeFile
    {
        /// <summary>Výměna souborů ve Windows (starý obsah do backup). Zkoušky sem dávají svazek, který ji neumí.</summary>
        internal static Action<string, string, string> Swap = WindowsSwap;
        internal static void WindowsSwap(string tmp, string path, string backup) => File.Replace(tmp, path, backup, true);

        /// <summary>Zapíše data na cestu. backup = kam odložit dosavadní obsah cíle (null = zahodit). flush = počkat, až jsou data
        /// opravdu na disku (jinak by po výpadku proudu mohl zbýt prázdný soubor).</summary>
        public static void Write(string path, byte[] data, string backup = null, bool flush = true)
        {
            path = Path.GetFullPath(path);
            string tmp = Path.Combine(Path.GetDirectoryName(path), "." + Path.GetFileName(path) + ".pbtmp");
            try
            {
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(data, 0, data.Length);
                    if (flush) fs.Flush(true);
                }
                if (new FileInfo(tmp).Length != data.Length) throw new IOException("Soubor se nezapsal celý.");
            }
            catch { TryDelete(tmp); throw; }                    // cíl je nedotčený
            Put(tmp, path, backup);
        }

        /// <summary>Vymění cíl za hotový dočasný soubor. Když to nejde, cíl zůstane, jaký byl, a dočasný soubor zmizí; jediná výjimka je
        /// svazek odpojený uprostřed – pak zůstanou oba a chyba řekne, pod jakými jmény.</summary>
        static void Put(string tmp, string path, string backup)
        {
            bool keepTmp = false;
            try
            {
                for (int n = 0; ; n++)
                    try
                    {
                        if (!File.Exists(path)) { File.Move(tmp, path); return; }
                        Swap(tmp, path, backup);
                        return;
                    }
                    catch (IOException) when (n < 2) { Thread.Sleep(70); }          // antivir nebo náhled v Průzkumníku drží soubor jen chvíli
                    catch (IOException) { break; }                                  // svazek, který výměnu neumí (některé síťové a výměnné disky)

                if (!File.Exists(path)) { File.Move(tmp, path); return; }           // výměna stihla jen první půlku: cíl je už odsunutý
                string aside = backup != null && !File.Exists(backup) ? backup : FreeName(path + ".puvodni");
                File.Move(path, aside);                                             // zamčený soubor skončí tady, nedotčený
                try { File.Move(tmp, path); }
                catch (Exception e)
                {
                    try { File.Move(aside, path); }
                    catch
                    {
                        keepTmp = true;
                        throw new IOException($"{e.Message}\n\nPůvodní soubor zůstal jako „{Path.GetFileName(aside)}“ a nový obsah jako „{Path.GetFileName(tmp)}“ ve složce {Path.GetDirectoryName(path)}.", e);
                    }
                    throw;
                }
                if (backup == null) TryDelete(aside);
            }
            catch { if (!keepTmp) TryDelete(tmp); throw; }
        }

        static string FreeName(string path)
        {
            string p = path;
            for (int n = 2; File.Exists(p) && n < 1000; n++) p = path + n;
            return p;
        }

        public static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }      // dočasný soubor drží jiný program, obsah je v bezpečí jinde
    }
}
