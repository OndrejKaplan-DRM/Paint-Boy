// Vzhled na jednom místě: měřítko DPI, písma, barvy (jako PDF-boy, moderní vzhled) a vykreslování lišt.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PaintBoy.UI
{
    static class Ui
    {
        /// <summary>Měřítko monitoru, na kterém okno Paint-Boye je (1 = 100 %). Mění ho jen <see cref="Use"/>.</summary>
        public static float Scale = 1f;
        /// <summary>Kolikrát je Scale větší než měřítko, ve kterém Windows počítají písma v bodech (to mají pro celý program jedno,
        /// podle hlavního monitoru). Notebook 125 % a okno na monitoru 100 %: 0,8.</summary>
        public static float FontScale = 1f;
        public static Font Font, Small, Bold;
        /// <summary>Jen zkouška rozložení (PAINTBOY_ZKOUSKA_MERITKO=1.25 na stroji se 100 %): okno vyjde jako na T460 při 125 %,
        /// jen titulek okna zůstane malý. Měřítko monitoru se pak nehlídá.</summary>
        public static bool Faked { get; private set; }

        public static void Init()
        {
            Use(System_);
            string env = Environment.GetEnvironmentVariable("PAINTBOY_ZKOUSKA_MERITKO");
            if (!string.IsNullOrEmpty(env) && float.TryParse(env, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fake) && fake > Scale && fake <= 3)
            { Faked = true; Use(fake); }
        }

        static float System_ { get { try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) return Math.Max(1f, g.DpiX / 96f); } catch { return 1f; } } }      // bez obrazovky: 100 %

        /// <summary>Od teď se kreslí v tomhle měřítku: míry i písma. Co už je postavené, musí se postavit znovu (MainForm.Rescale).</summary>
        public static void Use(float scale)
        {
            Scale = Math.Max(1f, scale); FontScale = Scale / System_;
            Font = Make("Segoe UI", 9f * FontScale, FontStyle.Regular);
            Small = Make("Segoe UI", 8f * FontScale, FontStyle.Regular);
            Bold = Make("Segoe UI", 9f * FontScale, FontStyle.Bold);
        }

        // ---- měřítko monitoru (Windows 8.1 a novější; jinde 0 = neví se) ----
        [StructLayout(LayoutKind.Sequential)] struct R { public int L, T, Rt, B; }
        [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref R r, uint flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int kind, out uint x, out uint y);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);

        public static float ScaleAt(Rectangle r)
        {
            if (Faked || Environment.OSVersion.Platform != PlatformID.Win32NT) return 0;
            var w = new R { L = r.Left, T = r.Top, Rt = r.Right, B = r.Bottom };
            try { return GetDpiForMonitor(MonitorFromRect(ref w, 2), 0, out uint x, out _) == 0 ? x / 96f : 0; } catch { return 0; }      // starší Windows: jedno měřítko pro všechny monitory
        }

        public static float ScaleOf(IntPtr window)
        {
            if (Faked || Environment.OSVersion.Platform != PlatformID.Win32NT) return 0;
            try { return GetDpiForWindow(window) / 96f; } catch { return 0; }      // starší Windows: jedno měřítko pro všechny monitory
        }

        /// <summary>Nabídka na pravé tlačítko: písmo z Windows, a na monitoru s jiným měřítkem v jeho velikosti.</summary>
        public static ContextMenuStrip Menu(int icon)
        {
            var m = new ContextMenuStrip { Renderer = MainForm.Renderer, ImageScalingSize = new Size(S(icon), S(icon)) };
            if (FontScale != 1) m.Font = Font;
            return m;
        }

        /// <summary>Rozbalovací seznam na liště: písmo jako popisky vedle něj a šířka aspoň podle nejdelší položky, ať se nic neuřízne
        /// (seznam na liště si písmo sám nevezme, ani na monitoru s jiným měřítkem).</summary>
        public static ToolStripComboBox List(int width, bool editable, object[] items, string tip)
        {
            int text = 0;
            foreach (var i in items) text = Math.Max(text, TextRenderer.MeasureText(i.ToString(), Font, Size.Empty, TextFormatFlags.NoPadding).Width);
            var c = new ToolStripComboBox
            {
                Font = Font, AutoSize = false, Width = Math.Max(S(width), text + BarWidth + S(10)), DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.System, ToolTipText = tip
            };
            c.Items.AddRange(items);
            c.Height = c.ComboBox.PreferredHeight;          // jinak ho Windows zvětší až po rozložení lišty a sedí o bod jinde podle toho, kdy
            return c;
        }

        /// <summary>Šířka posuvníku v měřítku okna (Windows ji programu říkají jen pro hlavní monitor).</summary>
        public static int BarWidth => (int)Math.Round(SystemInformation.VerticalScrollBarWidth * FontScale);
        public static int BarHeight => (int)Math.Round(SystemInformation.HorizontalScrollBarHeight * FontScale);

        static Font Make(string name, float pt, FontStyle st)
        {
            try { var f = new Font(name, pt, st); if (f.Name == name || Environment.OSVersion.Platform != PlatformID.Win32NT) return f; } catch { }      // písmo chybí, zkusí se další v pořadí
            return new Font(SystemFonts.MessageBoxFont.FontFamily, pt, st);
        }

        public static int S(float px) => (int)Math.Round(px * Scale);
        public static Size Sz(int w, int h) => new Size(S(w), S(h));
    }

    static class Theme
    {
        public static readonly Color Chrome = Color.FromArgb(0xF4, 0xF5, 0xF7);     // lišty
        public static readonly Color Desk = Color.FromArgb(0xE3, 0xE6, 0xEB);       // plocha pod obrázkem
        public static readonly Color Paper = Color.White;
        public static readonly Color Ink = Color.FromArgb(0x1E, 0x23, 0x29);
        public static readonly Color Ink2 = Color.FromArgb(0x56, 0x60, 0x6D);
        public static readonly Color Ink3 = Color.FromArgb(0x9A, 0xA2, 0xAD);
        public static readonly Color Line = Color.FromArgb(0xD4, 0xD8, 0xDE);
        public static readonly Color Hover = Color.FromArgb(0xE6, 0xE9, 0xEE);
        public static readonly Color Press = Color.FromArgb(0xD9, 0xDD, 0xE4);
        public static readonly Color Accent = Color.FromArgb(0x24, 0x59, 0xC0);
        public static readonly Color AccentSoft = Color.FromArgb(0xDB, 0xE5, 0xF8);
        public static readonly Color Marker = Color.FromArgb(0xFF, 0xD7, 0x40);
    }

    /// <summary>Ploché lišty bez přechodů: zapnutý nástroj má jemně modrý podklad a modrý rámeček.</summary>
    sealed class FlatRenderer : ToolStripProfessionalRenderer
    {
        public FlatRenderer() : base(new FlatColors()) { RoundedEdges = false; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var b = new SolidBrush(e.ToolStrip is ToolStripDropDown ? Theme.Paper : Theme.Chrome)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown) { using (var p = new Pen(Theme.Line)) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1); return; }
            if (e.ToolStrip is MenuStrip) return;
            using (var p = new Pen(Theme.Line))
            {
                var r = e.ToolStrip.ClientRectangle;
                if (e.ToolStrip.Dock == DockStyle.Left) e.Graphics.DrawLine(p, r.Right - 1, 0, r.Right - 1, r.Bottom);
                else if (e.ToolStrip.Dock == DockStyle.Bottom || e.ToolStrip is StatusStrip) e.Graphics.DrawLine(p, 0, 0, r.Right, 0);
                else e.Graphics.DrawLine(p, 0, r.Bottom - 1, r.Right, r.Bottom - 1);
            }
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            var b = e.Item as ToolStripButton;
            var r = new Rectangle(1, 1, e.Item.Width - 2, e.Item.Height - 2);
            Color? fill = null, edge = null;
            if (b != null && b.Checked) { fill = Theme.AccentSoft; edge = Theme.Accent; }
            if (e.Item.Pressed) fill = Theme.Press;
            else if (e.Item.Selected && e.Item.Enabled) fill = b != null && b.Checked ? Theme.AccentSoft : Theme.Hover;
            if (fill == null) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Round(r, Ui.S(3)))
            {
                using (var br = new SolidBrush(fill.Value)) g.FillPath(br, path);
                if (edge != null) using (var p = new Pen(edge.Value)) g.DrawPath(p, path);
            }
        }

        protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e) => OnRenderButtonBackground(e);
        protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e) => OnRenderButtonBackground(e);

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (var p = new Pen(Theme.Line))
            {
                var r = e.Item.ContentRectangle;
                if (e.Vertical) e.Graphics.DrawLine(p, r.Width / 2, Ui.S(4), r.Width / 2, r.Height - Ui.S(4));
                else if (e.ToolStrip is ToolStripDropDown) e.Graphics.DrawLine(p, Ui.S(28), r.Height / 2, r.Width - Ui.S(4), r.Height / 2);
                else e.Graphics.DrawLine(p, Ui.S(4), r.Height / 2, r.Width - Ui.S(4), r.Height / 2);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Ink : Theme.Ink3;
            base.OnRenderItemText(e);
        }

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = Math.Max(1, rad * 2);
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        sealed class FlatColors : ProfessionalColorTable
        {
            public override Color MenuItemSelected => Theme.Hover;
            public override Color MenuItemBorder => Theme.Line;
            public override Color MenuBorder => Theme.Line;
            public override Color MenuItemSelectedGradientBegin => Theme.Hover;
            public override Color MenuItemSelectedGradientEnd => Theme.Hover;
            public override Color MenuItemPressedGradientBegin => Theme.Press;
            public override Color MenuItemPressedGradientEnd => Theme.Press;
            public override Color ToolStripDropDownBackground => Theme.Paper;
            public override Color ImageMarginGradientBegin => Theme.Paper;
            public override Color ImageMarginGradientMiddle => Theme.Paper;
            public override Color ImageMarginGradientEnd => Theme.Paper;
            public override Color MenuStripGradientBegin => Theme.Chrome;
            public override Color MenuStripGradientEnd => Theme.Chrome;
            public override Color StatusStripGradientBegin => Theme.Chrome;
            public override Color StatusStripGradientEnd => Theme.Chrome;
            public override Color ToolStripGradientBegin => Theme.Chrome;
            public override Color ToolStripGradientMiddle => Theme.Chrome;
            public override Color ToolStripGradientEnd => Theme.Chrome;
            public override Color SeparatorDark => Theme.Line;
            public override Color SeparatorLight => Theme.Chrome;
            public override Color CheckBackground => Theme.AccentSoft;
            public override Color CheckSelectedBackground => Theme.AccentSoft;
            public override Color CheckPressedBackground => Theme.AccentSoft;
            public override Color ButtonSelectedHighlight => Theme.Hover;
            public override Color ButtonCheckedHighlight => Theme.AccentSoft;
            public override Color OverflowButtonGradientBegin => Theme.Chrome;
            public override Color OverflowButtonGradientMiddle => Theme.Chrome;
            public override Color OverflowButtonGradientEnd => Theme.Chrome;
        }
    }
}
