// Verze vedle původního souboru (Foto.png → Foto_v02.0.png → Foto_v02.1.png): originál zůstává nedotčený. Stejné pravidlo má
// PicsViewer (core/versions.py, Ondřej 2026-12-13, volba 3a), aby celá řada Boy pojmenovávala úpravy stejně.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace PaintBoy.App
{
    static class Versions
    {
        static readonly Regex shape = new Regex(@"^(?<base>.+?)_v(?<r>\d{2,3})(?:\.(?<i>\d{1,3}))?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Jméno bez přípony → základ a číslo verze; originál má řadu 1, starší značka „_v02“ platí jako „_v02.0“.</summary>
        public static (string stem, int row, int iter) Split(string stem)
        {
            var m = shape.Match(stem ?? "");
            return m.Success ? (m.Groups["base"].Value, int.Parse(m.Groups["r"].Value), m.Groups["i"].Success ? int.Parse(m.Groups["i"].Value) : 0) : (stem, 1, 0);
        }

        public static bool IsVersion(string path) => shape.IsMatch(Path.GetFileNameWithoutExtension(path) ?? "");

        /// <summary>Jméno (bez přípony) příští verze: z originálu nová řada, z verze další iterace její řady. Číslo je o jednu vyšší než
        /// nejvyšší existující napříč příponami, takže se nikdy netrefí do souboru, který už ve složce je.</summary>
        public static string NextStem(string stem, IEnumerable<string> existingStems)
        {
            var (name, row, iter) = Split(stem);
            var same = existingStems.Select(Split).Where(s => string.Equals(s.stem, name, StringComparison.OrdinalIgnoreCase))
                                    .Concat(new[] { (stem: name, row, iter) }).ToList();
            int r = row == 1 ? same.Max(s => s.row) + 1 : row;
            int i = row == 1 ? 0 : same.Where(s => s.row == row).Max(s => s.iter) + 1;
            return $"{name}_v{r:00}.{i}";
        }

        /// <summary>Cesta nové verze ve stejné složce (volitelně s jinou příponou).</summary>
        public static string NextPath(string path, string ext = null)
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            string[] files;
            try { files = Directory.GetFiles(dir); } catch { files = new string[0]; }
            string stem = NextStem(Path.GetFileNameWithoutExtension(path), files.Select(Path.GetFileNameWithoutExtension));
            string p = Path.Combine(dir, stem + (ext ?? Path.GetExtension(path)));
            // složka, kterou nejde vypsat, nebo závod s jiným programem: raději další číslo než přepsat
            for (int n = 0; File.Exists(p) && n < 1000; n++) p = Path.Combine(dir, (stem = NextStem(stem, new string[0])) + (ext ?? Path.GetExtension(path)));
            return p;
        }
    }
}
