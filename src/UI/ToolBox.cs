// Nástroje vlevo: jeden sloupec ikon ve skupinách (v nízkém okně dva nebo tři); klik vybere, bublina ukáže klávesu.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PaintBoy.UI
{
    sealed class ToolBox : Control
    {
        readonly MainForm F;
        readonly List<Tool[]> groups;
        readonly List<(Rectangle r, Tool t)> cells = new List<(Rectangle, Tool)>();
        readonly List<int> seps = new List<int>();
        readonly ToolTip tip = new ToolTip { InitialDelay = 350, ReshowDelay = 100 };
        Tool hover;
        int cols = 1;
        bool laying;
        readonly int cell = Ui.S(30), gap = Ui.S(9), pad = Ui.S(4);

        public ToolBox(MainForm f, IEnumerable<IEnumerable<Tool>> groups)
        {
            F = f;
            this.groups = groups.Select(g => g.ToArray()).Where(g => g.Length > 0).ToList();
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Chrome;
            Dock = DockStyle.Left;
            Width = pad * 2 + cols * cell + Ui.S(1);
            AccessibleName = "Nástroje";
        }

        public IEnumerable<Tool> Tools => groups.SelectMany(g => g);
        public int Columns => cols;

        int HeightFor(int c) => pad * 2 + groups.Sum(g => (g.Length + c - 1) / c) * cell + (groups.Count - 1) * gap;

        protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); Relayout(); }
        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Relayout(); }

        void Relayout()
        {
            if (laying || Height <= 0) return;
            laying = true;
            try
            {
                int want = HeightFor(1) <= Height ? 1 : HeightFor(2) <= Height ? 2 : 3;
                cols = want;
                int w = pad * 2 + cols * cell + Ui.S(1);
                if (Width != w)
                {   // šířka nastavená uprostřed rozvržení rodiče se ztratí (pak by druhý sloupec nebyl vidět): nastavit až po něm
                    if (IsHandleCreated) BeginInvoke(new Action(() => { if (Width != w) Width = w; }));
                    else Width = w;
                }
                cells.Clear(); seps.Clear();
                int y = pad;
                foreach (var g in groups)
                {
                    for (int i = 0; i < g.Length; i++)
                        cells.Add((new Rectangle(pad + (i % cols) * cell, y + (i / cols) * cell, cell, cell), g[i]));
                    y += (g.Length + cols - 1) / cols * cell;
                    seps.Add(y + gap / 2);
                    y += gap;
                }
                if (seps.Count > 0) seps.RemoveAt(seps.Count - 1);
                Invalidate();
            }
            finally { laying = false; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Chrome);
            using (var p = new Pen(Theme.Line))
            {
                g.DrawLine(p, Width - 1, 0, Width - 1, Height);
                foreach (int y in seps) g.DrawLine(p, pad + Ui.S(3), y, Width - pad - Ui.S(4), y);
            }
            int icon = Glyphs.IconSize;
            foreach (var (r, t) in cells)
            {
                var box = Rectangle.Inflate(r, -Ui.S(1), -Ui.S(1));
                bool on = t == F.CurrentTool;
                if (on || t == hover)
                    using (var path = FlatRenderer.Round(box, Ui.S(4)))
                    {
                        using (var b = new SolidBrush(on ? Theme.AccentSoft : Theme.Hover)) g.FillPath(b, path);
                        if (on) using (var pen = new Pen(Theme.Accent)) g.DrawPath(pen, path);
                    }
                g.DrawImage(t.Image(icon), r.X + (r.Width - icon) / 2, r.Y + (r.Height - icon) / 2, icon, icon);
            }
        }

        Tool At(Point p) => cells.FirstOrDefault(c => c.r.Contains(p)).t;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            var t = At(e.Location);
            if (t == hover) return;
            hover = t;
            string k = t == null ? "" : F.ToolKeyText(t);
            tip.SetToolTip(this, t == null ? "" : t.Name + (k.Length > 0 ? $" ({k})" : ""));
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { hover = null; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            var t = At(e.Location);
            if (t != null && e.Button == MouseButtons.Left) { F.SelectTool(t); F.Canvas.Focus(); }
        }

        /// <summary>Střed ikony nástroje (samotest klikne přesně tam, kam by klikl člověk).</summary>
        public Point CenterOf(string id) { var c = cells.FirstOrDefault(x => x.t.Id == id); return c.t == null ? Point.Empty : new Point(c.r.X + c.r.Width / 2, c.r.Y + c.r.Height / 2); }

        protected override void Dispose(bool disposing) { if (disposing) tip.Dispose(); base.Dispose(disposing); }
    }
}
