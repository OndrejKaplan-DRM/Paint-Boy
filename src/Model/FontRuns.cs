// Znaky, které zvolené písmo nemá (⊕ ⊖ ⊙ ∅ ① ★ ⚠…): Windows si pro ně samy sahají do různých náhradních písem, takže měly pokaždé jinou
// velikost a výšku (změřeno 2026-12-24: 81 z 323 symbolů). Kreslí se proto jedním písmem Segoe UI Symbol, zvětšeným na výšku velkých
// písmen zvoleného písma a posazeným na stejnou linku.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace PaintBoy.Model
{
    static partial class Fonts
    {
        /// <summary>Kus řádku jedním písmem; Dy = posun dolů, aby všechny kusy ležely na stejné lince.</summary>
        public struct Run { public string S; public Font Font; public float Dy; }

        const string SymbolFont = "Segoe UI Symbol";
        static readonly Dictionary<string, bool> hasGlyph = new Dictionary<string, bool>();
        static readonly Dictionary<string, float> capHeight = new Dictionary<string, float>();
        /// <summary>Zkoušky mimo Windows: které znaky písmu chybí (null = zeptat se Windows).</summary>
        internal static Func<string, char, bool> MissingHook;

        static bool IsSymbol(char c) => c >= '\u2010' && c < '\uD800' || c == '\u00AE';

        /// <summary>Rozdělí řádek na kusy podle písma. Běžný text je jeden kus a nic se nezjišťuje.</summary>
        public static List<Run> Runs(string s, Font f)
        {
            var res = new List<Run>(1);
            int from = 0; Font sym = null; float dy = 0;
            void Add(int to, bool symbols)
            {
                if (to > from) res.Add(new Run { S = s.Substring(from, to - from), Font = symbols ? sym : f, Dy = symbols ? dy : 0 });
                from = to;
            }
            bool cur = false;
            for (int i = 0; i < s.Length; i++)
            {
                bool x = IsSymbol(s[i]) && !Has(f, s[i]) && (sym != null || Symbol(f, out sym, out dy)) && Has(sym, s[i]);
                if (x != cur) { Add(i, cur); cur = x; }
            }
            Add(s.Length, cur);
            return res;
        }

        static bool Symbol(Font f, out Font sym, out float dy)
        {
            sym = null; dy = 0;
            var fam = Family(SymbolFont);
            if (MissingHook == null && fam.Name != SymbolFont) return false;            // písmo tu není (jiný systém): nechat na Windows
            float k = Cap(f.FontFamily, f.Style) / Cap(fam, Style(fam, f.Bold, f.Italic));
            sym = Get(SymbolFont, f.Size * Math.Max(0.75f, Math.Min(1.3f, k)), f.Bold, f.Italic);
            dy = Ascent(f) - Ascent(sym);
            return true;
        }

        static float Ascent(Font f) => f.Size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style);

        /// <summary>Výška velkého písmene v dílech velikosti písma.</summary>
        static float Cap(FontFamily fam, FontStyle st)
        {
            string key = fam.Name + "|" + (int)st;
            if (capHeight.TryGetValue(key, out float h)) return h;
            using (var p = new GraphicsPath())
            {
                p.AddString("H", fam, (int)st, 200, PointF.Empty, StringFormat.GenericTypographic);
                h = p.PointCount > 0 ? p.GetBounds().Height / 200f : 0.7f;
            }
            return capHeight[key] = h > 0.2f ? h : 0.7f;
        }

        /// <summary>Má písmo samo tento znak (bez náhradních písem)?</summary>
        static bool Has(Font f, char c)
        {
            if (MissingHook != null) return f.FontFamily.Name == Family(SymbolFont).Name || !MissingHook(f.FontFamily.Name, c);
            string key = f.FontFamily.Name + "|" + (int)f.Style + "|" + c;
            if (hasGlyph.TryGetValue(key, out bool has)) return has;
            return hasGlyph[key] = AskWindows(f, c);
        }

        static bool AskWindows(Font f, char c)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return true;
            IntPtr dc = IntPtr.Zero, font = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                dc = CreateCompatibleDC(IntPtr.Zero); font = f.ToHfont(); old = SelectObject(dc, font);
                var gi = new ushort[1];
                return GetGlyphIndicesW(dc, c.ToString(), 1, gi, 1) == 0xFFFFFFFF || gi[0] != 0xFFFF;
            }
            catch { return true; }
            finally
            {
                if (old != IntPtr.Zero) SelectObject(dc, old);
                if (font != IntPtr.Zero) DeleteObject(font);
                if (dc != IntPtr.Zero) DeleteDC(dc);
            }
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern uint GetGlyphIndicesW(IntPtr dc, string s, int n, [Out] ushort[] gi, uint flags);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);

        // ---- jediné cesty, kterými se kreslí a měří text objektů ----
        static bool Plain(string s) { foreach (char c in s) if (IsSymbol(c)) return false; return true; }
        static float RawWidth(string s, Font f) => Measure.MeasureString(s, f, PointF.Empty, Format).Width;

        public static float Width(string s, Font f)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            if (Plain(s)) return RawWidth(s, f);
            float w = 0; foreach (var r in Runs(s, f)) w += RawWidth(r.S, r.Font);
            return w;
        }

        public static void Draw(Graphics g, string s, Font f, Brush br, PointF p)
        {
            if (Plain(s)) { g.DrawString(s, f, br, p, Format); return; }
            foreach (var r in Runs(s, f)) { g.DrawString(r.S, r.Font, br, new PointF(p.X, p.Y + r.Dy), Format); p.X += RawWidth(r.S, r.Font); }
        }

        public static void AddTo(GraphicsPath path, string s, Font f, PointF p)
        {
            foreach (var r in Runs(s, f)) { path.AddString(r.S, r.Font.FontFamily, (int)r.Font.Style, r.Font.Size, new PointF(p.X, p.Y + r.Dy), Format); p.X += RawWidth(r.S, r.Font); }
        }
    }
}
