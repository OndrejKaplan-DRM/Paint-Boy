// Nápověda (F1): text zalomený na šířku okna, klávesy ve vlastním sloupci a hledání v nápovědě. Obsah se skládá ze
// skutečných nástrojů, příkazů a nastavených kláves, takže nemůže zastarat.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using PaintBoy.App;

namespace PaintBoy.UI
{
    sealed class HelpForm : Form
    {
        enum Kind { Title, Section, Group, Row, Text }

        /// <summary>Řádek nápovědy; Words = lidová slova navíc pro hledání (z hledání příkazů).</summary>
        sealed class Line { public Kind Kind; public string Key = "", Text = "", Words = ""; }

        readonly List<Line> lines = new List<Line>();
        readonly TextBox search;
        readonly RichTextBox box;

        public string Query { get => search.Text; set => search.Text = value; }
        public string Body => box.Text;

        public HelpForm(MainForm f)
        {
            Fill(f);
            Text = "Paint-Boy – nápověda"; Font = Ui.Font; BackColor = Theme.Paper; ShowInTaskbar = false; KeyPreview = true;
            if (f.Icon != null) Icon = f.Icon;
            var area = Screen.FromControl(f).WorkingArea;
            Size = new Size(Math.Min(Ui.S(820), area.Width), Math.Min(Ui.S(720), area.Height)); MinimumSize = Ui.Sz(420, 300);
            StartPosition = FormStartPosition.CenterParent;
            int pad = Ui.S(12);
            search = new TextBox { Dock = DockStyle.Top, BorderStyle = BorderStyle.FixedSingle };
            ShortcutPanel.Cue(search, "Hledat v nápovědě (třeba „šipka“, „uložit“ nebo „Ctrl+D“)");
            search.TextChanged += (s, e) => Refill();
            box = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Theme.Paper, ForeColor = Theme.Ink, DetectUrls = false, ScrollBars = RichTextBoxScrollBars.Vertical, TabStop = false };
            var gap = new Panel { Dock = DockStyle.Top, Height = Ui.S(8) };
            Padding = new Padding(pad, pad, Ui.S(4), Ui.S(4));
            Controls.Add(box); Controls.Add(gap); Controls.Add(search);
            Refill();
            Shown += (s, e) => search.Focus();
        }

        void Add(Kind kind, string key, string text, string words = "") => lines.Add(new Line { Kind = kind, Key = key, Text = text, Words = words });

