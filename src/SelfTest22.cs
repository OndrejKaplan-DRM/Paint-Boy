// Zkouška 1.3 jen na přání v CI: skutečné programy řady Boy ze svých vydání. Paint-Boy je najde ve složce vedle, předá jim uložený
// obrázek a ony ho otevřou ve svém okně. Spouští se, jen když proměnná PAINTBOY_RADA ukazuje na složku s rozbalenými programy
// (build.yml, ruční spuštění s volbou „rada“); běžná zkouška cizí programy nespouští.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy
{
    static partial class SelfTest
    {
        /// <summary>Běžící kopie programu z dané složky (stejnojmenný program odjinud se nepočítá).</summary>
        static List<Process> Running(string exe) => Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe)).Where(p =>
        {
            try { return string.Equals(p.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }      // proces mezitím skončil nebo patří někomu jinému
        }).ToList();

        static void RealFamily()
        {
            string box = Environment.GetEnvironmentVariable("PAINTBOY_RADA");
            if (string.IsNullOrEmpty(box) || !IsWin) return;
            string old = Environment.GetEnvironmentVariable("PAINTBOY_SADA"); var hook = Suite.StartHook;
            string file = Path.Combine(dir, "můj sken řady.png"), next = Path.Combine(dir, "můj sken řady_v02.0.png");
            Environment.SetEnvironmentVariable("PAINTBOY_SADA", box); Suite.StartHook = null;
            try
            {
                using (var b = Raster.New(900, 600, Color.White)) { FakeScreen(b); ImageIO.Save(b, file, 90); }
                ulong original = FileHash(file); File.Delete(next);
                var tools = Suite.Tools(true);
                Need("CI: skutečné programy řady se najdou ve složce vedle", tools.Count >= 2 && tools.All(t => t.Problem == null),
                    string.Join(" · ", tools.Select(t => $"{t.Name} {t.Version} ({(t.Manifest ? "nastroj.json" : "podle jména")}) {t.Problem}")));
                foreach (var t in tools)
                {
                    F.Open(file, false); Scribble2();                    // neuložená úprava: předat se musí nová verze, ne stará podoba
                    var offer = Suite.Offers(file).FirstOrDefault(o => o.tool.Id == t.Id);
                    if (offer.tool == null) { Need($"{t.Name} nabízí otevření obrázku PNG", false, string.Join(", ", t.Verbs.Select(v => v.Id))); continue; }
                    File.Delete(next); var before = Running(t.Exe).Select(p => p.Id).ToList(); var sw = Stopwatch.StartNew(); string title = "";
                    bool sent = F.OpenInSuite(offer.tool, offer.verb); var mine = new List<Process>();
                    while (sent && sw.ElapsedMilliseconds < 60000)
                    {
                        Pump(); Thread.Sleep(200); mine = Running(t.Exe).Where(p => !before.Contains(p.Id)).ToList();
                        title = mine.Select(p => p.MainWindowTitle).FirstOrDefault(x => x.Contains("můj sken řady")) ?? "";
                        if (title != "") break;
                    }
                    double s = sw.Elapsed.TotalSeconds; for (int i = 0; i < 30; i++) { Pump(); Thread.Sleep(100); }
                    ShotScreen($"rada-{t.Id}.png");
                    Need($"Otevřít v…: {t.Name} {t.Version} otevře novou verzi obrázku a původní soubor zůstane", sent && title.Contains("_v02.0") &&
                        File.Exists(next) && FileHash(file) == original, $"okno „{title}“ za {s:0.0} s, sloveso {offer.verb.Id}, {F.StatusText}");
                    foreach (var p in mine) try { p.Kill(); p.WaitForExit(5000); } catch (InvalidOperationException) { /* už skončil sám */ }
                    D.MarkSaved();
                }
            }
            finally { Suite.StartHook = hook; Environment.SetEnvironmentVariable("PAINTBOY_SADA", old); Suite.Tools(true); D.MarkSaved(); }
        }

        /// <summary>Celá obrazovka tak, jak ji vidí člověk.</summary>
        static void ShotScreen(string name)
        {
            var r = System.Windows.Forms.SystemInformation.VirtualScreen;
            using (var b = Raster.New(r.Width, r.Height, Color.Black))
            {
                using (var g = Graphics.FromImage(b)) if (!ScreenBlt(g, r)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                b.Save(Path.Combine(dir, name), System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}
