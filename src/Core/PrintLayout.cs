// Tisk: obrázek ve skutečné velikosti podle DPI, větší zmenšený na šířku stránky. Dlouhý obrázek (výřez celé stránky) by se na jednu
// stránku zmenšil do nečitelného proužku, proto se rozdělí na víc stránek; řeže se v nejklidnějším místě, ne skrz řádek textu.
// Míry stránky jsou v setinách palce, jak je počítají Windows při tisku.
using System;
using System.Collections.Generic;
using System.Drawing;

namespace PaintBoy.Core
{
    static class PrintLayout
    {
        /// <summary>Okraj stránky 1,27 cm (ve Wordu „úzký“): u snímku obrazovky rozhoduje čitelnost, ne okraj.</summary>
        public const int Margin = 50;
        /// <summary>Kvůli výšce se obrázek zmenší nejvýš na 60 % velikosti, kterou dovolí šířka; víc už ne, raději se rozdělí.</summary>
        const float Least = 0.6f;

        public struct Page
        {
            /// <summary>Která část obrázku (v bodech) a kam na stránku přijde.</summary>
            public Rectangle Part; public RectangleF Place;
        }

        public static bool Landscape(Size img) => img.Width > img.Height * 1.15;

        /// <summary>Stránky po sobě: každý řádek obrázku je právě na jedné, všechny mají stejné měřítko.</summary>
        public static List<Page> Pages(Bitmap img, float dpi, RectangleF room)
        {
            float unit = 100f / (dpi < 1 ? 96 : dpi);
            float wide = Math.Min(1f, room.Width / (img.Width * unit)), whole = Math.Min(wide, room.Height / (img.Height * unit));
            var res = new List<Page>();
            float k = unit * (whole >= wide * Least ? whole : wide);
            int fit = whole >= wide * Least ? img.Height : Math.Max(1, (int)(room.Height / k));
            for (int y = 0; y < img.Height;)
            {
                int end = img.Height - y <= fit ? img.Height : CalmRow(img, y + fit - fit / 5, y + fit);
                float w = img.Width * k;
                res.Add(new Page { Part = new Rectangle(0, y, img.Width, end - y), Place = new RectangleF(room.X + (room.Width - w) / 2, room.Y, w, (end - y) * k) });
                y = end;
            }
            return res;
        }

        /// <summary>Kde říznout: hned pod řádkem, ve kterém se barva mění nejméně (mezera mezi řádky textu, linka tabulky). Co nejníž.</summary>
        static int CalmRow(Bitmap img, int from, int to)
        {
            if (to - from < 2) return to;
            var p = Raster.Read(img, new Rectangle(0, from, img.Width, to - from), out int stride);
            int best = to, least = int.MaxValue;
            for (int y = to - from - 1; y >= 0 && least > 0; y--)
            {
                int n = 0;
                for (int x = 1; x < img.Width && n < least; x++) if (p[y * stride + x] != p[y * stride + x - 1]) n++;
                if (n < least) { least = n; best = from + y + 1; }
            }
            return best;
        }
    }
}
