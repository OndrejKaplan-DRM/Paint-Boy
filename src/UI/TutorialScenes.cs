// Průvodce: pět vymyšlených obrazovek typických případů (formulář, dialog tisku, webová stránka, tabulka, nastavení plné voleb)
// a „co bude dál“ mimo editor (mail, chat, požadavek, příručka). Všechno kreslí kód; žádné skutečné snímky, jména ani adresy
// (repo je veřejné).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    /// <summary>Jedna vymyšlená obrazovka: obraz, oblast výřezu a místa, na která průvodce ukazuje (v souřadnicích výřezu).</summary>
    sealed class DemoScreen
    {
        public string Title, Tag;
        public Bitmap Bmp;
        public Rectangle Crop;
        public readonly Dictionary<string, RectangleF> At = new Dictionary<string, RectangleF>();
        public void Mark(string k, float x, float y, float w, float h) => At[k] = new RectangleF(x - Crop.X, y - Crop.Y, w, h);
        public PointF C(string k) { var r = At[k]; return new PointF(r.X + r.Width / 2, r.Y + r.Height / 2); }
    }

    static class TutorialScenes
    {
        public const int W = 960, H = 600;
        static readonly Color Ink = Color.FromArgb(31, 41, 55), Ink2 = Color.FromArgb(100, 112, 128), Line = Color.FromArgb(203, 213, 225),
            Blue = Color.FromArgb(36, 89, 192), Paper = Color.White, Desk = Color.FromArgb(226, 232, 240);

        static Font F(float px, bool bold = false) => new Font("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

        static Graphics Begin(Bitmap b)
        {
            var g = Graphics.FromImage(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            return g;
        }

        static void Text(Graphics g, string s, float px, float x, float y, Color c, bool bold = false)
        { using (var f = F(px, bold)) using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y); }

        static readonly StringFormat Typo = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap };
        static float Measure(Graphics g, string s, Font f) => g.MeasureString(s, f, int.MaxValue, Typo).Width;

        static void Wrap(Graphics g, string s, float px, RectangleF r, Color c, bool bold = false)
        { using (var f = F(px, bold)) using (var b = new SolidBrush(c)) g.DrawString(s, f, b, r); }

        static void Fill(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }

        static void Box(Graphics g, float x, float y, float w, float h, Color fill, Color? border = null, float rad = 4)
        {
            using (var p = Round(new RectangleF(x, y, w, h), rad))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                if (border != null) using (var pen = new Pen(border.Value)) g.DrawPath(pen, p);
            }
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = Math.Max(0.1f, rad * 2);
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        /// <summary>Okno prohlížeče: lišta s adresou a bílá stránka.</summary>
        static void Browser(Graphics g, string address)
        {
            g.Clear(Desk);
            using (var br = new SolidBrush(Color.FromArgb(219, 226, 234))) g.FillRectangle(br, 0, 0, W, 44);
            for (int i = 0; i < 3; i++) using (var b = new SolidBrush(Color.FromArgb(170, 180, 192))) g.FillEllipse(b, 16 + i * 18, 16, 11, 11);
            Box(g, 90, 9, 560, 26, Paper, Line, 13);
            Text(g, address, 13, 106, 13, Ink2);
            g.FillRectangle(Brushes.White, 0, 44, W, H - 44);
        }

        static void Lines(Graphics g, float x, float y, float w, int n, float gap = 18)
        {
            var rnd = new Random(7 + (int)x + (int)y);
            for (int i = 0; i < n; i++) Box(g, x, y + i * gap, w * (i == n - 1 ? 0.55f : 0.82f + 0.18f * (float)rnd.NextDouble()), 8, Color.FromArgb(226, 232, 240), null, 4);
        }

        // ---- 1. formulář s chybou → vývojář ----
        public static DemoScreen Form()
        {
            var s = new DemoScreen { Title = "Chyba ve formuláři → vývojáři", Tag = "formular", Bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb), Crop = new Rectangle(80, 118, 620, 440) };
            using (var g = Begin(s.Bmp))
            {
                Browser(g, "intranet.example/zadost");
                Fill(g, Blue, 0, 44, W, 58);
                Text(g, "Žádost o přístup do aplikace", 22, 40, 58, Color.White, true);
                Box(g, 80, 128, 620, 420, Paper, Line, 8);
                void Field(string label, float y, string val, float w = 360)
                {
                    Text(g, label, 14, 110, y, Ink, true);
                    Box(g, 110, y + 24, w, 34, Paper, Color.FromArgb(160, 172, 188), 4);
                    if (val != null) Text(g, val, 15, 120, y + 31, Ink);
                }
                Field("Jméno a příjmení *", 148, null);
                Field("Datum narození *", 224, "31. 02. 1985", 200);
                Field("E-mail", 300, "jan.vzor@example.com");
                Field("Oddělení", 376, "Klinika – administrativa        ▾");
                Box(g, 110, 470, 140, 40, Blue, null, 6);
                Text(g, "Odeslat", 15, 148, 479, Color.White, true);
                Text(g, "Pole s * jsou povinná.", 13, 280, 482, Ink2);
                Box(g, 730, 128, 190, 150, Color.FromArgb(241, 245, 249), null, 8);
                Wrap(g, "Nápověda: žádost schvaluje vedoucí oddělení do 3 dnů.", 13, new RectangleF(744, 142, 164, 120), Ink2);
            }
            s.Mark("name", 110, 172, 360, 34); s.Mark("date", 110, 248, 200, 34); s.Mark("send", 110, 470, 140, 40);
            return s;
        }

        // ---- 2. dialog tisku → návod pro kolegyni ----
        public static DemoScreen Print()
        {
            var s = new DemoScreen { Title = "Návod pro kolegyni: kam kliknout", Tag = "tisk", Bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb), Crop = new Rectangle(236, 92, 488, 420) };
            using (var g = Begin(s.Bmp))
            {
                g.Clear(Color.FromArgb(203, 216, 232));
                Lines(g, 40, 40, 160, 6, 22);
                Box(g, 250, 104, 460, 396, Paper, Color.FromArgb(148, 163, 184), 8);
                Fill(g, Color.FromArgb(241, 245, 249), 251, 105, 458, 40);
                Text(g, "Tisk", 16, 268, 114, Ink, true);
                Text(g, "✕", 15, 682, 114, Ink2);
                Text(g, "Tiskárna:", 14, 272, 172, Ink);
                Box(g, 370, 164, 312, 34, Paper, Color.FromArgb(160, 172, 188), 4);
                Text(g, "Sdílená tiskárna – 2. patro", 14, 380, 172, Ink); Text(g, "▾", 14, 662, 171, Ink2);
                Text(g, "Stránky:", 14, 272, 222, Ink);
                using (var p = new Pen(Ink2, 1.5f)) { g.DrawEllipse(p, 370, 224, 14, 14); g.DrawEllipse(p, 370, 254, 14, 14); }
                using (var br = new SolidBrush(Blue)) g.FillEllipse(br, 373, 227, 8, 8);
                Text(g, "Vše", 14, 392, 222, Ink); Text(g, "Rozsah:", 14, 392, 252, Ink); Box(g, 460, 250, 80, 24, Paper, Line, 3);
                using (var p = new Pen(Ink2, 1.5f)) g.DrawRectangle(p, 370, 304, 16, 16);
                Text(g, "Oboustranný tisk", 14, 394, 302, Ink);
                using (var f = F(14)) s.Mark("duplexText", 394, 302, Measure(g, "Oboustranný tisk", f) + 6, 20);
                Text(g, "Kopie:", 14, 272, 354, Ink); Box(g, 370, 348, 60, 30, Paper, Line, 3); Text(g, "1", 14, 384, 354, Ink);
                Box(g, 470, 440, 110, 38, Blue, null, 6); Text(g, "Tisknout", 15, 490, 449, Color.White, true);
                Box(g, 590, 440, 100, 38, Paper, Color.FromArgb(160, 172, 188), 6); Text(g, "Zrušit", 15, 616, 449, Ink);
            }
            s.Mark("printer", 370, 164, 312, 34); s.Mark("duplex", 370, 302, 150, 20); s.Mark("print", 470, 440, 110, 38);
            return s;
        }

        // ---- 3. webová stránka → přesunout a smazat ----
        public static DemoScreen Web()
        {
            var s = new DemoScreen { Title = "Úprava stránky: přesunout, smazat", Tag = "web", Bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb), Crop = new Rectangle(36, 92, 888, 490) };
            using (var g = Begin(s.Bmp))
            {
                Browser(g, "intranet.example/oddeleni");
                Fill(g, Color.FromArgb(30, 64, 120), 0, 44, W, 48);
                Text(g, "Oddělení – úvodní stránka", 18, 40, 55, Color.White, true);
                Box(g, 60, 108, 840, 50, Color.FromArgb(255, 213, 79), null, 6);
                Text(g, "AKCE! Kurz tabulek se slevou 50 % – klikněte zde!!!", 17, 84, 121, Color.FromArgb(120, 53, 15), true);
                Text(g, "Novinky", 17, 60, 178, Ink, true);
                Lines(g, 60, 210, 520, 8, 20);
                Box(g, 60, 430, 300, 130, Color.FromArgb(241, 245, 249), Line, 8);
                Text(g, "Kontakty", 16, 78, 444, Ink, true);
                Text(g, "Sekretariát: 000 000 000", 13, 78, 474, Ink2);
                Text(g, "E-mail: info@example.com", 13, 78, 496, Ink2);
                Text(g, "Po–Pá 8–15 h", 13, 78, 518, Ink2);
                Box(g, 640, 178, 260, 120, Color.FromArgb(241, 245, 249), Line, 8);
                Text(g, "Rychlé odkazy", 15, 656, 190, Ink, true);
                Lines(g, 656, 222, 200, 3, 22);
                using (var p = new Pen(Color.FromArgb(203, 213, 225), 1.5f) { DashPattern = new[] { 4f, 3f } }) g.DrawRectangle(p, 640, 320, 260, 130);
            }
            s.Mark("banner", 60, 108, 840, 50); s.Mark("contacts", 60, 430, 300, 130); s.Mark("slot", 640, 320, 260, 130);
            return s;
        }

        // ---- 4. tabulka s chybou a citlivým údajem ----
        public static DemoScreen Table()
        {
            var s = new DemoScreen { Title = "Tabulka: chyba a citlivý údaj", Tag = "tabulka", Bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb), Crop = new Rectangle(60, 96, 820, 432) };
            using (var g = Begin(s.Bmp))
            {
                g.Clear(Color.FromArgb(241, 245, 249));
                Fill(g, Color.FromArgb(22, 101, 52), 0, 0, W, 40);
                Text(g, "Rozpočet 2027.xlsx", 15, 20, 10, Color.White, true);
                g.FillRectangle(Brushes.White, 70, 106, 800, 300);
                string[] head = { "Položka", "Q1", "Q2", "Celkem" };
                string[,] rows = { { "Materiál", "400", "520", "920" }, { "Služby", "300", "300", "600" }, { "Cestovné", "120", "0", "120" }, { "Součet", "820", "820", "1 460" } };
                float[] cx = { 70, 330, 510, 690, 870 };
                using (var pen = new Pen(Line))
                {
                    for (int r = 0; r <= 5; r++) g.DrawLine(pen, 70, 106 + r * 50, 870, 106 + r * 50);
                    foreach (var x in cx) g.DrawLine(pen, x, 106, x, 356);
                }
                Fill(g, Color.FromArgb(226, 232, 240), 71, 107, 799, 49);
                for (int c = 0; c < 4; c++) Text(g, head[c], 16, cx[c] + 16, 120, Ink, true);
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 4; c++) Text(g, rows[r, c], 16, cx[c] + 16, 170 + r * 50, Ink, r == 3);
                // citlivý údaj: poloha změřená písmem, kterým se kreslí (zakrytí musí sedět přesně)
                string pre = "Řešitel: Jan Vzor · r. č. ", rc = "000000/0000", post = " · tel. 000 000 000";
                using (var f = F(15)) using (var b = new SolidBrush(Ink2))
                {
                    float x = 86, wPre = Measure(g, pre, f), wRc = Measure(g, rc, f);
                    g.DrawString(pre + rc + post, f, b, x, 380, Typo);
                    s.Mark("rc", x + wPre - 4, 377, wRc + 8, f.GetHeight(g) + 6);
                }
            }
            s.Mark("total", 690, 306, 180, 50); s.Mark("q2", 510, 306, 180, 50);
            return s;
        }

        // ---- 5. nastavení plné voleb → návod do příručky (zvýraznění oblasti) ----
        public static DemoScreen Mailbox()
        {
            var s = new DemoScreen { Title = "Návod do příručky: kde to zapnout", Tag = "nastaveni", Bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb), Crop = new Rectangle(30, 50, 900, 520) };
            Color bar = Color.FromArgb(51, 65, 85), edge = Color.FromArgb(160, 172, 188);
            using (var g = Begin(s.Bmp))
            {
                g.Clear(Desk);
                Box(g, 30, 50, 900, 520, Paper, Color.FromArgb(148, 163, 184), 8);
                using (var p = Round(new RectangleF(30, 50, 900, 44), 8)) using (var br = new SolidBrush(bar)) { g.FillPath(br, p); g.FillRectangle(br, 30, 80, 900, 14); }
                Text(g, "Pošta · Nastavení", 16, 50, 61, Color.White, true);
                Text(g, "✕", 15, 900, 61, Color.FromArgb(203, 213, 225));
                using (var br = new SolidBrush(Color.FromArgb(241, 245, 249))) g.FillRectangle(br, 31, 94, 219, 475);
                string[] menu = { "Obecné", "Účet a heslo", "Podpis", "Automatická odpověď", "Pravidla", "Kalendář", "Oznámení", "Vzhled", "Jazyk a čas" };
                for (int i = 0; i < menu.Length; i++)
                {
                    float y = 112 + i * 40;
                    if (i == 3) { Box(g, 40, y - 7, 200, 34, Color.FromArgb(219, 234, 254), null, 6); s.Mark("menu", 40, y - 7, 200, 34); }
                    Text(g, menu[i], 14, 56, y, i == 3 ? Blue : Ink, i == 3);
                }
                Text(g, "Automatická odpověď", 20, 280, 108, Ink, true);
                Text(g, "Když nejsi v práci, odesílatel dostane tuhle zprávu.", 13, 280, 140, Ink2);
                void Check(string label, float y, bool on)
                {
                    using (var p = new Pen(Ink2, 1.5f)) g.DrawRectangle(p, 280, y, 15, 15);
                    if (on) using (var p = new Pen(Blue, 2.2f)) g.DrawLines(p, new[] { new PointF(283, y + 8), new PointF(287, y + 12), new PointF(293, y + 4) });
                    Text(g, label, 14, 306, y - 3, Ink);
                }
                Check("Ukazovat náhled zprávy v seznamu", 176, true);
                Check("Potvrzovat přečtení", 206, false);
                Box(g, 280, 240, 620, 150, Paper, Line, 8);                               // to důležité: přepínač, data a text odpovědi
                Box(g, 300, 258, 46, 24, Color.FromArgb(203, 213, 225), null, 12);
                g.FillEllipse(Brushes.White, 303, 261, 18, 18);
                Text(g, "Posílat automatickou odpověď", 15, 358, 259, Ink, true);
                using (var f = F(15, true)) s.Mark("toggleText", 358, 259, Measure(g, "Posílat automatickou odpověď", f) + 8, 22);
                Text(g, "Od:", 14, 300, 304, Ink2); Box(g, 336, 298, 130, 30, Paper, edge, 4); Text(g, "23. 12. 2026", 14, 346, 304, Ink);
                Text(g, "Do:", 14, 486, 304, Ink2); Box(g, 522, 298, 130, 30, Paper, edge, 4); Text(g, "2. 1. 2027", 14, 532, 304, Ink);
                Box(g, 300, 340, 580, 36, Color.FromArgb(248, 250, 252), Line, 4);
                Text(g, "Jsem mimo kancelář, e-maily si přečtu po návratu.", 13, 310, 349, Ink2);
                Check("Odpovídat i lidem mimo organizaci", 410, false);
                Check("Přeposílat zprávy zástupci", 440, false);
                Check("Zvuk při nové zprávě", 470, true);
                Box(g, 690, 516, 100, 36, Blue, null, 6); Text(g, "Uložit", 15, 716, 524, Color.White, true);
                Box(g, 800, 516, 100, 36, Paper, edge, 6); Text(g, "Zrušit", 15, 826, 524, Ink);
            }
            s.Mark("block", 280, 240, 620, 150); s.Mark("toggle", 300, 258, 46, 24); s.Mark("save", 690, 516, 100, 36);
            return s;
        }

        public static Bitmap Crop(DemoScreen s) => Raster.Copy(s.Bmp, s.Crop);

        // ---- co bude dál mimo editor ----
        static Bitmap Window(string title, Color bar, out Graphics g, int w = 880, int h = 560)
        {
            var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            g = Begin(b);
            g.Clear(Color.Transparent);
            Box(g, 0, 0, w - 1, h - 1, Paper, Color.FromArgb(148, 163, 184), 10);
            using (var p = Round(new RectangleF(0, 0, w - 1, 46), 10)) using (var br = new SolidBrush(bar)) g.FillPath(br, p);
            Fill(g, bar, 0, 30, w - 1, 16);
            Text(g, title, 16, 20, 12, Color.White, true);
            return b;
        }

        static void Picture(Graphics g, Bitmap img, RectangleF max)
        {
            float k = Math.Min(max.Width / img.Width, max.Height / img.Height);
            var r = new RectangleF(max.X, max.Y, img.Width * k, img.Height * k);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(img, r);
            using (var p = new Pen(Line)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }

        /// <summary>Nová zpráva (obecný mail, žádná značka): Komu, Předmět, text a vložený obrázek.</summary>
        public static Bitmap Mail(Bitmap img, string to, string subject, string body)
        {
            var b = Window("Nová zpráva", Color.FromArgb(51, 78, 134), out var g);
            using (g)
            {
                Box(g, 20, 58, 96, 30, Blue, null, 5); Text(g, "Odeslat", 14, 38, 64, Color.White, true);
                Text(g, "Komu:", 14, 140, 64, Ink2); Text(g, to, 14, 200, 64, Ink);
                using (var p = new Pen(Line)) { g.DrawLine(p, 20, 98, 860, 98); g.DrawLine(p, 20, 134, 860, 134); }
                Text(g, "Předmět:", 14, 20, 106, Ink2); Text(g, subject, 14, 100, 106, Ink, true);
                Wrap(g, body, 15, new RectangleF(20, 146, 840, 90), Ink);
                Picture(g, img, new RectangleF(20, 240, 560, 300));
            }
            return b;
        }

        /// <summary>Chat s kolegyní: moje zpráva s obrázkem, její odpověď.</summary>
        public static Bitmap Chat(Bitmap img, string mine, string reply)
        {
            var b = Window("Chat · Jana (kolegyně)", Color.FromArgb(76, 59, 140), out var g);
            using (g)
            {
                Fill(g, Color.FromArgb(245, 243, 255), 1, 47, 877, 512);
                Box(g, 300, 66, 560, 44, Color.FromArgb(221, 214, 254), null, 14); Text(g, mine, 15, 318, 78, Ink);
                Picture(g, img, new RectangleF(420, 120, 440, 320));
                Box(g, 20, 470, 300, 44, Paper, Line, 14); Text(g, reply, 15, 38, 482, Ink);
            }
            return b;
        }

        /// <summary>Požadavek pro správce webu: úkoly a obrázek.</summary>
        public static Bitmap Ticket(Bitmap img, string title, string[] todo)
        {
            var b = Window(title, Color.FromArgb(22, 101, 52), out var g);
            using (g)
            {
                for (int i = 0; i < todo.Length; i++)
                {
                    using (var p = new Pen(Ink2, 1.5f)) g.DrawRectangle(p, 24, 66 + i * 30, 15, 15);
                    Text(g, todo[i], 15, 48, 63 + i * 30, Ink);
                }
                Picture(g, img, new RectangleF(24, 76 + todo.Length * 30, 560, 380 - todo.Length * 30));
            }
            return b;
        }

        /// <summary>Stránka příručky oddělení: nadpis, kroky a vložený obrázek.</summary>
        public static Bitmap Manual(Bitmap img, string title, string[] steps)
        {
            var b = Window("Příručka oddělení – dokument", Color.FromArgb(30, 64, 120), out var g);
            using (g)
            {
                using (var br = new SolidBrush(Color.FromArgb(226, 232, 240))) g.FillRectangle(br, 1, 47, 877, 512);
                Box(g, 110, 60, 660, 488, Paper, Line, 2);
                Text(g, title, 20, 140, 76, Ink, true);
                for (int i = 0; i < steps.Length; i++) Text(g, (i + 1) + ". " + steps[i], 14, 140, 114 + i * 24, Ink);
                Picture(g, img, new RectangleF(140, 124 + steps.Length * 24, 600, 408 - steps.Length * 24));
            }
            return b;
        }

        /// <summary>Mřížka s nadpisem: úvod (obrazovky případů) a konec (hotové obrázky). Do 4 kusů 2 × 2, pět a šest ve 3 sloupcích;
        /// neúplná řada je vycentrovaná.</summary>
        public static Bitmap Grid(string heading, IList<Bitmap> imgs, IList<string> labels)
        {
            var b = new Bitmap(900, 580, PixelFormat.Format32bppArgb);
            using (var g = Begin(b))
            {
                g.Clear(Color.Transparent);
                Box(g, 0, 0, 899, 579, Color.FromArgb(22, 33, 59), null, 14);
                Text(g, heading, 24, 30, 18, Color.White, true);
                int n = Math.Min(imgs.Count, 6), cols = n <= 4 ? 2 : 3, gap = cols == 2 ? 20 : 15;
                float cw = (840f - (cols - 1) * gap) / cols, ch = 236;
                for (int i = 0; i < n; i++)
                {
                    int row = i / cols, inRow = Math.Min(cols, n - row * cols);
                    float x = 30 + (i % cols) * (cw + gap) + (cols - inRow) * (cw + gap) / 2, y = 70 + row * 252;
                    Box(g, x, y, cw, ch, Color.FromArgb(37, 52, 87), null, 10);
                    Picture(g, imgs[i], new RectangleF(x + 10, y + 10, cw - 20, 186));
                    Box(g, x + 10, y + 204, 24, 24, Color.FromArgb(255, 138, 61), null, 12);
                    Text(g, (i + 1).ToString(), 15, x + 16, y + 206, Color.White, true);
                    float px = 15, room = cw - 50;                     // popisek se musí vejít vedle čísla: jinak menší písmo
                    for (; px > 10; px -= 0.5f) using (var f = F(px)) if (Measure(g, labels[i], f) <= room) break;
                    Text(g, labels[i], px, x + 42, y + 206 + (15 - px) * 0.6f, Color.White);
                }
            }
            return b;
        }
    }
}
