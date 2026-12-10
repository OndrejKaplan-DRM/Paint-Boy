// Úklid složky výstupů (Ondřej 2026-12-10: „256 dní, nebo 256 souborů“): obrázky Paint-Boye starší než N dní
// nebo nad N nejnovějších jdou do Koše (ne natrvalo), jednou denně při startu. Jiné soubory ve složce se nikdy nemažou.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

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

        /// <summary>Které soubory uklidit: jen jména s předponou a příponou obrázku; starší než days dní,
        /// nebo za count nejnovějšími (0 = to hledisko vypnuto). Soubor keep (otevřený obrázek) nikdy.</summary>
        public static List<string> Candidates(IEnumerable<(string path, DateTime time)> files, string template, DateTime now, int days, int count, string keep = null)
        {
            var res = new List<string>();
            string prefix = Prefix(template);
            if (prefix == null || days <= 0 && count <= 0) return res;
            var ours = files.Where(f => Path.GetFileName(f.path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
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

        public static bool Recycle(IList<string> paths)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT || paths.Count == 0) return false;
            string from = string.Join("\0", paths) + "\0\0";
            try
            {
                if (IntPtr.Size == 8) { var o = new Op64 { wFunc = FO_DELETE, pFrom = from, fFlags = Flags }; return Op(ref o) == 0; }
                var p = new Op32 { wFunc = FO_DELETE, pFrom = from, fFlags = Flags }; return Op(ref p) == 0;
            }
            catch { return false; }
        }
    }
}
