// Testy 1.1.3: co se nepovede v pozadí, to program řekne (záloha, nastavení, složka) a údaje fotky nezmizí potichu.
using System;
using System.Collections.Generic;
using System.IO;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.Tests
{
    static partial class T
    {
        static List<string> Heard(Action what)
        {
            var said = new List<string>(); var before = Trouble.Show;
            foreach (var kind in new[] { "záloha", "nastavení" }) Trouble.Over(kind);       // dřívější test mohl totéž ohlásit svému oknu
            Trouble.Show = said.Add;
            try { what(); } finally { Trouble.Show = before; }
            return said;
        }

        public static void TestTroubleBackupIsReportedOnce()
        {
            string place = Path.Combine(Tmp, "obnova-14"), old = Recovery.Dir;
            File.WriteAllText(place, "x");                                                  // místo složky je soubor: záloha nemá kam
            Recovery.Init(Path.Combine(place, "obnova"));
            try
            {
                using (var b = Noise(30, 20, 1))
                {
                    var said = Heard(() =>
                    {
                        Need(!Recovery.Write(b, null, "a") && !Recovery.Write(b, null, "a") && Recovery.Failed, "záloha se nepovede");
                        File.Delete(place);
                        Need(Recovery.Write(b, null, "a") && !Recovery.Failed, "jakmile je kam, záloha se povede");
                        SafeFile.Swap = (tmp, path, backup) => { File.Delete(tmp); throw new IOException("plný disk"); };
                        Need(!Recovery.Write(b, null, "b") && Recovery.Failed, "a zase ne");
                    });
                    Need(said.Count == 2 && said[0].StartsWith("Průběžná záloha se nedaří zapsat") && said[0].Contains("Ctrl+S"),
                        "ohlásí se jednou a po obnovení znovu: " + string.Join(" | ", said));
                }
            }
            finally { SafeFile.Swap = SafeFile.WindowsSwap; Recovery.Shutdown(); if (old != null) Recovery.Init(old); }
        }

        public static void TestTroubleSettings()
        {
            string blocked = Path.Combine(Tmp, "soubor-misto-slozky"); File.WriteAllText(blocked, "x");
            try
            {
                Settings.Load(Path.Combine(blocked, "PaintBoy.ini"));                       // „složka“ je soubor: zapsat nejde
                Settings.Set("width.arrow", 9);
                var said = Heard(() => { Settings.Save(); Settings.Save(); });
                Need(said.Count == 1 && said[0].StartsWith("Nastavení se zatím nepodařilo uložit"), "ohlásí se jednou: " + string.Join(" | ", said));
                Need(Settings.Int("width.arrow") == 9, "v paměti nastavení platí dál");
            }
            finally { Settings.Load(Path.Combine(Tmp, "test.ini")); Trouble.Over("nastavení"); }
        }

        public static void TestTroubleFolder()
        {
            var said = Heard(() => { Output.Reveal("neplatná\0cesta"); Output.Reveal("neplatná\0cesta"); });
            Need(said.Count == 2 && said[0].StartsWith("Složku se nepodařilo otevřít"), "každý klik dostane odpověď: " + string.Join(" | ", said));
        }

        public static void TestLostPhotoInfoIsReported()
        {
            var info = PhotoInfo.Read(FullPhoto(false));
            using (var b = Noise(60, 40, 9))
                foreach (var ext in new[] { ".jpg", ".png", ".tif", ".bmp", ".gif" })
                {
                    bool can = ext != ".bmp" && ext != ".gif";
                    Need(ImageIO.Save(b, Path.Combine(Tmp, "hlaseni" + ext), 90, null, info) == can,
                        ext + (can ? ": údaje v souboru jsou" : ": formát údaje neudrží a Save to řekne"));
                    Need(ImageIO.Save(b, Path.Combine(Tmp, "hlaseni" + ext), 90), ext + ": bez údajů není co hlásit");
                }
        }
    }
}
