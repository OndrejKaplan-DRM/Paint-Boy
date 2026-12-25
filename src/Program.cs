// Vstupní bod: volby příkazové řádky, nastavení, okno, zachycení pádu (obraz se uloží do složky obnovy).
using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("PaintBoy.Tests")]

namespace PaintBoy
{
    /// <summary>Volby z příkazové řádky. Bez voleb: prázdný obrázek; s cestou: otevře soubor.</summary>
    sealed class Options
    {
        public string File;            // obrázek k otevření
        public readonly System.Collections.Generic.List<string> More = new System.Collections.Generic.List<string>();   // další soubory („Odeslat do“ jich pošle víc): každý do vlastního okna
        public bool New;               // --new: nové okno, i když Paint-Boy běží na pozadí
        public bool Clip;              // --clip: otevřít obrázek ze schránky
        public string Shot;            // --shot JMÉNO: převzít výřez, který jiné okno odložilo mezi zahozené (měl nad sebou dialog)
        public string SelfTestDir;     // --selftest SLOŽKA: zkouška ve skutečném okně, výsledek selftest.json
        public string ProbeFile;       // --startup-probe SOUBOR: zapíše čas do prvního vykreslení a skončí
        public string SettingsPath;    // --settings SOUBOR: jiné nastavení (testy startují čistě)
        public string MakeIcon;        // --make-icon SOUBOR.ico: vyrobí ikonu aplikace z kódu ikon
        public bool Tutorial;          // --tutorial: okno průvodce (s --settings dočasnou kopií nastavení)
        public bool Hidden;            // --hidden: start s Windows bez okna (Ctrl+PrtSc nebo další spuštění ho ukáže)

