// Zkouška 0.6 ve skutečném okně: nejpoužívanější nástroje nahoře v panelu, prohnutí rovné šipky prostředním táhlem
// (Zpět nenechá zbytky), údaje o obrázku u palety, schování na pozadí a ukázání, ve Windows spouštění s Windows a Koš.
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        static bool IsWin => Environment.OSVersion.Platform == PlatformID.Win32NT;

        static void Steps06()
        {
            // panel: hned pod výběrem a ořezem šipka, číslo, zvýrazňovač, obdélník, text
            var panel = F.ToolBox.Tools.Select(t => t.Id).ToList();
            Need("panel: nahoře šipka, číslo v kruhu, zvýrazňovač, rámeček a text", panel.Skip(2).Take(5).SequenceEqual(MainForm.EverydayTools) &&
                panel.Take(2).SequenceEqual(new[] { "select", "crop" }),
                string.Join(" ", panel));

            // rovná šipka se prostředním táhlem prohne; Zpět vrátí pixely přesně
            F.NewBlank(800, 500, Color.White); D.MarkSaved();
            ulong before = Raster.Hash(D.Bmp);
            Use("arrow"); Drag(new PointF(200, 300), new PointF(600, 300));
            var arrow = (F.CurrentTool as ObjTool)?.Live as Model.LineObj;
            Need("rovná šipka má prostřední táhlo", arrow != null && arrow.Form == 0 && arrow.Handles().Any(h => h.Id == 2));
            DragHandle(2, 0, -120);
            Need("táhlo ohne šipku do oblouku (bez přepínání nástroje)", arrow != null && arrow.Form == 1 && Math.Abs(arrow.Bend) > 0.25f &&
                F.CurrentTool.Id == "arrow",
                arrow == null ? "nic" : arrow.Form + " / " + arrow.Bend + " / " + F.CurrentTool.Id);
            F.CurrentTool.Commit(); Pump();
            Need("prohnutá šipka je krok historie", D.History.Steps.Last().Label == "Prohnutá šipka", D.History.Steps.Last().Label);
            ShotWindow("sipka-prohnuta.png");
            F.Commands["undo"].Run(); Pump();
            Need("Zpět po prohnuté šipce nenechá zbytky", Raster.Hash(D.Bmp) == before);

            // údaje o obrázku vlevo dole u palety
            F.CountColorsNow(); Pump();
            string info = F.InfoText;
            Need("údaje dole: px, DPI, cm, barvy a kam se uloží", info.Contains("800 × 500 px") && info.Contains(" DPI · ") && info.Contains(" cm") &&
                info.Contains("1 barva") && info.Contains("Neuloženo"),
                info.Replace("\n", " | "));
            F.Commands["done"].Run(); Pump(); F.CountColorsNow(); Pump();
            info = F.InfoText;
            Need("po Hotovo údaje ukážou jméno, velikost souboru a složku", D.Path != null && info.Contains(Path.GetFileName(D.Path)) &&
                info.Contains(" kB · ") && info.Contains(Path.GetDirectoryName(D.Path)),
                info.Replace("\n", " | "));
            ShotWindow("okno-06.png");

            // schování na pozadí a ukázání (zavření okna při běhu na pozadí)
            F.HideToBackground(); Pump();
            Need("na pozadí: okno schované, prázdný obrázek", !F.Visible && F.InBackground && D.Scratch && D.Untouched);
            F.ShowFromBackground(); Pump();
            Need("z pozadí se okno zase ukáže", F.Visible && !F.InBackground);

            if (IsWin) BackgroundWindows();
            TidyCheck();
        }

        /// <summary>Spouštění s Windows: zápis do Run, místo na pozadí, další spuštění a Ctrl+PrtSc okno ukážou. Jména jen pro zkoušku.</summary>
        static void BackgroundWindows()
        {
            Autostart.ValueName = "PaintBoySelfTest";
            Resident.MutexName = @"Local\PaintBoy.SelfTest.Resident"; Resident.EventName = @"Local\PaintBoy.SelfTest.Show";
            try
            {
                Settings.Set("start.windows", true); F.ApplyAutostart();
                string run = Autostart.Current() ?? "";
                Need("spouštění s Windows: záznam v Run s --hidden a cestou k exe", run == Autostart.Command(Application.ExecutablePath) &&
                    Resident.Owner, run);
                F.HideToBackground(); Pump();
                Need("další spuštění Paint-Boye ukáže okno z pozadí", Resident.SignalShow() && WaitFor(() => F.Visible));
                F.HideToBackground(); Pump();
                F.HotkeyRegion = false; F.SimulateHotkey();
                bool shown = WaitFor(() => F.Visible && !D.Scratch);
                F.HotkeyRegion = true;
                Need("Ctrl+PrtSc z pozadí ukáže okno s výřezem", shown, D.Bmp.Size.ToString());
                D.MarkSaved();
            }
            finally
            {
                Settings.Set("start.windows", false); F.ApplyAutostart();
                Need("vypnutí smaže záznam v Run a pustí místo na pozadí", Autostart.Current() == null && !Resident.Owner);
                Autostart.ValueName = "PaintBoy";
            }
        }

        /// <summary>Čeká nejvýš čtyři vteřiny, až podmínka platí; po splnění ji už znovu nevolá.</summary>
        static bool WaitFor(Func<bool> cond)
        {
            for (int i = 0; i < 100; i++) { if (cond()) return true; Pump(); Thread.Sleep(40); }
            return false;
        }

        /// <summary>Úklid: staré obrázky Paint-Boye do Koše (ve Windows), cizí soubor zůstane; jinde se nemaže nic.</summary>
        static void TidyCheck()
        {
            string dir = Path.Combine(Path.GetTempPath(), "paintboy-tidy-" + Guid.NewGuid().ToString("N").Substring(0, 6));
            Directory.CreateDirectory(dir);
            var ours = Enumerable.Range(1, 4).Select(i => Path.Combine(dir, $"PaintBoyPic-2025010{i}-120000.png")).ToList();
            string foreign = Path.Combine(dir, "smlouva.png"), fresh = Path.Combine(dir, "PaintBoyPic-dnes.png");
            foreach (var p in ours.Concat(new[] { foreign, fresh })) { File.WriteAllBytes(p, new byte[] { 1, 2, 3 }); }
            foreach (var p in ours.Append(foreign)) File.SetLastWriteTime(p, DateTime.Now.AddDays(-300));
            int n = Tidy.Run(dir, DateTime.Now);
            if (IsWin)
                Need("úklid: staré obrázky Paint-Boye do Koše, nový a cizí soubor zůstanou", n == 4 && ours.All(p => !File.Exists(p)) && File.Exists(foreign) &&
                    File.Exists(fresh), n.ToString());
            else
                Need("úklid mimo Windows nic nemaže (Koš jen ve Windows)", n == -1 && ours.All(File.Exists));
            try { Directory.Delete(dir, true); } catch { }      // úklid zkoušky
        }
    }
}
