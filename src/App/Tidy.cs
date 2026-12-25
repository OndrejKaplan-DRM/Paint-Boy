// Úklid složky výstupů (Ondřej 2026-12-10: „256 dní, nebo 256 souborů“): obrázky Paint-Boye starší než N dní
// nebo nad N nejnovějších jdou do Koše (ne natrvalo), jednou denně při startu. Jiné soubory ve složce se nikdy nemažou:
// bere se jen jméno přesně ve tvaru šablony (od 0.9; dřív stačilo, že jméno šablonou začíná).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PaintBoy.App
{
    static class Tidy
    {
        static readonly string[] Exts = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff" };

        /// <summary>Předpona jmen podle šablony (text před prvním {…}), např. „PaintBoyPic“; kratší než 3 znaky = úklid nic nebere.</summary>
        public static string Prefix(string template)
        {
            if (string.IsNullOrWhiteSpace(template)) template = Output.DefaultName;
            int i = template.IndexOf('{');
            string lit = i < 0 ? template : template.Substring(0, i);
            string p = lit.Trim().Length == 0 ? "" : Output.Clean(lit);
            return p.Length >= 3 ? p : null;
        }

        /// <summary>Tvar jména podle šablony, přesně jak ho dává Output.Name: text šablony doslova, čísla data jako čísla,
        /// volitelně pořadí „-2“. Soubor, který někdo přejmenoval nebo který jen stejně začíná (IMG_1234.jpg u šablony „IMG-{…}“,
        /// PaintBoyPic-poznámka.png), úklid nebere. Šablona se jménem měsíce nebo dne sedí jen na ten měsíc (opatrná strana).</summary>
        public static Regex Pattern(string template)
        {
            if (Prefix(template) == null) return null;
            if (string.IsNullOrWhiteSpace(template)) template = Output.DefaultName;
            string sample = Output.Name(template, new DateTime(2111, 11, 11, 11, 11, 11));
            var sb = new StringBuilder("^");
            for (int i = 0; i < sample.Length; i++)
            {
                if (!char.IsDigit(sample[i])) { sb.Append(Regex.Escape(sample[i].ToString())); continue; }
                int run = 1;
                while (i + 1 < sample.Length && char.IsDigit(sample[i + 1])) { i++; run++; }
                sb.Append(run <= 2 ? @"\d{1,2}" : @"\d{" + run + "}");       // den, měsíc, hodina bez nuly mají 1–2 číslice; delší běhy přesně
            }
            sb.Append(@"(-\d+)?$");
            return new Regex(sb.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        /// <summary>Které soubory uklidit: jen jména ve tvaru šablony a s příponou obrázku; starší než days dní,
        /// nebo za count nejnovějšími (0 = to hledisko vypnuto). Soubor keep (otevřený obrázek) nikdy.</summary>
        public static List<string> Candidates(IEnumerable<(string path, DateTime time)> files, string template, DateTime now, int days, int count, string keep = null)
        {
            var res = new List<string>();
            var shape = Pattern(template);
            if (shape == null || days <= 0 && count <= 0) return res;
            var ours = files.Where(f => shape.IsMatch(Path.GetFileNameWithoutExtension(f.path))
                                        && Exts.Contains(Path.GetExtension(f.path).ToLowerInvariant()))
                            .OrderByDescending(f => f.time).ToList();
            for (int i = 0; i < ours.Count; i++)
            {
                bool old = days > 0 && ours[i].time < now.AddDays(-days);
                bool over = count > 0 && i >= count;
                if ((old || over) && !string.Equals(ours[i].path, keep, StringComparison.OrdinalIgnoreCase)) res.Add(ours[i].path);
            }
            return res;
        }

        /// <summary>Uklidí složku podle nastavení; vrací počet souborů v Koši (−1 = Koš není k dispozici, nic se nesmazalo).</summary>
        public static int Run(string dir, DateTime now, string keep = null)
        {
            if (!Directory.Exists(dir)) return 0;
            var files = new DirectoryInfo(dir).GetFiles().Select(f => (f.FullName, f.LastWriteTime));
            var list = Candidates(files, Settings.Str("out.name"), now, Settings.Int("out.keep.days"), Settings.Int("out.keep.count"), keep);
            if (list.Count == 0) return 0;
            return Recycle(list) ? list.Count(p => !File.Exists(p)) : -1;
        }

        // ---- Koš: SHFileOperation s FOF_ALLOWUNDO (jen Windows; jinde se nic nemaže) ----
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Op64 { public IntPtr hwnd; public uint wFunc; public string pFrom, pTo; public ushort fFlags; public int aborted; public IntPtr maps; public string title; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
        struct Op32 { public IntPtr hwnd; public uint wFunc; public string pFrom, pTo; public ushort fFlags; public int aborted; public IntPtr maps; public string title; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHFileOperationW")] static extern int Op(ref Op64 op);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHFileOperationW")] static extern int Op(ref Op32 op);
        const uint FO_DELETE = 3;
        const ushort Flags = 0x0004 | 0x0010 | 0x0040 | 0x0400 | 0x4000;   // tiše, bez potvrzení, do Koše, bez chybových oken; natrvalo jen s dotazem

        /// <summary>Má disk s tímhle souborem Koš? Síťový a výměnný ho nemá a na pevném ho může vypnout uživatel nebo správce: „do Koše“ by tam
        /// znamenalo smazat natrvalo, proto se tam nic nemaže a přepsaný obsah zůstane vedle. True jen tehdy, když je to jisté.</summary>
        public static bool HasBin(string path)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return true;
            try
            {
                string root = Path.GetPathRoot(Path.GetFullPath(path)), windows = @"Software\Microsoft\Windows\CurrentVersion\";
                if (root.StartsWith(@"\\") || new DriveInfo(root).DriveType != DriveType.Fixed) return false;
                if (Number(Registry.CurrentUser, windows + @"Policies\Explorer", "NoRecycleFiles") == 1 || Number(Registry.LocalMachine, windows + @"Policies\Explorer", "NoRecycleFiles") == 1) return false;
                string bin = BinKey(root);                                    // disk vytvořený příkazem subst jméno svazku nemá, Koš také ne
                if (bin == null || Number(Registry.CurrentUser, bin, "NukeOnDelete") == 1) return false;
                long limit = Number(Registry.CurrentUser, bin, "MaxCapacity"); // v MB; větší soubor by šel mimo Koš
                return limit < 0 || !File.Exists(path) || new FileInfo(path).Length < limit * 1048576;
            }
            catch { return false; }
        }

        /// <summary>Kde má Windows nastavení Koše pro disk (HKCU); null = svazek nemá jméno.</summary>
        internal static string BinKey(string root)
        {
            var name = new StringBuilder(64); int at;
            return GetVolumeNameForVolumeMountPoint(root, name, name.Capacity) && (at = name.ToString().IndexOf('{')) > 0
                ? @"Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume\" + name.ToString(at, 38) : null;
        }

        static long Number(RegistryKey hive, string key, string name) { using (var k = hive.OpenSubKey(key)) return k?.GetValue(name) is int n ? n : -1; }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool GetVolumeNameForVolumeMountPoint(string root, StringBuilder name, int size);

        /// <summary>Dá soubory do Koše. False = Koš není nebo to nešlo; na disku bez Koše se souborů ani nedotkne.</summary>
        public static bool Recycle(IList<string> paths) =>
            Environment.OSVersion.Platform == PlatformID.Win32NT && paths.Count > 0 && paths.All(HasBin) && ShellDelete(string.Join("\0", paths) + "\0\0");

        internal static bool ShellDelete(string from)
        {
            try
            {
                if (IntPtr.Size == 8) { var o = new Op64 { wFunc = FO_DELETE, pFrom = from, fFlags = Flags }; return Op(ref o) == 0; }
                var p = new Op32 { wFunc = FO_DELETE, pFrom = from, fFlags = Flags }; return Op(ref p) == 0;
            }
            catch { return false; }
        }
    }
}
