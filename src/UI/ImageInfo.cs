// Údaje o obrázku v řádku palety místo nápovědy k barvám (Ondřej 2026-12-10): rozměr v px, DPI, velikost při tisku,
// počet barev, jméno a velikost souboru, složka. Jako stavový řádek IrfanView; klik na 1. řádek = Vlastnosti, na 2. = složka.
using System;
using System.Globalization;
using System.IO;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    static class ImageInfo
    {
        static readonly CultureInfo Cs = CultureInfo.GetCultureInfo("cs-CZ");

        /// <summary>1 barva, 2–4 barvy, 5+ barev (tisíce s mezerou).</summary>
        public static string Colors(int n) => n.ToString("N0", Cs) + " " + (n == 1 ? "barva" : n >= 2 && n <= 4 ? "barvy" : "barev");

        public static string Kb(long bytes) =>
            bytes < 1024 * 1024 ? string.Format(Cs, "{0:0.#} kB", bytes / 1024.0) : string.Format(Cs, "{0:0.0} MB", bytes / 1048576.0);

        /// <summary>První řádek: 1024 × 768 px · 96 DPI · 27,1 × 20,3 cm · 1 234 barev (počet až po spočítání, colors &lt; 0 = zatím ne).</summary>
        public static string Size(Doc doc, int colors, bool alpha)
        {
            double dpi = doc.Dpi;
            string s = $"{doc.Width} × {doc.Height} px · " + dpi.ToString("0.#", Cs) + " DPI · " +
                       string.Format(Cs, "{0:0.0} × {1:0.0} cm", doc.Width / dpi * 2.54, doc.Height / dpi * 2.54);
            if (colors >= 0) s += " · " + Colors(colors);
            if (alpha) s += " · s průhledností";
            return s;
        }

        /// <summary>Druhý řádek: jméno · velikost souboru · složka; nový obrázek řekne, kam ho Hotovo uloží.</summary>
        public static string File(Doc doc, long bytes)
        {
            if (doc.Path == null) return "Neuloženo · Hotovo uloží do " + Output.Dir;
            string size = bytes >= 0 ? " · " + Kb(bytes) : "";
            return (doc.Dirty ? "• neuložené změny · " : "") + Path.GetFileName(doc.Path) + size + " · " + Path.GetDirectoryName(doc.Path);
        }
    }
}
