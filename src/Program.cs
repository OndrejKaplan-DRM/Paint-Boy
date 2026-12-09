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
        public bool Clip;              // --clip: otevřít obrázek ze schránky
        public string SelfTestDir;     // --selftest SLOŽKA: zkouška ve skutečném okně, výsledek selftest.json
        public string ProbeFile;       // --startup-probe SOUBOR: zapíše čas do prvního vykreslení a skončí
        public string SettingsPath;    // --settings SOUBOR: jiné nastavení (testy startují čistě)
        public string MakeIcon;        // --make-icon SOUBOR.ico: vyrobí ikonu aplikace z kódu ikon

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
                    case "--selftest": o.SelfTestDir = Next(); break;
                    case "--startup-probe": o.ProbeFile = Next(); break;
                    case "--settings": o.SettingsPath = Next(); break;
                    case "--make-icon": o.MakeIcon = Next(); break;
                    default: if (!a.StartsWith("-")) o.File = a; break;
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
        public static Options Opt;
        static UI.MainForm form;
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
            form = new UI.MainForm(Opt);
            Mark("okno sestavené");
            Application.Run(form);
            return Environment.ExitCode;
        }

        /// <summary>Nečekaná chyba: obraz uloží do složky obnovy (příští start ho nabídne) a řekne kam.</summary>
        static void Crash(Exception ex)
        {
            string saved = null;
            try
            {
                var bmp = form?.CurrentBitmap;
                if (bmp != null && App.Recovery.Write(bmp, form.Doc?.Path, form.Doc?.Title)) saved = App.Recovery.Dir;
            }
            catch { saved = null; }
            string msg = "Paint-Boy narazil na chybu:\n\n" + ex?.Message +
                         (saved != null ? "\n\nRozdělaný obrázek je uložený ve složce obnovy a Paint-Boy ti ho při příštím spuštění nabídne:\n" + saved : "") + "\n\n" + ex?.StackTrace;
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "PaintBoy-chyby.log"), DateTime.Now + "\n" + ex + "\n\n"); } catch { }
            if (Opt?.SelfTestDir != null || Opt?.ProbeFile != null)
            {
                try { Directory.CreateDirectory(Opt.SelfTestDir ?? Path.GetTempPath()); File.WriteAllText(Path.Combine(Opt.SelfTestDir ?? Path.GetTempPath(), "crash.txt"), ex?.ToString()); } catch { }
                Environment.Exit(3);
            }
            MessageBox.Show(msg, "Paint-Boy – chyba", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
