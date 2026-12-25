// Průvodce: příkaz Nápověda → Průvodce otevře samostatné okno Paint-Boye (--tutorial) s dočasnou kopií nastavení, takže
// rozdělaná práce, nastavení, schránka i složka výstupů zůstanou netknuté. Okno průvodce nic neukládá a na nic se neptá.
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using PaintBoy.App;

namespace PaintBoy.UI
{
    sealed partial class MainForm
    {
        Tutorial tutorial;
        public bool IsTutorialWindow => opt.Tutorial;
        public Tutorial CurrentTutorial => tutorial;

        /// <summary>Naposledy spuštěné okno průvodce (zkouška na něj čeká).</summary>
        public Process LastTutorialProcess { get; private set; }

        void TutorialCmd()
        {
            try
            {
                Settings.Save();
                string tmp = Path.Combine(Path.GetTempPath(), "PaintBoy-pruvodce-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".ini");
                if (Settings.FilePath != null && File.Exists(Settings.FilePath)) File.Copy(Settings.FilePath, tmp, true);
                LastTutorialProcess = Process.Start(new ProcessStartInfo(Application.ExecutablePath, $"--tutorial --settings \"{tmp}\"") { UseShellExecute = false });
                Status("Průvodce se otevírá v novém okně – tvůj obrázek tu zůstane, jak je");
            }
            catch (Exception ex) { Dialogs.Ask(this, "Průvodce se nepodařilo spustit:\n" + ex.Message, "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        /// <summary>Okno průvodce: dočasná složka výstupů, žádné ukládání, pak hned scénář.</summary>
        void StartTutorialWindow()
        {
            Text = $"Paint-Boy – průvodce ({Tutorial.Minutes})";
            SkipSavePrompt = true;
            Settings.Set("out.dir", Path.Combine(Path.GetTempPath(), "PaintBoy-pruvodce"));
            Settings.Set("out.tidy", false);
            // zkouška (SelfTest11): rychlost přes proměnnou prostředí; pak se okno samo zavře a vedle dočasného nastavení nechá značku
            double speed = 1; bool auto = false;
            string env = Environment.GetEnvironmentVariable("PAINTBOY_PRUVODCE_ZKOUSKA");
            if (!string.IsNullOrEmpty(env) && double.TryParse(env, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) && v > 0) { speed = v; auto = true; }
            BeginInvoke(new Action(async () =>
            {
                await StartTutorial(speed).ConfigureAwait(true);
                if (!auto) return;
                try { File.WriteAllText(Settings.FilePath + ".hotovo", string.Format(System.Globalization.CultureInfo.InvariantCulture, "kapitol={0};obrazku={1};dobehl={2};scenar={3:0};skutecne={4:0}",
                    tutorial.Chapters.Count, tutorial.Results.Count, tutorial.Finished, tutorial.ScheduledMs * speed, tutorial.ElapsedMs)); } catch { }      // zkouška pozná chybějící záznam
                Close();
            }));
        }

        /// <summary>Spustí scénář v tomto okně (zkouška ho pouští zrychleně).</summary>
        public Task StartTutorial(double speed)
        {
            tutorial = new Tutorial(this, speed);
            return tutorial.Run();
        }

        public Task StartTutorial(Tutorial t) { tutorial = t; return t.Run(); }

        /// <summary>Zkouška: klávesa cestou, kterou jde stisk v okně (ProcessCmdKey). True = okno ji spolklo nebo vyřídilo.</summary>
        internal bool KeyForTest(Keys keyData)
        {
            var m = Message.Create(Handle, 0x0100, (IntPtr)(int)(keyData & Keys.KeyCode), IntPtr.Zero);   // WM_KEYDOWN
            return ProcessCmdKey(ref m, keyData);
        }

        bool TutorialKey(Keys k) => tutorial != null && tutorial.Key(k & Keys.KeyCode);

        /// <summary>Klávesy v okně, kde hraje průvodce: mezerník, → a Esc patří jemu, Alt+F4 oknu, ostatní nic nedělají
        /// (jinak by šlo uprostřed scény přepnout nástroj nebo otevřít dialog). Null = průvodce nehraje, klávesu řeší okno.</summary>
        bool? TutorialKeys(Keys keyData)
        {
            if (tutorial == null) return null;
            if ((keyData & Keys.Modifiers) == 0 && TutorialKey(keyData)) return true;
            if (!tutorial.Running) return null;
            return keyData != (Keys.Alt | Keys.F4);
        }
    }
}
