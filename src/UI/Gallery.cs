// Galerie vpravo nad historií: rodiny tvarů ve dvou sloupcích (šipky, čáry, mnohoúhelníky, hvězdy, značky, bubliny, nadpisy,
// rámečky). Klik na rodinu použije naposledy zvolený tvar, šipka ▾ rozbalí celou rodinu s náhledy.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.Model;

namespace PaintBoy.UI
{
    sealed class Gallery : Control
    {
        public sealed class Variant { public string Name, Tool, Glyph; public Action Apply; public Func<Obj> Sample; }
        public sealed class Family { public string Name; public Variant[] Items; public int Last; public int MenuIcon = 24; }

        readonly MainForm F;
        public readonly List<Family> Families;
        readonly List<(Rectangle main, Rectangle arrow, Family f)> cells = new List<(Rectangle, Rectangle, Family)>();
        readonly ToolTip tip = new ToolTip { InitialDelay = 350 };
        static readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>();
        (Family f, bool arrow) hover;
        readonly int head = Ui.S(24), rowH = Ui.S(32);

        public Gallery(MainForm f)
        {
            F = f;
            Families = Build();
            var last = Settings.Str("gallery.last").Split(',');
            for (int i = 0; i < Families.Count && i < last.Length; i++)
                if (int.TryParse(last[i], out int v) && v >= 0 && v < Families[i].Items.Length) Families[i].Last = v;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Chrome;
            Dock = DockStyle.Top;
            Height = head + (Families.Count + 1) / 2 * rowH + Ui.S(6);
            AccessibleName = "Galerie tvarů";
        }

        // ---- obsah galerie ----
        static Color Ink => Theme.Ink2;
        static LineObj Ln(bool arrow, int form, int head = 0, int dash = 0) =>
            new LineObj { A = new PointF(6, 66), B = new PointF(70, 14), Arrow = arrow, Form = form, Head = head, Dash = dash, Bend = form == 2 ? 0.22f : 0.3f, Amp = 5, Wave = 15, Width = 4, C1 = Ink };
        static ShapeObj Sh(int type, int sides = 5, float? adj = null) =>
            new ShapeObj { R = new RectangleF(4, 6, 70, 64), Type = type, Sides = sides, Adjust = adj ?? ShapeObj.DefaultAdjust(type), Width = 4, C1 = Ink };
        static StampObj St(int type) => new StampObj { R = new RectangleF(2, 2, 72, 72), Type = type };
        static Variant V(string name, string tool, Action apply, Func<Obj> sample = null, string glyph = null) =>
            new Variant { Name = name, Tool = tool, Apply = apply ?? (() => { }), Sample = sample, Glyph = glyph };
        static Action Set(params (string k, object v)[] kv) => () => { foreach (var (k, v) in kv) Settings.Set(k, v); };

