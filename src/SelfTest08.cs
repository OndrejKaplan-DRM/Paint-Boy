// Zkouška průvodce ve skutečném okně (0.8, pátý případ 0.9): celý scénář zrychleně (všech pět případů, výsledné obrázky,
// snímky klíčových chvil i s ukazatelem a pruhem s popisem), délka scénáře a kapitol, příkaz v Nápovědě, nízké okno.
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
            Need("Nápověda → Průvodce (Shift+F1)", F.Commands.TryGetValue("tutorial", out var tc) && tc.Keys == (Keys.Shift | Keys.F1) &&
                tc.Items.OfType<ToolStripMenuItem>().Any());
            // nízké okno: panel přejde na 2 sloupce a musí se rozšířit (jinak je půlka nástrojů schovaná)
            var size0 = F.Size; var state0 = F.WindowState;
            F.WindowState = FormWindowState.Normal; Pump();
            for (int h = F.Height; h >= F.MinimumSize.Height && F.ToolBox.Columns < 2; h -= 30) { F.Height = h; Pump(); Pump(); }
            int cols = F.ToolBox.Columns, need = F.ToolBox.Tools.Select(x => F.ToolBox.CenterOf(x.Id)).Count(p => p.X >= F.ToolBox.Width ||
                p.Y >= F.ToolBox.Height);
            Need("nízké okno: panel nástrojů ve 2 sloupcích a všechny nástroje vidět", cols == 2 && need == 0,
                $"{cols} sl., šířka {F.ToolBox.Width}, mimo {need}");
            F.Size = size0; F.WindowState = state0; Pump(); Pump();
            F.NewBlank(800, 500, Color.White); D.MarkSaved();
            var t = new Tutorial(F, 0.03);
            string pending = null; TaskCompletionSource<bool> gate = null;
            var shots = new System.Collections.Generic.List<string>();
            t.Checkpoint = name => { pending = name; gate = new TaskCompletionSource<bool>(); return gate.Task; };
            // vstup do okna během průvodce (0.9 jen ručně): myš do lišt a nabídek spolkne filtr, klávesy kromě mezerníku, → a Esc okno
            string inputCheck = null; int dialogs = 0;
            var askHook = Dialogs.AskHook; var showHook = Dialogs.ShowHook; var commonHook = Dialogs.CommonHook;
            Dialogs.AskHook = (x, b) => { dialogs++; return DialogResult.Cancel; };
            Dialogs.ShowHook = d => { dialogs++; return DialogResult.Cancel; };
            Dialogs.CommonHook = d => { dialogs++; return DialogResult.Cancel; };
            void TryInput()
            {
                var menu = F.MainMenuStrip; IntPtr h = menu != null ? menu.Handle : F.Handle;
                var down = Message.Create(h, 0x0201, (IntPtr)1, (IntPtr)((10 << 16) | 20));           // WM_LBUTTONDOWN do nabídky
                var move = Message.Create(F.Canvas.Handle, 0x0200, IntPtr.Zero, (IntPtr)((50 << 16) | 50)); // WM_MOUSEMOVE nad plátnem
                var frame = Message.Create(F.Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);                   // WM_NCLBUTTONDOWN na titulek
                bool mDown = Application.FilterMessage(ref down), mMove = Application.FilterMessage(ref move), mFrame = Application.FilterMessage(ref frame);
                string toolBefore = F.CurrentTool?.Id; int steps = D.History.Steps.Count;
                var keys = new[] { Keys.P, Keys.Delete, Keys.Control | Keys.Z, Keys.Control | Keys.O, Keys.Control | Keys.N, Keys.Control | Keys.S, Keys.F1 };
                var passed = keys.Where(k => !F.KeyForTest(k)).ToList();
                Pump();
                inputCheck = (t.BlockingInput && mDown && mMove && !mFrame ? "mys-ok"
                    : $"mys: filtr {t.BlockingInput}, klik {mDown}, pohyb {mMove}, rámeček {mFrame}")
                    + (passed.Count == 0 ? " klavesy-ok" : " prošly klávesy " + string.Join(",", passed))
                    + (F.CurrentTool?.Id == toolBefore && D.History.Steps.Count == steps ? " stav-ok"
                        : $" nástroj {toolBefore}→{F.CurrentTool?.Id}, kroků {steps}→{D.History.Steps.Count}");
            }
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
                    if (name == "pruvodce-pripad1") TryInput();
                    gate.SetResult(true);
                }
            }
            Dialogs.AskHook = askHook; Dialogs.ShowHook = showHook; Dialogs.CommonHook = commonHook;
            times["pruvodce_zkouska_ms"] = sw.Elapsed.TotalMilliseconds;
            Need("průvodce: myš do nabídek a plátna spolkne, rámeček okna ne; klávesy kromě mezerníku, → a Esc nic nedělají; žádný dialog",
                inputCheck == "mys-ok klavesy-ok stav-ok" && dialogs == 0, (inputCheck ?? "kontrola neproběhla") + $", dialogů {dialogs}");
            var after = Message.Create(F.Handle, 0x0201, (IntPtr)1, IntPtr.Zero);
            Need("po průvodci myš zase chodí (filtr pryč)", !t.BlockingInput && !Application.FilterMessage(ref after));
            // nástroje mimo panel (křížek, zvýraznění oblasti) průvodce vybírá ze skutečné nabídky Nástroje a položku ukáže
            var offPanel = new[] { "wrong", "spotlight" };
            Need("průvodce: křížek a zvýraznění vybere z nabídky Nástroje (položka ukázaná a označená)",
                offPanel.All(x => F.ToolBox.CenterOf(x) == Point.Empty) && offPanel.All(x => t.MenuPicks.Contains(x + ":vybrana")) &&
                    t.MenuPicks.All(x => x.EndsWith(":vybrana"))
                && offPanel.All(x => shots.Contains("pruvodce-nabidka-" + x)), string.Join(" ", t.MenuPicks));
            times["pruvodce_s"] = t.ScheduledMs / 1000;
            Need("průvodce doběhl celý: úvod, 5 případů, konec", run.IsCompleted && t.Finished && t.Chapters.Count == Tutorial.Cases + 2 && !run.IsFaulted,
                string.Join(" | ", t.Chapters) + (run.IsFaulted ? " " + run.Exception?.InnerException?.Message : ""));
            Need("průvodce nenarazil na chybu (text v pruhu)", !(F.Controls.OfType<CaptionBar>().FirstOrDefault()?.Typed ?? "").Contains("narazil"));
            Need("průvodce: 5 hotových obrázků (každý s poznámkami)", t.Results.Count == Tutorial.Cases && t.Results.All(b => b.Width > 300),
                t.Results.Count.ToString());
            // délka: celek podle slibu v nabídce (2,5 min) a žádný případ výrazně delší než ostatní
            var ends = t.ChapterMs.Skip(1).Concat(new[] { t.ScheduledMs }).ToList();
            var len = t.ChapterMs.Select((a, i) => (ends[i] - a) / 1000).ToList();
            for (int i = 0; i < len.Count; i++) times["pruvodce_kapitola" + i + "_s"] = len[i];
            Need("průvodce trvá kolem 2,5 minuty (slib v nabídce)", t.ScheduledMs > 115000 && t.ScheduledMs < 165000 && Tutorial.PlannedSeconds == 150,
                (t.ScheduledMs / 1000).ToString("0") + " s");
            Need("průvodce: každý případ 15–40 s", len.Count == Tutorial.Cases + 2 && len.Skip(1).Take(Tutorial.Cases).All(x => x >= 15 && x <= 40),
                string.Join(" ", len.Select(x => x.ToString("0"))));
            Need("průvodce: snímky úvodu, případů, mailu, nabídek, příručky a konce", shots.Count >= 9, string.Join(" ", shots));
            Need("nabídka a titulek říkají délku průvodce stejně", F.Commands["tutorial"].Text.Contains(Tutorial.Minutes), F.Commands["tutorial"].Text);
            Need("po průvodci je okno zase k použití (pruh pryč, plátno povolené)", F.Canvas.Enabled && !F.Controls.OfType<CaptionBar>().Any());
            // případ 5: okolí ztmavené, zvýrazněný blok ve své barvě, červená čísla navrchu
            if (t.Results.Count == Tutorial.Cases)
            {
                var mb = TutorialScenes.Mailbox(); var blk = Rectangle.Round(mb.At["block"]); var menu = Rectangle.Round(mb.At["menu"]); mb.Bmp.Dispose();
                var r5 = t.Results[4];
                var inside = Raster.Pixel(r5, blk.Left + 300, blk.Top + 80); var outside = Raster.Pixel(r5, blk.Left + 300, blk.Bottom + 100);
                int red = 0;
                for (int y = menu.Top; y < menu.Bottom; y++) for (int x = menu.Right - 40; x < menu.Right; x++)
                {
                    var c = Raster.Pixel(r5, x, y); if (c.R > 190 && c.G < 80 && c.B < 80) red++;
                }
                Need("průvodce 5: okolí ztmavené, blok jasný, číslo 1 červené i na ztmaveném", inside.R > 240 && outside.R > 90 && outside.R < 135 && red > 80,
                    $"uvnitř {inside.R}, okolí {outside.R}, červených px {red}");
            }
            // zakrytí v případu 4 musí přikrýt celé rodné číslo: v oblasti čísla jen černá
            if (t.Results.Count >= 4)
            {
                var tab = TutorialScenes.Table(); var rcr = Rectangle.Round(tab.At["rc"]); tab.Bmp.Dispose();
                var inner = Rectangle.Inflate(rcr, -3, -3);
                int light = 0;
                for (int y = inner.Top; y < inner.Bottom; y++) for (int x = inner.Left; x < inner.Right; x++)
                {
                    var c = Raster.Pixel(t.Results[3], x, y); if (c.R > 60) light++;
                }
                Need("průvodce: zakrytí přikryje celé rodné číslo", light == 0, light + " světlých px v " + rcr);
            }
            for (int i = 0; i < t.Results.Count; i++) t.Results[i].Save(Path.Combine(dir, $"pruvodce-vysledek{i + 1}.png"), ImageFormat.Png);
            D.MarkSaved();
        }
    }
}
