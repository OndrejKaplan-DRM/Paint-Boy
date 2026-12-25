// Hledání příkazů (1.0, Ctrl+F a Nápověda): napiš pár písmen a Enter spustí příkaz, zvolí nástroj nebo tvar z galerie. Každá funkce je
// tak dohledatelná, i když není na liště ani v panelu (směr „primitivní“: na očích jen každodenní věci). Bez diakritiky, slova
// v libovolném pořadí, k tomu běžná lidová slova („rozmazat“, „screenshot“, „začernit“), která v názvech příkazů nejsou.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PaintBoy.UI
{
    static class CommandSearch
    {
        /// <summary>Slova, která lidé hledají a v názvu příkazu nejsou (klíč = id příkazu). Zkouška hlídá, že každý klíč existuje.</summary>
        public static readonly Dictionary<string, string> Synonyms = new Dictionary<string, string>
        {
            ["t.select"] = "oznacit presunout posunout kus obrazku",
            ["t.redact"] = "rozmazat rozmazani blur pixelace zacernit zakryt anonymizovat anonymizace schovat citlive udaje rodne cislo heslo cenzura mozaika",
            ["t.spotlight"] = "ztmavit okoli zvyraznit reflektor fokus zamereni",
            ["t.highlighter"] = "fixa marker podtrhnout zluta zvyraznit",
            ["t.arrow"] = "ukazatel smer ukazat",
            ["t.number"] = "krok kroky poradi postup cislovani cislovat navod",
            ["t.rect"] = "ramecek ctverec ohranicit cerveny oramovat",
            ["t.ellipse"] = "kruh krouzek kolecko zakrouzkovat",
            ["t.text"] = "psat napsat popis komentar pismo font",
            ["t.title"] = "napis wordart velky",
            ["t.bubble"] = "komentar poznamka callout popisek",
            ["t.crop"] = "orezat vyriznout uriznout",
            ["t.eraser"] = "smazat vymazat gumovat mazani",
            ["t.fill"] = "vyplnit kybl plechovka zalit kyblik",
            ["t.picker"] = "nabrat barvu pipeta zjistit barvu",
            ["t.pencil"] = "kreslit rukou cmarat",
            ["t.stamp"] = "ikona symbol razitko hvezda",
            ["t.ok"] = "ano spravne odskrtnout zelena",
            ["t.wrong"] = "ne chyba x cervena",
            ["newwin"] = "druhe okno dalsi instance vedle sebe porovnat",
            ["open"] = "nacist soubor vic obrazku najednou",
            ["openin"] = "picsviewer ocr pdf precist text prohlizec poslat predat otevrit v",
            ["capture"] = "screenshot snimek printscreen prtsc sejmout vystrizek okno",
            ["capturelong"] = "screenshot snimek rolovani scrollovat scroll posouvani cela webova stranka dlouhy dokument", ["capturelast"] = "screenshot snimek znovu opakovat stejna oblast", ["capturedelay"] = "screenshot snimek casovac odpocet menu bublina za chvili pozdeji",
            ["border"] = "okraj oramovat obrys linka kolem ohraniceni",
            ["capturefull"] = "screenshot snimek printscreen monitor",
            ["globalcapture"] = "screenshot printscreen prtsc klavesa snimek",
            ["save"] = "ulozeni nova verze", ["saveas"] = "png jpg gif format prevest export", ["saveover"] = "prepsat original nahradit",
            ["undiscard"] = "obnovit ztraceny smazany neulozeny zapomnel jsem ulozit zpet",
            ["done"] = "odeslat poslat mail chat dokoncit",
            ["copy"] = "kopie schranka", ["copyall"] = "kopie schranka", ["paste"] = "schranka vlozeni", ["pastenew"] = "schranka",
            ["resize"] = "zmensit zvetsit procenta rozmer pixely mensi vetsi rozliseni",
            ["canvas"] = "okraj pridat misto rozsirit papir",
            ["trim"] = "bile odriznout ramecek", ["cropsel"] = "vyriznout zmensit",
            ["rotr"] = "natocit", ["rotl"] = "natocit", ["rotangle"] = "natocit narovnat sikmo", ["rot180"] = "natocit vzhuru nohama",
            ["fliph"] = "zrcadlit otocit prevratit", ["flipv"] = "zrcadlit otocit prevratit",
            ["gray"] = "cernobile sede bez barev", ["invert"] = "negativ prevratit barvy",
            ["props"] = "rozliseni velikost cm informace o obrazku", ["settings"] = "volby moznosti predvolby konfigurace slozka jmeno souboru", ["allsettings"] = "volby moznosti pokrocile predvolby konfigurace vse",
            ["print"] = "tisknout tiskarna papir a4", ["outdir"] = "kde je ulozene ulozeno najit soubor",
            ["keys"] = "pomoc help navod", ["shortcuts"] = "zmenit klavesu premapovat klavesnice",
            ["tutorial"] = "navod jak na to video ukazka zaciname", ["symbol"] = "znak alfa beta stupen mikro omega specialni znaky", ["bold"] = "tucne bold silne pismo", ["italic"] = "kurziva sikme pismo italic",
            ["undo"] = "vratit chyba krok zpatky", ["redo"] = "vpred", ["restore"] = "vratit", ["history"] = "kroky panel",
            ["gallery"] = "tvary panel", ["more"] = "paleta odstin", ["custom"] = "rgb hex odstin michat", ["swap"] = "vymenit popredi pozadi",
            ["fit"] = "cely obrazek zoom", ["actual"] = "zoom sto procent skutecna velikost", ["zoomin"] = "zvetsit lupa", ["zoomout"] = "zmensit lupa",
            ["duplicate"] = "kopie zdvojit klonovat", ["reedit"] = "zmenit opravit text", ["about"] = "verze licence autor", ["exit"] = "zavrit ukoncit vypnout",
        };

        /// <summary>Malá písmena bez diakritiky, vše ostatní než písmena, číslice a „+“ jako mezera.</summary>
        public static string Fold(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char ch in s.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(ch) || ch == '+' ? char.ToLowerInvariant(ch) : ' ');
            }
            return sb.ToString();
        }

        static string Words(string s) => " " + string.Join(" ", Fold(s).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) + " ";

        /// <summary>Slovo dotazu proti textu: 3 = celé slovo, 2 = začátek slova, 1 = začátek bez koncovky (delší slova: „otočení“ najde
        /// „otočit“, „začernění“ najde „začernit“), 0 = nic.</summary>
        static int Hit(string hay, string w)
        {
            if (hay.Contains(" " + w + " ")) return 3;
            if (hay.Contains(" " + w)) return 2;
            return w.Length >= 6 && hay.Contains(" " + w.Substring(0, Math.Max(4, w.Length - 3))) ? 1 : 0;
        }

        /// <summary>Příkazy, které pasují na dotaz, od nejlepšího: každé slovo dotazu musí najít začátek slova v názvu, v lidových slovech,
        /// ve skupině nebo v klávese. Prázdný dotaz vrátí všechno v pořadí nabídek.</summary>
        public static List<Cmd> Find(IEnumerable<Cmd> all, string query, int max = 12)
        {
            var words = Fold(query).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return all.Take(max).ToList();
            var scored = new List<(Cmd c, int score, int order)>();
            int n = 0;
            foreach (var c in all)
            {
                string name = Words(c.Text), other = Words(Synonyms.TryGetValue(c.Id, out var s) ? s : ""), rest = Words(c.Group + " " + c.AllKeys);
                int score = 0; bool every = true;
                foreach (var w in words)
                {
                    int a = Hit(name, w), b = Hit(other, w), g = Hit(rest, w);
                    int best = Math.Max(a * 4, Math.Max(b * 3, g));
                    if (best == 0) { every = false; break; }
                    score += best;
                }
                n++;
                if (!every) continue;
                if (name.StartsWith(" " + words[0])) score += 4;
                if (c.Tool != null) score += 2;                         // nástroj je častější cíl než stejně pojmenovaná varianta z galerie
                scored.Add((c, score, n));
            }
            return scored.OrderByDescending(x => x.score).ThenBy(x => x.order).Select(x => x.c).Take(max).ToList();
        }

        /// <summary>Okno hledání. Vrací zvolený příkaz (null = Esc); spustí ho až volající, po zavření okna.</summary>
        public static Cmd Ask(IWin32Window owner, IEnumerable<Cmd> all, string initial = "")
        {
            using (var d = new SearchForm(all.ToList(), initial))
                return Dialogs.Show(d, owner) == DialogResult.OK ? d.Chosen : null;
        }
    }

    /// <summary>Hledací pole a seznam: ikona, název, skupina a klávesa; šipky vybírají, Enter nebo klik spustí.</summary>
    sealed class SearchForm : Form
    {
        readonly List<Cmd> all;
        List<Cmd> hits = new List<Cmd>();
        readonly TextBox box;
        readonly ListBox list;
        readonly Label hint;
        public Cmd Chosen { get; private set; }
        public IReadOnlyList<Cmd> Hits => hits;

        public SearchForm(List<Cmd> cmds, string initial)
        {
            all = cmds;
            Text = "Najít příkaz"; Font = Ui.Font; BackColor = Theme.Paper; ClientSize = Ui.Sz(560, 440);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent; KeyPreview = true;
            int pad = Ui.S(12), w = ClientSize.Width - 2 * pad;
            box = new TextBox { Location = new Point(pad, pad), Width = w, BorderStyle = BorderStyle.FixedSingle, Font = new Font(Ui.Font.FontFamily, Ui.Font.Size * 1.25f), Text = initial };
            hint = new Label { AutoSize = false, Location = new Point(pad, ClientSize.Height - Ui.S(30)), Size = new Size(w, Ui.S(20)), ForeColor = Theme.Ink2 };
            int top = box.Bottom + Ui.S(8);
            list = new ListBox { Location = new Point(pad, top), Size = new Size(w, hint.Top - Ui.S(6) - top), IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = Ui.S(27), BorderStyle = BorderStyle.FixedSingle };
            list.DrawItem += DrawRow;
            list.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left && list.IndexFromPoint(e.Location) >= 0) Accept(); };
            box.TextChanged += (s, e) => Refill();
            Controls.AddRange(new Control[] { box, list, hint });
            Refill();
            Shown += (s, e) => { box.Focus(); box.SelectAll(); };
        }

        public string Query { get => box.Text; set => box.Text = value; }

        void Refill()
        {
            hits = CommandSearch.Find(all, box.Text, 200);
            list.BeginUpdate(); list.Items.Clear(); list.Items.AddRange(hits.Select(c => (object)c.Text).ToArray()); list.EndUpdate();
            if (hits.Count > 0) list.SelectedIndex = 0;
            hint.Text = hits.Count == 0 ? "Nic takového Paint-Boy neumí. Zkus jiné slovo." : "Piš klidně bez háčků: „rozmazat“, „otočit“, „dpi“ · Enter nebo klik spustí · Esc zavře";
        }

        /// <summary>Zvolí označený řádek; příkaz, který teď nejde (není výběr), řekne proč a okno nechá.</summary>
        public void Accept()
        {
            int i = list.SelectedIndex;
            if (i < 0 || i >= hits.Count) return;
            if (!hits[i].Enabled()) { hint.Text = $"„{hits[i].Text}“ teď nejde (chybí výběr, objekt nebo krok)."; return; }
            Chosen = hits[i];
            DialogResult = DialogResult.OK;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            int n = list.Items.Count, page = Math.Max(1, list.ClientSize.Height / list.ItemHeight - 1);
            int step = k == Keys.Down ? 1 : k == Keys.Up ? -1 : k == Keys.PageDown ? page : k == Keys.PageUp ? -page : 0;
            if (step != 0) { if (n > 0) list.SelectedIndex = Math.Max(0, Math.Min(n - 1, list.SelectedIndex + step)); return true; }
            if (k == Keys.Enter) { Accept(); return true; }
            if (k == Keys.Escape) { DialogResult = DialogResult.Cancel; return true; }
            return base.ProcessCmdKey(ref msg, k);
        }

        void DrawRow(object s, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= hits.Count) return;
            var c = hits[e.Index]; bool sel = (e.State & DrawItemState.Selected) != 0, on = c.Enabled();
            using (var b = new SolidBrush(sel ? Theme.AccentSoft : Theme.Paper)) e.Graphics.FillRectangle(b, e.Bounds);
            if (sel) using (var b = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(b, e.Bounds.X, e.Bounds.Y, Ui.S(3), e.Bounds.Height);
            int px = Ui.S(18), x = e.Bounds.X + Ui.S(10);
            var at = new Rectangle(x, e.Bounds.Y + (e.Bounds.Height - px) / 2, px, px);
            Bitmap img = c.Picture != null ? c.Picture(px) : c.Tool != null ? c.Tool.Image(px) : Glyphs.Has(c.Icon) ? Glyphs.Get(c.Icon, px) : null;
            if (img != null) e.Graphics.DrawImage(img, at);
            else if (!c.Swatch.IsEmpty) using (var b = new SolidBrush(c.Swatch)) { e.Graphics.FillRectangle(b, Rectangle.Inflate(at, -Ui.S(2), -Ui.S(2))); }
            x += px + Ui.S(10);
            string right = c.Group + (c.KeyText.Length > 0 ? "   " + c.KeyText : "");
            var fmt = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            int rw = Math.Min(e.Bounds.Width / 2, TextRenderer.MeasureText(right, Ui.Small).Width + Ui.S(12));
            TextRenderer.DrawText(e.Graphics, right, Ui.Small, new Rectangle(e.Bounds.Right - rw, e.Bounds.Y, rw - Ui.S(6), e.Bounds.Height), on ? Theme.Ink2 : Theme.Ink3, fmt | TextFormatFlags.Right);
            TextRenderer.DrawText(e.Graphics, c.Text, sel ? Ui.Bold : Ui.Font, new Rectangle(x, e.Bounds.Y, e.Bounds.Right - rw - x, e.Bounds.Height), on ? Theme.Ink : Theme.Ink3, fmt);
        }

        protected override void Dispose(bool disposing) { if (disposing) box.Font.Dispose(); base.Dispose(disposing); }
    }
}
