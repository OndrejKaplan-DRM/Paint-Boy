// Běh na pozadí a úklid výstupů. Volba „Spouštět s Windows“ (Ondřej 2026-12-10, 1a): start s --hidden bez okna a bez ikony
// u hodin, Ctrl+PrtSc nebo další spuštění okno ukáže; zavření okna (X) ho po otázce na uložení jen schová, Soubor → Konec
// ukončí úplně. Úklid PaintBoyOut (2b) jednou denně, pár sekund po startu, ve vlastním vlákně.
using System;
using System.Threading;
using System.Windows.Forms;
using PaintBoy.App;

namespace PaintBoy.UI
{
    sealed partial class MainForm
    {
        bool stayHidden;        // okno se nesmí ukázat (start s Windows, nebo schované po zavření)
        bool quitting;          // Soubor → Konec: ukončit i na pozadí

        public bool InBackground => stayHidden && !Visible;

        protected override void SetVisibleCore(bool value)
        {
            if (stayHidden && value)
            {
                if (!IsHandleCreated) { CreateHandle(); BeginInvoke(new Action(BackgroundStart)); }
                value = false;
            }
            base.SetVisibleCore(value);
        }

        /// <summary>Start bez okna: klávesa výřezu, čekání na další spuštění, úklid.</summary>
        void BackgroundStart()
        {
            RegisterHotkeys();
            ListenForShow();
            ScheduleTidy();
        }

        void ListenForShow()
        {
            if (Resident.Owner) Resident.Listen(() => { try { BeginInvoke(new Action(ShowFromBackground)); } catch { } });      // okno se zrovna zavírá
        }

        /// <summary>Ukáže okno (z pozadí, ze zmenšení na liště) a dá ho dopředu.</summary>
        public void ShowFromBackground()
        {
            stayHidden = false;
            if (WindowState == FormWindowState.Minimized) WindowState = lastShown;
            Show(); Activate(); BringToFront();
        }

        /// <summary>Zavření okna na pozadí: uloží polohu okna, schová ho a nechá prázdný obrázek (paměť se uvolní).</summary>
        public void HideToBackground()
        {
            tool?.Commit();
            RememberWindow();
            stayHidden = true;
            Hide();
            NewBlank(Settings.Int("new.width"), Settings.Int("new.height"), System.Drawing.Color.White);
            doc.Scratch = true;
            GC.Collect();
            if (opt.SelfTestDir == null) Settings.Save();
        }

        void QuitCmd()
        {
            quitting = true;
            Close();
            if (!IsDisposed && Visible) quitting = false;     // Zrušit u otázky na uložení
        }

        /// <summary>Zaškrtnutí „Spouštět s Windows“ v Nastavení: zápis do Run a převzetí místa na pozadí.</summary>
        public void ApplyAutostart()
        {
            bool on = Settings.Bool("start.windows");
            bool ok = Autostart.Apply(on, Application.ExecutablePath);
            if (on) { if (Resident.TryOwn()) ListenForShow(); }
            else Resident.Release();
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            Status(!on ? "Paint-Boy se už nespouští s Windows"
                 : ok ? $"Paint-Boy se spustí s Windows schovaný; {cmds["globalcapture"].KeyText} půjde hned. Zavření okna ho jen schová, úplně ho ukončí Soubor → Konec."
                 : "Spouštění s Windows se nepodařilo zapsat");
        }

        // ---- zahozené obrázky: po 24 hodinách pryč (chvíli po startu a pak každou hodinu, ať to platí i při běhu na pozadí) ----
        System.Windows.Forms.Timer discardTimer;

        void ScheduleDiscardedCleanup()
        {
            if (discardTimer != null || opt.SelfTestDir != null || opt.ProbeFile != null) return;
            discardTimer = new System.Windows.Forms.Timer { Interval = 6000 };
            discardTimer.Tick += (s, e) => { discardTimer.Interval = 3600 * 1000; ThreadPool.QueueUserWorkItem(_ => Discarded.Clean(DateTime.Now)); };
            discardTimer.Start();
        }

        // ---- úklid složky výstupů ----
        System.Windows.Forms.Timer tidyTimer;

        void ScheduleTidy()
        {
            if (tidyTimer != null || opt.SelfTestDir != null || opt.ProbeFile != null || !Settings.Bool("out.tidy")) return;
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (Settings.Str("out.tidy.last") == today) return;
            tidyTimer = new System.Windows.Forms.Timer { Interval = 4000 };
            tidyTimer.Tick += (s, e) => { tidyTimer.Stop(); tidyTimer.Dispose(); tidyTimer = null; TidyNow(today); };
            tidyTimer.Start();
        }

        void TidyNow(string today)
        {
            Settings.Set("out.tidy.last", today); Settings.Save();
            string dir = Output.Dir, keep = doc?.Path;
            var t = new Thread(() =>
            {
                int n = 0;
                try { n = Tidy.Run(dir, DateTime.Now, keep); } catch { }      // úklid je služba navíc, zkusí se zase zítra
                if (n > 0) try { BeginInvoke(new Action(() => Status($"Úklid {Output.FolderName}: {n} starých obrázků v Koši (nad {Settings.Int("out.keep.count")} souborů nebo starší než {Settings.Int("out.keep.days")} dní)"))); } catch { }      // okno se zrovna zavírá
            }) { IsBackground = true };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }
    }
}