        void Fill(MainForm f)
        {
            string K(string id) => f.Commands.TryGetValue(id, out var c) && c.Keys != Keys.None ? c.KeyText : "–";
            void Sec(string s) => Add(Kind.Section, "", s);
            void Row(string key, string text, string words = "") => Add(Kind.Row, key, text, words);

            Add(Kind.Title, "", "Paint-Boy – rychlé kreslení a popisky do snímků obrazovky");
            Row("Nejrychleji", $"Win+Shift+S (výstřižek Windows) → Paint-Boy (obrázek ze schránky se vloží sám) → ořez ({K("t.crop")}) → šipka ({K("t.arrow")}), bublina ({K("t.bubble")}) → Hotovo ({K("done")}): zkopíruje a uloží.");
            Row("Nevíš, kde co je?", $"{K("findcmd")} a napiš, co chceš udělat (rozmazat, zmenšit, razítko…). Průvodce ({Tutorial.Minutes}, pět typických případů): Nápověda → Průvodce ({K("tutorial")}).");
            Row("Nový obrázek", $"Hotovo ({K("done")}) a {K("save")} ho uloží bez dialogu do Stažené soubory\\{Output.FolderName} jako PaintBoyPic-datum.png; při zavření se Paint-Boy vždy zeptá.");
            Row("Otevřený soubor", $"Nikdy se nepřepíše sám: {K("save")} uloží vedle něj novou verzi (foto_v02.0.png). Přepsat ho jde jen příkazem Soubor → Uložit přes původní…, starý obsah pak je v Koši.");
            Row("Zahozený obrázek", "Vrátí ho Soubor → Vrátit zahozený obrázek (24 hodin).");
            Row("Výřez obrazovky", $"{K("globalcapture")} z jakéhokoli okna; klik vezme okno pod myší, tažení oblast. {K("capturelast")} vezme znovu stejné místo. Soubor → Další výřezy: dlouhá stránka (sama se posouvá a složí) a výřez se zpožděním (stihneš otevřít nabídku).");
            Row("Spuštění s Windows", $"Když ho zapneš ({K("settings")}), běží Paint-Boy schovaný a zavření okna ho jen schová; úplně ho ukončí Soubor → Konec.");
            Row("Víc obrázků najednou", $"Otevřít, přetažení do okna nebo Odeslat do v Průzkumníku; každý má vlastní okno, prázdné otevře {K("newwin")}.");
            Row("Další programy Boy", "Soubor → Otevřít v… předá obrázek PicsVieweru, OCR-boyi nebo PDF-boyi ze složky vedle.");
            Row("Nastavení", $"Klávesy: záložka Zkratky nahoře ({K("shortcuts")}). Ukládání a chování: {K("settings")}. Úplně všechny hodnoty: Soubor → Všechna nastavení…");

            Sec("Nástroje");
            foreach (var t in f.Tools) Row(f.ToolKeyText(t), $"{t.Name} – {t.Hint}", Synonyms("t." + t.Id));

            Sec("Příkazy");
            foreach (var g in f.Commands.Values.Where(c => c.Tool == null).GroupBy(c => c.Group))
            {
                Add(Kind.Group, "", g.Key);
                foreach (var c in g) Row(c.KeyText, c.Text + (c.Bound.Count > 1 ? " (také " + string.Join(", ", c.Bound.Skip(1).Select(Cmd.KeyName)) + ")" : ""), Synonyms(c.Id));
            }

            Sec("Myš a klávesy");
            Row("Tlačítka myši", "Levé = barva 1, pravé = barva 2 (u gumy naopak). Každý nástroj si pamatuje svou barvu 1 (šipka, rámeček, text…).");
            Row("Pravé na objektu", "U výběru a nástrojů objektů: Upravit, Kopie vedle, Do popředí, Smazat.");
            Row("Posun a zoom", "Ctrl+kolečko = zoom, kolečko = posun, Shift+kolečko = posun do stran, mezerník+táhnutí nebo prostřední tlačítko = posun.");
            Row($"{K("widthdown")} a {K("widthup")}", "Tenčí a silnější čára.");
            Row("Alt+1…9", "Rychlé barvy: 1 červená, 2 černá, 3 bílá, 4 žlutá, 5 zelená, 6 modrá.");
            Row("Shift při tažení", $"Vodorovně, svisle, po 15°, čtverec a kruh. {K("duplicate")} = kopie výběru nebo objektu kousek vedle.");
            Row("Esc, Enter, Del", "Esc položí objekt nebo zruší výběr, Enter položí, Del smaže, šipky posunou o 1 px (Shift 10 px).");
            Row("Psaní textu", $"Označ tažením myší, dvojklikem slovo, Shift+šipkami nebo {K("selectall")} všechno; {K("copy")}, {K("cut")} a {K("paste")} pak platí pro text, {K("undo")} vrací po slovech, Ctrl+šipky skáčou a Ctrl+Backspace maže po slovech, {K("bold")} tučně, {K("italic")} kurzíva. {K("copy")} bez označení text položí a zkopíruje celý obrázek.", "oznacit vybrat pismeno slovo kurzor");
            Row("Dvojklik", "Na text, bublinu, šipku nebo tvar ho otevře k úpravě (když přes něj nic dalšího nekreslíš).");
            Row("Okraj obrázku", "Táhla vpravo a dole od obrázku mění velikost plátna (šrafované se odřízne).");
            Row("Historie", "Klik na krok vrátí obrázek do toho stavu; když po návratu zpět nakreslíš něco nového, staré kroky jdou obnovit.");
            Row("Galerie vpravo", "Klik na rodinu použije naposledy zvolený tvar, šipka ▾ ukáže všechny (prohnuté šipky, mnohoúhelníky, nadpisy…).");
            Row("Šipka a čára", "Prostřední táhlo je prohne do oblouku (zpátky na přímku = zase rovná); u zvlněné táhlo nad vlnou mění výšku vln.");
            Row("Údaje dole", "Rozměr, DPI, velikost při tisku, počet barev, jméno a složka; klik na 1. řádek = vlastnosti, na 2. = otevře složku.");
            Row("Výběr a laso", "Díra po přesunu se vyplní barvou okolí (v liště jde přepnout na barvu 2).");
            Row("Mazání jedné barvy", "Guma v režimu „Jen barvu 1“, nebo výplň v režimu „Všude“ (nahradí barvu v celém obrázku).");
            Row("Přetažení ven", "Tlačítko se šipkou z rámečku na liště chyť a táhni do Outlooku, Teams nebo složky: přenese obrázek jako PNG.");
            Row("Po pádu", "Rozdělaná práce se průběžně zálohuje a Paint-Boy ji při dalším spuštění nabídne.");
            Row("Zakrytí", "Černé pole je bezpečné. Pixelace a rozmazání se u textu dají zpětně uhodnout (Depix).");
            Row("Soubor nastavení", Settings.FilePath + (Settings.Portable ? " (přenosně vedle programu)" : ""));
        }

