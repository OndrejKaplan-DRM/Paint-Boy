// Co se nepovedlo v pozadí a uživatel by to jinak nepoznal: průběžná záloha, zápis nastavení, otevření složky.
// Řekne se ve stavovém řádku, každý druh jednou, dokud se to zase nepovede; žádné vyskakovací okno.
using System;
using System.Collections.Generic;

namespace PaintBoy.App
{
    static class Trouble
    {
        /// <summary>Kam to napsat; nastaví hlavní okno. Volá se i z vedlejších vláken.</summary>
        public static Action<string> Show;
        static readonly HashSet<string> said = new HashSet<string>();

        public static void Say(string kind, string text)
        {
            var show = Show;
            if (show == null) return;                              // okno ještě není: nikdo by to neviděl, ohlásí se to příště
            lock (said) if (!said.Add(kind)) return;
            show(text);
        }

        /// <summary>Už to zase jde: příští potíž téhož druhu se zase ohlásí.</summary>
        public static void Over(string kind) { lock (said) said.Remove(kind); }
    }
}
