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

        void TutorialCmd()
        {
            try
            {
                Settings.Save();
                string tmp = Path.Combine(Path.GetTempPath(), "PaintBoy-pruvodce-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".ini");
                if (Settings.FilePath != null && File.Exists(Settings.FilePath)) File.Copy(Settings.FilePath, tmp, true);
                Process.Start(new ProcessStartInfo(Application.ExecutablePath, $"--tutorial --settings \"{tmp}\"") { UseShellExecute = false });
                Status("Průvodce se otevírá v novém okně – tvůj obrázek tu zůstane, jak je");
            }
            catch (Exception ex) { MessageBox.Show(this, "Průvodce se nepodařilo spustit:\n" + ex.Message, "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        /// <summary>Okno průvodce: dočasná složka výstupů, žádné ukládání, pak hned scénář.</summary>
        void StartTutorialWindow()
        {
            Text = "Paint-Boy – průvodce (2 min)";
            SkipSavePrompt = true;
            Settings.Set("out.dir", Path.Combine(Path.GetTempPath(), "PaintBoy-pruvodce"));
            Settings.Set("out.tidy", false);
            BeginInvoke(new Action(async () => await StartTutorial(1).ConfigureAwait(true)));
        }

        /// <summary>Spustí scénář v tomto okně (zkouška ho pouští zrychleně).</summary>
        public Task StartTutorial(double speed)
        {
            tutorial = new Tutorial(this, speed);
            return tutorial.Run();
        }

        public Task StartTutorial(Tutorial t) { tutorial = t; return t.Run(); }

        bool TutorialKey(Keys k) => tutorial != null && tutorial.Key(k & Keys.KeyCode);
    }
}
