// Snímek obrazovky: skryje okno, vyfotí všechny monitory, u výřezu nechá táhnout oblast nad zmraženým snímkem.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    static class ScreenCapture
    {
        public static Bitmap Take(Form owner, bool region, bool hideOwner = true)
        {
            bool hide = hideOwner && Settings.Bool("capture.hide");      // klávesa odkudkoli: okno vzadu nebo na liště se neschovává
            int delay = Settings.Int("capture.delay");
            var state = owner.WindowState;
            if (hide) { owner.Hide(); Application.DoEvents(); Thread.Sleep(260); }
            if (delay > 0) Thread.Sleep(delay * 1000);
            Bitmap shot = null, result = null;
            try
            {
                shot = Grab();
                if (!region) { result = shot; shot = null; }
                else
                    using (var f = new CaptureForm(shot))
                        if (Dialogs.Show(f, null) == DialogResult.OK && f.Result.Width > 0 && f.Result.Height > 0) result = Raster.Copy(shot, f.Result);
            }
            finally
            {
                shot?.Dispose();
                if (hide) { owner.Show(); owner.WindowState = state; owner.Activate(); }
            }
            return result;
        }

        /// <summary>Celá virtuální obrazovka (všechny monitory) v 32 bpp s neprůhledností.</summary>
        public static Bitmap Grab()
        {
            var vs = SystemInformation.VirtualScreen;
            using (var rgb = new Bitmap(vs.Width, vs.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(rgb)) g.CopyFromScreen(vs.Left, vs.Top, 0, 0, vs.Size, CopyPixelOperation.SourceCopy);
                return ImageIO.ToArgb(rgb);
            }
        }
    }

    /// <summary>Výběr výřezu přes celou obrazovku: táhni oblast · klik = celý monitor · Enter = vše · Esc = zrušit.</summary>
    sealed class CaptureForm : Form
    {
        readonly Bitmap shot, dim;
        Point start; bool dragging;
        Rectangle sel;
        public Rectangle Result { get; private set; }

        public CaptureForm(Bitmap shot)
        {
            this.shot = shot;
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; Bounds = SystemInformation.VirtualScreen;
            TopMost = true; ShowInTaskbar = false; KeyPreview = true; Cursor = Cursors.Cross;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            dim = new Bitmap(shot);
            using (var g = Graphics.FromImage(dim)) using (var b = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillRectangle(b, 0, 0, dim.Width, dim.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.DrawImageUnscaled(dim, 0, 0);
            if (sel.Width > 0 && sel.Height > 0)
            {
                g.DrawImage(shot, sel, sel, GraphicsUnit.Pixel);
                using (var p = new Pen(Theme.Accent, 2)) g.DrawRectangle(p, sel);
                string t = $"{sel.Width} × {sel.Height}";
                var sz = g.MeasureString(t, Ui.Font);
                var r = new RectangleF(sel.X, Math.Max(0, sel.Y - sz.Height - 6), sz.Width + 8, sz.Height + 4);
                using (var b = new SolidBrush(Color.FromArgb(220, 30, 35, 41))) g.FillRectangle(b, r);
                g.DrawString(t, Ui.Font, Brushes.White, r.X + 4, r.Y + 2);
            }
            var scr = Screen.FromPoint(Cursor.Position).Bounds;
            scr.Offset(-Bounds.X, -Bounds.Y);
            string help = "Táhni myší výřez · klik = celý tento monitor · Enter = všechny monitory · Esc = zrušit";
            var hs = g.MeasureString(help, Ui.Font);
            var hr = new RectangleF(scr.X + (scr.Width - hs.Width) / 2 - 10, scr.Y + 16, hs.Width + 20, hs.Height + 10);
            using (var b = new SolidBrush(Color.FromArgb(230, 30, 35, 41))) g.FillRectangle(b, hr);
            g.DrawString(help, Ui.Font, Brushes.White, hr.X + 10, hr.Y + 5);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { DialogResult = DialogResult.Cancel; return; }
            start = e.Location; dragging = true; sel = Rectangle.Empty;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging) return;
            sel = Rectangle.FromLTRB(Math.Min(start.X, e.X), Math.Min(start.Y, e.Y), Math.Max(start.X, e.X), Math.Max(start.Y, e.Y));
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!dragging) return;
            dragging = false;
            if (sel.Width < 4 || sel.Height < 4)
            {
                var scr = Screen.FromPoint(PointToScreen(e.Location)).Bounds;
                scr.Offset(-Bounds.X, -Bounds.Y);
                Result = scr;
            }
            else Result = sel;
            DialogResult = DialogResult.OK;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel;
            if (e.KeyCode == Keys.Enter) { Result = new Rectangle(0, 0, shot.Width, shot.Height); DialogResult = DialogResult.OK; }
            base.OnKeyDown(e);
        }

        protected override void Dispose(bool disposing) { if (disposing) dim.Dispose(); base.Dispose(disposing); }
    }
}
