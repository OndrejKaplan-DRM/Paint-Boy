// Zkouška 0.9 ve skutečném okně, část 3: průvodce spuštěný z Nápovědy jako samostatný proces (a co po sobě nechá), dlouhý
// běh (30 kol typické práce: objekty GDI a USER ani paměť nesmí růst – Paint-Boy teď může běžet na pozadí celé dny),
// velký obrázek 3840 × 2160 (časy) a rozložení okna při 125 % jako na T460 (druhý proces se zvětšeným měřítkem a písmy).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr process, int flags);
        static int GuiObjects(int kind) { try { return IsWin ? GetGuiResources(Process.GetCurrentProcess().Handle, kind) : 0; } catch { return 0; } }

        static void Steps11(bool first, bool second)
        {
            if (first) TutorialProcess();
            if (second) { LongRun(); BigImage(); }
            if (first) { LayoutParent(); CrashParent(); }
            F.NewBlank(400, 300, Color.White); D.MarkSaved(); F.Canvas.SetZoom(1); Use("arrow");
        }

        static Bitmap Screen_(int w, int h) { var b = Raster.New(w, h, Color.White); FakeScreen(b); return b; }

        static bool WaitExit(Process p, int seconds)
        {
            var sw = Stopwatch.StartNew();
            while (!p.HasExited && sw.Elapsed.TotalSeconds < seconds) { Pump(); System.Threading.Thread.Sleep(80); }
            if (p.HasExited) return true;
            try { p.Kill(); } catch { }      // proces mezitím skončil sám
            return false;
        }

        // ---- průvodce z Nápovědy: samostatný proces, nic po sobě nenechá ----
        static void TutorialProcess()
        {
            string temp = Path.GetTempPath(), outDir = Output.Dir;
            int Files() => Directory.Exists(outDir) ? Directory.GetFiles(outDir).Length : 0;
            HashSet<string> Temp() => new HashSet<string>(Directory.GetFiles(temp, "PaintBoy-pruvodce-*"));
            ulong clip0 = 0; bool clip = false;
            try { using (var c = Raster.New(48, 32,
                Color.MediumPurple)) ImageIO.ToClipboard(c); using (var back = ImageIO.FromClipboard(out _)) if (back != null) { clip0 = Raster.Hash(back); clip = true; } } catch { }      // schránku drží jiný program: tahle část se nezkouší (clip = false)
            F.NewBlank(300, 200, Color.White); Scribble();
            var doc0 = F.Doc; ulong pix0 = Raster.Hash(D.Bmp);
            Settings.Save();                                    // příkaz ukládá nastavení sám; porovnává se stav těsně před ním
            var before = Temp(); int files0 = Files(); ulong ini0 = FileHash(Settings.FilePath);
            Environment.SetEnvironmentVariable("PAINTBOY_PRUVODCE_ZKOUSKA", "0.2");      // pětkrát rychleji: asi 30 s, časovače jako naostro
            string marker = null, result = "";
            try
            {
                F.Commands["tutorial"].Run(); Pump();
                var p = F.LastTutorialProcess;
                bool exited = p != null && WaitExit(p, 120);
                int code = exited ? p.ExitCode : -1;
                marker = Temp().Except(before).FirstOrDefault(x => x.EndsWith(".hotovo"));
                result = marker != null ? File.ReadAllText(marker) : "";
                var kv = result.Split(';').Select(x => x.Split('=')).Where(x => x.Length == 2).ToDictionary(x => x[0], x => x[1]);
                string V(string k) => kv.TryGetValue(k, out var v) ? v : "";
                Need("průvodce z Nápovědy: samostatný proces přehraje všech pět případů a skončí bez chyby",
                    exited && code == 0 && V("kapitol") == (Tutorial.Cases + 2).ToString() && V("obrazku") == Tutorial.Cases.ToString() &&
                        V("dobehl") == "True", $"kód {code}, {result}");
                double plan = 0, real = 0;
                double.TryParse(V("scenar"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out plan);
                double.TryParse(V("skutecne"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out real);
                times["pruvodce_proces_scenar_s"] = plan / 1000; times["pruvodce_proces_skutecne_s"] = real / 1000;
                Need("průvodce drží čas scénáře (skutečný běh se od plánu liší nejvýš o 6 %)", plan > 20000 && real > plan * 0.97 && real < plan * 1.06,
                    $"scénář {plan / 1000:0.0} s, skutečně {real / 1000:0.0} s");
                if (marker != null) File.Delete(marker);
                var left = Temp().Except(before).ToList();
                bool clipSame = !clip;
                if (clip) try { using (var back = ImageIO.FromClipboard(out _)) clipSame = back != null &&
                    Raster.Hash(back) == clip0; } catch { }      // schránka nejde přečíst = clipSame zůstane false a zkouška padne
                string tutOut = Path.Combine(temp, "PaintBoy-pruvodce");
                int inTutOut = Directory.Exists(tutOut) ? Directory.GetFiles(tutOut).Length : 0;
                Need("průvodce po sobě nic nenechá: dočasné nastavení smazané, složka výstupů, nastavení, schránka i rozdělaný obrázek beze změny",
                    left.Count == 0 && Files() == files0 && FileHash(Settings.FilePath) == ini0 && clipSame && F.Doc == doc0 && Raster.Hash(D.Bmp) == pix0 &&
                        D.Dirty && inTutOut == 0,
                    $"zbylo {left.Count} ({string.Join(", ", left.Select(Path.GetFileName))}), výstupy {files0}→{Files()}, schránka {(clip ? clipSame.ToString() : "nezkoušena")}, v dočasných výstupech {inTutOut}");
            }
            catch (Exception ex) { Need("průvodce z Nápovědy jako samostatný proces", false, ex.Message); }
            finally { Environment.SetEnvironmentVariable("PAINTBOY_PRUVODCE_ZKOUSKA", null); }
            D.MarkSaved();
        }

        // ---- dlouhý běh: typická práce pořád dokola ----
        static void Round(int i)
        {
            var shot = Screen_(1280, 720);
            F.SetDoc(new Doc(shot) { Fresh = true });
            Use("arrow"); Drag(new PointF(200, 500), new PointF(520, 260));
            Use("rect"); Drag(new PointF(600, 120), new PointF(980, 300));
            Use("text"); Click(new PointF(640, 340)); Type("Kolo " + i + " – čeština ěščřž");
            Use("number"); Click(new PointF(150 + i * 7 % 300, 150)); Click(new PointF(260, 200));
            Use("highlighter"); Drag(new PointF(100, 620), new PointF(700, 628));
            Use("redact"); Drag(new PointF(900, 500), new PointF(1100, 560));
            F.CurrentTool.Commit();
            F.Commands["undo"].Run(); F.Commands["undo"].Run(); F.Commands["redo"].Run();
            Use("select");
            Drag(new PointF(100, 100), new PointF(300, 250));                                  // výběr a jeho nabídka na pravé tlačítko
            F.ShowSelectionMenu(new Point(200, 200)); Pump(); F.LastObjectMenu?.Close(); Pump();
            (F.CurrentTool as SelectTool)?.Deselect();
            var at = new PointF(360, 380);
            F.Canvas.ObjectMenu?.Invoke(at, Point.Round(F.Canvas.ToView(at))); Pump(); F.LastObjectMenu?.Close();
            if (i % 3 == 0)
            {
                F.Commands["symbol"].Run(); Pump(); F.LastDropDown?.Close(); var gm = F.Gallery.Open(i % F.Gallery.Families.Count); Pump(); gm?.Close();
            }
            if (i % 5 == 0) { F.Commands["shortcuts"].Run(); Pump(); F.LastDropDown?.Close(); }
            F.Commands["copyall"].Run();
            if (i % 4 == 0) F.Commands["done"].Run(); else D.MarkSaved();
            F.Canvas.SetZoom(i % 2 == 0 ? 2 : 0.5f); F.Commands["fit"].Run();
            F.RefreshCommands(); Pump();
        }

        static void LongRun()
        {
            var made = new List<string>();
            void Settle2()
            {
                F.NewBlank(64, 64, Color.White); D.MarkSaved(); Pump(); for (int k = 0; k < 3; k++) { GC.Collect(); GC.WaitForPendingFinalizers(); } Pump();
            }
            try
            {
                for (int i = 0; i < 4; i++) Round(i);                       // zahřátí: mezipaměti ikon, písem, nabídek
                Settle2();
                int gdi0 = GuiObjects(0), user0 = GuiObjects(1); long man0 = GC.GetTotalMemory(true);
                int items0 = F.Commands.Values.Sum(c => c.Items.Count);
                long priv0; using (var me = Process.GetCurrentProcess()) priv0 = me.PrivateMemorySize64;
                const int rounds = 30;
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < rounds; i++) Round(100 + i);
                times["kolo_prace_ms"] = sw.ElapsedMilliseconds / (double)rounds;
                Settle2();
                int gdi1 = GuiObjects(0), user1 = GuiObjects(1); long man1 = GC.GetTotalMemory(true);
                long priv1; using (var me = Process.GetCurrentProcess()) priv1 = me.PrivateMemorySize64;
                times["rust_gdi"] = gdi1 - gdi0; times["rust_user"] = user1 - user0;
                times["rust_spravovane_MB"] = (man1 - man0) / 1048576.0; times["rust_procesu_MB"] = (priv1 - priv0) / 1048576.0;
                if (IsWin) Need($"dlouhý běh ({rounds} kol práce): objekty GDI a USER nerostou", gdi1 - gdi0 <= 12 && user1 - user0 <= 12,
                    $"GDI {gdi0}→{gdi1}, USER {user0}→{user1}");
                int items1 = F.Commands.Values.Sum(c => c.Items.Count);
                Need($"dlouhý běh ({rounds} kol práce): položky nabídek u příkazů nepřibývají", items1 == items0, $"{items0} → {items1}");
                Need($"dlouhý běh ({rounds} kol práce): spravovaná paměť neroste", man1 - man0 < 12 * 1048576,
                    $"{man0 / 1048576.0:0.0} → {man1 / 1048576.0:0.0} MB");
                Need($"dlouhý běh ({rounds} kol práce): paměť procesu neroste o víc než 80 MB", priv1 - priv0 < 80L * 1048576,
                    $"{priv0 / 1048576.0:0} → {priv1 / 1048576.0:0} MB");
            }
            catch (Exception ex)
            {
                var e = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex; Need("dlouhý běh", false, e.ToString());
            }
        }

        // ---- velký obrázek: 3840 × 2160 ----
        static void BigImage()
        {
            try
            {
                F.SetDoc(new Doc(Screen_(3840, 2160))); Pump();
                var sw = Stopwatch.StartNew();
                Use("arrow");
                var t = F.CurrentTool; var a = new PointF(400, 1800); var b = new PointF(3300, 500);
                t.Down(Ev(a), a);
                sw.Restart();
                for (int i = 1; i <= 20; i++) { var p = new PointF(a.X + (b.X - a.X) * i / 20, a.Y + (b.Y - a.Y) * i / 20); t.Move(Ev(p), p); }
                double move = sw.ElapsedMilliseconds / 20.0;
                t.Up(Ev(b), b); t.Commit();
                Use("spotlight"); sw.Restart(); Drag(new PointF(1000, 600), new PointF(2600, 1500)); F.CurrentTool.Commit();
                double spot = sw.ElapsedMilliseconds;
                sw.Restart(); F.Commands["undo"].Run(); F.Commands["redo"].Run(); double undo = sw.ElapsedMilliseconds / 2.0;
                sw.Restart(); int colors = Raster.CountColors(D.Bmp, out _); double info = sw.ElapsedMilliseconds;
                sw.Restart(); F.Commands["rotr"].Run(); double rot = sw.ElapsedMilliseconds; F.Commands["undo"].Run();
                string big = Path.Combine(dir, "velky-4k.png");
                sw.Restart(); ImageIO.Save(D.Bmp, big, 90); double save = sw.ElapsedMilliseconds; long bytes = new FileInfo(big).Length; File.Delete(big);
                times["4k_sipka_krok_ms"] = move; times["4k_zvyrazneni_ms"] = spot; times["4k_zpet_ms"] = undo; times["4k_barvy_ms"] = info;
                times["4k_otoceni_ms"] = rot; times["4k_ulozeni_png_ms"] = save;
                Need("obrázek 3840 × 2160: tah šipky do 120 ms na krok, zvýraznění oblasti do 4 s, Zpět do 2 s, uložení PNG do 6 s",
                    move < 120 && spot < 4000 && undo < 2000 && save < 6000 && colors > 2 && bytes > 1000,
                    $"šipka {move:0} ms, zvýraznění {spot:0} ms, Zpět {undo:0} ms, barvy {info:0} ms, otočení {rot:0} ms, PNG {save:0} ms ({bytes / 1024} kB)");
            }
            catch (Exception ex)
            {
                var e = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex; Need("obrázek 3840 × 2160", false, e.ToString());
            }
            F.NewBlank(64, 64, Color.White); D.MarkSaved(); GC.Collect();
        }

        // ---- rozložení při 125 % (T460: 1920 × 1080, hlavní panel Windows dole) ----
        static void LayoutParent()
        {
            string sub = Path.Combine(dir, "meritko125");
            try
            {
                if (Directory.Exists(sub)) Directory.Delete(sub, true);
                Directory.CreateDirectory(sub);
                var psi = new ProcessStartInfo(Application.ExecutablePath,
                    $"--selftest \"{sub}\" --settings \"{Path.Combine(sub, "PaintBoy.ini")}\"") { UseShellExecute = false };
                psi.EnvironmentVariables["PAINTBOY_ZKOUSKA_MERITKO"] = "1.25";
                psi.EnvironmentVariables["PAINTBOY_ZKOUSKA_JEN"] = "rozlozeni";
                bool exited; int code;
                using (var p = Process.Start(psi)) { exited = WaitExit(p, 90); code = exited ? p.ExitCode : -1; }
                string list = Path.Combine(sub, "rozlozeni.txt");
                if (!exited || !File.Exists(list)) { Need("125 %: druhý proces se zvětšeným měřítkem doběhl", false, $"kód {code}"); return; }
                foreach (var line in File.ReadAllLines(list, Encoding.UTF8))
                {
                    var c = line.Split('\t');
                    if (c.Length >= 3) Need("125 %: " + c[1], c[0] == "1", c[2]);
                }
                foreach (var png in Directory.GetFiles(sub, "*.png")) File.Copy(png, Path.Combine(dir, Path.GetFileName(png)), true);
            }
            catch (Exception ex) { Need("125 %: rozložení ve druhém procesu", false, ex.Message); }
        }

        /// <summary>Běží ve druhém procesu (PAINTBOY_ZKOUSKA_JEN=rozlozeni, měřítko 1,25): okno jako na T460 a co se do něj vejde.</summary>
        static void LayoutChild()
        {
            var rows = new List<string>();
            void Row(string what, bool ok, string detail = "") => rows.Add((ok ? "1" : "0") + "\t" + what + "\t" + detail.Replace("\t",
                " ").Replace("\n", " "));
            try
            {
                var scr = Screen.PrimaryScreen.Bounds;
                int w = Math.Min(1920, scr.Width), h = Math.Min(1080 - 50, scr.Height);        // hlavní panel Windows při 125 % má 50 px
                F.WindowState = FormWindowState.Normal; F.Bounds = new Rectangle(0, 0, w, h); Pump(); Pump();
                F.SetDoc(new Doc(Screen_(1536, 864))); Pump(); Pump();
                Row("měřítko 1,25 a okno 1920 × 1030 px", Math.Abs(Ui.Scale - 1.25f) < 0.01f && F.Width == w && F.Height == h,
                    $"měřítko {Ui.Scale}, okno {F.Width} × {F.Height}, obrazovka {scr.Width} × {scr.Height}");
                using (var fresh = WindowPixels())
                {   // okno, které na tohle měřítko přešlo z monitoru se 100 %, musí být na bod stejné jako spuštěné rovnou tady
                    F.Rescale(1f); Pump(); bool small = Ui.Scale == 1f; F.Rescale(1.25f); Pump();
                    using (var moved = WindowPixels())
                    {
                        string d = Difference(fresh, moved);
                        Row("okno přenesené z monitoru se 100 % je na bod stejné jako čerstvě spuštěné", small && d == "", d);
                        if (d != "") { fresh.Save(Path.Combine(dir, "prestavba125-pred.png")); moved.Save(Path.Combine(dir, "prestavba125-po.png")); }
                    }
                }
                F.SetDoc(new Doc(Raster.New(2400, 9000, Color.White))); Pump();
                Row("dlouhá široká stránka se otevře na šířku okna jen se svislým posuvníkem", F.Canvas.Controls.OfType<VScrollBar>().Any(b => b.Visible) &&
                    !F.Canvas.Controls.OfType<HScrollBar>().Any(b => b.Visible), $"zoom {F.Canvas.Zoom:0.000}");
                F.SetDoc(new Doc(Screen_(1536, 864))); Pump(); Pump();
                int bars = F.Canvas.Controls.OfType<ScrollBar>().Count(b => b.Visible);
                Row("snímek celé obrazovky se otevře na velikost okna bez posuvníků", bars == 0 && F.Canvas.Zoom < 1,
                    $"zoom {F.Canvas.Zoom:0.000}, posuvníků {bars}");
                int outside = F.ToolBox.Tools.Select(x => F.ToolBox.CenterOf(x.Id)).Count(p => p.X >= F.ToolBox.Width || p.Y >= F.ToolBox.Height - Ui.S(10));
                Row("panel nástrojů v jednom sloupci a všechny nástroje vidět", F.ToolBox.Columns == 1 && outside == 0,
                    $"{F.ToolBox.Columns} sl., {F.ToolBox.Tools.Count()} nástrojů, mimo {outside}, výška panelu {F.ToolBox.Height}");
                ToolStrip Strip(string field) => typeof(MainForm).GetField(field, Hidden)?.GetValue(F) as ToolStrip;
                string Over(ToolStrip s) => s == null ? "?" : string.Join(", ",
                    s.Items.Cast<ToolStripItem>().Where(i => i.Available &&
                    i.Placement != ToolStripItemPlacement.Main).Select(i => i.Text ?? i.ToolTipText ?? i.GetType().Name));
                var bar = Strip("bar"); var menu = Strip("menu"); var status = Strip("status");
                Row("horní lišta se vejde celá (nic v přetečení)", Over(bar) == "", Over(bar));
                // rozbalená nabídka delší než místo pod lištou by se posunula přes lištu, pod ukazatel myši
                int room = F.Bottom - menu.PointToScreen(new Point(0, menu.Height)).Y; var tall = new List<string>(); int top = 0;
                foreach (var m in menu.Items.OfType<ToolStripMenuItem>().Where(x => x.HasDropDownItems))
                {
                    m.ShowDropDown(); Pump(); int mh = m.DropDown.Height; top = Math.Max(top, mh); if (mh > room) tall.Add(m.Text.Replace("&", "") + " " + mh);
                    if (m == F.ToolsMenu) ShotWindow("okno-125-nabidka.png", false);
                    m.HideDropDown(); Pump();
                }
                Row("každá rozbalená nabídka se vejde pod lištu", tall.Count == 0, $"místo {room} px, nejvyšší {top} px {string.Join(", ", tall)}");
                Row("nabídka a stavový řádek se vejdou", Over(menu) == "" && Over(status) == "", Over(menu) + " | " + Over(status));
                var opts = (typeof(MainForm).GetField("opts", Hidden)?.GetValue(F) as OptionsBar)?.Strip;
                var overflow = new List<string>();
                foreach (var t in F.Tools) { F.SelectTool(t); Pump(); string o = Over(opts); if (o != "") overflow.Add(t.Id + ": " + o); }
                Row("lišta voleb se u každého nástroje vejde celá", overflow.Count == 0, string.Join(" · ", overflow.Take(6)));
                F.SelectTool("arrow"); Pump();
                // řádky s údaji o obrázku vpravo od palety: text se musí vejít bez tří teček
                F.RefreshInfo(); Pump(); F.Refresh(); Pump();
                var pal = F.Controls.OfType<Palette>().FirstOrDefault();
                var r1 = (Rectangle)typeof(Palette).GetField("info1", Hidden).GetValue(pal);
                var lines = F.InfoText.Split('\n');
                int need1 = TextRenderer.MeasureText(lines[0], Ui.Small).Width, need2 = TextRenderer.MeasureText(lines.Last(), Ui.Small).Width;
                Row("údaje o obrázku dole se vejdou na šířku", r1.Width >= need1 && r1.Width >= need2, $"místo {r1.Width} px, řádky {need1} a {need2} px");
                Use("arrow"); Drag(new PointF(300, 500), new PointF(700, 300)); F.CurrentTool.Commit(); Pump();
                var area = F.Canvas.ClientSize;
                Row("plátno má aspoň 1500 × 700 px", area.Width >= 1500 && area.Height >= 700, $"{area.Width} × {area.Height}");
                ShotWindow("okno-125.png");
            }
            catch (Exception ex) { Row("výjimka", false, ex.ToString()); }
            File.WriteAllLines(Path.Combine(dir, "rozlozeni.txt"), rows, new UTF8Encoding(false));
            Environment.ExitCode = 0;
            F.SkipSavePrompt = true;
            F.Close();
        }
    }
}