        static List<Family> Build()
        {
            var fam = new List<Family>
            {
                new Family { Name = "Šipky", Items = new[]
                {
                    V("Šipka", "arrow", Set(("arrow.head", 0)), () => Ln(true, 0)),
                    V("Šipka s otevřenou hlavou", "arrow", Set(("arrow.head", 1)), () => Ln(true, 0, 1)),
                    V("Oboustranná šipka", "arrow", Set(("arrow.head", 2)), () => Ln(true, 0, 2)),
                    V("Bloková šipka", "arrow", Set(("arrow.head", 3)), () => Ln(true, 0, 3)),
                    V("Prohnutá šipka", "arrowcurve", Set(("arrow.head", 0), ("curve.form", 1)), () => Ln(true, 1)),
                    V("Šipka esíčko", "arrowcurve", Set(("arrow.head", 0), ("curve.form", 2)), () => Ln(true, 2)),
                    V("Šipka po volné křivce", "arrowcurve", Set(("arrow.head", 0), ("curve.form", 6)), () => Ln(true, 6)),
                    V("Prohnutá bloková šipka", "arrowcurve", Set(("arrow.head", 3), ("curve.form", 1)), () => Ln(true, 1, 3)),
                    V("Zvlněná šipka", "arrowwave", Set(("arrow.head", 0), ("wave.form", 3)), () => Ln(true, 3)),
                    V("Klikatá šipka", "arrowwave", Set(("arrow.head", 0), ("wave.form", 4)), () => Ln(true, 4)),
                    V("Šipka se smyčkami", "arrowwave", Set(("arrow.head", 0), ("wave.form", 5)), () => Ln(true, 5)),
                } },
                new Family { Name = "Čáry", Items = new[]
                {
                    V("Čára", "line", Set(("line.dash", 0)), () => Ln(false, 0)),
                    V("Čárkovaná čára", "line", Set(("line.dash", 1)), () => Ln(false, 0, 0, 1)),
                    V("Tečkovaná čára", "line", Set(("line.dash", 2)), () => Ln(false, 0, 0, 2)),
                    V("Oblouk", "curve", Set(("line.dash", 0), ("curve.form", 1)), () => Ln(false, 1)),
                    V("Esíčko", "curve", Set(("line.dash", 0), ("curve.form", 2)), () => Ln(false, 2)),
                    V("Volná křivka (dvě táhla)", "curve", Set(("line.dash", 0), ("curve.form", 6)), () => Ln(false, 6)),
                    V("Vlnovka", "wave", Set(("line.dash", 0), ("wave.form", 3)), () => Ln(false, 3)),
                    V("Klikatice", "wave", Set(("line.dash", 0), ("wave.form", 4)), () => Ln(false, 4)),
                    V("Smyčky", "wave", Set(("line.dash", 0), ("wave.form", 5)), () => Ln(false, 5)),
                    V("Lomená čára (klikáním)", "polygon", null, null, "polygon"),
                } },
                new Family { Name = "Tvary", Items = new[]
                {
                    V("Trojúhelník", "shape", () => ShapeTool.Choose(0), () => Sh(0)),
                    V("Pravoúhlý trojúhelník", "shape", () => ShapeTool.Choose(0, 0, 0), () => Sh(0, 5, 0)),
                    V("Kosodélník", "shape", () => ShapeTool.Choose(1), () => Sh(1)),
                    V("Lichoběžník", "shape", () => ShapeTool.Choose(2), () => Sh(2)),
                    V("Kosočtverec", "shape", () => ShapeTool.Choose(3), () => Sh(3)),
                    V("Pětiúhelník", "shape", () => ShapeTool.Choose(4, 5), () => Sh(4, 5)),
                    V("Šestiúhelník", "shape", () => ShapeTool.Choose(4, 6), () => Sh(4, 6)),
                    V("Osmiúhelník", "shape", () => ShapeTool.Choose(4, 8), () => Sh(4, 8)),
                    V("Mnohoúhelník klikáním", "polygon", null, null, "polygon"),
                    V("Srdce", "shape", () => ShapeTool.Choose(7), () => Sh(7)),
                    V("Mrak", "shape", () => ShapeTool.Choose(8), () => Sh(8)),
                    V("Kříž", "shape", () => ShapeTool.Choose(10), () => Sh(10)),
                } },
                new Family { Name = "Hvězdy", Items = new[]
                {
                    V("Hvězda", "shape", () => ShapeTool.Choose(5, 5, 0.45f), () => Sh(5, 5, 0.45f)),
                    V("Hvězda se 4 cípy", "shape", () => ShapeTool.Choose(5, 4, 0.4f), () => Sh(5, 4, 0.4f)),
                    V("Hvězda se 6 cípy", "shape", () => ShapeTool.Choose(5, 6, 0.55f), () => Sh(5, 6, 0.55f)),
                    V("Hvězda s 8 cípy", "shape", () => ShapeTool.Choose(5, 8, 0.5f), () => Sh(5, 8, 0.5f)),
                    V("Výbuch", "shape", () => ShapeTool.Choose(6), () => Sh(6)),
                } },
                new Family { Name = "Značky", Items = new[]
                {
                    V("Fajfka – v pořádku", "ok", Set(("mark.badge", false)), () => St(0)),
                    V("Křížek – špatně", "wrong", Set(("mark.badge", false)), () => St(1)),
                    V("Vykřičník – upozornění", "warn", Set(("mark.badge", false)), () => St(6)),
                    V("Otazník – co je to?", "question", Set(("mark.badge", false)), () => St(7)),
                    V("Fajfka v kroužku", "ok", Set(("mark.badge", true)), () => St(8)),
                    V("Křížek v kroužku", "wrong", Set(("mark.badge", true)), () => St(9)),
                    V("Vykřičník v kroužku", "warn", Set(("mark.badge", true)), () => St(10)),
                    V("Otazník v kroužku", "question", Set(("mark.badge", true)), () => St(3)),
                    V("Pozor", "stamp", Set(("stamp.kind", 2)), () => St(2)),
                    V("Info", "stamp", Set(("stamp.kind", 4)), () => St(4)),
                    V("Hvězda", "stamp", Set(("stamp.kind", 5)), () => St(5)),
                    V("Zákaz", "stamp", Set(("stamp.kind", 11)), () => St(11)),
                } },
                new Family { Name = "Bubliny", Items = BubbleObj.Styles.Select((n, i) => V("Bublina – " + n.ToLowerInvariant(), "bubble", Set(("bubble.kind", i)),
                    () => new BubbleObj { Pos = new PointF(26, 10), Tail = new PointF(6, 70), Text = "Aa", SizePt = 11, Style = i, Width = 3, C1 = Ink, C2 = Color.White }))
                    .Concat(new[] { V("Popisek: rámeček a bublina", "callout", Set(("bubble.kind", 0)),
                        () => new CalloutObj { Target = new RectangleF(4, 44, 34, 28), Pos = new PointF(46, 6), Text = "Aa", SizePt = 11, Width = 3, FrameWidth = 4, C1 = Ink, C2 = Color.White }) }).ToArray() },
                new Family { Name = "Nadpisy", MenuIcon = 34, Items = TitleObj.Styles.Select((n, i) => V("Nadpis – " + n.ToLowerInvariant(), "title",
                    Set(("title.style", i), ("title.font", TitleObj.StyleFonts[i])),
                    () => new TitleObj { Pos = new PointF(20, 14), Text = "Aa", Style = i, SizePt = 30, FontName = TitleObj.StyleFonts[i], Bold = true,
                        C1 = i == 1 ? Color.FromArgb(0, 190, 255) : Color.FromArgb(224, 32, 27), C2 = Color.White })).ToArray() },
                new Family { Name = "Rámečky", Items = new[]
                {
                    V("Rámeček", "rect", Set(("shape.fill", 0), ("shape.round", false)), null, "rect"),
                    V("Zaoblený rámeček", "rect", Set(("shape.fill", 0), ("shape.round", true)), null, "round"),
                    V("Kroužek", "ellipse", Set(("shape.fill", 0)), null, "ellipse"),
                    V("Zakroužkování od ruky", "shape", () => ShapeTool.Choose(9), () => Sh(9)),
                    V("Zvýraznění oblasti (ztmavit okolí)", "spotlight", Set(("spot.ellipse", false)), null, "spotlight"),
                    V("Zvýraznění kruhem", "spotlight", Set(("spot.ellipse", true)), null, "spotellipse"),
                    V("Lupa: zvětšený výřez", "magnifier", null, null, "magnifier"),
                    V("Zakrytí černě", "redact", Set(("redact.mode", 0)), null, "redact"),
                    V("Zakrytí okolní barvou", "redact", Set(("redact.mode", 1)), null, "redact1"),
                    V("Pixelace", "redact", Set(("redact.mode", 2)), null, "pixelate"),
                    V("Rozmazání", "redact", Set(("redact.mode", 3)), null, "blur"),
                } },
            };
            return fam;
        }