        public static Options Parse(string[] args)
        {
            var o = new Options();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string Next() => i + 1 < args.Length ? args[++i] : null;
                switch (a.ToLowerInvariant())
                {
                    case "--clip": case "/clip": o.Clip = true; break;
                    case "--shot": o.Shot = Next(); o.New = true; break;
                    case "--selftest": o.SelfTestDir = Next(); break;
                    case "--startup-probe": o.ProbeFile = Next(); break;
                    case "--settings": o.SettingsPath = Next(); break;
                    case "--make-icon": o.MakeIcon = Next(); break;
                    case "--hidden": o.Hidden = true; break;
                    case "--tutorial": o.Tutorial = true; break;
                    case "--new": o.New = true; break;
                    default: if (!a.StartsWith("-")) { if (o.File == null) o.File = a; else o.More.Add(a); } break;
                }
            }
            return o;
        }
    }

    static class Program
    {
        public static readonly Stopwatch Clock = Stopwatch.StartNew();
        public static string ExeDir => AppDomain.CurrentDomain.BaseDirectory;
        public static string Version
        {
            get { var v = typeof(Program).Assembly.GetName().Version; return v.Major + "." + v.Minor + "." + v.Build; }
        }
        /// <summary>Z čeho je tohle exe: zkratka commitu a jeho datum, doplní build.py při sestavení („2129285 z 25. 12. 2026“). Mimo build.py prázdné.</summary>
        public static string BuildInfo
        {
            get
            {
                var info = System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(typeof(Program).Assembly)?.InformationalVersion ?? "";
                var m = System.Text.RegularExpressions.Regex.Match(info, @"\+([0-9a-f]{7,})\.(\d{4})-(\d\d)-(\d\d)$");
                return m.Success ? $"{m.Groups[1].Value} z {int.Parse(m.Groups[4].Value)}. {int.Parse(m.Groups[3].Value)}. {m.Groups[2].Value}" : "";
            }
        }
        public static Options Opt;
        static UI.MainForm form;
        static volatile bool exiting;      // Application.Run skončil: chyby po něm už nikoho neohrožují
        static readonly System.Collections.Generic.List<string> marks = new System.Collections.Generic.List<string>();

        /// <summary>Značka času startu (pro --startup-probe): kde se tráví čas do prvního vykreslení.</summary>
        public static void Mark(string what) { if (Opt?.ProbeFile != null) marks.Add($"{Clock.Elapsed.TotalMilliseconds:0} {what}"); }
        public static string Marks => string.Join("\n", marks);

        [STAThread]
        static int Main(string[] args)
        {
            Opt = Options.Parse(args);
            Mark("Main");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => Crash(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Crash(e.ExceptionObject as Exception);
            App.Settings.Load(Opt.SettingsPath);
            Mark("nastavení");
            UI.Ui.Init();
            Mark("písma a DPI");
            if (Opt.MakeIcon != null) return UI.Glyphs.WriteAppIcon(Opt.MakeIcon) ? 0 : 1;
            if (!BackgroundGate()) return 0;
            form = new UI.MainForm(Opt);
            Mark("okno sestavené");
            Application.Run(form);
            exiting = true;
            if (Opt.Tutorial && Opt.SettingsPath != null && Path.GetFileName(Opt.SettingsPath).StartsWith("PaintBoy-pruvodce-"))
                try { File.Delete(Opt.SettingsPath); } catch { }      // dočasná kopie nastavení průvodce
            return Environment.ExitCode;
        }

        /// <summary>Běh na pozadí (volba start.windows): jedna instance drží místo; další spuštění bez souboru ji jen ukáže.
        /// False = tento proces má skončit (už běží, nebo je volba vypnutá a v Run zbyl starý záznam).</summary>
        static bool BackgroundGate()
        {
            if (Opt.SelfTestDir != null || Opt.ProbeFile != null || Opt.Tutorial) return true;
            bool on = App.Settings.Bool("start.windows");
            if (Opt.Hidden && !on) { App.Autostart.Apply(false, Application.ExecutablePath); return false; }
            if (!on) return true;
            if (App.Resident.TryOwn()) { App.Autostart.Apply(true, Application.ExecutablePath); return true; }
            if (Opt.Hidden) return false;                                      // na pozadí už jeden běží
            if (Opt.File == null && !Opt.Clip && !Opt.New && App.Resident.SignalShow()) return false;   // ukáže ten na pozadí
            return true;                                                       // se souborem: další okno
        }

        /// <summary>Nečekaná chyba: obraz uloží do složky obnovy (příští start ho nabídne) a řekne kam.</summary>
        static void Crash(Exception ex)
        {
            if (exiting)
            {   // okno je už zavřené a obraz uložený nebo zahozený: pozdní chybu (úklid knihoven při konci) jen zapsat, žádné okno
                try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "PaintBoy-chyby.log"), DateTime.Now + " (při ukončení)\n" + ex + "\n\n"); } catch { }      // chybu při konci už není komu hlásit
                return;
            }
            string saved = null;
            try
            {
                var bmp = form?.CurrentBitmap;
                if (bmp != null && App.Recovery.Write(bmp, form.Doc?.Path, form.Doc?.Title)) saved = App.Recovery.Dir;
            }
            catch { saved = null; }
            string msg = "Paint-Boy narazil na chybu:\n\n" + ex?.Message +
                         (saved != null ? "\n\nRozdělaný obrázek je uložený ve složce obnovy a Paint-Boy ti ho při příštím spuštění nabídne:\n" + saved : "") + "\n\n" + ex?.StackTrace;
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "PaintBoy-chyby.log"), DateTime.Now + "\n" + ex + "\n\n"); } catch { }      // chybu i tak ukáže okno níž
            if (Opt?.SelfTestDir != null || Opt?.ProbeFile != null)
            {
                try { Directory.CreateDirectory(Opt.SelfTestDir ?? Path.GetTempPath()); File.WriteAllText(Path.Combine(Opt.SelfTestDir ?? Path.GetTempPath(), "crash.txt"), ex?.ToString()); } catch { }      // zkouška pozná pád i podle návratového kódu
                Environment.Exit(3);
            }
            MessageBox.Show(msg, "Paint-Boy – chyba", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
