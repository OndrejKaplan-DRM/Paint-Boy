// Zkouška ve skutečném okně (--selftest SLOŽKA): projde nástroje jako uživatel, historii, soubory a schránku,
// uloží snímky okna a obrázku a výsledek selftest.json. Kód 0 = vše prošlo. Pouští ji CI na Windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static class SelfTest
    {
        sealed class Check { public string Name, Detail; public bool Ok; }
        static readonly List<Check> checks = new List<Check>();
        static readonly Dictionary<string, double> times = new Dictionary<string, double>();
        static MainForm F;
        static string dir;

        static void Need(string name, bool ok, string detail = "") { checks.Add(new Check { Name = name, Ok = ok, Detail = detail }); }

        public static void Run(MainForm f, string outDir)
        {
            F = f; dir = outDir;
            Directory.CreateDirectory(dir);
            times["okno_ms"] = Program.Clock.ElapsedMilliseconds;
            try { Steps(); }
            catch (Exception ex) { Need("výjimka", false, ex.ToString()); }
            Write();
            Environment.ExitCode = checks.All(c => c.Ok) ? 0 : 1;
            F.SkipSavePrompt = true;
            F.Close();
        }

        static void Pump() { for (int i = 0; i < 3; i++) Application.DoEvents(); }

        static MouseEventArgs Ev(PointF p, MouseButtons b = MouseButtons.Left, int clicks = 1)
        {
            var v = F.Canvas.ToView(p);
            return new MouseEventArgs(b, clicks, (int)Math.Round(v.X), (int)Math.Round(v.Y), 0);
        }

        static void Use(string id) { F.SelectTool(id); Pump(); }

        static void Drag(PointF a, PointF b, MouseButtons btn = MouseButtons.Left, int n = 10)
        {
            var t = F.CurrentTool;
            t.Down(Ev(a, btn), a);
            for (int i = 1; i <= n; i++) { var p = new PointF(a.X + (b.X - a.X) * i / n, a.Y + (b.Y - a.Y) * i / n); t.Move(Ev(p, btn), p); }
            t.Up(Ev(b, btn), b);
        }

        static void Click(PointF p, MouseButtons btn = MouseButtons.Left) { var t = F.CurrentTool; t.Down(Ev(p, btn), p); t.Up(Ev(p, btn), p); }
        static void Type(string s) { foreach (char c in s) F.CurrentTool.Char(c); }
        static Doc D => F.Doc;

        static void Steps()
        {
            var sw = Stopwatch.StartNew();
            F.NewBlank(960, 600, Color.White);
            FakeScreen(D.Bmp);
            D.MarkSaved();
            ulong orig = Raster.Hash(D.Bmp);
            F.Canvas.SetZoom(1);
            F.SetColor(Color.FromArgb(224, 32, 27), 1); F.SetColor(Color.White, 2);
            Pump();

            // šipka, upravená táhlem, pak položená
            Use("arrow");
            Drag(new PointF(470, 330), new PointF(330, 215));
            var arrow = (F.CurrentTool as ObjTool).Live as Model.LineObj;
            Need("šipka vznikla jako upravitelný objekt", arrow != null && D.History.Steps.Count == 1);
            if (arrow != null) { F.CurrentTool.Move(Ev(arrow.B), arrow.B); }
            F.CurrentTool.Commit();
            Need("šipka je jeden krok", D.History.Steps.Count == 1 && D.History.Steps[0].Label == "Šipka", D.History.Steps.Count + "");

            // obdélník (rámeček), elipsa (kroužek), čárkovaná čára
            Use("rect"); Drag(new PointF(40, 160), new PointF(300, 250)); F.CurrentTool.Commit();
            Use("ellipse"); Drag(new PointF(600, 70), new PointF(720, 120)); F.CurrentTool.Commit();
            Settings.Set("line.dash", 1); Use("line"); Drag(new PointF(40, 560), new PointF(420, 560)); F.CurrentTool.Commit(); Settings.Set("line.dash", 0);

            // bublina podle délky textu
            Use("bubble");
            Drag(new PointF(180, 290), new PointF(250, 400));
            var bt = F.CurrentTool;
            Type("Krátký");
            var bub = (bt as ObjTool).Live as Model.BubbleObj;
            float w1 = bub?.Body().Width ?? 0;
            Type(" text, který se při psaní zalomí a bublina naroste");
            float w2 = bub?.Body().Width ?? 0, h2 = bub?.Body().Height ?? 0;
            Need("bublina roste s textem a zalamuje", bub != null && w2 > w1 && h2 > 40 && bub.Layout().Count >= 2, $"š {w1:0}→{w2:0}, v {h2:0}, řádků {bub?.Layout().Count}");
            ShotWindow("okno-bublina.png");
            bt.Commit();

            // text s podkladem, číslované kroky, značky
            Settings.Set("text.back", 2);
            Use("text"); Click(new PointF(560, 260)); Type("Klikni sem ✓"); F.CurrentTool.Commit();
            Settings.Set("text.back", 0);
            Use("number"); Settings.Set("number.next", 1);
            foreach (var p in new[] { new PointF(80, 140), new PointF(80, 300), new PointF(80, 380) }) { Click(p); F.CurrentTool.Commit(); }
            Need("čísla kroků jdou 1, 2, 3", Settings.Int("number.next") == 4, "další = " + Settings.Int("number.next"));
            Use("stamp"); Settings.Set("stamp.kind", 0); Click(new PointF(880, 160)); F.CurrentTool.Commit();
            Settings.Set("stamp.kind", 1); Click(new PointF(880, 220)); F.CurrentTool.Commit(); Settings.Set("stamp.kind", 0);

            // kreslení myší a zvýrazňovač
            Use("pen"); Drag(new PointF(600, 420), new PointF(760, 470));
            Use("marker"); Drag(new PointF(600, 480), new PointF(760, 520));
            Use("highlighter");
            var row0 = Raster.Read(D.Bmp, new Rectangle(100, 103, 320, 1), out _);
            Drag(new PointF(100, 103), new PointF(420, 103));
            var row1 = Raster.Read(D.Bmp, new Rectangle(100, 103, 320, 1), out _);
            int yellow = 0, darkerRed = 0;
            for (int i = 0; i < row0.Length; i++)
            {
                if ((row0[i] & 0xFFFFFF) == 0xFFFFFF && ((row1[i] >> 16) & 255) > 230 && (row1[i] & 255) < 60) yellow++;
                if (((row1[i] >> 16) & 255) < ((row0[i] >> 16) & 255)) darkerRed++;
            }
            Need("zvýrazňovač: bílá zežloutne, text zůstane (násobení)", yellow > 150 && darkerRed == 0, $"žlutých {yellow}, ztmavených v červené {darkerRed}");
            Use("pencil"); Drag(new PointF(430, 500), new PointF(470, 540));

            // zakrytí: černě a pixelace
            Use("redact"); Settings.Set("redact.mode", 0); Drag(new PointF(612, 323), new PointF(760, 341)); F.CurrentTool.Commit();
            Need("zakrytí je černé", Raster.Pixel(D.Bmp, 650, 332).ToArgb() == Color.Black.ToArgb());
            Settings.Set("redact.mode", 2); Drag(new PointF(612, 353), new PointF(760, 371)); F.CurrentTool.Commit(); Settings.Set("redact.mode", 0);

            // výplň
            Use("fill"); var fillAt = new PointF(905, 560); Click(fillAt);
            Need("výplň obarví plochu", Raster.Pixel(D.Bmp, 905, 560).ToArgb() == F.C1.ToArgb());

            // výběr: přesun, otočení, kopie do schránky a zpět
            Use("select");
            Drag(new PointF(600, 60), new PointF(730, 130));
            var sel = F.CurrentTool as SelectTool;
            Need("výběr má správnou velikost", sel != null && sel.Sel.Width == 130 && sel.Sel.Height == 70, sel?.Sel.ToString());
            Drag(new PointF(660, 90), new PointF(660, 160));
            sel.Rotate90(true);
            Need("plovoucí výběr se otočil", sel.Float != null && Math.Abs(sel.Float.Dest.Width - 70) < 0.5, sel.Float?.Dest.ToString());
            try
            {
                F.Commands["copy"].Run(); Pump();
                var back = ImageIO.FromClipboard(out _);
                Need("schránka: kopie výběru a zpět", back != null && back.Width == 70 && back.Height == 130, back == null ? "nic" : back.Size.ToString());
                back?.Dispose();
            }
            catch (Exception ex) { Need("schránka: kopie výběru a zpět", Environment.OSVersion.Platform != PlatformID.Win32NT, "bez schránky: " + ex.Message); }
            sel.Deselect();
            ShotWindow("okno-hotovo.png");
            D.Bmp.Save(Path.Combine(dir, "obrazek-hotovo.png"), ImageFormat.Png);

            // znovuotevření textu dvojklikem a úprava
            int stepsBefore = D.History.Steps.Count;
            Use("select");
            F.CurrentTool.DoubleClick(new PointF(600, 265));
            var reopened = F.CurrentTool is TextTool tt && tt.Editing;
            if (reopened) { Type("!"); F.CurrentTool.Commit(); }
            var lastLabel = D.History.Steps.Last().Label;
            Need("dvojklik otevře položený text a úprava ho nahradí", reopened && D.History.Steps.Count == stepsBefore && lastLabel.Contains("Klikni sem ✓!"), lastLabel);

            // historie: vše zpět a znovu dá stejný obraz
            ulong final = Raster.Hash(D.Bmp);
            int n = D.History.Pos;
            var t0 = Stopwatch.StartNew();
            D.History.JumpTo(0);
            double undoAll = t0.Elapsed.TotalMilliseconds;
            bool clean = !D.Dirty, same0 = Raster.Hash(D.Bmp) == orig;
            if (!same0) D.Bmp.Save(Path.Combine(dir, "chyba-zpet-vse.png"), ImageFormat.Png);
            D.History.JumpTo(n);
            bool sameN = Raster.Hash(D.Bmp) == final;
            Need("Zpět všech kroků vrátí čistý obrázek, Znovu vrátí výsledek", clean && same0 && sameN, $"{n} kroků, zpět {undoAll:0} ms, čistý {clean}, původní {same0}, výsledek {sameN}");
            times["zpet_vse_ms"] = undoAll;

            // zahozená větev: 2× zpět, nový krok, obnovit
            D.History.Undo(); D.History.Undo();
            Use("rect"); Drag(new PointF(20, 20), new PointF(60, 50)); F.CurrentTool.Commit();
            Need("nový krok po návratu zahodí větev, ale jde obnovit", D.History.HasAbandoned && D.History.RestoreAbandoned() && Raster.Hash(D.Bmp) == final);

            // ořez nástrojem, otočení, plátno – a zpět
            var size0 = D.Bmp.Size;
            Use("crop"); Drag(new PointF(100, 100), new PointF(500, 400));
            ((CropTool)F.CurrentTool).Apply();
            Need("ořez na 400 × 300", D.Width == 400 && D.Height == 300, D.Bmp.Size.ToString());
            D.History.Undo();
            Need("Zpět vrátí ořez", D.Bmp.Size == size0 && Raster.Hash(D.Bmp) == final);
            F.Commands["rotr"].Run();
            Need("otočení doprava prohodí rozměry", D.Width == size0.Height && D.Height == size0.Width);
            D.History.Undo();
            F.ResizeCanvas(1000, 500, ContentAlignment.TopLeft, "Plátno");
            Need("plátno 1000 × 500", D.Width == 1000 && D.Height == 500);
            D.History.Undo();
            Need("vše zpět na výsledek", Raster.Hash(D.Bmp) == final);

            // výkon: 100 šipek s živou úpravou
            Use("arrow");
            var t1 = Stopwatch.StartNew();
            for (int i = 0; i < 100; i++) { Drag(new PointF(20 + i * 3, 590), new PointF(120 + i * 3, 520), n: 4); F.CurrentTool.Commit(); }
            times["sipka_ms"] = t1.Elapsed.TotalMilliseconds / 100;
            D.History.JumpTo(D.History.Pos - 100);

            // soubory: uložit a načíst všechny formáty
            foreach (var ext in new[] { ".png", ".jpg", ".bmp", ".gif", ".tif" })
            {
                string p = Path.Combine(dir, "zkouska" + ext);
                var t2 = Stopwatch.StartNew();
                ImageIO.Save(D.Bmp, p, 90);
                times["ulozit" + ext.Replace(".", "_") + "_ms"] = t2.Elapsed.TotalMilliseconds;
                using (var b = ImageIO.Load(p, out _))
                {
                    bool same = ext == ".png" || ext == ".bmp" || ext == ".tif" ? Raster.CountDiff(b, D.Bmp) == 0 : b.Size == D.Bmp.Size;
                    Need("soubor " + ext + " uložit a načíst" + (ext == ".jpg" || ext == ".gif" ? " (rozměr)" : " (bez ztráty)"), same, new FileInfo(p).Length / 1024 + " kB");
                }
            }
            times["selftest_ms"] = sw.Elapsed.TotalMilliseconds;
            Use("arrow");
        }

        /// <summary>Napodobenina snímku obrazovky (formulář), aby popisky vypadaly jako při skutečné práci.</summary>
        static void FakeScreen(Bitmap b)
        {
            using (var g = Graphics.FromImage(b))
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.Clear(Color.FromArgb(243, 244, 246));
                g.FillRectangle(new SolidBrush(Color.FromArgb(36, 89, 192)), 0, 0, b.Width, 40);
                var f = new Font("Segoe UI", 11f); var fb = new Font("Segoe UI", 12f, FontStyle.Bold);
                g.DrawString("Registrace účastníka – formulář (ukázka)", fb, Brushes.White, 14, 9);
                g.FillRectangle(Brushes.White, 30, 70, 520, 460);
                g.DrawString("Jméno a příjmení", f, Brushes.DimGray, 110, 92);
                g.DrawRectangle(Pens.Silver, 110, 116, 300, 28);
                g.DrawString("Datum narození", f, Brushes.DimGray, 110, 160);
                g.DrawRectangle(Pens.Silver, 110, 184, 160, 28);
                g.DrawString("31. 02. 2026", f, Brushes.Black, 116, 188);
                g.DrawString("Poznámka", f, Brushes.DimGray, 110, 300);
                g.DrawRectangle(Pens.Silver, 110, 324, 380, 90);
                g.FillRectangle(new SolidBrush(Color.FromArgb(36, 89, 192)), 110, 450, 120, 34);
                g.DrawString("Odeslat", fb, Brushes.White, 136, 455);
                g.DrawString("Rodné číslo: 000000/0000", f, Brushes.Black, 612, 320);
                g.DrawString("Telefon: +420 000 000 000", f, Brushes.Black, 612, 350);
                g.DrawString("Text, který zvýrazníme", f, Brushes.Black, 100, 94 - 2);
                g.FillRectangle(Brushes.White, 880, 520, 60, 60);
                g.DrawRectangle(Pens.Gray, 880, 520, 60, 60);
            }
        }

        static void ShotWindow(string name)
        {
            Pump();
            try
            {
                F.Activate(); F.Refresh(); Pump();
                var r = F.RectangleToScreen(F.ClientRectangle);
                using (var b = new Bitmap(r.Width, r.Height))
                {
                    using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                    b.Save(Path.Combine(dir, name), ImageFormat.Png);
                }
            }
            catch (Exception ex) { Need("snímek okna " + name, false, ex.Message); }
        }

        static void Write()
        {
            var sb = new StringBuilder("{\n  \"ok\": " + (checks.All(c => c.Ok) ? "true" : "false") + ",\n  \"verze\": \"" + Program.Version + "\",\n  \"casy\": {");
            sb.Append(string.Join(",", times.Select(kv => $"\n    \"{kv.Key}\": {kv.Value.ToString("0.0", CultureInfo.InvariantCulture)}")));
            sb.Append("\n  },\n  \"kontroly\": [");
            sb.Append(string.Join(",", checks.Select(c => $"\n    {{\"ok\": {(c.Ok ? "true" : "false")}, \"co\": \"{Esc(c.Name)}\", \"detail\": \"{Esc(c.Detail)}\"}}")));
            sb.Append("\n  ]\n}\n");
            File.WriteAllText(Path.Combine(dir, "selftest.json"), sb.ToString(), new UTF8Encoding(false));
            Console.WriteLine(sb.ToString());
        }

        static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
    }
}
