// Zkouška 0.9 ve skutečném okně, část 2: myš přes plátno (zoom, posun, pravé tlačítko, dvojklik, táhlo okraje), každý nástroj
// (tah, klik, pravé tlačítko, tah přes okraj, obrázek 1 × 1; Zpět vrátí pixely přesně), každý příkaz v pěti stavech bez
// výjimky a náhodná práce se stálým semínkem (historie musí zůstat konzistentní).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        /// <summary>Událost myši přímo plátnu (stejná cesta jako od Windows): bod v souřadnicích obrázku se převede na bod okna.</summary>
        static void CMouse(string what, MouseButtons b, PointF img, int clicks = 1, int delta = 0)
        {
            var v = F.Canvas.ToView(img);
            typeof(Canvas).GetMethod(what, Hidden).Invoke(F.Canvas, new object[] { new MouseEventArgs(b, clicks, (int)Math.Floor(v.X),
                (int)Math.Floor(v.Y), delta) });
        }

        static void CClick(PointF img, MouseButtons b = MouseButtons.Left) { CMouse("OnMouseDown", b, img); CMouse("OnMouseUp", b, img); }

        static void Steps10()
        {
            Dialogs.AskHook = (text, buttons) => buttons == MessageBoxButtons.OK ? DialogResult.OK : DialogResult.No;
            Dialogs.ShowHook = d => DialogResult.Cancel;
            Dialogs.CommonHook = d => DialogResult.Cancel;
            try
            {
                CanvasMouse();
                ToolMatrix();
                CommandSmoke();
                Monkey(20261211, 400);
            }
            finally { Dialogs.AskHook = null; Dialogs.ShowHook = null; Dialogs.CommonHook = null; F.HotkeyRegion = true; }
            F.NewBlank(400, 300, Color.White); D.MarkSaved(); F.Canvas.SetZoom(1); Use("arrow");
        }

        // ---- myš přes plátno ----
        static void CanvasMouse()
        {
            var red = Color.FromArgb(224, 32, 27); var blue = Color.FromArgb(30, 60, 200);
            F.NewBlank(300, 200, Color.White); D.MarkSaved();
            F.SetColor(red, 1); F.SetColor(blue, 2);
            Settings.Set("width.pencil", 1);
            Use("pencil"); F.SetColor(red, 1);
            F.Canvas.SetZoom(8); Pump();
            CClick(new PointF(10.5f, 10.5f));
            bool exact = Same(Raster.Pixel(D.Bmp, 10, 10), red) && Same(Raster.Pixel(D.Bmp, 9, 10), Color.White) &&
                Same(Raster.Pixel(D.Bmp, 11, 10), Color.White)
                         && Same(Raster.Pixel(D.Bmp, 10, 9), Color.White) && Same(Raster.Pixel(D.Bmp, 10, 11), Color.White);
            Need("myš při zoomu 800 %: klik tužkou obarví přesně jeden pixel pod kurzorem", exact, Raster.Pixel(D.Bmp, 10, 10).ToString());
            CClick(new PointF(20.5f, 10.5f), MouseButtons.Right);
            Need("myš: pravé tlačítko kreslí barvou 2", Same(Raster.Pixel(D.Bmp, 20, 10), blue), Raster.Pixel(D.Bmp, 20, 10).ToString());
            F.Canvas.SetZoom(0.5f); Pump();
            CClick(new PointF(100.5f, 100.5f));
            int hits = 0;
            for (int y = 99; y <= 101; y++) for (int x = 99; x <= 101; x++) if (Same(Raster.Pixel(D.Bmp, x, y), red)) hits++;
            Need("myš při zoomu 50 %: klik trefí pixel pod kurzorem (±1)", hits >= 1, hits + " px");

            // velký obrázek, posunutý pohled
            F.NewBlank(3000, 2000, Color.White); D.MarkSaved(); F.Canvas.SetZoom(1); Pump();
            F.Canvas.Reveal(new PointF(2500, 1800)); Pump();
            var vis = F.Canvas.VisibleImage; var iv = F.Canvas.ImageView;
            CClick(new PointF(2500.5f, 1800.5f));
            Need("myš po posunu pohledu: klik trefí správné místo velkého obrázku", vis.Contains(2500, 1800) && Same(Raster.Pixel(D.Bmp, 2500, 1800), red),
                vis.ToString());
            // počátek obrázku na celém pixelu okna i po zoomu kolem kurzoru (jinak se při 100 % kreslí o pixel vedle toho, co je vidět)
            bool whole = iv.X == Math.Round(iv.X) && iv.Y == Math.Round(iv.Y);
            foreach (var z in new[] { 2f, 3f, 1.5f, 1f })
            {
                F.Canvas.SetZoom(z, new Point(333, 217)); Pump();
                var o = F.Canvas.ImageView;
                whole &= o.X == Math.Round(o.X) && o.Y == Math.Round(o.Y);
            }
            Need("plátno: obrázek začíná vždy na celém pixelu okna (po posunu i po zoomu kolem kurzoru)", whole, F.Canvas.ImageView.ToString());
            F.Canvas.SetZoom(1); Pump();
            // kolečko posune, prostřední tlačítko táhne pohled
            F.Canvas.Reveal(new PointF(1500, 1000)); Pump();
            var v0 = F.Canvas.VisibleImage;
            CMouse("OnMouseWheel", MouseButtons.None, new PointF(1500, 1000), 0, -120); Pump();
            var v1 = F.Canvas.VisibleImage;
            var at = new PointF(v1.X + 300, v1.Y + 200);
            CMouse("OnMouseDown", MouseButtons.Middle, at);
            CMouse("OnMouseMove", MouseButtons.Middle, new PointF(at.X - 120, at.Y - 80));
            CMouse("OnMouseUp", MouseButtons.Middle, new PointF(at.X, at.Y));
            var v2 = F.Canvas.VisibleImage;
            Need("kolečko posune pohled dolů, prostřední tlačítko ho táhne", v1.Y > v0.Y + 20 && Math.Abs(v2.X - v1.X - 120) < 3 &&
                Math.Abs(v2.Y - v1.Y - 80) < 3,
                $"kolečko {v0.Y:0}→{v1.Y:0}, tah {v1.X:0},{v1.Y:0}→{v2.X:0},{v2.Y:0}");

            // pravé tlačítko nad položenou šipkou = nabídka, nástroj klik nedostane; dvojklik otevře text
            F.NewBlank(600, 400, Color.White); D.MarkSaved(); F.Canvas.SetZoom(1); Pump();
            Use("arrow"); Drag(new PointF(100, 100), new PointF(300, 100)); F.CurrentTool.Commit();
            Use("text"); Click(new PointF(100, 250)); Type("Dvojklik"); F.CurrentTool.Commit();
            Use("select");
            int steps = D.History.Steps.Count;
            CMouse("OnMouseDown", MouseButtons.Right, new PointF(200, 100)); Pump();
            bool menu = F.LastObjectMenu != null;
            CMouse("OnMouseUp", MouseButtons.Right, new PointF(200, 100));
            F.LastObjectMenu?.Close(); Pump();
            Need("myš: pravé tlačítko nad šipkou ukáže nabídku objektu a nic nenakreslí", menu && D.History.Steps.Count == steps);
            CMouse("OnMouseDoubleClick", MouseButtons.Left, new PointF(130, 262), 2); Pump();
            Need("myš: dvojklik na text ho otevře k úpravě", F.CurrentTool is TextTool tt && tt.Editing, F.CurrentTool.Id);
            F.CurrentTool.Commit();

            // táhlo na pravém okraji plátna: plátno se rozšíří, Zpět ho vrátí
            Use("select"); Pump();
            var img = F.Canvas.ImageView;
            var grip = new Point((int)img.Right + Ui.S(6), (int)(img.Y + img.Height / 2));
            MouseEventArgs E(int x, int y) => new MouseEventArgs(MouseButtons.Left, 1, x, y, 0);
            typeof(Canvas).GetMethod("OnMouseDown", Hidden).Invoke(F.Canvas, new object[] { E(grip.X, grip.Y) });
            typeof(Canvas).GetMethod("OnMouseMove", Hidden).Invoke(F.Canvas, new object[] { E(grip.X + 50, grip.Y) });
            typeof(Canvas).GetMethod("OnMouseUp", Hidden).Invoke(F.Canvas, new object[] { E(grip.X + 50, grip.Y) });
            Pump();
            bool wider = D.Width > 640 && D.Width < 670 && D.Height == 400;
            int w1 = D.Width;
            F.Commands["undo"].Run(); Pump();
            Need("myš: táhlo na okraji plátna ho rozšíří, Zpět vrátí", wider && D.Width == 600, $"600 → {w1} → {D.Width}");
        }

        // ---- každý nástroj ----
        static void Gesture(Tool t, PointF a, PointF b, MouseButtons btn)
        {
            switch (t.Id)
            {
                case "text": case "title": Click(a, btn); Type("Až 9"); break;
                case "bubble": case "callout": Drag(a, b, btn); Type("Ab"); break;
                case "number": case "ok": case "wrong": case "warn": case "question": case "stamp": case "fill": case "picker": Click(a, btn); break;
                case "polygon": Click(a, btn); Click(new PointF(b.X, a.Y), btn); Click(b, btn); Click(a, btn); break;
                case "lasso": Path_(a, new PointF(b.X, a.Y), b, new PointF(a.X, b.Y), a); break;
                default: Drag(a, b, btn); break;
            }
        }

        static void Settle()
        {
            if (F.CurrentTool is CropTool ct && ct.HasRect) ct.Apply();
            F.CurrentTool.Commit();
            if (F.CurrentTool is SelectTool st) st.Deselect();
            Pump();
        }

        /// <summary>Kde se obrázek liší od původního (počet pixelů a obdélník rozdílů).</summary>
        static string DiffBox(Bitmap orig, Bitmap now)
        {
            if (now.Size != orig.Size) return "jiný rozměr " + now.Size;
            var x = Raster.Read(orig, new Rectangle(Point.Empty, orig.Size), out _); var y = Raster.Read(now, new Rectangle(Point.Empty, now.Size), out _);
            int n = 0, l = int.MaxValue, t = int.MaxValue, r = -1, b = -1, w = orig.Width;
            for (int i = 0; i < x.Length; i++) if (x[i] != y[i])
            {
                n++; l = Math.Min(l, i % w); r = Math.Max(r, i % w); t = Math.Min(t, i / w); b = Math.Max(b, i / w);
            }
            return n == 0 ? "stejné" : $"{n} px v {l},{t}–{r},{b}";
        }

        /// <summary>Čisté plátno se vzorem, na kterém je vidět každý nevrácený pixel (plochy, přechod barev).</summary>
        static Bitmap Pattern(int w, int h)
        {
            F.NewBlank(w, h, Color.White);
            using (var g = Graphics.FromImage(D.Bmp))
            {
                g.FillRectangle(Brushes.Gainsboro, w / 8, h / 6, w * 3 / 8, h * 2 / 5);
                g.FillEllipse(Brushes.SteelBlue, w / 2, h / 4, w * 3 / 10, h / 2);
                using (var p = new Pen(Color.DarkOrange, 3)) g.DrawLine(p, 0, h - 1, w - 1, 0);
            }
            D.MarkSaved();
            F.SetColor(Color.FromArgb(224, 32, 27), 1); F.SetColor(Color.White, 2);
            return Raster.Copy(D.Bmp, D.Bounds);
        }

        static void ToolMatrix()
        {
            Settings.Set("crop.instant", true);
            var bad = new List<string>(); int done = 0, variants = 0;
            string step = "";
            void Fail(string where, Exception ex)
            {
                var e = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                bad.Add($"{where}: {e.GetType().Name} {e.Message}");
            }

            foreach (var t in F.Tools)
            {
                try
                {
                    using (var orig = Pattern(320, 220))
                    {
                        ulong base_ = Raster.Hash(D.Bmp);
                        bool Back() { D.History.JumpTo(0); return Raster.Hash(D.Bmp) == base_ && D.Bmp.Size == orig.Size; }
                        foreach (var (name, a, b, btn) in new[]
                        {
                            ("levé", new PointF(60, 50), new PointF(200, 150), MouseButtons.Left),
                            ("pravé", new PointF(210, 160), new PointF(70, 60), MouseButtons.Right),
                            ("přes okraj", new PointF(-30, -20), new PointF(360, 250), MouseButtons.Left),
                            ("bod", new PointF(100, 100), new PointF(100, 100), MouseButtons.Left),
                        })
                        {
                            step = name;
                            F.SelectTool(t); Pump();
                            int n0 = D.History.Pos;
                            Gesture(t, a, b, btn);
                            Settle();
                            int added = D.History.Pos - n0;
                            if (added < 0 || added > 2) bad.Add($"{t.Id}/{name}: {added} kroků");
                            if (!Back()) { bad.Add($"{t.Id}/{name}: Zpět nevrátí původní obrázek ({DiffBox(orig, D.Bmp)})"); break; }
                            D.History.JumpTo(D.History.Steps.Count);
                            if (!Back()) { bad.Add($"{t.Id}/{name}: Znovu a Zpět nevrátí původní obrázek ({DiffBox(orig, D.Bmp)})"); break; }
                        }
                        // smazání živého objektu nenechá stopu ani krok
                        step = "Del";
                        F.SelectTool(t); Pump();
                        int s0 = D.History.Pos; ulong h0 = Raster.Hash(D.Bmp);
                        Gesture(t, new PointF(60, 50), new PointF(200, 150), MouseButtons.Left);
                        if (t is ObjTool ot && ot.Live != null)
                        {
                            if (!t.Delete() || D.History.Pos != s0 ||
                                Raster.Hash(D.Bmp) != h0) bad.Add($"{t.Id}/Del: zůstal krok nebo stopa ({DiffBox(orig, D.Bmp)})");
                        }
                        else Settle();
                    }
                    // obrázek 1 × 1
                    step = "1×1";
                    F.NewBlank(1, 1, Color.White); F.SelectTool(t); Pump();
                    Gesture(t, new PointF(0.2f, 0.2f), new PointF(0.8f, 0.8f), MouseButtons.Left); Settle();
                    Gesture(t, new PointF(-5, -5), new PointF(9, 7), MouseButtons.Left); Settle();
                    done++;
                }
                catch (Exception ex) { Fail($"{t.Id}/{step}", ex); }
            }

            // jedna zkouška jedné varianty: tah přes vzor, položit, Zpět musí vrátit každý pixel
            void Variant(string label, Action select, PointF? from = null, PointF? to = null)
            {
                try
                {
                    using (var orig = Pattern(480, 320))
                    {
                        ulong base_ = Raster.Hash(D.Bmp);
                        select(); Pump();
                        Gesture(F.CurrentTool, from ?? new PointF(90, 70), to ?? new PointF(330, 230), MouseButtons.Left);
                        Settle();
                        D.History.JumpTo(0);
                        if (Raster.Hash(D.Bmp) != base_) bad.Add($"{label}: Zpět nevrátí původní obrázek ({DiffBox(orig, D.Bmp)})");
                        variants++;
                    }
                }
                catch (Exception ex) { Fail(label, ex); }
            }

            // nejsilnější čáry a největší velikosti: nic nesmí kreslit mimo oblast, kterou si krok uložil
            var thick = new (string k, int v)[] { ("width.pencil", 8), ("width.pen", 64), ("width.marker", 96), ("width.highlighter", 96),
                ("width.eraser", 200), ("width.shape", 64),
                ("width.arrow", 64), ("width.line", 64), ("width.bubble", 16), ("number.pt", 60), ("stamp.size", 200), ("redact.strength", 64),
                    ("text.size", 60), ("title.size", 90) };
            var keep = thick.ToDictionary(x => x.k, x => Settings.Str(x.k));
            foreach (var (k, v) in thick) Settings.Set(k, v);
            foreach (var t in F.Tools) Variant(t.Id + "/nejsilnější", () => F.SelectTool(t));
            foreach (var kv in keep) Settings.Set(kv.Key, kv.Value);
            foreach (var t in F.Tools.Where(x => x is BrushTool || x is HighlighterTool))       // šikmo, vodorovně, svisle a zpět přes sebe
                foreach (var (a, b) in new[] { (new PointF(100, 60), new PointF(101, 250)), (new PointF(60, 120), new PointF(400, 121)),
                    (new PointF(350, 260), new PointF(120, 90)) })
                    Variant(t.Id + "/směr", () => F.SelectTool(t), a, b);

            // všechny varianty z galerie (šipky, čáry, tvary, hvězdy, značky, bubliny, nadpisy, rámečky)
            foreach (var fam in F.Gallery.Families)
                for (int i = 0; i < fam.Items.Length; i++)
                {
                    int k = i; var f = fam;
                    Variant($"galerie {f.Name}/{f.Items[k].Name}", () => F.Gallery.Use(f, k));
                }
            // režimy z lišty voleb
            void Mode(string key, object value, string tool, object back)
            {
                Settings.Set(key, value);
                Variant($"{tool} {key}={value}", () => F.SelectTool(tool));
                Settings.Set(key, back);
            }
            Mode("eraser.only", true, "eraser", false);
            for (int m = 0; m <= 3; m++) Mode("redact.mode", m, "redact", 0);
            for (int m = 0; m <= 2; m++) Mode("text.back", m, "text", 0);
            for (int m = 0; m <= 2; m++) Mode("shape.fill", m, "rect", 0);
            Mode("shape.round", true, "rect", false);
            Mode("spot.ellipse", true, "spotlight", false);
            Mode("fill.global", true, "fill", false);
            for (int m = 1; m <= 2; m++) Mode("line.dash", m, "arrow", 0);

            Settings.Set("crop.instant", false);
            Need($"každý z {F.Tools.Count} nástrojů: levé a pravé tlačítko, tah přes okraj, klik, Del a obrázek 1 × 1 bez chyby; Zpět vrátí pixely přesně",
                bad.Count(x => !x.Contains("/nejsilnější") && !x.StartsWith("galerie") && !x.Contains("=") && !x.Contains("/směr")) == 0 &&
                    done == F.Tools.Count,
                string.Join(" · ", bad.Where(x => !x.Contains("/nejsilnější") && !x.StartsWith("galerie") && !x.Contains("=") &&
                    !x.Contains("/směr")).Take(12)));
            var vbad = bad.Where(x => x.Contains("/nejsilnější") || x.StartsWith("galerie") || x.Contains("=") || x.Contains("/směr")).ToList();
            Need($"{variants} variant (nejsilnější čáry, směry tahu, celá galerie, režimy zakrytí, textu, tvarů): Zpět vrátí pixely přesně", vbad.Count == 0 &&
                variants > 120,
                string.Join(" · ", vbad.Take(12)));
        }

        // ---- každý příkaz v pěti stavech ----
        static readonly string[] SkipCommands = { "exit", "tutorial", "outdir", "more", "custom", "capture", "globalcapture" };

        static void State(int k)
        {
            F.NewBlank(260, 180, Color.White);
            using (var g = Graphics.FromImage(D.Bmp)) g.FillRectangle(Brushes.SteelBlue, 60, 40, 100, 70);
            D.MarkSaved();
            switch (k)
            {
                case 1: Use("select"); Drag(new PointF(40, 30), new PointF(180, 130)); break;                          // výběr
                case 2: Use("arrow"); Drag(new PointF(30, 150), new PointF(200, 60)); break;                           // živá šipka
                case 3: Use("text"); Click(new PointF(40, 60)); Type("abc"); break;                                    // rozepsaný text
                case 4: Use("select"); Drag(new PointF(40, 30), new PointF(180, 130)); Drag(new PointF(100, 80), new PointF(130, 100));
                break;   // plovoucí výběr
                default: Use("arrow"); break;
            }
            Pump();
        }

        static void CommandSmoke()
        {
            string[] names = { "prázdný", "výběr", "živá šipka", "rozepsaný text", "plovoucí výběr" };
            var bad = new List<string>(); int ran = 0;
            var ids = F.Commands.Keys.Where(id => !SkipCommands.Contains(id)).ToList();
            Settings.Set("capture.timer", 1); Settings.Set("capture.last", "");
            for (int k = 0; k < names.Length; k++)
                foreach (var id in ids)
                {
                    if (k > 0 && id.StartsWith("capture")) continue;          // snímek obrazovky schovává okno: stačí jednou
                    try
                    {
                        State(k);
                        var c = F.Commands[id];
                        if (!c.Enabled()) continue;
                        F.HotkeyRegion = false;
                        c.Run(); ran++;
                        F.RefreshCommands(); Pump();
                        F.LastDropDown?.Close(); F.LastObjectMenu?.Close(); Pump();
                    }
                    catch (Exception ex) { bad.Add($"{id} ({names[k]}): {ex.GetType().Name} {ex.Message}"); }
                }
            if (!F.SideShown(true)) F.ToggleSide(true);
            if (!F.SideShown(false)) F.ToggleSide(false);
            Need($"každý příkaz v pěti stavech (prázdný, výběr, živá šipka, rozepsaný text, plovoucí výběr) bez výjimky ({ran} spuštění)",
                bad.Count == 0 && ran > 350,
                string.Join(" · ", bad.Take(10)));
        }

        // ---- náhodná práce: stálé semínko, při chybě je posloupnost v monkey.log ----
        static void Monkey(int seed, int count)
        {
            var rnd = new Random(seed);
            var log = new StringBuilder();
            string[] cmds = { "undo", "undo", "redo", "restore", "reedit", "duplicate", "cut", "copy", "paste", "selectall", "delete", "cropsel", "trim",
                "rotr", "rotl", "rot180",
                              "fliph", "flipv", "invert", "gray", "swap", "zoomin", "zoomout", "fit", "actual", "prevtool", "widthup", "widthdown", "qc1",
                                  "qc2", "qc5", "done" };
            F.NewBlank(360, 240, Color.White);
            using (var g = Graphics.FromImage(D.Bmp))
            {
                g.FillRectangle(Brushes.Gainsboro, 30, 30, 140, 90); g.FillEllipse(Brushes.SteelBlue, 200, 80, 110, 110);
            }
            D.MarkSaved();
            var doc = F.Doc; ulong base_ = Raster.Hash(D.Bmp); var size = D.Bmp.Size;
            string fail = null; int i = 0;
            PointF P() => new PointF(rnd.Next(-20, D.Width + 20), rnd.Next(-20, D.Height + 20));
            try
            {
                for (; i < count && fail == null; i++)
                {
                    int kind = rnd.Next(100);
                    if (kind < 45)
                    {
                        var t = F.Tools[rnd.Next(F.Tools.Count)];
                        var a = P(); var b = P(); var btn = rnd.Next(5) == 0 ? MouseButtons.Right : MouseButtons.Left;
                        log.AppendLine($"{i} nástroj {t.Id} {a} → {b} {btn}");
                        F.SelectTool(t); Gesture(t, a, b, btn);
                        if (rnd.Next(3) > 0) Settle();
                    }
                    else if (kind < 85)
                    {
                        string id = cmds[rnd.Next(cmds.Length)];
                        log.AppendLine($"{i} příkaz {id}");
                        var c = F.Commands[id];
                        if (c.Enabled()) { c.Run(); F.RefreshCommands(); }
                    }
                    else if (kind < 92) { log.AppendLine($"{i} Esc"); Key(Keys.Escape); }
                    else if (kind < 96) { log.AppendLine($"{i} Del"); Key(Keys.Delete); }
                    else { var p = P(); log.AppendLine($"{i} dvojklik {p}"); F.CurrentTool.DoubleClick(p); }
                    Pump();
                    if (F.Doc != doc) fail = "příkaz vyměnil dokument";
                    else if (D.History.Pos < 0 || D.History.Pos > D.History.Steps.Count) fail = "poloha v historii mimo meze";
                }
                Settle();
                if (fail == null && D.History.Dropped == 0)
                {
                    ulong end = Raster.Hash(D.Bmp); int pos = D.History.Pos;
                    D.History.JumpTo(0);
                    if (Raster.Hash(D.Bmp) != base_ || D.Bmp.Size != size) fail = "Zpět všech kroků nevrátí původní obrázek";
                    D.History.JumpTo(pos);
                    if (fail == null && Raster.Hash(D.Bmp) != end) fail = "Znovu nevrátí konečný obrázek";
                }
            }
            catch (Exception ex)
            {
                var e = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                fail = $"krok {i}: {e.GetType().Name} {e.Message} {e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}";
            }
            if (fail != null) File.WriteAllText(Path.Combine(dir, "monkey.log"), log.ToString());
            Need($"náhodná práce ({count} akcí, semínko {seed}): bez výjimky, Zpět všeho vrátí původní obrázek a Znovu konečný", fail == null,
                (fail ?? "") + (fail != null ? " · posloupnost v monkey.log" : $"{D.History.Steps.Count} kroků"));
            D.MarkSaved();
        }
    }
}
