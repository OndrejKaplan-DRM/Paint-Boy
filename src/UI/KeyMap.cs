// Klávesové zkratky: příkaz s výchozími a vlastními klávesami, jména kláves (i pro českou klávesnici),
// vyhrazené klávesy, střety a uložení vlastních kláves do nastavení keys.map.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PaintBoy.UI
{
    sealed class Cmd
    {
        public string Id, Text, Icon, Group;
        public Keys[] Default = new Keys[0];
        /// <summary>Platné klávesy; první se ukazuje v nabídkách a bublinách.</summary>
        public readonly List<Keys> Bound = new List<Keys>();
        public Tool Tool;                       // příkaz, který zvolí nástroj
        public bool Global;                     // klávesa platí v celých Windows (RegisterHotKey), ne jen v okně
        public System.Drawing.Color Swatch;     // rychlá barva: v panelu zkratek kolečko té barvy
        public Func<int, System.Drawing.Bitmap> Picture;     // vlastní obrázek (varianta z galerie v hledání příkazů)
        public Action Run;
        public Func<bool> Enabled = () => true;
        public Func<bool> Checked;
        public readonly List<ToolStripItem> Items = new List<ToolStripItem>();
        public Keys Keys => Bound.Count > 0 ? Bound[0] : Keys.None;
        public string KeyText => Keys == Keys.None ? "" : KeyName(Keys);
        public string AllKeys => string.Join(", ", Bound.Select(KeyName));
        public bool Custom => !Bound.SequenceEqual(Default);

        public static string KeyName(Keys k)
        {
            var parts = new List<string>();
            if ((k & Keys.Control) != 0) parts.Add("Ctrl");
            if ((k & Keys.Shift) != 0) parts.Add("Shift");
            if ((k & Keys.Alt) != 0) parts.Add("Alt");
            parts.Add(Cap(k & Keys.KeyCode));
            return string.Join("+", parts);
        }

        /// <summary>Popis klávesy, jak je na klávesnici (u interpunkce podle rozložení: na české „ú“ místo „[“).</summary>
        public static string Cap(Keys c)
        {
            if (c >= Keys.D0 && c <= Keys.D9) return ((int)(c - Keys.D0)).ToString();
            if (c >= Keys.NumPad0 && c <= Keys.NumPad9) return "Num " + (int)(c - Keys.NumPad0);
            switch (c)
            {
                case Keys.Add: return "Num +";
                case Keys.Subtract: return "Num −";
                case Keys.Multiply: return "Num *";
                case Keys.Divide: return "Num /";
                case Keys.Delete: return "Del";
                case Keys.Escape: return "Esc";
                case Keys.Return: return "Enter";
                case Keys.Back: return "Backspace";
                case Keys.Space: return "Mezerník";
                case Keys.Tab: return "Tab";
                case Keys.PageUp: return "PgUp";
                case Keys.PageDown: return "PgDn";
                case Keys.Insert: return "Ins";
                case Keys.PrintScreen: return "PrtSc";
                case Keys.Left: return "←";
                case Keys.Right: return "→";
                case Keys.Up: return "↑";
                case Keys.Down: return "↓";
                case Keys.None: return "";
            }
            string fallback = c switch
            {
                Keys.Oemplus => "+", Keys.OemMinus => "−", Keys.Oemcomma => ",", Keys.OemPeriod => ".", Keys.OemOpenBrackets => "[",
                Keys.OemCloseBrackets => "]", Keys.OemSemicolon => ";", Keys.OemQuotes => "'", Keys.OemQuestion => "/", Keys.OemPipe => "\\",
                Keys.Oemtilde => "`", Keys.OemBackslash => "<", _ => null
            };
            if (fallback == null) return c.ToString();
            if (c == Keys.Oemplus || c == Keys.OemMinus) return fallback;     // na české klávesnici jsou + a − na klávesách 1 a =; Ctrl+„+“ řeší CzechLayout
            char ch = LayoutChar(c);
            return ch != '\0' ? char.ToUpperInvariant(ch).ToString() : fallback;
        }

        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);

        static char LayoutChar(Keys c)
        {
            try
            {
                if (Environment.OSVersion.Platform != PlatformID.Win32NT) return '\0';
                uint v = MapVirtualKey((uint)c, 2) & 0x7FFF;      // MAPVK_VK_TO_CHAR; horní bit = mrtvá klávesa (čárka, háček)
                return v >= 32 ? (char)v : '\0';
            }
            catch { return '\0'; }
        }
    }

    static class KeyMap
    {
        /// <summary>Zápis do nastavení: jména z výčtu Keys (nezávisí na rozložení klávesnice).</summary>
        public static string Format(Keys k)
        {
            var parts = new List<string>();
            if ((k & Keys.Control) != 0) parts.Add("Ctrl");
            if ((k & Keys.Shift) != 0) parts.Add("Shift");
            if ((k & Keys.Alt) != 0) parts.Add("Alt");
            parts.Add((k & Keys.KeyCode).ToString());
            return string.Join("+", parts);
        }

        public static Keys Parse(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return Keys.None;
            Keys mods = Keys.None, code = Keys.None;
            foreach (var p in s.Split('+').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                if (p.Equals("Ctrl", StringComparison.OrdinalIgnoreCase)) mods |= Keys.Control;
                else if (p.Equals("Shift", StringComparison.OrdinalIgnoreCase)) mods |= Keys.Shift;
                else if (p.Equals("Alt", StringComparison.OrdinalIgnoreCase)) mods |= Keys.Alt;
                else if (Enum.TryParse(p, true, out Keys k) && (k & Keys.Modifiers) == 0) code = k;
                else return Keys.None;
            }
            return code == Keys.None ? Keys.None : code | mods;
        }

        static bool IsModifierKey(Keys c) => c == Keys.ShiftKey || c == Keys.ControlKey || c == Keys.Menu || c == Keys.LWin || c == Keys.RWin ||
            c == Keys.LShiftKey || c == Keys.RShiftKey || c == Keys.LControlKey || c == Keys.RControlKey || c == Keys.LMenu || c == Keys.RMenu || c == Keys.Capital;

        /// <summary>Proč se klávesa nedá přiřadit (null = dá). Klávesa pro celé Windows smí PrtSc, ale potřebuje Ctrl, Alt nebo Shift
        /// (kromě PrtSc a F-kláves), jinak by se v ostatních programech nedalo psát.</summary>
        public static string Reserved(Keys k, bool global = false)
        {
            Keys c = k & Keys.KeyCode, m = k & Keys.Modifiers;
            if (global && c == Keys.PrintScreen && (m & Keys.Control) != 0 && (m & Keys.Alt) != 0) return "Ctrl+Alt je na české klávesnici AltGr";
            if (global && c == Keys.PrintScreen) return null;
            if (global && m == Keys.None && !(c >= Keys.F1 && c <= Keys.F24)) return "klávesa pro celé Windows potřebuje Ctrl, Alt nebo Shift (jinak by se jinde nedalo psát)";
            if (c == Keys.None || IsModifierKey(c)) return "stiskni i písmeno nebo jinou klávesu";
            if ((m & Keys.Control) != 0 && (m & Keys.Alt) != 0) return "Ctrl+Alt je na české klávesnici AltGr (píše @, {, }, €…)";
            if (m == Keys.Alt && c >= Keys.A && c <= Keys.Z) return "Alt+písmeno otevírá nabídky";
            if (m == Keys.None || m == Keys.Shift)
            {
                if (c == Keys.Escape) return "Esc ruší a pokládá objekty";
                if (c == Keys.Return) return "Enter pokládá objekty";
                if (c == Keys.Delete || c == Keys.Back) return "Del a Backspace mažou";
                if (c == Keys.Space) return "mezerník posouvá obrázek";
                if (c == Keys.Left || c == Keys.Right || c == Keys.Up || c == Keys.Down) return "šipky posouvají objekt";
            }
            if (c == Keys.F10 || c == Keys.Apps || c == Keys.PrintScreen) return "klávesu si bere Windows";
            return null;
        }

        public static Cmd Find(IEnumerable<Cmd> cmds, Keys k) => k == Keys.None ? null : cmds.FirstOrDefault(c => c.Bound.Contains(k));

        /// <summary>Výchozí klávesy všem, pak vlastní z nastavení; vlastní klávesa odebere stejnou výchozí jinému příkazu.</summary>
        public static void Load(IDictionary<string, Cmd> cmds, string map)
        {
            foreach (var c in cmds.Values) { c.Bound.Clear(); c.Bound.AddRange(c.Default); }
            foreach (var part in (map ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int i = part.IndexOf('=');
                if (i <= 0 || !cmds.TryGetValue(part.Substring(0, i).Trim(), out var c)) continue;
                var keys = part.Substring(i + 1).Split('|').Select(Parse).Where(k => k != Keys.None && Reserved(k, c.Global) == null).Distinct().Take(3).ToList();
                foreach (var o in cmds.Values) if (o != c) o.Bound.RemoveAll(keys.Contains);
                c.Bound.Clear(); c.Bound.AddRange(keys);
            }
        }

        public static string Save(IEnumerable<Cmd> cmds) =>
            string.Join(";", cmds.Where(c => c.Custom).Select(c => c.Id + "=" + string.Join("|", c.Bound.Select(Format))));

        /// <summary>Přiřadí klávesu (slot = pořadí nahrazované klávesy, -1 = přidat). Vrátí příkaz, který ji měl dřív.</summary>
        public static Cmd Assign(IEnumerable<Cmd> cmds, Cmd c, Keys k, int slot)
        {
            var old = cmds.FirstOrDefault(o => o != c && o.Bound.Contains(k));
            old?.Bound.Remove(k);
            if (c.Bound.Contains(k)) return old;
            if (slot >= 0 && slot < c.Bound.Count) c.Bound[slot] = k;
            else if (c.Bound.Count < 3) c.Bound.Add(k);
            else c.Bound[c.Bound.Count - 1] = k;
            return old;
        }

        /// <summary>Vrátí výchozí klávesy; když je mezitím dostal jiný příkaz, vezme mu je.</summary>
        public static void Reset(IEnumerable<Cmd> cmds, Cmd c)
        {
            foreach (var o in cmds) if (o != c) o.Bound.RemoveAll(c.Default.Contains);
            c.Bound.Clear(); c.Bound.AddRange(c.Default);
        }

        public static void ResetAll(IEnumerable<Cmd> cmds) { foreach (var c in cmds) { c.Bound.Clear(); c.Bound.AddRange(c.Default); } }
    }
}
