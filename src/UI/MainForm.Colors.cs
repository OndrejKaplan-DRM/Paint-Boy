// Barva pro každý nástroj (Ondřej 2026-12-10, volba 1a; jako Greenshot a Snagit): šipka, rámeček a text si pamatují svou barvu 1,
// takže zůstanou červené, i když tužka kreslí černě. Výběr, ořez, kapátko a guma vlastní barvu nemají: barva zvolená v nich
// (třeba kapátkem) přejde na nástroj, který se zvolí potom. Zvýrazňovač má svou barvu odjakživa (highlighter.color).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using PaintBoy.App;

namespace PaintBoy.UI
{
    sealed partial class MainForm
    {
        static readonly HashSet<string> NoOwnColor = new HashSet<string> { "select", "lasso", "crop", "picker", "eraser", "highlighter" };
        Dictionary<string, Color> toolColors;
        Color? pendingColor;     // zvolená v nástroji bez vlastní barvy; dostane ji další nástroj

        public bool OwnColor(Tool t) => t != null && Settings.Bool("color.pertool") && !NoOwnColor.Contains(t.Id);

        Dictionary<string, Color> ToolColors()
        {
            if (toolColors != null) return toolColors;
            toolColors = new Dictionary<string, Color>();
            foreach (var part in (Settings.Str("tool.colors") ?? "").Split(';'))
            {
                int i = part.IndexOf('=');
                if (i <= 0) continue;
                var c = Settings.ParseColor(part.Substring(i + 1).Trim(), Color.Empty);
                if (c != Color.Empty) toolColors[part.Substring(0, i).Trim()] = c;
            }
            return toolColors;
        }

        /// <summary>Barva, kterou nástroj použije: zapamatovaná, jinak výchozí barva 1 (červená).</summary>
        public Color ToolColor(string id) => ToolColors().TryGetValue(id, out var c) ? c : Settings.DefaultCol("color.1");

        void LoadToolColor(Tool t)
        {
            if (!OwnColor(t)) return;
            if (pendingColor is Color p) { pendingColor = null; c1 = p; Remember(t.Id, p); }
            else c1 = ToolColor(t.Id);
            Settings.Set("color.1", c1);
            palette?.Invalidate();
        }

        void RememberToolColor(Color c)
        {
            if (!Settings.Bool("color.pertool")) return;
            if (OwnColor(tool)) { Remember(tool.Id, c); pendingColor = null; }
            else pendingColor = c;
        }

        void Remember(string id, Color c)
        {
            ToolColors()[id] = c;
            Settings.Set("tool.colors", string.Join(";", toolColors.Select(kv => kv.Key + "=" + Settings.ToHex(kv.Value))));
        }
    }
}
