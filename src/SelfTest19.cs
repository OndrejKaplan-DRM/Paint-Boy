// Zkouška 1.3: Ctrl+PrtSc, když je v Paint-Boyi otevřený dialog nebo otázka. Obrázek pod nimi se nesmí vyměnit (dialog by dál pracoval
// s výřezem, Uložit jako by ho zapsalo pod vybrané jméno), výřez dostane vlastní okno. Dialog i druhé okno jsou tu skutečné.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        static void CaptureOverDialog()
        {
            var (start, ask, show, common) = (Suite.StartHook, Dialogs.AskHook, Dialogs.ShowHook, Dialogs.CommonHook);
            var opened = new List<string>(); string asked = ""; bool region = F.HotkeyRegion, before = Settings.Bool("capture.hide");
            Suite.StartHook = (exe, args) => opened.Add(args);
            F.HotkeyRegion = false; Settings.Set("capture.hide", false);
            try
            {
                // skutečný dialog se svou smyčkou zpráv; klávesu a OK zastoupí časovač
                Dialogs.ShowHook = null; Dialogs.CommonHook = null;
                Dialogs.AskHook = (text, b) => DialogResult.No;      // otázka by znamenala, že se obrázek mění
                F.NewBlank(300, 200, Color.White); Scribble(); var doc = D; int step = 0; bool drop = true;
                using (var hand = new Timer { Interval = 250 })
                {
                    hand.Tick += (s, e) =>
                    {
                        var d = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f != F && f.Modal);
                        if (d == null) return;
                        if (step++ == 0)
                        {
                            var data = new DragEventArgs(new DataObject(DataFormats.FileDrop, new[] { Application.ExecutablePath + ".png" }), 0, 0, 0,
                                DragDropEffects.All, DragDropEffects.None);
                            typeof(MainForm).GetMethod("OnDragEnter", Hidden).Invoke(F, new object[] { data }); drop = data.Effect != DragDropEffects.None;
                            if (IsWin) F.SimulateHotkey(); else F.HotkeyCapture();
                        }
                        else if (opened.Count > 0 || step > 12) { hand.Stop(); Find<NumericUpDown>(d).Value = 50; d.DialogResult = DialogResult.OK; }
                    };
                    hand.Start(); F.Commands["resize"].Run(); hand.Stop();
                }
                Pump();
                Need("Ctrl+PrtSc nad otevřeným dialogem: obrázek pod ním zůstane, dialog doběhne na něm a výřez jde do vlastního okna", D == doc &&
                    D.Width == 150 && D.Height == 100 && opened.Count == 1 && opened[0].StartsWith("--shot "),
                    $"{(D == doc ? "stejný obrázek" : "JINÝ OBRÁZEK")} {D.Width} × {D.Height}, nových oken {opened.Count} {opened.FirstOrDefault()}");
                Need("otevřený dialog: soubor přetažený na okno pod ním se nevezme", !drop);

                // druhé okno je skutečný proces se stejnými argumenty
                if (opened.Count == 1) HandedParent(opened[0]);

                // otázka po předchozím výřezu ještě visí a přijde další Ctrl+PrtSc
                opened.Clear(); F.NewBlank(300, 200, Color.White); Scribble(); doc = D;
                Dialogs.AskHook = (text, b) => { asked += text.Split('\n')[0] + "|"; F.HotkeyCapture(); return DialogResult.Cancel; };
                F.HotkeyCapture(); Pump();
                Need("další Ctrl+PrtSc nad otázkou na uložení se neztratí: druhý výřez má vlastní okno, rozdělaný obrázek zůstal", D == doc &&
                    opened.Count == 1 && asked == "Tenhle obrázek ještě není uložený.|" &&
                    Discarded.List().Any(e => opened[0].Contains(Path.GetFileName(e.Image))), $"otázky {asked} nových oken {opened.Count}");

                // další okno nejde spustit: výřez se neztratí a Paint-Boy řekne, kde je
                asked = ""; Suite.StartHook = (exe, args) => throw new IOException("program nejde spustit");
                Dialogs.AskHook = (text, b) => { asked = text; return DialogResult.OK; };
                Dialogs.ShowHook = d => { F.HotkeyCapture(); return DialogResult.Cancel; };
                F.Commands["resize"].Run(); Pump();
                bool clip = false;
                try { using (var c = ImageIO.FromClipboard(out _)) clip = c != null &&
                    c.Width == SystemInformation.VirtualScreen.Width; } catch { }      // schránka nejde přečíst: clip zůstane false
                Need("další okno nejde spustit: výřez je ve schránce a hlášení to řekne", D == doc && asked.Contains("program nejde spustit") &&
                    (clip ? asked.Contains("Je ve schránce") : !IsWin), asked.Replace('\n', ' '));
            }
            finally
            {
                (Suite.StartHook, Dialogs.AskHook, Dialogs.ShowHook, Dialogs.CommonHook) = (start, ask, show, common);
                F.HotkeyRegion = region; Settings.Set("capture.hide", before);
                foreach (var e in Discarded.List()) e.Remove();
                D.MarkSaved();
            }
        }

        static void HandedParent(string args)
        {
            string sub = Path.Combine(dir, "vyrez-okno"), result = Path.Combine(sub, "vysledek.txt");
            Directory.CreateDirectory(sub); File.Delete(result);
            var kept = Discarded.List().FirstOrDefault(e => args.Contains(Path.GetFileName(e.Image)));
            ulong want = 0; if (kept != null) using (var b = ImageIO.Load(kept.Image, out _)) want = Raster.Hash(b);
            var psi = new ProcessStartInfo(Application.ExecutablePath, args + $" --selftest \"{sub}\"") { UseShellExecute = false };
            psi.EnvironmentVariables["PAINTBOY_ZKOUSKA_JEN"] = "vyrez";
            bool done; using (var p = Process.Start(psi)) done = WaitExit(p, 60);
            var row = File.Exists(result) ? File.ReadAllText(result, Encoding.UTF8).Split('\t') : new[] { "", "druhé okno výsledek nezapsalo" };
            Need("druhé okno výřez převezme: stejný do posledního bodu, neuložený (zavření se zeptá), dole řekne, co to je, a odložený soubor smaže", done &&
                kept != null && row[0] == want.ToString() && row[1].StartsWith("neuložený") && row[1].Contains("„Výřez obrazovky") && !File.Exists(kept.Image),
                $"{row[1]}, odložený soubor {(kept == null ? "nebyl" : File.Exists(kept.Image) ? "ZŮSTAL" : "pryč")}");
        }

        /// <summary>Druhý proces (PAINTBOY_ZKOUSKA_JEN=vyrez): zapíše, s jakým obrázkem začal.</summary>
        static void HandedChild()
        {
            bool asks = false; Dialogs.AskHook = (t, b) => { asks = true; return DialogResult.Cancel; };
            F.ConfirmClose(); Dialogs.AskHook = null;
            File.WriteAllText(Path.Combine(dir, "vysledek.txt"),
                $"{Raster.Hash(D.Bmp)}\t{(D.Fresh && D.Dirty && asks ? "neuložený" : "JAKO ULOŽENÝ")} {D.Width} × {D.Height}, „{F.StatusText}“", Encoding.UTF8);
            F.SkipSavePrompt = true; F.Close();
        }
    }
}