        // ---- náhledy ----
        /// <summary>Ikona varianty: skutečný objekt nakreslený zvlášť a zmenšený do čtverce (ostrý v každém měřítku).</summary>
        public static Bitmap Icon(Variant v, int size)
        {
            string key = v.Name + "|" + size;
            if (icons.TryGetValue(key, out var b)) return b;
            b = new Bitmap(size, size);
            if (v.Sample == null) { using (var g = Graphics.FromImage(b)) Glyphs.Draw(g, v.Glyph ?? "shape", size, Theme.Ink2); }
            else
            {
                var o = v.Sample();
                var r = o.Bounds();
                if (r.X < 2 || r.Y < 2) { o.Move(Math.Max(0, 2 - r.X), Math.Max(0, 2 - r.Y)); r = o.Bounds(); }
                int w = Math.Max(4, Math.Min(400, r.Right + 4)), h = Math.Max(4, Math.Min(400, r.Bottom + 4));
                using (var big = new Bitmap(w, h, Raster.Fmt))
                {
                    o.Paint(big);
                    var c = Opaque(big);
                    if (!c.IsEmpty)
                        using (var g = Graphics.FromImage(b))
                        {
                            float k = Math.Min((size - 1f) / c.Width, (size - 1f) / c.Height);
                            if (k > 1.6f) k = 1.6f;
                            float dw = c.Width * k, dh = c.Height * k;
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(big, new RectangleF((size - dw) / 2, (size - dh) / 2, dw, dh), c, GraphicsUnit.Pixel);
                        }
                }
            }
            icons[key] = b;
            return b;
        }

