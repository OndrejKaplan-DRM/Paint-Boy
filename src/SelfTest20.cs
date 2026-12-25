// Zkouška 1.3: tisk ve Windows na tiskárnu „Microsoft Print to PDF“ (soubor zůstane mezi výsledky CI) a náhled. V Linuxu bez tiskárny
// se zkouší jen rozložení na stránky (tests/Tests.cs).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        /// <summary>Dlouhá stránka z vodorovných pruhů po 40 bodech, každý jinou barvou: po složení stránek jde poznat, že nic nechybí a nic není dvakrát.</summary>
        static Bitmap Stripes(int w, int n)
        {
            var b = Raster.New(w, n * 40, Color.White);
            using (var g = Graphics.FromImage(b)) for (int i = 0; i < n; i++) using (var c = new SolidBrush(StripeColor(i))) g.FillRectangle(c, 0,
                i * 40, w, 40);
            return b;
        }
        static Color StripeColor(int i) => Color.FromArgb(40 + i * 97 % 180, 40 + i * 53 % 180, 40 + i * 151 % 180);

        static void Printing()
        {
            if (!IsWin) return;
            string pdf = PrinterSettings.InstalledPrinters.Cast<string>().FirstOrDefault(p => p.Contains("Print to PDF"));
            Need("CI: tiskárna do PDF je ve Windows k dispozici", pdf != null,
                string.Join(", ", PrinterSettings.InstalledPrinters.Cast<string>()) + " · výchozí " + new PrinterSettings().PrinterName);
            if (pdf == null) return;
            var (common, show, ask) = (Dialogs.CommonHook, Dialogs.ShowHook, Dialogs.AskHook); string asked = "";
            try
            {
                Dialogs.AskHook = (t, b) => { asked += t; return DialogResult.OK; };
                (string status, int pages, int wide, long size, double ms) Print(string name, Action<PrinterSettings> more = null)
                {
                    string file = Path.Combine(dir, name); File.Delete(file);
                    Dialogs.CommonHook = d =>
                    {
                        var p = ((PrintDialog)d).PrinterSettings; p.PrinterName = pdf; p.PrintToFile = true; p.PrintFileName = file; more?.Invoke(p);
                        return DialogResult.OK;
                    };
                    var sw = Stopwatch.StartNew(); F.Commands["print"].Run(); double ms = sw.Elapsed.TotalMilliseconds; string status = F.StatusText;
                    long size = -1;
                    for (int i = 0; i < 100; i++)
                    {
                        Pump(); System.Threading.Thread.Sleep(200); long now = File.Exists(file) ? new FileInfo(file).Length : 0;
                        if (now > 0 && now == size) break; size = now;
                    }
                    string raw = "";
                    try
                    {
                        raw = Encoding.GetEncoding(28591).GetString(File.ReadAllBytes(file));
                    }
                    catch (IOException) { /* soubor ještě drží tiskárna: počet stran vyjde 0 a zkouška padne */ }
                    return (status, Regex.Matches(raw, @"/Type\s*/Page\b").Count, Regex.Matches(raw, @"/Width\s+(\d+)").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)).DefaultIfEmpty().Max(), size, ms);
                }
                // dlouhá stránka
                F.SetDoc(new Doc(Stripes(1000, 150))); var a = Print("tisk-dlouhy.pdf");
                Need("tisk dlouhé stránky: rozdělí se na víc stran", asked == "" && a.pages >= 4 && a.size > 2000 && a.status.Contains($"({a.pages} stran"),
                    $"{a.status}; v souboru {a.pages} stran, {a.size / 1024} kB, {a.ms:0} ms {asked}");
                var some = Print("tisk-strana2.pdf", p => { p.PrintRange = PrintRange.SomePages; p.FromPage = 2; p.ToPage = 3; });
                Need("tisk vybraných stran 2 až 3", some.pages == 2 && some.status.Contains("(2 strany)"), $"{some.status}; v souboru {some.pages}");
                // běžný snímek obrazovky
                F.SetDoc(new Doc(Raster.New(1920, 1080, Color.White))); FakeScreen(D.Bmp);
                var shot = Print("tisk-snimek.pdf");
                Need("tisk snímku 1920 × 1080 na jednu stranu na šířku, bez ztráty bodů", shot.pages == 1 && shot.size > 2000 &&
                    !shot.status.Contains("stran") && shot.wide == 1920,
                    $"{shot.status}; stran {shot.pages}, šířka obrázku v souboru {shot.wide}, {shot.size / 1024} kB, {shot.ms:0} ms");
                PrintedPages(pdf);
                Dialogs.ShowHook = d =>
                {
                    d.Show(F); for (int i = 0; i < 20; i++) { Pump(); System.Threading.Thread.Sleep(50); } ShotForm(d, "nahled-tisku.png"); d.Hide();
                    return DialogResult.Cancel;
                };
                F.SetDoc(new Doc(Stripes(1000, 150))); F.Commands["preview"].Run(); Pump();
                Need("náhled tisku se otevře bez chyby", asked == "", asked);
            }
            finally { (Dialogs.CommonHook, Dialogs.ShowHook, Dialogs.AskHook) = (common, show, ask); D.MarkSaved(); }
        }

        /// <summary>Stránky tak, jak je dostane tiskárna: každý pruh dlouhé stránky je na papíře právě jednou, celý a ve správném pořadí.</summary>
        static void PrintedPages(string printer)
        {
            const int n = 150; var pc = new PreviewPrintController { UseAntiAlias = false }; var seen = new List<(int i, int rows)>(); string sizes = "";
            bool inside = true;
            using (var img = Stripes(1000, n))
            using (var pd = MainForm.PrintJob(img, "pruhy", 96, null))
            {
                pd.PrinterSettings.PrinterName = printer; pd.PrintController = pc; pd.Print();
                foreach (var page in pc.GetPreviewPageInfo())
                    using (var b = Raster.New(page.PhysicalSize.Width * 2, page.PhysicalSize.Height * 2, Color.White))
                    {
                        using (var g = Graphics.FromImage(b)) g.DrawImage(page.Image, 0, 0, b.Width, b.Height);
                        sizes += $"{page.PhysicalSize.Width}×{page.PhysicalSize.Height} ";
                        inside &= Same(Raster.Pixel(b, b.Width / 2, 90), Color.White) && Same(Raster.Pixel(b, 90, b.Height / 2), Color.White) &&
                            Same(Raster.Pixel(b, b.Width - 90, b.Height / 2), Color.White) && Same(Raster.Pixel(b, b.Width / 2, b.Height - 90), Color.White);
                        for (int y = 0; y < b.Height; y++)
                        {
                            var c = Raster.Pixel(b, b.Width / 2, y); int i = Enumerable.Range(0, n).FirstOrDefault(k => Near(c, StripeColor(k)) );
                            if (!Near(c, StripeColor(i))) continue;
                            if (seen.Count > 0 && seen[seen.Count - 1].i == i) seen[seen.Count - 1] = (i, seen[seen.Count - 1].rows + 1); else seen.Add((i, 1));
                        }
                    }
            }
            // na švu dvou pruhů vyjde řádek smíchané barvy, která může připomínat jiný pruh: jednotlivé řádky se nepočítají, půlky pruhu z konce a začátku stránky patří k sobě
            var bars = new List<(int i, int rows)>();
            foreach (var s in seen.Where(s => s.rows > 2)) if (bars.Count > 0 && bars[bars.Count - 1].i == s.i) bars[bars.Count - 1] = (s.i,
                bars[bars.Count - 1].rows + s.rows); else bars.Add(s);
            seen = bars;
            bool order = seen.Count == n && seen.Select((s, k) => s.i == k).All(ok => ok);
            int least = seen.Count == 0 ? 0 : seen.Min(s => s.rows), most = seen.Count == 0 ? 0 : seen.Max(s => s.rows);
            Need("na papíře je každý kus dlouhé stránky právě jednou, ve správném pořadí a stejně velký, okraje zůstanou bílé", order && inside &&
                most - least <= 4, $"{seen.Count} pruhů z {n}, výška {least} až {most}, stránky {sizes}");
        }
        static bool Near(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) <= 9;
    }
}
