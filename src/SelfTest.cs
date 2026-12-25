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
    static partial class SelfTest
    {
        sealed class Check { public string Name, Detail; public bool Ok; }
        static readonly List<Check> checks = new List<Check>();
        static readonly Dictionary<string, double> times = new Dictionary<string, double>();
        static readonly List<string> started = new List<string>();
        static MainForm F;
        static string dir;

        static void Need(string name, bool ok, string detail = "")
        {
            checks.Add(new Check { Name = name, Ok = ok, Detail = detail });
            if (lit == "" && F != null && F.IsHandleCreated && !F.IsDisposed) { string l = LitButton(); if (l.EndsWith("NE")) lit = $"po kroku „{name}“: {l}"; }
        }
        static string lit = "";       // první krok, po kterém zůstalo na horní liště zvýrazněné tlačítko, na kterém myš není

        public static void Run(MainForm f, string outDir)
        {
            F = f; dir = outDir;
            Directory.CreateDirectory(dir);
            times["okno_ms"] = Program.Clock.ElapsedMilliseconds;
            Suite.StartHook = (exe, args) => started.Add(exe + "|" + args);        // „Nové okno“ a „Otevřít v…“ jen zapsat, nic nespouštět
            switch (Environment.GetEnvironmentVariable("PAINTBOY_ZKOUSKA_JEN"))   // druhé procesy zkoušky
            {
                case "rozlozeni": LayoutChild(); return;
                case "pad": CrashChild(); return;
                case "obnova": RecoverChild(); return;
                case "vyrez": HandedChild(); return;
            }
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

        /// <summary>Celá zkouška; PAINTBOY_ZKOUSKA_CAST=1 až 5 pustí jen tu část (build.py je v Linuxu pouští najednou, každou na vlastní
        /// obrazovce). Ve Windows běží vždy celá v jednom okně, tak jako při dlouhé práci.</summary>
        static void Steps()
        {
            string part = Environment.GetEnvironmentVariable("PAINTBOY_ZKOUSKA_CAST") ?? "";
            var sw = Stopwatch.StartNew();
            Settings.Set("out.dir", Path.Combine(dir, "vystupy"));      // výstupy zkoušky ne do Stažených souborů
            string only = Environment.GetEnvironmentVariable("PAINTBOY_ZKOUSKA_KROK");       // při ladění jen jeden krok: jméno funkce, třeba Rescaling
            if (!string.IsNullOrEmpty(only))
            {
                typeof(SelfTest).GetMethod(only, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null); return;
            }
            if (part == "" || part == "1") { Basics(); Steps03(); Steps06(); Steps07(); Steps08(); }
            if (part == "" || part == "2") { Steps09(); Steps12(); Troubles(); WritingText(); Rescaling(); CaptureOverDialog(); Printing(); SymbolSheet(); }
            if (part == "" || part == "3") Steps10();
            if (part == "" || part == "4" || part == "5") Steps11(part != "5", part != "4");
            Need("na horní liště nezůstane zvýrazněné tlačítko, na kterém myš není", lit == "", lit);
            OtherDisks();                                                  // jen v CI: síťový disk, FAT32, exFAT
            RealFamily();                                                  // jen v CI na přání: skutečné programy řady Boy
            MixedScale();                                                  // jen v CI a až nakonec: přepíná měřítko obrazovky
            times["cast" + part + "_s"] = Math.Round(sw.Elapsed.TotalSeconds, 1);
        }

        static void Basics()
        {
            var sw = Stopwatch.StartNew();
            Settings.Set("crop.instant", false);                          // starší kroky čekají na Enter; rychlý ořez má vlastní krok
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
            Need("bublina roste s textem a zalamuje", bub != null && w2 > w1 && h2 > 40 && bub.Layout().Count >= 2,
                $"š {w1:0}→{w2:0}, v {h2:0}, řádků {bub?.Layout().Count}");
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

            // 0.2: prohnutá a zvlněná šipka, klikatice, tvary z galerie, nadpis, přímé značky
            Steps02Draw();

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
            Need("dvojklik otevře položený text a úprava ho nahradí", reopened && D.History.Steps.Count == stepsBefore && lastLabel.Contains("Klikni sem ✓!"),
                lastLabel);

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
            Need("Zpět všech kroků vrátí čistý obrázek, Znovu vrátí výsledek", clean && same0 && sameN,
                $"{n} kroků, zpět {undoAll:0} ms, čistý {clean}, původní {same0}, výsledek {sameN}");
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
                    Need("soubor " + ext + " uložit a načíst" + (ext == ".jpg" || ext == ".gif" ? " (rozměr)" : " (bez ztráty)"), same,
                        new FileInfo(p).Length / 1024 + " kB");
                }
            }
            Steps02Checks();
            times["selftest_ms"] = sw.Elapsed.TotalMilliseconds;
            Use("arrow");
        }

        static void Path_(params PointF[] pts)
        {
            var t = F.CurrentTool;
            t.Down(Ev(pts[0]), pts[0]);
            for (int i = 1; i < pts.Length; i++)
                for (int k = 1; k <= 6; k++)
                {
                    var p = new PointF(pts[i - 1].X + (pts[i].X - pts[i - 1].X) * k / 6, pts[i - 1].Y + (pts[i].Y - pts[i - 1].Y) * k / 6);
                    t.Move(Ev(p), p);
                }
            t.Up(Ev(pts[pts.Length - 1]), pts[pts.Length - 1]);
        }

        static void DragHandle(int id, float dx, float dy)
        {
            var o = (F.CurrentTool as ObjTool)?.Live;
            if (o == null) return;
            var h = o.Handles().First(x => x.Id == id).P;
            var to = new PointF(h.X + dx, h.Y + dy);
            var t = F.CurrentTool;
            t.Down(Ev(h), h); t.Move(Ev(to), to); t.Up(Ev(to), to);
        }

        static Gallery.Family Fam(string name) => F.Gallery.Families.First(f => f.Name == name);

        static void Steps02Draw()
        {
            Use("arrowcurve"); Drag(new PointF(780, 470), new PointF(930, 400));
            var curved = (F.CurrentTool as ObjTool).Live as Model.LineObj;
            Need("prohnutá šipka je oblouk podle nastavení", curved != null && curved.Form == 1 &&
                Math.Abs(curved.Bend - Settings.Int("curve.bend") / 100f) < 0.001f,
                curved == null ? "nic" : curved.Form + " / " + curved.Bend);
            DragHandle(2, 0, -25);
            Need("táhlo prohnutí ohne šipku a hodnotu si zapamatuje", curved != null && curved.Bend > 0.31f &&
                Settings.Int("curve.bend") == (int)Math.Round(curved.Bend * 100),
                curved?.Bend + " / " + Settings.Int("curve.bend"));
            F.CurrentTool.Commit();
            Settings.Set("wave.form", 3); Use("arrowwave"); Drag(new PointF(780, 300), new PointF(945, 300)); F.CurrentTool.Commit();
            Settings.Set("wave.form", 4); Use("wave"); Drag(new PointF(40, 588), new PointF(420, 588)); F.CurrentTool.Commit(); Settings.Set("wave.form", 3);
            var labels = D.History.Steps.Skip(D.History.Steps.Count - 3).Select(x => x.Label).ToArray();
            Need("prohnutá, zvlněná šipka a klikatice jsou kroky s vlastním názvem",
                labels.SequenceEqual(new[] { "Prohnutá šipka", "Zvlněná šipka", "Klikatice" }), string.Join(", ", labels));
            Settings.Set("curve.form", 6); Use("curve"); Drag(new PointF(600, 150), new PointF(760, 150));
            string free0 = Settings.Str("curve.free");
            DragHandle(4, 0, -30);
            var fc = (F.CurrentTool as ObjTool).Live as Model.LineObj;
            Need("volná křivka: táhlo řídicího bodu ji ohne a tvar si pamatuje", fc != null && fc.Form == 6 && Settings.Str("curve.free") != free0,
                free0 + " → " + Settings.Str("curve.free"));
            ShotWindow("okno-krivka.png");
            F.CurrentTool.Commit(); Settings.Set("curve.form", 1);

            F.Gallery.Use(Fam("Hvězdy"), 0);
            Need("galerie: hvězda zvolí nástroj Tvar", F.CurrentTool.Id == "shape" && Settings.Int("shape.kind") == 5, F.CurrentTool.Id);
            Drag(new PointF(790, 45), new PointF(850, 100)); F.CurrentTool.Commit();
            var fam = Fam("Tvary");
            F.Gallery.Use(fam, Array.FindIndex(fam.Items, v => v.Name == "Kosodélník"));
            Drag(new PointF(870, 45), new PointF(950, 100));
            int adj0 = Settings.Int("shape.adjust");
            DragHandle(20, -20, 0);
            Need("ruční táhlo zkosí kosodélník a volba si to pamatuje", Settings.Int("shape.adjust") < adj0, adj0 + " → " + Settings.Int("shape.adjust"));
            F.CurrentTool.Commit();

            F.Gallery.Use(Fam("Nadpisy"), 2);
            Click(new PointF(430, 128)); Type("HOTOVO"); F.CurrentTool.Commit();
            Need("nadpis razítkem je krok „Nadpis …“", D.History.Steps.Last().Label == "Nadpis „HOTOVO“", D.History.Steps.Last().Label);

            Settings.Set("mark.badge", false);
            Use("ok"); Click(new PointF(800, 540)); F.CurrentTool.Commit();
            Use("wrong"); Click(new PointF(800, 250)); F.CurrentTool.Commit();
            Use("warn"); Click(new PointF(930, 250)); F.CurrentTool.Commit();
            Settings.Set("mark.badge", true);
            Use("question"); Click(new PointF(930, 345)); F.CurrentTool.Commit();
            Settings.Set("mark.badge", false);
            var badge = Raster.Pixel(D.Bmp, 917, 345);
            int whiteish = Raster.Read(D.Bmp, new Rectangle(924, 336, 12, 18), out _).Count(p => (p & 0xFF) > 230 && ((p >> 8) & 0xFF) > 230 &&
                ((p >> 16) & 0xFF) > 230);
            Need("přímé značky ✓ ✗ ! ? (otazník v modrém kroužku)", badge.B > 180 && badge.R < 80 && whiteish >= 12, badge + ", bílých v otazníku " + whiteish);

            // rozbalená galerie a výběr symbolů na snímku okna
            var m = F.Gallery.Open(0); Pump();
            ShotWindow("okno-galerie.png", false);
            m.Close(); Pump();
            F.Commands["symbol"].Run(); Pump();
            ShotWindow("okno-symboly.png", false);
            F.LastDropDown?.Close(); Pump();
        }

        static bool Same(Color a, Color b) => a.ToArgb() == b.ToArgb();

        static bool Key(Keys k)
        {
            var m = Message.Create(F.Canvas.Handle, 0x100, (IntPtr)(int)(k & Keys.KeyCode), IntPtr.Zero);
            var mi = typeof(MainForm).GetMethod("ProcessCmdKey", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var args = new object[] { m, k };
            return (bool)mi.Invoke(F, args);
        }

        static void Steps02Checks()
        {
            // klávesy nových nástrojů
            var keys = new (Keys k, string id)[]
            {
                (Keys.Shift | Keys.A, "arrowcurve"), (Keys.W, "arrowwave"), (Keys.Shift | Keys.W, "wave"), (Keys.Shift | Keys.L, "curve"), (Keys.V, "ok"),
                    (Keys.X, "wrong"),
                (Keys.U, "warn"), (Keys.Q, "question"), (Keys.Shift | Keys.S, "lasso"), (Keys.Z, "redact"), (Keys.Shift | Keys.T, "title"),
                    (Keys.Shift | Keys.R, "shape"),
            };
            var wrong = keys.Where(x => { Key(x.k); return F.CurrentTool.Id != x.id; }).Select(x => Cmd.KeyName(x.k) + "→" + F.CurrentTool.Id).ToList();
            Need("klávesy nových nástrojů (Shift+A, W, Shift+W, V, X, U, Q, Shift+S, Z…)", wrong.Count == 0, string.Join(", ", wrong));
            Need("nástroje vlevo v jednom sloupci", F.ToolBox.Columns == 1, F.ToolBox.Columns + " sloupce, výška " + F.ToolBox.Height);

            var red = Color.FromArgb(224, 32, 27); var blue = Color.FromArgb(30, 60, 200); var green = Color.FromArgb(34, 177, 76);
            // guma jen na barvu 1
            F.NewBlank(200, 120, Color.White);
            using (var g = Graphics.FromImage(D.Bmp))
            {
                using (var b = new SolidBrush(red)) g.FillRectangle(b, 20, 20, 80, 80);
                using (var b = new SolidBrush(blue)) g.FillRectangle(b, 100, 20, 80, 80);
            }
            F.SetColor(red, 1); F.SetColor(Color.White, 2);
            Settings.Set("eraser.only", true); Settings.Set("width.eraser", 20);
            Use("eraser"); Drag(new PointF(10, 60), new PointF(190, 60));
            Settings.Set("eraser.only", false);
            Need("guma jen na barvu 1: červená zmizí, modrá zůstane", Same(Raster.Pixel(D.Bmp, 60, 60), Color.White) &&
                Same(Raster.Pixel(D.Bmp, 140, 60), blue) && Same(Raster.Pixel(D.Bmp, 60, 30), red),
                Raster.Pixel(D.Bmp, 60, 60) + " " + Raster.Pixel(D.Bmp, 140, 60));
            // výplň všude: nahradí barvu i v oddělených plochách
            using (var g = Graphics.FromImage(D.Bmp)) using (var b = new SolidBrush(blue)) g.FillRectangle(b, 5, 105, 10, 10);
            Settings.Set("fill.global", true); F.SetColor(green, 1);
            Use("fill"); Click(new PointF(140, 40));
            Settings.Set("fill.global", false);
            Need("výplň všude nahradí barvu v celém obrázku", Same(Raster.Pixel(D.Bmp, 140, 90), green) && Same(Raster.Pixel(D.Bmp, 8, 108), green) &&
                Same(Raster.Pixel(D.Bmp, 60, 30), red));

            // laso: přesun tvaru, díra barvou okolí, rohy mimo laso zůstanou
            var bg = Color.FromArgb(200, 210, 220);
            F.NewBlank(300, 200, bg);
            using (var g = Graphics.FromImage(D.Bmp))
            {
                using (var b = new SolidBrush(red)) g.FillEllipse(b, 70, 70, 60, 60);
                g.FillRectangle(Brushes.Black, 52, 52, 6, 6);
            }
            F.SetColor(Color.White, 2);
            Use("lasso");
            Path_(new PointF(100, 55), new PointF(150, 100), new PointF(100, 150), new PointF(50, 100), new PointF(100, 55));
            var ls = F.CurrentTool as SelectTool;
            Need("laso vybere obrys", ls != null && ls.IsLasso && ls.Sel.Width >= 99 && ls.Sel.Width <= 101, ls?.Sel.ToString());
            Drag(new PointF(100, 100), new PointF(220, 100));
            ls?.Commit();
            Need("laso: díra má barvu okolí, tvar je jinde, roh mimo laso zůstal", Same(Raster.Pixel(D.Bmp, 100, 100), bg) &&
                Same(Raster.Pixel(D.Bmp, 220, 100), red)
                && Same(Raster.Pixel(D.Bmp, 55, 55), Color.Black) && Same(Raster.Pixel(D.Bmp, 175, 55), bg),
                $"díra {Raster.Pixel(D.Bmp, 100, 100)}, cíl {Raster.Pixel(D.Bmp, 220, 100)}, roh {Raster.Pixel(D.Bmp, 55, 55)}, roh v cíli {Raster.Pixel(D.Bmp, 175, 55)}");
            ls?.Deselect();
            // kopie výběru (Ctrl+táhnutí) a Del: zmizí jen kopie, originál zůstane (v 0.1 ho Del přemazal barvou 2)
            Use("select"); Drag(new PointF(180, 60), new PointF(260, 140));
            var cs = (SelectTool)F.CurrentTool;
            int stepsNow = D.History.Steps.Count;
            typeof(SelectTool).GetMethod("Lift", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(cs,
                new object[] { true });
            cs.Float.Move(-100, 0);
            cs.Delete();
            Need("Del na kopii výběru smaže jen kopii, originál zůstane", Same(Raster.Pixel(D.Bmp, 220, 100), red) && D.History.Steps.Count == stepsNow,
                Raster.Pixel(D.Bmp, 220, 100) + ", kroků " + D.History.Steps.Count);

            // zvýraznění oblasti
            F.NewBlank(200, 120, Color.White);
            Settings.Set("spot.dim", 50); Settings.Set("spot.ellipse", false);
            Use("spotlight"); Drag(new PointF(50, 30), new PointF(150, 90)); F.CurrentTool.Commit();
            int dim = Raster.Pixel(D.Bmp, 10, 10).R;
            Need("zvýraznění oblasti ztmaví okolí a střed nechá", dim > 110 && dim < 145 && Same(Raster.Pixel(D.Bmp, 100, 60), Color.White), "okolí " + dim);

            // obnova po pádu: záloha neuloženého obrázku a záloha „spadlé“ instance
            bool saved = F.Autosave();
            string own = System.IO.Path.Combine(Recovery.Dir, Recovery.Id + ".png");
            for (int i = 0; i < 100 && !File.Exists(own); i++) System.Threading.Thread.Sleep(30);
            Need("průběžná záloha zapíše neuložený obrázek do složky obnovy", saved && File.Exists(own), own);
            string orphan = "20000101-000000-1";
            if (File.Exists(own))
            {
                for (int i = 0; i < 50; i++) { try
                {
                    File.Copy(own, System.IO.Path.Combine(Recovery.Dir, orphan + ".png"), true); break;
                }
                catch (IOException) { System.Threading.Thread.Sleep(40); } }
                File.WriteAllText(System.IO.Path.Combine(Recovery.Dir, orphan + ".txt"), "original=\ntitle=Zkouška\n");
            }
            var found = Recovery.Orphans();
            Need("záloha instance, která skončila bez úklidu, se najde (a vlastní ne)", found.Count == 1 && found[0].Id == orphan &&
                found[0].Title == "Zkouška",
                string.Join(", ", found.Select(x => x.Id)));
            foreach (var e in found) Recovery.Remove(e);

            // galerie: každá varianta má ikonu a vede na existující nástroj
            var bad = F.Gallery.Families.SelectMany(f => f.Items).Where(v => Gallery.Icon(v, 24) == null ||
                !F.Tools.Any(t => t.Id == v.Tool)).Select(v => v.Name).ToList();
            Need("galerie: " + F.Gallery.Families.Sum(f => f.Items.Length) + " variant v " + F.Gallery.Families.Count + " rodinách má ikonu a nástroj",
                bad.Count == 0, string.Join(", ", bad));

        }

        /// <summary>Všechny symboly písmem Segoe UI do obrázku a kontrola, které znaky se kreslí jako prázdný čtvereček.</summary>
        static void SymbolSheet()
        {
            var font = Model.Fonts.Get("Segoe UI", 26, false, false);
            Bitmap Render(string text)
            {
                var b = new Bitmap(56, 44, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(b))
                {
                    g.Clear(Color.White);
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.DrawString(text, font, Brushes.Black, 6, 4, Model.Fonts.Format);
                }
                return b;
            }
            var chars = new List<string>();
            foreach (var item in Symbols.All)
            {
                var en = StringInfo.GetTextElementEnumerator(item);
                while (en.MoveNext()) { var c = (string)en.Current; if (!chars.Contains(c) && c.Trim().Length > 0) chars.Add(c); }
            }
            var missing = new List<string>();
            using (var tofu = Render("\u0378"))
                foreach (var c in chars) using (var b = Render(c)) if (Raster.CountDiff(b, tofu) == 0) missing.Add(c);
            times["symboly_chybi"] = missing.Count;
            Need($"symboly ze všech záložek se vykreslí ({chars.Count} znaků)", missing.Count * 20 <= chars.Count,
                missing.Count + " chybí: " + string.Join(" ", missing.Take(80)));
            // přehled do obrázku
            var big = Model.Fonts.Get("Segoe UI", 22, false, false); var lbl = Model.Fonts.Get("Segoe UI", 13, true, false);
            using (var sheet = new Bitmap(1400, 60 + Symbols.Groups.Length * 120, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Color.White);
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    float y = 10;
                    foreach (var (name, items) in Symbols.Groups)
                    {
                        g.DrawString(name, lbl, Brushes.DimGray, 10, y);
                        float x = 10, yy = y + 22;
                        foreach (var it in items)
                        {
                            float w = Model.Fonts.Width(it, big) + 12;
                            if (x + w > sheet.Width - 10) { x = 10; yy += 34; }
                            Model.Fonts.Draw(g, it, big, missing.Any(it.Contains) ? Brushes.Red : Brushes.Black, new PointF(x, yy));
                            x += w;
                        }
                        y = yy + 44;
                    }
                }
                sheet.Save(System.IO.Path.Combine(dir, "symboly.png"), ImageFormat.Png);
            }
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

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx,
            int sy, int rop);

        /// <summary>Snímek obrazovky i s vrstvenými okny (ukazatel průvodce): BitBlt se SRCCOPY | CAPTUREBLT, jen ve Windows.
        /// CopyFromScreen kombinaci příznaků nepustí (výčet CopyPixelOperation nemá příznaky).</summary>
        static bool ScreenBlt(Graphics g, Rectangle r)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return false;
            IntPtr screen = GetDC(IntPtr.Zero), dst = g.GetHdc();
            try { return BitBlt(dst, 0, 0, r.Width, r.Height, screen, r.X, r.Y, 0x00CC0020 | 0x40000000); }
            finally { g.ReleaseHdc(dst); ReleaseDC(IntPtr.Zero, screen); }
        }

        static void ShotWindow(string name, bool activate = true)
        {
            Pump();
            try
            {
                if (activate) F.Activate();
                F.Refresh(); Pump();
                var r = F.RectangleToScreen(F.ClientRectangle);
                using (var b = new Bitmap(r.Width, r.Height))
                {
                    using (var g = Graphics.FromImage(b))
                        if (!ScreenBlt(g, r)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                    b.Save(Path.Combine(dir, name), ImageFormat.Png);
                }
            }
            catch (Exception ex) { Need("snímek okna " + name, false, ex.Message); }
        }

        static void Write()
        {
            var sb = new StringBuilder("{\n  \"ok\": " + (checks.All(c => c.Ok) ? "true"
                : "false") + ",\n  \"verze\": \"" + Program.Version + "\",\n  \"casy\": {");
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