        static string Synonyms(string id) => CommandSearch.Synonyms.TryGetValue(id, out var s) ? s : "";

        /// <summary>Nechá jen řádky, které obsahují začátky všech hledaných slov, a k nim jejich nadpisy.</summary>
        void Refill()
        {
            var words = CommandSearch.Fold(search.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var show = lines;
            if (words.Length > 0)
            {
                show = new List<Line>();
                Line section = null, group = null;
                foreach (var l in lines)
                {
                    if (l.Kind == Kind.Section) { section = l; group = null; continue; }
                    if (l.Kind == Kind.Group) { group = l; continue; }
                    string hay = " " + CommandSearch.Fold(l.Key + " " + l.Text + " " + l.Words + " " + group?.Text);
                    if (l.Kind != Kind.Row || !words.All(w => hay.Contains(" " + w))) continue;
                    if (section != null) { show.Add(section); section = null; }
                    if (group != null && !show.Contains(group)) show.Add(group);
                    show.Add(l);
                }
                if (show.Count == 0) show.Add(new Line { Kind = Kind.Text, Text = "Tohle v nápovědě není. Zkus jiné slovo." });
            }
            // Mono: RichTextBox s více písmy padá (Line.RecalculateLine přidá totéž písmo dvakrát), v Linuxu proto jen holý text
            if (Environment.OSVersion.Platform == PlatformID.Win32NT) box.Rtf = Rtf(show);
            else box.Text = string.Join("\n", show.Select(l => l.Kind == Kind.Row ? l.Key + "\t" + l.Text : l.Text));
            box.Select(0, 0);
        }

        // ---- zápis do RTF: sloupec kláves a předsazený text drží i při zalomení řádku ----
        static string Rtf(List<Line> show)
        {
            int size = (int)Math.Round(Ui.Font.Size * 2), column = (int)Math.Round(2100 * Ui.FontScale);   // půlbody a dvacetiny bodu
            string Color_(Color c) => $@"\red{c.R}\green{c.G}\blue{c.B};";
            var sb = new StringBuilder(@"{\rtf1\ansi\deff0{\fonttbl{\f0\fnil " + Ui.Font.Name + @";}}{\colortbl ;" + Color_(Theme.Ink) + Color_(Theme.Accent) + Color_(Theme.Ink2) + "}" + $@"\f0\fs{size}\cf1 ");
            foreach (var l in show)
            {
                switch (l.Kind)
                {
                    case Kind.Title: sb.Append($@"\pard\sa140\b\fs{size + 6} "); Escape(sb, l.Text); sb.Append($@"\b0\fs{size}\par "); break;
                    case Kind.Section: sb.Append($@"\pard\sb280\sa100\b\cf2\fs{size + 4} "); Escape(sb, l.Text); sb.Append($@"\b0\cf1\fs{size}\par "); break;
                    case Kind.Group: sb.Append(@"\pard\sb140\sa50\b "); Escape(sb, l.Text); sb.Append(@"\b0\par "); break;
                    case Kind.Text: sb.Append(@"\pard\sa50 "); Escape(sb, l.Text); sb.Append(@"\par "); break;
                    default:
                        sb.Append($@"\pard\li{column}\fi-{column}\tx{column}\sa50\cf3 "); Escape(sb, l.Key); sb.Append(@"\cf1\tab "); Escape(sb, l.Text); sb.Append(@"\par "); break;
                }
            }
            return sb.Append("}").ToString();
        }

        static void Escape(StringBuilder sb, string s)
        {
            foreach (char c in s)
                if (c == '\\' || c == '{' || c == '}') sb.Append('\\').Append(c);
                else if (c < 128) sb.Append(c);
                else sb.Append(@"\u").Append((short)c).Append('?');
        }

        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            if (k == Keys.Escape) { if (search.Text.Length > 0) search.Text = ""; else Close(); return true; }
            if (k == (Keys.Control | Keys.F)) { search.Focus(); search.SelectAll(); return true; }
            int scroll = k == Keys.PageDown ? 3 : k == Keys.PageUp ? 2 : k == Keys.Down ? 1 : k == Keys.Up ? 0 : -1;
            if (scroll >= 0 && search.Focused) { try { SendMessage(box.Handle, 0x115, (IntPtr)scroll, IntPtr.Zero); } catch { } return true; }   // WM_VSCROLL: listuje i s kurzorem v hledání
            return base.ProcessCmdKey(ref msg, k);
        }
    }
}
