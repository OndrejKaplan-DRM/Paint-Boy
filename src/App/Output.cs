// Výstupy: složka Stažené soubory\PaintBoyOut a jména souborů bez diakritiky a mezer (PaintBoyPic-20261209-190612.png).
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace PaintBoy.App
{
    static class Output
    {
        public const string FolderName = "PaintBoyOut";
        public const string DefaultName = "PaintBoyPic-{yyyyMMdd-HHmmss}";
        static readonly Guid DownloadsId = new Guid("374DE290-123F-4565-9164-39C4925E467B");

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);

        static bool Windows => Environment.OSVersion.Platform == PlatformID.Win32NT;

        /// <summary>Stažené soubory: skutečné umístění z Windows (může být přesunuté na jiný disk), jinak domovská složka\Downloads.</summary>
        public static string Downloads()
        {
            if (Windows)
                try
                {
                    if (SHGetKnownFolderPath(DownloadsId, 0, IntPtr.Zero, out var p) == 0)
                        try { var s = Marshal.PtrToStringUni(p); if (!string.IsNullOrEmpty(s)) return s; } finally { Marshal.FreeCoTaskMem(p); }
                }
                catch { }      // Windows složku neřekly, použije se domovská
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(home)) home = Environment.GetEnvironmentVariable("HOME");
            if (string.IsNullOrEmpty(home)) home = Path.GetTempPath();
            return Path.Combine(home, "Downloads");
        }

        /// <summary>Složka výstupů: nastavení out.dir, jinak Stažené soubory\PaintBoyOut.</summary>
        public static string Dir
        {
            get
            {
                var d = Settings.Str("out.dir");
                return string.IsNullOrWhiteSpace(d) ? Path.Combine(Downloads(), FolderName) : Environment.ExpandEnvironmentVariables(d.Trim());
            }
        }

        public static string Ensure() { var d = Dir; Directory.CreateDirectory(d); return d; }

        /// <summary>Jméno podle šablony: text ve složených závorkách je formát data a času ({yyyyMMdd-HHmmss}).</summary>
        public static string Name(string template, DateTime t)
        {
            if (string.IsNullOrWhiteSpace(template)) template = DefaultName;
            string s = Regex.Replace(template, @"\{([^{}]*)\}", m =>
            {
                try { return t.ToString(m.Groups[1].Value.Length == 0 ? "yyyyMMdd-HHmmss" : m.Groups[1].Value, CultureInfo.InvariantCulture); }
                catch (FormatException) { return m.Groups[1].Value; }
            });
            return Clean(s);
        }

        /// <summary>Jen písmena bez diakritiky, číslice, tečka, podtržítko a pomlčka; mezery a jiné znaky jako pomlčka.</summary>
        public static string Clean(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in (s ?? "").Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                if (ch < 128 && (char.IsLetterOrDigit(ch) || ch == '.' || ch == '_' || ch == '-')) sb.Append(ch);
                else if (ch == 'ß') sb.Append("ss");
                else sb.Append('-');
            }
            string r = Regex.Replace(sb.ToString(), "-{2,}", "-").Trim('-', '.', '_');
            if (r.Length > 120) r = r.Substring(0, 120).TrimEnd('-', '.', '_');
            if (Regex.IsMatch(r, @"^(con|prn|aux|nul|com\d|lpt\d)(\..*)?$", RegexOptions.IgnoreCase)) r = "PaintBoy-" + r;     // jména zařízení ve Windows nejdou uložit
            return r.Length == 0 ? "PaintBoyPic" : r;
        }

        /// <summary>Leží soubor ve složce pro dočasné soubory (příloha otevřená z mailu, obrázek ze zipu)? Windows nebo Outlook ji časem
        /// smažou, proto se úpravy ukládají do složky výstupů, ne vedle takového souboru.</summary>
        public static bool IsTemporary(string path)
        {
            try
            {
                string p = Path.GetFullPath(path).Replace('/', '\\') + "\\", tmp = Path.GetFullPath(Path.GetTempPath()).Replace('/', '\\').TrimEnd('\\') + "\\";
                if (p.StartsWith(tmp, StringComparison.OrdinalIgnoreCase)) return true;
                foreach (var part in new[] { "\\INetCache\\", "\\Content.Outlook\\", "\\Temporary Internet Files\\" })
                    if (p.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            catch { }      // nesmyslná cesta není dočasná složka
            return false;
        }

        /// <summary>Volná cesta: jméno.png, jinak jméno-2.png, jméno-3.png…</summary>
        public static string NextPath(string dir, string name, string ext)
        {
            string p = Path.Combine(dir, name + ext);
            for (int i = 2; File.Exists(p); i++) p = Path.Combine(dir, $"{name}-{i}{ext}");
            return p;
        }

        /// <summary>Přípona podle nastavení save.format (png, jpg…).</summary>
        public static string Ext()
        {
            string e = "." + (Settings.Str("save.format") ?? "png").Trim().TrimStart('.').ToLowerInvariant();
            return Array.IndexOf(Core.ImageIO.SaveExt, e) >= 0 ? e : ".png";
        }

        /// <summary>Nová cesta ve výstupní složce (složku vytvoří).</summary>
        public static string NewPath(DateTime t) => NextPath(Ensure(), Name(Settings.Str("out.name"), t), Ext());

        /// <summary>Otevře složku v Průzkumníkovi; je-li dán soubor, označí ho. Když to nejde (odpojený disk, práva), řekne proč.</summary>
        public static void Reveal(string path)
        {
            try
            {
                if (File.Exists(path) && Windows) { Process.Start("explorer.exe", "/select,\"" + path + "\""); return; }
                string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                if (string.IsNullOrEmpty(dir)) return;
                Directory.CreateDirectory(dir);
                if (Windows) Process.Start("explorer.exe", "\"" + dir + "\"");
                else Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
            }
            catch (Exception ex) { Trouble.Show?.Invoke($"Složku se nepodařilo otevřít: {ex.Message}"); }
        }
    }
}
