// Zkouška 0.8 ve skutečném okně: celý průvodce zrychleně (všechny čtyři případy, výsledné obrázky, snímky klíčových chvil
// i s ukazatelem a pruhem s popisem), délka scénáře kolem 2 minut, příkaz v Nápovědě, nová ikona.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        static void Steps08()
        {
            Need("Nápověda → Průvodce (Shift+F1)", F.Commands.TryGetValue("tutorial", out var tc) && tc.Keys == (Keys.Shift | Keys.F1) && tc.Items.OfType<ToolStripMenuItem>().Any());
            // nízké okno: panel přejde na 2 sloupce a musí se rozšířit (jinak je půlka nástrojů schovaná)
            var size0 = F.Size; var state0 = F.WindowState;
            F.WindowState = FormWindowState.Normal; Pump();
            for (int h = F.Height; h >= F.MinimumSize.Height && F.ToolBox.Columns < 2; h -= 30) { F.Height = h; Pump(); Pump(); }
            int cols = F.ToolBox.Columns, need = F.ToolBox.Tools.Select(x => F.ToolBox.CenterOf(x.Id)).Count(p => p.X >= F.ToolBox.Width || p.Y >= F.ToolBox.Height);
            Need("nízké okno: panel nástrojů ve 2 sloupcích a všechny nástroje vidět", cols == 2 && need == 0, $"{cols} sl., šířka {F.ToolBox.Width}, mimo {need}");
            F.Size = size0; F.WindowState = state0; Pump(); Pump();
            F.NewBlank(800, 500, Color.White); D.MarkSaved();
            var t = new Tutorial(F, 0.03);
            string pending = null; TaskCompletionSource<bool> gate = null;
            var shots = new System.Collections.Generic.List<string>();
            t.Checkpoint = name => { pending = name; gate = new TaskCompletionSource<bool>(); return gate.Task; };
            var sw = Stopwatch.StartNew();
            var run = F.StartTutorial(t);
            while (!run.IsCompleted && sw.Elapsed.TotalSeconds < 120)
            {
                Application.DoEvents(); Thread.Sleep(5);
                if (pending != null)
                {
                    string name = pending; pending = null;
                    Application.DoEvents(); Thread.Sleep(60); Application.DoEvents();
                    ShotWindow(name + ".png", false); shots.Add(name);
                    gate.SetResult(true);
                }
            }
            times["pruvodce_zkouska_ms"] = sw.Elapsed.TotalMilliseconds;
            times["pruvodce_s"] = t.ScheduledMs / 1000;
            Need("průvodce doběhl celý: úvod, 4 případy, konec", run.IsCompleted && t.Finished && t.Chapters.Count == 6 && !run.IsFaulted,
                string.Join(" | ", t.Chapters) + (run.IsFaulted ? " " + run.Exception?.InnerException?.Message : ""));
            Need("průvodce: 4 hotové obrázky (každý s poznámkami)", t.Results.Count == 4 && t.Results.All(b => b.Width > 300), t.Results.Count.ToString());
            Need("průvodce trvá kolem 2 minut", t.ScheduledMs > 90000 && t.ScheduledMs < 150000, (t.ScheduledMs / 1000).ToString("0") + " s");
            Need("průvodce: snímky úvodu, případů, mailu, nabídky a konce", shots.Count >= 6, string.Join(" ", shots));
            Need("po průvodci je okno zase k použití (pruh pryč, plátno povolené)", F.Canvas.Enabled && !F.Controls.OfType<CaptionBar>().Any());
            // zakrytí v případu 4 musí přikrýt celé rodné číslo: v oblasti čísla jen černá
            if (t.Results.Count == 4)
            {
                var tab = TutorialScenes.Table(); var rcr = Rectangle.Round(tab.At["rc"]); tab.Bmp.Dispose();
                var inner = Rectangle.Inflate(rcr, -3, -3);
                int light = 0;
                for (int y = inner.Top; y < inner.Bottom; y++) for (int x = inner.Left; x < inner.Right; x++) { var c = Raster.Pixel(t.Results[3], x, y); if (c.R > 60) light++; }
                Need("průvodce: zakrytí přikryje celé rodné číslo", light == 0, light + " světlých px v " + rcr);
            }
            for (int i = 0; i < t.Results.Count; i++) t.Results[i].Save(Path.Combine(dir, $"pruvodce-vysledek{i + 1}.png"), ImageFormat.Png);
            D.MarkSaved();
        }
    }
}