        static Rectangle Opaque(Bitmap b)
        {
            var a = Raster.Read(b, Raster.Bounds(b), out int s);
            int l = int.MaxValue, t = int.MaxValue, r = -1, bt = -1;
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                    if (a[y * s + x] >> 24 > 16) { if (x < l) l = x; if (x > r) r = x; if (y < t) t = y; if (y > bt) bt = y; }
            return r < 0 ? Rectangle.Empty : Rectangle.FromLTRB(l, t, r + 1, bt + 1);
        }

        // ---- volba ----
        public void Use(Family f, int i)
        {
            f.Last = i;
            Settings.Set("gallery.last", string.Join(",", Families.Select(x => x.Last)));
            var v = f.Items[i];
            v.Apply();
            F.UseTool(v.Tool);
            F.Status(v.Name + " · " + (F.CurrentTool?.Hint ?? ""));
            Invalidate();
        }

        /// <summary>Rozbalí rodinu (samotest tak vyfotí nabídku s náhledy).</summary>
        public ContextMenuStrip Open(int family) { var c = cells[family]; return ShowMenu(c.f, Rectangle.Union(c.main, c.arrow)); }

        ContextMenuStrip ShowMenu(Family f, Rectangle at)
        {
            var m = new ContextMenuStrip { Renderer = MainForm.Renderer, ImageScalingSize = new Size(Ui.S(f.MenuIcon), Ui.S(f.MenuIcon)), ShowImageMargin = true };
            for (int i = 0; i < f.Items.Length; i++)
            {
                int k = i;
                var it = new ToolStripMenuItem(f.Items[i].Name, Icon(f.Items[i], Ui.S(f.MenuIcon)), (s, e) => Use(f, k)) { Checked = i == f.Last };
                m.Items.Add(it);
            }
            m.Closed += (s, e) => BeginInvoke(new Action(m.Dispose));
            m.Show(this, new Point(at.Right, at.Bottom), ToolStripDropDownDirection.BelowLeft);   // do plátna, ne za okraj okna
            return m;
        }

