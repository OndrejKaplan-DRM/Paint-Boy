// Plátno: zobrazení obrázku se zoomem a posuvníky, předání myši a kláves nástroji, táhla okraje plátna.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed class Canvas : Control
    {
        public Doc Doc { get; private set; }
        public Tool Tool;
        public float Zoom { get; private set; } = 1f;
        public static readonly float[] Steps = { 0.05f, 0.1f, 0.125f, 0.167f, 0.25f, 0.333f, 0.5f, 0.667f, 0.75f, 1f, 1.25f, 1.5f, 2f, 3f, 4f, 6f, 8f, 12f, 16f, 24f, 32f };
        public event Action ViewChanged;
        public event Action<PointF?> PointerMoved;
        public event Action<Size> CanvasResizeRequested;
        public Func<bool> SpaceHeld = () => false;

        readonly HScrollBar hs = new HScrollBar();
        readonly VScrollBar vs = new VScrollBar();
        readonly Panel corner = new Panel { BackColor = Theme.Chrome };
        float scrollX, scrollY, originX, originY;
        Rectangle view;
        bool panning; Point panStart; float panSX, panSY;
        int edge = -1; Size edgeSize;
        readonly Timer blink = new Timer { Interval = 530 };
        public bool CaretVisible { get; private set; } = true;
        TextureBrush checker;
        readonly Preview preview = new Preview();       // zmenšený obrázek pro zoom pod 100 %
        public Preview Preview => preview;

        public Canvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Desk;
            hs.Scroll += (s, e) => { scrollX = hs.Value; Relayout(); Invalidate(); ViewChanged?.Invoke(); };
            vs.Scroll += (s, e) => { scrollY = vs.Value; Relayout(); Invalidate(); ViewChanged?.Invoke(); };
            Controls.Add(hs); Controls.Add(vs); Controls.Add(corner);
            blink.Tick += (s, e) => { if (Tool != null && Tool.Editing) { CaretVisible = !CaretVisible; Invalidate(); } else CaretVisible = true; };
            blink.Start();
            using (var b = new Bitmap(16, 16))
            {
                using (var g = Graphics.FromImage(b)) { g.Clear(Color.White); g.FillRectangle(Brushes.Gainsboro, 0, 0, 8, 8); g.FillRectangle(Brushes.Gainsboro, 8, 8, 8, 8); }
                checker = new TextureBrush(b);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { blink.Dispose(); toastTimer?.Dispose(); checker?.Dispose(); preview.Dispose(); }
            base.Dispose(disposing);
        }

        public void SetDoc(Doc d)
        {
            preview.Drop();
            if (Doc != null) { Doc.Changed -= OnDocChanged; Doc.Resized -= OnDocResized; }
            Doc = d;
            Doc.Changed += OnDocChanged;
            Doc.Resized += OnDocResized;
            FitOrActual();
            // dlouhá stránka by celá byla nečitelný proužek: otevře se na šířku okna, od začátku (celou ji ukáže Na velikost okna)
            float wide = Math.Min(1f, (ClientSize.Width - Ui.BarWidth - Margin_ * 2 - 1) / (float)Doc.Width);
            if (Doc.Height > Doc.Width * 2 && Zoom < 0.5f && wide > Zoom * 1.5f) { Zoom = Math.Max(Steps[0], wide); scrollX = scrollY = 0; Relayout(); Invalidate(); ViewChanged?.Invoke(); }
        }

        void OnDocChanged(Rectangle r) { preview.Invalidate(r); if (r.IsEmpty) Invalidate(); else InvalidateImage(r); }
        void OnDocResized() { preview.Invalidate(Rectangle.Empty); Relayout(); Invalidate(); ViewChanged?.Invoke(); }

        public void InvalidateImage(Rectangle r)
        {
            var v = ToView(new RectangleF(r.X, r.Y, r.Width, r.Height));
            Invalidate(Rectangle.Inflate(Rectangle.Round(v), 3, 3));
        }

        // ---- souřadnice ----
        public PointF ToImage(Point v) => new PointF((v.X - originX) / Zoom, (v.Y - originY) / Zoom);
        public PointF ToView(PointF p) => new PointF(originX + p.X * Zoom, originY + p.Y * Zoom);
        public RectangleF ToView(RectangleF r) => new RectangleF(originX + r.X * Zoom, originY + r.Y * Zoom, r.Width * Zoom, r.Height * Zoom);
        public RectangleF ImageView => Doc == null ? RectangleF.Empty : new RectangleF(originX, originY, Doc.Width * Zoom, Doc.Height * Zoom);
        public Rectangle ViewRect => view;

        /// <summary>Viditelná část obrázku v jeho souřadnicích.</summary>
        public RectangleF VisibleImage
        {
            get
            {
                var a = ToImage(view.Location); var b = ToImage(new Point(view.Right, view.Bottom));
                var r = RectangleF.FromLTRB(a.X, a.Y, b.X, b.Y);
                r.Intersect(new RectangleF(0, 0, Doc.Width, Doc.Height));
                return r;
            }
        }

        int Margin_ => Ui.S(24);

        void Relayout()
        {
            if (Doc == null) return;
            float cw = Doc.Width * Zoom + 2 * Margin_, ch = Doc.Height * Zoom + 2 * Margin_;
            int sb = Ui.BarWidth, sh = Ui.BarHeight;
            var client = ClientSize;
            bool needH = cw > client.Width, needV = ch > client.Height;
            if (needH && !needV) needV = ch > client.Height - sh;
            if (needV && !needH) needH = cw > client.Width - sb;
            int vw = Math.Max(1, client.Width - (needV ? sb : 0)), vh = Math.Max(1, client.Height - (needH ? sh : 0));
            view = new Rectangle(0, 0, vw, vh);
            scrollX = Math.Max(0, Math.Min(scrollX, cw - vw));
            scrollY = Math.Max(0, Math.Min(scrollY, ch - vh));
            // počátek obrázku vždy na celém pixelu okna: s půlkou (po zoomu kolečkem, po Reveal) by se při 100 % kreslilo o pixel
            // vedle toho, co je vidět pod kurzorem
            originX = (float)Math.Round(needH ? Margin_ - scrollX : (vw - Doc.Width * Zoom) / 2);
            originY = (float)Math.Round(needV ? Margin_ - scrollY : (vh - Doc.Height * Zoom) / 2);
            if (!needH) scrollX = 0;
            if (!needV) scrollY = 0;
            hs.Visible = needH; vs.Visible = needV; corner.Visible = needH && needV;
            if (needH) { hs.SetBounds(0, vh, vw, sh); hs.Maximum = (int)Math.Ceiling(cw); hs.LargeChange = vw; hs.SmallChange = Ui.S(40); hs.Value = (int)Math.Min(scrollX, Math.Max(0, hs.Maximum - hs.LargeChange + 1)); }
            if (needV) { vs.SetBounds(vw, 0, sb, vh); vs.Maximum = (int)Math.Ceiling(ch); vs.LargeChange = vh; vs.SmallChange = Ui.S(40); vs.Value = (int)Math.Min(scrollY, Math.Max(0, vs.Maximum - vs.LargeChange + 1)); }
            if (needH && needV) corner.SetBounds(vw, vh, sb, sh);
            Model.Obj.HitTol = Ui.S(5) / Zoom;
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Relayout(); }

        /// <summary>Okno přešlo na monitor s jiným měřítkem: okraje, posuvníky a táhla podle něj, zoom zůstane.</summary>
        public void Rescaled() { Relayout(); Invalidate(); ViewChanged?.Invoke(); }

        // ---- zoom ----
        public void SetZoom(float z, Point? anchor = null)
        {
            if (Doc == null) return;
            z = Math.Max(Steps[0], Math.Min(Steps[Steps.Length - 1], z));
            var a = anchor ?? new Point(view.Width / 2, view.Height / 2);
            var ip = ToImage(a);
            Zoom = z;
            Relayout();
            scrollX = Margin_ + ip.X * Zoom - a.X;
            scrollY = Margin_ + ip.Y * Zoom - a.Y;
            Relayout();
            Invalidate();
            ViewChanged?.Invoke();
        }

        public void ZoomStep(int dir, Point? anchor = null)
        {
            float z = Zoom;
            float next = dir > 0 ? Steps.FirstOrDefault(s => s > z * 1.001f) : Steps.LastOrDefault(s => s < z * 0.999f);
            if (next > 0) SetZoom(next, anchor);
        }

        public float FitZoom()
        {
            if (Doc == null) return 1;
            int m = Margin_ * 2 + 1;            // stejný okraj jako Relayout, jinak by „na velikost okna“ mělo zbytečný posuvník a uříznutá táhla
            float z = Math.Min((ClientSize.Width - m) / (float)Doc.Width, (ClientSize.Height - m) / (float)Doc.Height);
            return Math.Max(Steps[0], Math.Min(1f, z));
        }

        public void FitOrActual() { Zoom = FitZoom(); scrollX = scrollY = 0; Relayout(); Invalidate(); ViewChanged?.Invoke(); }

        // ---- kreslení ----
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var b = new SolidBrush(Theme.Desk)) g.FillRectangle(b, e.ClipRectangle);
            if (Doc == null) return;
            var img = ImageView;
            using (var p = new Pen(Color.FromArgb(40, 0, 0, 0))) g.DrawRectangle(p, img.X - 1, img.Y - 1, img.Width + 1, img.Height + 1);
            var clip = Rectangle.Intersect(e.ClipRectangle, Rectangle.Ceiling(img));
            clip.Intersect(view);
            if (clip.Width > 0 && clip.Height > 0)
            {
                g.SetClip(clip);
                if (Doc.MayHaveAlpha) { checker.ResetTransform(); checker.TranslateTransform(originX, originY); g.FillRectangle(checker, clip); }
                int sx0 = Math.Max(0, (int)Math.Floor((clip.X - originX) / Zoom) - 2), sy0 = Math.Max(0, (int)Math.Floor((clip.Y - originY) / Zoom) - 2);
                int sx1 = Math.Min(Doc.Width, (int)Math.Ceiling((clip.Right - originX) / Zoom) + 2), sy1 = Math.Min(Doc.Height, (int)Math.Ceiling((clip.Bottom - originY) / Zoom) + 2);
                if (Preview.Fits(Doc.Bmp.Size, Zoom))
                {   // zoom pod 100 %: hotový zmenšený obrázek, pixel na pixel (počátek je vždy na celém pixelu okna)
                    var part = new Rectangle(clip.X - (int)originX, clip.Y - (int)originY, clip.Width, clip.Height);
                    var small = preview.Get(Doc, Zoom, part);
                    g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.CompositingMode = preview.Transparent ? CompositingMode.SourceOver : CompositingMode.SourceCopy;
                    g.DrawImage(small, clip, part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel);
                    g.CompositingMode = CompositingMode.SourceOver;
                }
                else if (sx1 > sx0 && sy1 > sy0)
                {
                    var src = new RectangleF(sx0, sy0, sx1 - sx0, sy1 - sy0);
                    var d = ToView(src);
                    var pts = new[] { d.Location, new PointF(d.Right, d.Top), new PointF(d.Left, d.Bottom) };
                    g.InterpolationMode = Zoom >= 1 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBilinear;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.CompositingMode = CompositingMode.SourceOver;
                    if (Zoom >= 1) g.DrawImage(Doc.Bmp, pts, src, GraphicsUnit.Pixel);       // bez ImageAttributes je GDI+ výrazně rychlejší
                    else
                        using (var ia = new ImageAttributes())
                        {
                            ia.SetWrapMode(WrapMode.TileFlipXY);
                            g.DrawImage(Doc.Bmp, pts, src, GraphicsUnit.Pixel, ia);
                        }
                    if (Zoom >= 8) DrawGrid(g, sx0, sy0, sx1, sy1);
                }
                g.ResetClip();
            }
            g.PixelOffsetMode = PixelOffsetMode.Default;
            g.InterpolationMode = InterpolationMode.Default;
            if (Tool == null || !Tool.Busy) DrawEdgeHandles(g);
            Tool?.Overlay(g);
            if (edge >= 0) DrawEdgePreview(g);
            DrawScene(g);
            DrawToast(g);
        }

        // ---- průvodce: obraz přes plátno (vymyšlená obrazovka, mail, mřížka), výběr výřezu ----
        Bitmap scene; public RectangleF? SceneSelection;
        public Bitmap Scene { get => scene; set { scene = value; SceneSelection = null; Invalidate(); } }

        /// <summary>Kde se obraz průvodce kreslí: vycentrovaný a zmenšený do plátna s okrajem.</summary>
        public RectangleF SceneRect
        {
            get
            {
                if (scene == null) return RectangleF.Empty;
                float m = Ui.S(24), k = Math.Min(1f, Math.Min((ClientSize.Width - 2 * m) / scene.Width, (ClientSize.Height - 2 * m) / scene.Height));
                float w = scene.Width * k, h = scene.Height * k;
                return new RectangleF((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
            }
        }

        public PointF SceneToView(PointF p) { var r = SceneRect; return new PointF(r.X + p.X * r.Width / scene.Width, r.Y + p.Y * r.Height / scene.Height); }

        void DrawScene(Graphics g)
        {
            if (scene == null) return;
            using (var dim = new SolidBrush(Color.FromArgb(110, 15, 23, 42))) g.FillRectangle(dim, ClientRectangle);
            var r = SceneRect;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(sh, r.X + Ui.S(4), r.Y + Ui.S(6), r.Width, r.Height);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(scene, r);
            g.InterpolationMode = InterpolationMode.Default;
            if (SceneSelection is RectangleF sel)
            {
                var a = SceneToView(sel.Location); var b = SceneToView(new PointF(sel.Right, sel.Bottom));
                var v = RectangleF.FromLTRB(a.X, a.Y, b.X, b.Y);
                using (var shade = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
                using (var outside = new Region(r)) { outside.Exclude(v); g.FillRegion(shade, outside); }
                using (var p = new Pen(Color.White, Ui.S(2)) { DashPattern = new[] { 3f, 2f } }) g.DrawRectangle(p, v.X, v.Y, v.Width, v.Height);
                using (var p = new Pen(Color.FromArgb(227, 36, 27), Ui.S(1))) g.DrawRectangle(p, v.X - 1, v.Y - 1, v.Width + 2, v.Height + 2);
            }
            g.SmoothingMode = SmoothingMode.None;
        }

        // ---- krátké oznámení vpravo dole (Uloženo, Zkopírováno): žádné okno, za 2,5 s zmizí ----
        string toast; DateTime toastAt; Timer toastTimer;
        public string ToastText => toast;

        public void Toast(string text)
        {
            if (toast != null) Invalidate(toastRect);
            toast = text; toastAt = DateTime.Now;
            if (toastTimer == null)
            {
                toastTimer = new Timer { Interval = 100 };
                toastTimer.Tick += (s, e) =>
                {   // dvě vteřiny stojí, pak zmizí: překresluje se jen on, ne celé plátno
                    double age = (DateTime.Now - toastAt).TotalMilliseconds;
                    if (age > 2600) { toast = null; toastTimer.Stop(); }
                    if (age > 1900) Invalidate(toastRect);
                };
            }
            toastTimer.Start();
            toastRect = Rectangle.Inflate(ToastBox(), 2, 2);
            Invalidate(toastRect);
        }

        Rectangle toastRect;        // kde je oznámení právě nakreslené (po změně velikosti okna jinde)
        Rectangle ToastBox()
        {
            var sz = TextRenderer.MeasureText(toast, Ui.Bold);
            return new Rectangle(ClientSize.Width - sz.Width - Ui.S(40), ClientSize.Height - sz.Height - Ui.S(30), sz.Width + Ui.S(24), sz.Height + Ui.S(14));
        }

        void DrawToast(Graphics g)
        {
            if (toast == null) return;
            double age = (DateTime.Now - toastAt).TotalMilliseconds;
            int alpha = age < 2000 ? 255 : (int)Math.Max(0, 255 * (1 - (age - 2000) / 600));
            if (alpha <= 0) return;
            var r = ToastBox();
            toastRect = Rectangle.Inflate(r, 2, 2);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = FlatRenderer.Round(r, Ui.S(6)))
            using (var b = new SolidBrush(Color.FromArgb(alpha * 230 / 255, 32, 110, 60))) g.FillPath(b, path);
            g.SmoothingMode = SmoothingMode.None;
            TextRenderer.DrawText(g, toast, Ui.Bold, r, Color.FromArgb(alpha, 255, 255, 255), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        void DrawGrid(Graphics g, int x0, int y0, int x1, int y1)
        {
            using (var p = new Pen(Color.FromArgb(46, 0, 0, 0)))
            {
                for (int x = x0; x <= x1; x++) { float vx = originX + x * Zoom; g.DrawLine(p, vx, originY + y0 * Zoom, vx, originY + y1 * Zoom); }
                for (int y = y0; y <= y1; y++) { float vy = originY + y * Zoom; g.DrawLine(p, originX + x0 * Zoom, vy, originX + x1 * Zoom, vy); }
            }
        }

        Rectangle[] EdgeHandles()
        {
            var img = ImageView; int s = Ui.S(7), o = Ui.S(3);
            return new[]
            {
                new Rectangle((int)img.Right + o, (int)(img.Y + img.Height / 2) - s / 2, s, s),
                new Rectangle((int)(img.X + img.Width / 2) - s / 2, (int)img.Bottom + o, s, s),
                new Rectangle((int)img.Right + o, (int)img.Bottom + o, s, s),
            };
        }

        void DrawEdgeHandles(Graphics g)
        {
            using (var p = new Pen(Theme.Ink3))
                foreach (var r in EdgeHandles()) { g.FillRectangle(Brushes.White, r); g.DrawRectangle(p, r); }
        }

        void DrawEdgePreview(Graphics g)
        {
            var img = ImageView;
            var r = new RectangleF(img.X, img.Y, edgeSize.Width * Zoom, edgeSize.Height * Zoom);
            using (var cut = new HatchBrush(HatchStyle.BackwardDiagonal, Color.FromArgb(150, 200, 30, 30), Color.FromArgb(60, 200, 30, 30)))
            {
                if (r.Right < img.Right) g.FillRectangle(cut, r.Right, img.Y, img.Right - r.Right, Math.Min(img.Height, r.Height));
                if (r.Bottom < img.Bottom) g.FillRectangle(cut, img.X, r.Bottom, img.Width, img.Bottom - r.Bottom);
            }
            using (var p = new Pen(Theme.Accent, Ui.S(1)) { DashStyle = DashStyle.Dash }) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
            Label(g, $"{edgeSize.Width} × {edgeSize.Height}", new PointF(r.Right + Ui.S(6), r.Bottom + Ui.S(6)));
        }

        public void Label(Graphics g, string text, PointF at)
        {
            var sz = g.MeasureString(text, Ui.Small);
            var r = new RectangleF(at.X, at.Y, sz.Width + Ui.S(6), sz.Height + Ui.S(2));
            using (var b = new SolidBrush(Color.FromArgb(220, 30, 35, 41))) g.FillRectangle(b, r);
            g.DrawString(text, Ui.Small, Brushes.White, r.X + Ui.S(3), r.Y + Ui.S(1));
        }

        public void DrawFrame(Graphics g, RectangleF imageRect, bool dashed = true)
        {
            var r = ToView(imageRect);
            using (var w = new Pen(Color.White, 1))
            using (var p = new Pen(Theme.Accent, 1) { DashStyle = dashed ? DashStyle.Dash : DashStyle.Solid })
            {
                g.DrawRectangle(w, r.X, r.Y, r.Width, r.Height);
                g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
            }
        }

        public void DrawHandles(Graphics g, IList<Model.Handle> hs)
        {
            int s = Ui.S(8);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = new Pen(Theme.Accent, Math.Max(1, Ui.S(1.2f))))
                foreach (var h in hs)
                {
                    var v = ToView(h.P);
                    var r = new RectangleF(v.X - s / 2f, v.Y - s / 2f, s, s);
                    g.FillEllipse(Brushes.White, r); g.DrawEllipse(p, r);
                }
            g.SmoothingMode = SmoothingMode.Default;
        }

        public int HandleAt(IList<Model.Handle> hs, Point v)
        {
            int best = -1; float bd = Ui.S(7);
            foreach (var h in hs)
            {
                var p = ToView(h.P);
                float d = (float)Math.Sqrt((p.X - v.X) * (p.X - v.X) + (p.Y - v.Y) * (p.Y - v.Y));
                if (d <= bd) { bd = d; best = h.Id; }
            }
            return best;
        }

        public bool Near(PointF imagePoint, Point v, int px)
        {
            var p = ToView(imagePoint);
            return Math.Abs(p.X - v.X) <= Ui.S(px) && Math.Abs(p.Y - v.Y) <= Ui.S(px);
        }

        public void DrawCaret(Graphics g, RectangleF imageRect)
        {
            if (!CaretVisible) return;
            var r = ToView(imageRect);
            g.FillRectangle(Brushes.Black, r.X, r.Y, Math.Max(1.5f, r.Width), r.Height);
        }

        public void ResetCaret() { CaretVisible = true; }

        // ---- myš a klávesy ----
        protected override bool IsInputKey(Keys k)
        {
            switch (k & Keys.KeyCode)
            {
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down: case Keys.Enter: case Keys.Escape: case Keys.Tab: return true;
            }
            return base.IsInputKey(k);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (Doc == null) return;
            if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && SpaceHeld()))
            { panning = true; panStart = e.Location; panSX = scrollX; panSY = scrollY; Cursor = Cursors.SizeAll; return; }
            if (e.Button == MouseButtons.Left && (Tool == null || !Tool.Busy))
            {
                var hs = EdgeHandles();
                for (int i = 0; i < hs.Length; i++)
                    if (Rectangle.Inflate(hs[i], Ui.S(3), Ui.S(3)).Contains(e.Location)) { edge = i; edgeSize = Doc.Bmp.Size; Capture = true; return; }
            }
            if (e.Button == MouseButtons.Right && (Tool == null || !Tool.Busy) && ObjectMenu != null && ObjectMenu(ToImage(e.Location), e.Location))
            { swallowRightUp = true; return; }      // pravé tlačítko na objekt = nabídka (nástroj klik nedostane)
            Tool?.Down(e, ToImage(e.Location));
        }

        /// <summary>Pravé tlačítko nad nakresleným objektem: MainForm ukáže nabídku a vrátí true.</summary>
        public Func<PointF, Point, bool> ObjectMenu;
        bool swallowRightUp;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (Doc == null) return;
            var p = ToImage(e.Location);
            if (panning)
            {
                scrollX = panSX - (e.X - panStart.X); scrollY = panSY - (e.Y - panStart.Y);
                Relayout(); Invalidate(); ViewChanged?.Invoke(); return;
            }
            if (edge >= 0)
            {
                int w = edge == 1 ? Doc.Width : Math.Max(1, (int)Math.Round(p.X));
                int h = edge == 0 ? Doc.Height : Math.Max(1, (int)Math.Round(p.Y));
                edgeSize = new Size(Math.Min(30000, w), Math.Min(30000, h));
                Invalidate(); PointerMoved?.Invoke(p); return;
            }
            if (e.Button == MouseButtons.None && (Tool == null || !Tool.Busy))
            {
                var hs = EdgeHandles();
                for (int i = 0; i < hs.Length; i++)
                    if (Rectangle.Inflate(hs[i], Ui.S(3), Ui.S(3)).Contains(e.Location))
                    { Cursor = i == 0 ? Cursors.SizeWE : i == 1 ? Cursors.SizeNS : Cursors.SizeNWSE; PointerMoved?.Invoke(p); return; }
                if (SpaceHeld()) { Cursor = Cursors.Hand; return; }
                Cursor = Tool?.Cursor ?? Cursors.Default;
            }
            Tool?.Move(e, p);
            PointerMoved?.Invoke(p);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (panning) { panning = false; Cursor = Tool?.Cursor ?? Cursors.Default; return; }
            if (edge >= 0)
            {
                edge = -1; Capture = false; Invalidate();
                if (edgeSize != Doc.Bmp.Size) CanvasResizeRequested?.Invoke(edgeSize);
                return;
            }
            if (e.Button == MouseButtons.Right && swallowRightUp) { swallowRightUp = false; return; }
            Tool?.Up(e, ToImage(e.Location));
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Tool?.DoubleClick(ToImage(e.Location));
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); PointerMoved?.Invoke(null); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (Doc == null) return;
            if ((ModifierKeys & Keys.Control) != 0) { ZoomStep(e.Delta > 0 ? 1 : -1, e.Location); return; }
            float d = -e.Delta / 120f * Ui.S(60);
            if ((ModifierKeys & Keys.Shift) != 0) scrollX += d; else scrollY += d;
            Relayout(); Invalidate(); ViewChanged?.Invoke();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Tool != null && Tool.KeyDown(e)) { e.Handled = true; e.SuppressKeyPress = Tool.Editing; ResetCaret(); Invalidate(); }
            base.OnKeyDown(e);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (Tool != null && Tool.Char(e.KeyChar)) { e.Handled = true; ResetCaret(); }
            base.OnKeyPress(e);
        }

        /// <summary>Posune pohled tak, aby byl vidět bod obrázku.</summary>
        public void Reveal(PointF p)
        {
            var v = ToView(p);
            if (view.Contains(Point.Round(v))) return;
            scrollX += v.X - view.Width / 2f; scrollY += v.Y - view.Height / 2f;
            Relayout(); Invalidate(); ViewChanged?.Invoke();
        }
    }
}
