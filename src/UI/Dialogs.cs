// Dialogy: nový obrázek, velikost obrázku, velikost plátna s náhledem ořezu, otočení o úhel, vlastnosti (DPI), rámeček; nápověda je v Help.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    static class Dialogs
    {
        public static Color LastBackground = Color.White;

        // ---- šev pro zkoušku: modální okna jdou nahradit funkcí (jinak by zkouška čekala na klik) ----
        /// <summary>Vlastní dialogy a nápověda: funkce dostane sestavené okno (může ho ukázat, vyfotit, nastavit prvky) a vrátí výsledek.</summary>
        public static Func<Form, DialogResult> ShowHook;
        /// <summary>Otázky a hlášení (text, tlačítka) → odpověď.</summary>
        public static Func<string, MessageBoxButtons, DialogResult> AskHook;
        /// <summary>Systémové dialogy: soubor, složka, barva, tisk.</summary>
        public static Func<CommonDialog, DialogResult> CommonHook;

        /// <summary>Kolik modálních oken je právě otevřených. Dokud nějaké je, obrázek pod ním se nesmí vyměnit: dialog počítá s tím, pro který
        /// se otevřel. (Form.Enabled to nepozná, Windows při dialogu vypínají okno mimo WinForms.)</summary>
        public static int Open { get; private set; }
        static DialogResult Modal(Func<DialogResult> show) { Open++; try { return show(); } finally { Open--; } }

        public static DialogResult Show(Form d, IWin32Window owner) => Modal(() => ShowHook != null ? ShowHook(d) : d.ShowDialog(owner));
        public static DialogResult Ask(IWin32Window owner, string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon) =>
            Modal(() => AskHook != null ? AskHook(text, buttons) : MessageBox.Show(owner, text, title, buttons, icon));
        public static DialogResult Common(CommonDialog d, IWin32Window owner) => Modal(() => CommonHook != null ? CommonHook(d) : d.ShowDialog(owner));

        sealed class Dlg : Form
        {
            public readonly TableLayoutPanel Grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Padding = new Padding(Ui.S(12)) };
            public Dlg(string title, int width)
            {
                Text = title; Font = Ui.Font; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false;
                StartPosition = FormStartPosition.CenterParent; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; BackColor = Theme.Paper;
                Grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.S(width)));
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = Ui.S(90), Height = Ui.S(28) };
                var cancel = new Button { Text = "Zrušit", DialogResult = DialogResult.Cancel, Width = Ui.S(90), Height = Ui.S(28) };
                var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(Ui.S(8)), BackColor = Theme.Chrome };
                buttons.Controls.Add(cancel); buttons.Controls.Add(ok);
                AcceptButton = ok; CancelButton = cancel;
                Controls.Add(Grid); Controls.Add(buttons);
            }
            public T Row<T>(string label, T c) where T : Control
            {
                Grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, Ui.S(6), Ui.S(10), Ui.S(4)) });
                c.Margin = new Padding(0, Ui.S(3), 0, Ui.S(3));
                if (!(c is CheckBox) && c.Dock == DockStyle.None && !(c is Panel)) c.Width = Ui.S(160);
                Grid.Controls.Add(c);
                return c;
            }
        }

        static NumericUpDown Num(decimal min, decimal max, decimal val, int dec = 0) =>
            new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, val)), DecimalPlaces = dec, ThousandsSeparator = true, TextAlign = HorizontalAlignment.Right };

        public static Size? NewImage(IWin32Window owner, Size? clip)
        {
            using (var d = new Dlg("Nový obrázek", 240))
            {
                var scr = Screen.PrimaryScreen.Bounds.Size;
                var presets = new List<(string, Size)>
                {
                    ($"Velikost obrazovky {scr.Width} × {scr.Height}", scr), ("Full HD 1920 × 1080", new Size(1920, 1080)), ("HD 1280 × 720", new Size(1280, 720)),
                    ("1024 × 768", new Size(1024, 768)), ("800 × 600", new Size(800, 600)), ("A4 na výšku 150 DPI (1240 × 1754)", new Size(1240, 1754)),
                    ("A4 na šířku 150 DPI (1754 × 1240)", new Size(1754, 1240)), ("Čtverec 1080 × 1080", new Size(1080, 1080)),
                };
                if (clip.HasValue) presets.Insert(0, ($"Jako obrázek ve schránce {clip.Value.Width} × {clip.Value.Height}", clip.Value));
                var combo = d.Row("Předvolba", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = Ui.S(240) });
                combo.Width = Ui.S(240);
                foreach (var p in presets) combo.Items.Add(p.Item1);
                var w = d.Row("Šířka (px)", Num(1, 30000, Settings.Int("new.width")));
                var h = d.Row("Výška (px)", Num(1, 30000, Settings.Int("new.height")));
                var bg = d.Row("Pozadí", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
                bg.Items.AddRange(new object[] { "Bílé", "Průhledné", "Barva 2" }); bg.SelectedIndex = 0;
                combo.SelectedIndexChanged += (s, e) => { var p = presets[combo.SelectedIndex].Item2; w.Value = p.Width; h.Value = p.Height; };
                if (Show(d, owner) != DialogResult.OK) return null;
                LastBackground = bg.SelectedIndex == 1 ? Color.Transparent : bg.SelectedIndex == 2 ? Settings.Col("color.2") : Color.White;
                return new Size((int)w.Value, (int)h.Value);
            }
        }

        public static (int w, int h, bool smooth)? ResizeImage(IWin32Window owner, Size cur)
        {
            using (var d = new Dlg("Velikost obrázku (převzorkování)", 200))
            {
                var pct = d.Row("Procenta", Num(1, 2000, 100));
                var w = d.Row("Šířka (px)", Num(1, 30000, cur.Width));
                var h = d.Row("Výška (px)", Num(1, 30000, cur.Height));
                var keep = d.Row("", new CheckBox { Text = "Zachovat poměr stran", Checked = true, AutoSize = true });
                var q = d.Row("Kvalita", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
                q.Items.AddRange(new object[] { "Hladká (fotky, snímky)", "Ostré pixely (pixel art)" }); q.SelectedIndex = 0;
                var info = d.Row("", new Label { AutoSize = true, ForeColor = Theme.Ink2 });
                bool busy = false;
                void Info() => info.Text = $"{cur.Width} × {cur.Height} → {w.Value} × {h.Value} px";
                pct.ValueChanged += (s, e) => { if (busy) return; busy = true; w.Value = Math.Max(1, Math.Round(cur.Width * pct.Value / 100)); h.Value = Math.Max(1, Math.Round(cur.Height * pct.Value / 100)); busy = false; Info(); };
                w.ValueChanged += (s, e) => { if (busy) return; busy = true; if (keep.Checked) h.Value = Math.Max(1, Math.Min(30000, Math.Round(w.Value * cur.Height / cur.Width))); busy = false; Info(); };
                h.ValueChanged += (s, e) => { if (busy) return; busy = true; if (keep.Checked) w.Value = Math.Max(1, Math.Min(30000, Math.Round(h.Value * cur.Width / cur.Height))); busy = false; Info(); };
                Info();
                if (Show(d, owner) != DialogResult.OK) return null;
                return ((int)w.Value, (int)h.Value, q.SelectedIndex == 0);
            }
        }

        public static (int w, int h, ContentAlignment anchor)? CanvasSize(IWin32Window owner, Bitmap bmp, Color bg)
        {
            using (var d = new Dlg("Velikost plátna (ořez nebo okraj)", 260))
            {
                var w = d.Row("Šířka (px)", Num(1, 30000, bmp.Width));
                var h = d.Row("Výška (px)", Num(1, 30000, bmp.Height));
                var anchor = ContentAlignment.TopLeft;
                var grid = new TableLayoutPanel { ColumnCount = 3, RowCount = 3, Width = Ui.S(90), Height = Ui.S(90) };
                var anchors = new[] { ContentAlignment.TopLeft, ContentAlignment.TopCenter, ContentAlignment.TopRight, ContentAlignment.MiddleLeft, ContentAlignment.MiddleCenter,
                                      ContentAlignment.MiddleRight, ContentAlignment.BottomLeft, ContentAlignment.BottomCenter, ContentAlignment.BottomRight };
                var preview = new Panel { Width = Ui.S(260), Height = Ui.S(180), BackColor = Theme.Desk };
                var btns = new List<Button>();
                foreach (var a in anchors)
                {
                    var b = new Button { Width = Ui.S(28), Height = Ui.S(28), Margin = new Padding(1), Tag = a, FlatStyle = FlatStyle.Flat };
                    b.Click += (s, e) => { anchor = (ContentAlignment)b.Tag; foreach (var x in btns) x.BackColor = (ContentAlignment)x.Tag == anchor ? Theme.Accent : Theme.Paper; preview.Invalidate(); };
                    btns.Add(b); grid.Controls.Add(b);
                }
                btns[0].BackColor = Theme.Accent;
                d.Row("Ukotvení", grid);
                var plus = d.Row("", new Button { Text = "Přidat okraj 20 px", AutoSize = true });
                plus.Click += (s, e) => { w.Value = Math.Min(30000, w.Value + 40); h.Value = Math.Min(30000, h.Value + 40); anchor = ContentAlignment.MiddleCenter; btns.ForEach(x => x.BackColor = (ContentAlignment)x.Tag == anchor ? Theme.Accent : Theme.Paper); preview.Invalidate(); };
                d.Row("Náhled", preview);
                var legend = d.Row("", new Label { AutoSize = true, ForeColor = Theme.Ink2, Text = "Červeně šrafované se odřízne, šedé přibude barvou 2." });
                w.ValueChanged += (s, e) => preview.Invalidate(); h.ValueChanged += (s, e) => preview.Invalidate();
                using (var thumb = Raster.Resize(bmp, Math.Max(1, Math.Min(bmp.Width, 400)), Math.Max(1, (int)(Math.Min(bmp.Width, 400) * (double)bmp.Height / bmp.Width)), true))
                {
                    preview.Paint += (s, e) => PaintCanvasPreview(e.Graphics, preview.ClientRectangle, thumb, bmp.Size, new Size((int)w.Value, (int)h.Value), anchor, bg);
                    if (Show(d, owner) != DialogResult.OK) return null;
                }
                return ((int)w.Value, (int)h.Value, anchor);
            }
        }

        /// <summary>Rámeček kolem celého obrázku: tloušťka a barva; obojí se pamatuje. Obrázek o něj povyroste, nic se nezakryje.</summary>
        public static (int px, Color color)? Border(IWin32Window owner, Bitmap bmp, Color c1, Color c2)
        {
            using (var d = new Dlg("Rámeček kolem obrázku", 240))
            {
                var colors = new[] { Color.FromArgb(140, 146, 154), Color.Black, Color.White, c1, c2 };
                var px = d.Row("Tloušťka (px)", Num(1, 200, Settings.Int("border.width")));
                var pick = d.Row("Barva", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
                pick.Items.AddRange(new object[] { "Šedá", "Černá", "Bílá (okraj navíc)", "Barva 1", "Barva 2" }); pick.SelectedIndex = Settings.Int("border.color");
                var preview = d.Row("Náhled", new Panel { Width = Ui.S(240), Height = Ui.S(160), BackColor = Theme.Desk });
                var info = d.Row("", new Label { AutoSize = true, ForeColor = Theme.Ink2 });
                void Upd() { info.Text = $"{bmp.Width} × {bmp.Height} → {bmp.Width + 2 * (int)px.Value} × {bmp.Height + 2 * (int)px.Value} px"; preview.Invalidate(); }
                px.ValueChanged += (s, e) => Upd(); pick.SelectedIndexChanged += (s, e) => Upd(); Upd();
                using (var thumb = Raster.Resize(bmp, Math.Max(1, Math.Min(bmp.Width, 400)), Math.Max(1, (int)(Math.Min(bmp.Width, 400) * (double)bmp.Height / bmp.Width)), true))
                {
                    preview.Paint += (s, e) =>
                    {
                        int n = (int)px.Value; float w = bmp.Width + 2 * n, h = bmp.Height + 2 * n, k = Math.Min((preview.Width - 16f) / w, (preview.Height - 16f) / h);
                        float x = (preview.Width - w * k) / 2, y = (preview.Height - h * k) / 2, m = Math.Max(1, n * k);      // tenký rámeček je v náhledu aspoň 1 px
                        using (var b = new SolidBrush(colors[pick.SelectedIndex])) e.Graphics.FillRectangle(b, x, y, w * k, h * k);
                        e.Graphics.DrawImage(thumb, x + m, y + m, w * k - 2 * m, h * k - 2 * m);
                    };
                    if (Show(d, owner) != DialogResult.OK) return null;
                }
                Settings.Set("border.width", (int)px.Value); Settings.Set("border.color", pick.SelectedIndex);
                return ((int)px.Value, colors[pick.SelectedIndex]);
            }
        }

        static void PaintCanvasPreview(Graphics g, Rectangle area, Bitmap thumb, Size img, Size canvas, ContentAlignment a, Color bg)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int ox = 0, oy = 0; string s = a.ToString();
            if (s.EndsWith("Center")) ox = (canvas.Width - img.Width) / 2; else if (s.EndsWith("Right")) ox = canvas.Width - img.Width;
            if (s.StartsWith("Middle")) oy = (canvas.Height - img.Height) / 2; else if (s.StartsWith("Bottom")) oy = canvas.Height - img.Height;
            var all = Rectangle.Union(new Rectangle(0, 0, canvas.Width, canvas.Height), new Rectangle(ox, oy, img.Width, img.Height));
            float k = Math.Min((area.Width - 16f) / all.Width, (area.Height - 16f) / all.Height);
            float x0 = area.X + (area.Width - all.Width * k) / 2 - all.X * k, y0 = area.Y + (area.Height - all.Height * k) / 2 - all.Y * k;
            var cv = new RectangleF(x0, y0, canvas.Width * k, canvas.Height * k);
            var im = new RectangleF(x0 + ox * k, y0 + oy * k, img.Width * k, img.Height * k);
            using (var b = new SolidBrush(bg.A == 0 ? Color.Gainsboro : bg)) g.FillRectangle(b, cv);
            g.DrawImage(thumb, im);
            using (var region = new Region(im)) using (var hatch = new HatchBrush(HatchStyle.BackwardDiagonal, Color.FromArgb(200, 210, 30, 30), Color.FromArgb(70, 210, 30, 30)))
            { region.Exclude(cv); g.FillRegion(hatch, region); }
            using (var p = new Pen(Theme.Accent, 2) { DashStyle = DashStyle.Dash }) g.DrawRectangle(p, cv.X, cv.Y, cv.Width, cv.Height);
        }

        public static (double angle, bool expand)? RotateAngle(IWin32Window owner, Bitmap bmp, bool selection)
        {
            using (var d = new Dlg(selection ? "Otočit výběr o úhel" : "Otočit obrázek o úhel", 260))
            {
                var ang = d.Row("Úhel (°, + doprava)", Num(-360, 360, 0, 1));
                ang.Increment = 0.5m;
                var quick = new FlowLayoutPanel { AutoSize = true, Width = Ui.S(260) };
                foreach (var v in new[] { -90, -15, -1, 1, 15, 90 })
                {
                    var b = new Button { Text = (v > 0 ? "+" : "") + v + "°", Size = Ui.Sz(41, 25), Margin = new Padding(1) };
                    b.Click += (s, e) => ang.Value = Math.Max(-360, Math.Min(360, ang.Value + v));
                    quick.Controls.Add(b);
                }
                d.Row("", quick);
                var expand = d.Row("", new CheckBox { Text = "Zvětšit plátno, aby se nic neořízlo", Checked = true, AutoSize = true, Enabled = !selection });
                var preview = d.Row("Náhled", new Panel { Width = Ui.S(260), Height = Ui.S(150), BackColor = Theme.Desk });
                using (var thumb = Raster.Resize(bmp, Math.Max(1, Math.Min(bmp.Width, 200)), Math.Max(1, (int)(Math.Min(bmp.Width, 200) * (double)bmp.Height / bmp.Width)), true))
                {
                    preview.Paint += (s, e) =>
                    {
                        using (var r = Raster.Rotate(thumb, (double)ang.Value, expand.Checked || selection, Color.Transparent))
                        {
                            float k = Math.Min((preview.Width - 10f) / r.Width, (preview.Height - 10f) / r.Height);
                            e.Graphics.DrawImage(r, (preview.Width - r.Width * k) / 2, (preview.Height - r.Height * k) / 2, r.Width * k, r.Height * k);
                        }
                    };
                    ang.ValueChanged += (s, e) => preview.Invalidate(); expand.CheckedChanged += (s, e) => preview.Invalidate();
                    if (Show(d, owner) != DialogResult.OK || ang.Value == 0) return null;
                }
                return ((double)ang.Value, expand.Checked || selection);
            }
        }

        public static float? Properties(IWin32Window owner, Doc doc)
        {
            using (var d = new Dlg("Vlastnosti obrázku", 220))
            {
                d.Row("Rozměr", new Label { Text = $"{doc.Width} × {doc.Height} px", AutoSize = true });
                var dpi = d.Row("Rozlišení (DPI)", Num(1, 10000, (decimal)Math.Round(doc.Dpi, 1), 1));
                var cm = d.Row("Při tisku", new Label { AutoSize = true, ForeColor = Theme.Ink2 });
                var presets = new FlowLayoutPanel { AutoSize = true, Width = Ui.S(220) };
                foreach (var v in new[] { 72, 96, 150, 300 })
                {
                    var b = new Button { Text = v.ToString(), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = new Padding(1) };
                    b.Click += (s, e) => dpi.Value = v;
                    presets.Controls.Add(b);
                }
                d.Row("", presets);
                void Upd() => cm.Text = $"{doc.Width / (double)dpi.Value * 2.54:0.0} × {doc.Height / (double)dpi.Value * 2.54:0.0} cm";
                dpi.ValueChanged += (s, e) => Upd(); Upd();
                d.Row("Paměť", new Label { Text = $"{doc.Width * (long)doc.Height * 4 / 1048576.0:0.0} MB, historie {doc.History.Bytes / 1048576.0:0.0} MB", AutoSize = true });
                if (doc.Path != null)
                {
                    long len = 0; try { len = new System.IO.FileInfo(doc.Path).Length; } catch { }      // soubor mezitím zmizel, velikost se neukáže
                    d.Row("Soubor", new Label { Text = doc.Path + $" ({len / 1024.0:0.#} kB)", AutoSize = true, MaximumSize = new Size(Ui.S(320), 0) });
                }
                if (Show(d, owner) != DialogResult.OK) return null;
                return (float)dpi.Value;
            }
        }

        public static void Help(MainForm f)
        {
            using (var d = new HelpForm(f)) Show(d, f);
        }

        public static void About(IWin32Window owner)
        {
            Ask(owner,
                $"Paint-Boy {Program.Version}{(Program.BuildInfo == "" ? "" : $" (sestavení {Program.BuildInfo})")}\n\nRychlé a jednoduché kreslení ve stylu starého Malování, upravené pro snímky obrazovky: šipky, bubliny, rámečky, čísla kroků, zakrytí.\n\n" +
                "Licence MIT · bez sítě, bez reklam, bez účtu · jedno exe pro .NET Framework 4.8 (Windows 10/11)\n" +
                "Zadání a zkoušení: Ondřej Kaplan · kód: Kristína (Claude)\nhttps://github.com/OndrejKaplan-DRM/Paint-Boy\n\nNastavení: " + Settings.FilePath,
                "O aplikaci Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