        // ---- kreslení a myš ----
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            cells.Clear();
            int pad = Ui.S(4), w = (Width - pad * 3) / 2, aw = Ui.S(16);
            for (int i = 0; i < Families.Count; i++)
            {
                var r = new Rectangle(pad + (i % 2) * (w + pad), head + (i / 2) * rowH, w, rowH - Ui.S(3));
                cells.Add((new Rectangle(r.X, r.Y, r.Width - aw, r.Height), new Rectangle(r.Right - aw, r.Y, aw, r.Height), Families[i]));
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Chrome);
            using (var p = new Pen(Theme.Line)) { g.DrawLine(p, 0, 0, 0, Height); g.DrawLine(p, 0, Height - 1, Width, Height - 1); }
            TextRenderer.DrawText(g, "Tvary a značky", Ui.Bold, new Rectangle(Ui.S(6), 0, Width, head), Theme.Ink2, TextFormatFlags.VerticalCenter);
            string active = F.CurrentTool?.Id;
            int icon = Glyphs.IconSize;
            foreach (var (main, arrow, f) in cells)
            {
                var whole = Rectangle.Union(main, arrow);
                bool on = f.Items[f.Last].Tool == active && f.Items.Any(v => v.Tool == active);
                using (var path = FlatRenderer.Round(whole, Ui.S(4)))
                {
                    using (var b = new SolidBrush(on ? Theme.AccentSoft : hover.f == f ? Theme.Hover : Color.White)) g.FillPath(b, path);
                    using (var pen = new Pen(on ? Theme.Accent : Theme.Line)) g.DrawPath(pen, path);
                }
                if (hover.f == f && hover.arrow) using (var b = new SolidBrush(Theme.Press)) g.FillRectangle(b, arrow.X, arrow.Y + 1, arrow.Width - 1, arrow.Height - 2);
                using (var pen = new Pen(Theme.Line)) g.DrawLine(pen, arrow.X, arrow.Y + Ui.S(5), arrow.X, arrow.Bottom - Ui.S(5));
                g.DrawImage(Icon(f.Items[f.Last], icon), main.X + Ui.S(4), main.Y + (main.Height - icon) / 2, icon, icon);
                var tr = new Rectangle(main.X + Ui.S(8) + icon, main.Y, main.Width - icon - Ui.S(9), main.Height);
                TextRenderer.DrawText(g, f.Name, Ui.Small, tr, Theme.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                var c = new Point(arrow.X + arrow.Width / 2, arrow.Y + arrow.Height / 2);
                using (var b = new SolidBrush(Theme.Ink2))
                    g.FillPolygon(b, new[] { new Point(c.X - Ui.S(3), c.Y - Ui.S(1)), new Point(c.X + Ui.S(3) + 1, c.Y - Ui.S(1)), new Point(c.X, c.Y + Ui.S(2) + 1) });
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            var hit = cells.FirstOrDefault(c => c.main.Contains(e.Location) || c.arrow.Contains(e.Location));
            var h = (hit.f, hit.f != null && hit.arrow.Contains(e.Location));
            if (h == hover) return;
            hover = h;
            tip.SetToolTip(this, hit.f == null ? "" : h.Item2 ? hit.f.Name + ": všechny tvary" : hit.f.Items[hit.f.Last].Name + " (▾ další)");
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { hover = (null, false); Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            var hit = cells.FirstOrDefault(c => c.main.Contains(e.Location) || c.arrow.Contains(e.Location));
            if (hit.f == null) return;
            if (e.Button == MouseButtons.Right || hit.arrow.Contains(e.Location)) ShowMenu(hit.f, Rectangle.Union(hit.main, hit.arrow));
            else if (e.Button == MouseButtons.Left) Use(hit.f, hit.f.Last);
        }

        protected override void Dispose(bool disposing) { if (disposing) tip.Dispose(); base.Dispose(disposing); }
    }
}
