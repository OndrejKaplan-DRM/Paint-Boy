// Průvodce (Nápověda → Průvodce, Shift+F1; Ondřej 2026-12-10: „Tutorial jako ve Sluneční soustavě 200, 2 minuty, titulky
// s ikonkami a piktogramy“; 2026-12-11 volba 2b: pátý případ): pět typických případů na vymyšlených obrazovkách – výřez,
// rámeček, šipka, text, čísla, zvýrazňovač, křížek, zakrytí, zvýraznění oblasti, Hotovo – a co se s obrázkem děje dál mimo
// editor (mail Dr. Novákovi, chat, požadavek, příručka). Běží v samostatném okně s dočasnou kopií nastavení, nic neukládá
// a schránky se nedotkne. Mezerník = pauza, → = další případ, Esc = konec; ostatní klávesy a myš v okně průvodce nic nedělají.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed class Tutorial
    {
        sealed class SkipChapter : Exception { }

        readonly MainForm F;
        readonly double speed;               // 1 = skutečný čas; zkouška běží zrychleně
        CaptionBar bar;
        CursorOverlay cur;
        readonly Stopwatch clock = new Stopwatch();
        double readUntil;                    // do kdy má čtenář stihnout přečíst poslední text (ms hodin průvodce)
        bool paused, skip, stop;
        public const double PlannedSeconds = 150;          // pět případů; ve Windows s ukazatelem vychází scénář na 2:2x
        public const string Minutes = "2,5 min";            // jediné místo pro nabídku, titulek okna a pruh
        public const int Cases = 5;
        public bool Running { get; private set; }
        public bool Finished { get; private set; }
        public Func<string, Task> Checkpoint; // zkouška: snímek v klíčových chvílích
        public readonly List<Bitmap> Results = new List<Bitmap>();
        public readonly List<string> Chapters = new List<string>();
        public readonly List<double> ChapterMs = new List<double>();     // čas scénáře na začátku každé kapitoly (zkouška hlídá délky)
        /// <summary>Nástroje vybrané přes nabídku Nástroje: „id:vybrana“ (položka ukázaná a označená), „id:jen-nabidka“
        /// (nabídka roluje, ukazatel jen otevřel Nástroje), „id:chybi“ (položka v nabídce není). Zkouška chce u každého „vybrana“.</summary>
        public readonly List<string> MenuPicks = new List<string>();
        /// <summary>Zda je zapnutý filtr, který bere myš liště, nabídkám a plátnu (zkouška ho ověřuje přes Application.FilterMessage).</summary>
        public bool BlockingInput { get; private set; }
        static readonly Color Red = Color.FromArgb(224, 32, 27);

        public Tutorial(MainForm f, double speed = 1) { F = f; this.speed = speed; }

        string K(string id) => F.Commands.TryGetValue(id, out var c) && c.KeyText.Length > 0 ? c.KeyText : "";

        // ---- ovládání ----
        public bool Key(Keys k)
        {
            if (!Running) { if (k == Keys.Escape && Finished && F.IsTutorialWindow) { F.Close(); return true; } return false; }
            if (k == Keys.Space) { paused = !paused; Tick(); return true; }
            if (k == Keys.Right) { skip = true; paused = false; return true; }
            if (k == Keys.Escape) { stop = true; paused = false; return true; }
            return false;
        }

        double Now => clock.Elapsed.TotalMilliseconds;

        void Tick()
        {
            if (bar == null) return;
            double s = Math.Min(ScheduledMs / 1000, PlannedSeconds);    // čas podle scénáře: stejný při zkoušce i naostro
            int all = (int)PlannedSeconds;
            bar.Clock(Finished ? 1f : (float)(s / PlannedSeconds), $"{(int)s / 60}:{(int)s % 60:00} / {all / 60}:{all % 60:00}", paused);
        }

        // délka průvodce ve skutečném čase, počítaná i při zrychlené zkoušce: čekání + čas na přečtení textů
        public double ScheduledMs { get; private set; }
        /// <summary>Skutečně uběhlý čas přehrávání bez pauz (zkouška ho srovnává se scénářem).</summary>
        public double ElapsedMs => clock.Elapsed.TotalMilliseconds;
        double virtRead;

        Task Wait(double ms) { ScheduledMs += ms; return Sleep(ms); }

        /// <summary>Ideální konec posledního čekání. Další čekání navazuje na něj, ne na skutečný čas: časovač Windows má krok
        /// 15,6 ms a každé čekání se o něj protáhne – stovky krátkých čekání (psaní popisů, pohyb ukazatele) by daly desítky vteřin navíc
        /// a průvodce „na 2,5 minuty“ by trval tři.</summary>
        double due;

        /// <summary>Čeká do času „end“ na hodinách průvodce (pauza hodiny zastaví); hlídá konec a přeskočení.</summary>
        async Task Until(double end)
        {
            for (;;)
            {
                if (stop) throw new OperationCanceledException();
                if (skip) throw new SkipChapter();
                if (paused) { clock.Stop(); Tick(); await Task.Delay(60); clock.Start(); continue; }
                Tick();
                double left = end - Now;
                if (left <= 0) return;
                await Task.Delay((int)Math.Max(1, Math.Min(left, 30)));
            }
        }

        /// <summary>Začátek dalšího úseku na ideální ose: navazuje na konec minulého; po zaseknutí (tažení okna, pomalý krok)
        /// se nedohání víc než čtvrt vteřiny.</summary>
        double Mark() { double now = Now; if (now - due > 250) due = now - 250; return due; }

        Task Sleep(double ms)
        {
            due = Mark() + ms * speed;
            return Until(due);
        }

        /// <summary>Animace řízená časem: krok dostane podíl 0–1 podle toho, kolik času úseku uběhlo. Pomalé kreslení ubere
        /// snímky, ne čas (pevný počet kroků se na pomalém stroji protahoval).</summary>
        async Task Animate(double ms, Action<double> frame)
        {
            ScheduledMs += ms;
            double t0 = Mark(), len = Math.Max(1, ms * speed);
            due = t0 + len;
            for (;;)
            {
                double u = Math.Min(1, Math.Max(0, (Now - t0) / len));
                frame(u);
                if (u >= 1) return;
                await Until(Math.Min(due, Now + 16));
            }
        }

        async Task Read()
        {
            if (virtRead > ScheduledMs) ScheduledMs = virtRead;
            if (readUntil > Mark()) { due = readUntil; await Until(due); }
        }

        /// <summary>Popis dole: piktogramy, psaný text (rychlost jako ve Sluneční soustavě), čas na přečtení.</summary>
        async Task Say(string text, params string[] icons)
        {
            await Read();
            bar.Icons = icons; bar.Key = "";
            int step = Math.Max(1, (int)Math.Ceiling(text.Length / 45.0)), steps = (text.Length + step - 1) / step;
            if (speed < 0.2) { bar.Line = text; ScheduledMs += steps * 22; }
            else
                for (int k = step; k < text.Length + step; k += step) { bar.Line = text.Substring(0, Math.Min(k, text.Length)); await Wait(22); }
            double read = Math.Min(5600, 700 + text.Length * 36);
            readUntil = Mark() + read * speed;      // na ideální ose, stejně jako čekání
            virtRead = ScheduledMs + read;
        }

        async Task ShowKey(string label) { if (label.Length == 0) return; bar.Key = label; await Wait(450); }

        async Task Shot(string name) { if (Checkpoint != null) await Checkpoint(name); }

        // ---- ukazatel ----
        Point OnCanvas(PointF img) => F.Canvas.PointToScreen(Point.Round(F.Canvas.ToView(img)));
        Point OnScene(PointF p) => F.Canvas.PointToScreen(Point.Round(F.Canvas.SceneToView(p)));
        Point OnTool(string id) => F.ToolBox.PointToScreen(F.ToolBox.CenterOf(id));
        ToolStripItem Button(string id) => F.Bar.Items.Cast<ToolStripItem>().FirstOrDefault(i => (i.Tag as Cmd)?.Id == id);
        Point OnButton(string id) { var b = Button(id); return b == null ? Point.Empty : F.Bar.PointToScreen(new Point(b.Bounds.X + b.Bounds.Width / 2, b.Bounds.Y + b.Bounds.Height / 2)); }

        async Task MoveTo(Point target, double ms = 600)
        {
            if (cur == null || target == Point.Empty) { await Wait(ms * 0.4); return; }
            var from = cur.Hot;
            await Animate(ms, u =>
            {
                double e = u * u * (3 - 2 * u);
                cur.Hot = new Point((int)(from.X + (target.X - from.X) * e), (int)(from.Y + (target.Y - from.Y) * e));
            });
        }

        async Task Tap(bool right = false)
        {
            if (cur == null) { await Wait(120); return; }
            await Animate(225, u => { cur.Ring((float)u, right); cur.Update(); });
            cur.Ring(-1);
        }

        MouseEventArgs Ev(PointF p, MouseButtons b = MouseButtons.Left)
        {
            var v = F.Canvas.ToView(p);
            return new MouseEventArgs(b, 1, (int)Math.Round(v.X), (int)Math.Round(v.Y), 0);
        }

        async Task Pick(string tool, Color? color = null)
        {
            if (F.ToolBox.CenterOf(tool) != Point.Empty) { await MoveTo(OnTool(tool)); await Tap(); }
            else await PickFromMenu(tool);
            F.SelectTool(tool);
            if (color != null) F.SetColor(color.Value, 1);
            await Wait(160);
        }

        /// <summary>Nástroj, který není v panelu vlevo: ukazatel otevře nabídku Nástroje a ukáže, kde je.</summary>
        async Task PickFromMenu(string tool)
        {
            var top = F.ToolsMenu;
            var strip = top?.Owner;
            if (strip == null) { await Wait(300); return; }
            await MoveTo(strip.PointToScreen(new Point(top.Bounds.X + top.Bounds.Width / 2, top.Bounds.Y + top.Bounds.Height / 2)));
            await Tap();
            var item = top.DropDownItems.OfType<ToolStripMenuItem>().FirstOrDefault(i => (i.Tag as Cmd)?.Id == "t." + tool);
            if (item == null) { MenuPicks.Add(tool + ":chybi"); return; }
            try
            {
                top.ShowDropDown();
                await Wait(350);
                var dd = top.DropDown; var r = item.Bounds;
                if (dd.Visible && r.Top >= 0 && r.Bottom <= dd.Height)       // na nízké obrazovce nabídka roluje: pak stačí klik na Nástroje
                {
                    await MoveTo(dd.PointToScreen(new Point(r.X + Math.Min(r.Width / 2, Ui.S(110)), r.Y + r.Height / 2)), 500);
                    item.Select();
                    await Wait(500);
                    MenuPicks.Add(tool + (item.Selected && dd.Visible ? ":vybrana" : ":nevybrana"));
                    await Shot("pruvodce-nabidka-" + tool);
                    await Tap();
                }
                else MenuPicks.Add(tool + ":jen-nabidka");
            }
            finally { top.HideDropDown(); }
        }

        async Task Drag(PointF a, PointF b, double ms = 700)
        {
            await MoveTo(OnCanvas(a));
            var t = F.CurrentTool;
            t.Down(Ev(a), a);
            await Animate(ms, u =>
            {
                if (u <= 0) return;
                var p = new PointF(a.X + (b.X - a.X) * (float)u, a.Y + (b.Y - a.Y) * (float)u);
                t.Move(Ev(p), p);
                if (cur != null) cur.Hot = OnCanvas(p);
                F.Canvas.Update();
            });
            t.Up(Ev(b), b);
        }

        async Task ClickAt(PointF p)
        {
            await MoveTo(OnCanvas(p));
            await Tap();
            var t = F.CurrentTool;
            t.Down(Ev(p), p); t.Up(Ev(p), p);
            await Wait(160);
        }

        async Task Type(string s)
        {
            foreach (char c in s) { F.CurrentTool.Char(c); F.Canvas.Update(); await Wait(45); }
        }

        /// <summary>Prostřední táhlo živé šipky o kus stranou: šipka se prohne.</summary>
        async Task Bend(float dx, float dy)
        {
            if (!((F.CurrentTool as ObjTool)?.Live is Model.LineObj l)) return;
            var h = l.Handles().First(x => x.Id == 2).P;
            await Drag(h, new PointF(h.X + dx, h.Y + dy), 650);
        }

        async Task Commit() { F.CurrentTool.Commit(); F.Canvas.Invalidate(); await Wait(150); }

        /// <summary>Hotovo naoko: v průvodci se nic neukládá a schránka zůstane tvoje.</summary>
        async Task Done()
        {
            F.CurrentTool.Commit();
            await MoveTo(OnButton("done"));
            await Tap();
            var done = Button("done") as ToolStripButton;
            if (done != null) done.Checked = true;              // stisknuté jen na chvíli (Select by ho nechal zvýrazněné až do konce)
            try
            {
                F.Canvas.Toast("✓ Zkopírováno a uloženo");
                Results.Add(Raster.Copy(F.Doc.Bmp, F.Doc.Bounds));
                await Wait(1400);
            }
            finally { if (done != null) done.Checked = false; }
        }

        /// <summary>Vymyšlená obrazovka, táhnutí výřezu a obrázek v Paint-Boyi.</summary>
        async Task Capture(DemoScreen s)
        {
            F.Canvas.Scene = s.Bmp;
            await Wait(1600);
            await ShowKey(K("globalcapture"));
            var a = new PointF(s.Crop.X, s.Crop.Y);
            await MoveTo(OnScene(a), 600);
            await Animate(1000, t =>
            {
                float u = (float)t;
                F.Canvas.SceneSelection = new RectangleF(a.X, a.Y, s.Crop.Width * u, s.Crop.Height * u);
                if (cur != null) cur.Hot = OnScene(new PointF(a.X + s.Crop.Width * u, a.Y + s.Crop.Height * u));
                F.Canvas.Invalidate(); F.Canvas.Update();
            });
            await Wait(350);
            F.Canvas.Scene = null;
            F.SetDoc(new Doc(TutorialScenes.Crop(s)));
            await Wait(500);
        }

        async Task Show(Bitmap scene, double ms)
        {
            F.Canvas.Scene = scene;
            await Wait(ms);
        }

        // ---- scénář ----
        public async Task Run()
        {
            Running = true;
            Setup();
            clock.Start();
            var screens = new[] { TutorialScenes.Form(), TutorialScenes.Print(), TutorialScenes.Web(), TutorialScenes.Table(), TutorialScenes.Mailbox() };
            try
            {
                await Chapter("Úvod", () => Intro(screens));
                await Chapter("1/5 · Chyba ve formuláři → Dr. Novák", () => Case1(screens[0]));
                await Chapter("2/5 · Návod pro kolegyni: kam kliknout", () => Case2(screens[1]));
                await Chapter("3/5 · Úprava stránky: přesunout, smazat", () => Case3(screens[2]));
                await Chapter("4/5 · Tabulka: chyba a citlivý údaj", () => Case4(screens[3]));
                await Chapter("5/5 · Návod do příručky: kde to zapnout", () => Case5(screens[4]));
                await Chapter("Konec", Outro);
                Finished = true;
            }
            catch (OperationCanceledException) { Finished = true; }
            catch (Exception ex) { bar.Line = "Průvodce narazil na chybu: " + ex.Message; Finished = true; }
            finally
            {
                Running = false; clock.Stop();
                foreach (var s in screens) s.Bmp.Dispose();
                Teardown();
            }
        }

        async Task Chapter(string title, Func<Task> body)
        {
            Chapters.Add(title); ChapterMs.Add(ScheduledMs);
            bar.Chapter = title;
            try { await body(); }
            catch (SkipChapter) { skip = false; readUntil = 0; }
            if (F.CurrentTool is ObjTool ot) ot.Commit();
            F.LastObjectMenu?.Close();
            F.Canvas.Scene = null;
        }

        async Task Intro(DemoScreen[] screens)
        {
            using (var grid = TutorialScenes.Grid($"Za {Minutes}: {Cases} typických případů", screens.Select(s => s.Bmp).ToList(), screens.Select(s => s.Title).ToList()))
            {
                F.Canvas.Scene = grid;
                await Say($"Paint-Boy za {Minutes}: výřez → šipky a text → Hotovo → do mailu nebo chatu.", "capture", "arrow", "text", "done");
                await Shot("pruvodce-uvod");
                await Wait(3400);
                await Say("Průvodce hraje sám, nic neukládá a schránky se nedotkne. Mezerník = pauza, šipka → = další případ, Esc = konec.", "app");
                await Wait(2600);
                F.Canvas.Scene = null;
            }
        }

        async Task Case1(DemoScreen s)
        {
            await Say($"Ve formuláři je chyba. {K("globalcapture")} odkudkoli a táhni oblast.", "capture");
            await Capture(s);
            await Say($"Červený rámeček kolem chyby ({K("t.rect")}).", "rect");
            await Pick("rect", Red);
            await Drag(new PointF(22, 122), new PointF(238, 172));
            await Commit();
            await Say($"Šipka ({K("t.arrow")}) k rámečku. Prostředním táhlem ji prohneš.", "arrow");
            await Pick("arrow", Red);
            await Drag(new PointF(372, 252), new PointF(246, 168));
            await Bend(18, 34);
            await Commit();
            await Say($"Text ({K("t.text")}): co je špatně.", "text");
            await Pick("text", Red);
            await ClickAt(new PointF(380, 238));
            await Type("Datum 31. 2. neexistuje");
            await Commit();
            await Say($"Číslo v kruhu ({K("t.number")}) čísluje samo: 1, 2.", "number");
            await Pick("number", Red);
            await ClickAt(new PointF(412, 71));
            await ClickAt(new PointF(262, 112));
            await Commit();
            await Shot("pruvodce-pripad1");
            await Say($"Hotovo ({K("done")}): obrázek zkopíruje a nový uloží.", "done");
            await Done();
            using (var mail = TutorialScenes.Mail(Results.Last(), "Dr. Novák <novak@example.com>", "Chyby ve formuláři žádosti",
                "Dobrý den, pane doktore, ve formuláři žádosti: 1) jméno musí být povinné, 2) datum 31. 2. projde – prosím doplnit kontrolu data. Díky!"))
            {
                F.Canvas.Scene = mail;
                await Say("A tohle pošlu Dr. Novákovi do mailu: Ctrl+V. Ať v appce opraví povinné jméno a kontrolu data.", "paste");
                await ShowKey("Ctrl+V");
                await Shot("pruvodce-mail");
                await Wait(5000);
                F.Canvas.Scene = null;
            }
        }

        async Task Case2(DemoScreen s)
        {
            await Say("Kolegyně neví, jak tisknout oboustranně. Výřez dialogu…", "capture");
            await Capture(s);
            await Say($"Čísla kroků ({K("t.number")}): klik, klik, klik.", "number");
            await Pick("number", Red);
            await ClickAt(new PointF(466, 89));
            await ClickAt(new PointF(308, 220));
            await ClickAt(new PointF(222, 344));
            await Commit();
            await Say($"Zvýrazňovač ({K("t.highlighter")}): tohle zaškrtnout.", "highlighter");
            await Pick("highlighter");
            var dx = s.At["duplexText"];
            await Drag(new PointF(dx.Left - 30, dx.Top + dx.Height / 2), new PointF(dx.Right, dx.Top + dx.Height / 2), 600);
            await Say("Text: sem kliknout.", "text");
            await Pick("text", Red);
            await ClickAt(new PointF(70, 356));
            await Type("sem kliknout");
            await Commit();
            await Say($"Hotovo ({K("done")}).", "done");
            await Done();
            using (var chat = TutorialScenes.Chat(Results.Last(), "Jano, takhle se tiskne oboustranně:", "Díky, funguje!"))
            {
                F.Canvas.Scene = chat;
                await Say("Do chatu: Ctrl+V a jedna věta. Obrázek řekne víc než odstavec.", "paste");
                await ShowKey("Ctrl+V");
                await Wait(5000);
                F.Canvas.Scene = null;
            }
        }

        async Task Case3(DemoScreen s)
        {
            await Say("Na webu oddělení chci přesunout kontakty a smazat reklamní pruh.", "capture");
            await Capture(s);
            await Say("Rámeček kolem kontaktů a šipka: přesunout sem.", "rect", "arrow");
            await Pick("rect", Red);
            await Drag(new PointF(16, 330), new PointF(332, 476));
            await Commit();
            await Pick("arrow", Red);
            await Drag(new PointF(340, 380), new PointF(600, 300));
            await Bend(-20, -60);
            var mid = ((F.CurrentTool as ObjTool)?.Live as Model.LineObj)?.Handles().First(h => h.Id == 2).P ?? new PointF(470, 300);
            await Commit();
            await Pick("text", Red);
            await ClickAt(new PointF(628, 250));
            await Type("přesunout sem");
            await Commit();
            await Say($"Křížek ({K("t.wrong")}): tohle smazat.", "cancel");
            await Pick("wrong", Red);
            await Drag(new PointF(806, 22), new PointF(846, 62), 300);
            await Commit();
            await Say("Pravé tlačítko na objektu: kopie, do popředí, smazat.", "duplicate", "front", "cancel");
            var hit = F.ObjectActions(mid).Count > 0 ? mid : new PointF(600, 300);
            await MoveTo(OnCanvas(hit));
            await Tap(true);
            F.Canvas.Enabled = true;
            F.Canvas.ObjectMenu?.Invoke(hit, Point.Round(F.Canvas.ToView(hit)));
            await Shot("pruvodce-nabidka");
            await Wait(2000);
            F.LastObjectMenu?.Close();
            F.Canvas.Enabled = false;
            await Say($"Hotovo ({K("done")}).", "done");
            await Done();
            using (var t = TutorialScenes.Ticket(Results.Last(), "Požadavek #142 · Úvodní stránka oddělení",
                new[] { "Kontakty přesunout do pravého sloupce", "Reklamní pruh nahoře smazat" }))
            {
                F.Canvas.Scene = t;
                await Say("Do požadavku pro správce webu: co přesunout a co smazat.", "paste");
                await ShowKey("Ctrl+V");
                await Wait(5000);
                F.Canvas.Scene = null;
            }
        }

        async Task Case4(DemoScreen s)
        {
            await Say("V tabulce nesedí součet a je v ní rodné číslo.", "capture");
            await Capture(s);
            await Say($"Zvýrazňovač ({K("t.highlighter")}) na chybný součet.", "highlighter");
            await Pick("highlighter");
            await Drag(new PointF(636, 236), new PointF(800, 236), 500);
            await Say("Šipka a text: zde opravit, správně je 1 640.", "arrow", "text");
            await Pick("arrow", Red);
            await Drag(new PointF(628, 352), new PointF(712, 252));
            await Commit();
            await Pick("text", Red);
            await ClickAt(new PointF(424, 346));
            await Type("zde opravit: 1 640");
            await Commit();
            await Say($"Citlivý údaj zakryj ({K("t.redact")}). Černé pole je bezpečné, pixelace jde uhodnout.", "redact");
            Settings.Set("redact.mode", 0);
            await Pick("redact");
            var rc = s.At["rc"];
            await Drag(new PointF(rc.Left, rc.Top), new PointF(rc.Right, rc.Bottom), 500);
            await Commit();
            await Shot("pruvodce-pripad4");
            await Say($"Hotovo ({K("done")}).", "done");
            await Done();
            using (var mail = TutorialScenes.Mail(Results.Last(), "Ekonomické oddělení <ekonom@example.com>", "Rozpočet 2027 – oprava součtu",
                "Dobrý den, v rozpočtu nesedí součet za oba kvartály – správně je 1 640. Rodné číslo jsem zakryl. Díky."))
            {
                F.Canvas.Scene = mail;
                await Say("Ekonomce do mailu: Ctrl+V. Rodné číslo neodchází – je zakryté.", "paste");
                await ShowKey("Ctrl+V");
                await Wait(5000);
                F.Canvas.Scene = null;
            }
        }

        async Task Case5(DemoScreen s)
        {
            await Say("Do příručky oddělení: kde se zapíná automatická odpověď. Obrazovka je plná voleb.", "capture");
            await Capture(s);
            await Say("Zvýraznění oblasti (nabídka Nástroje nebo galerie): okolí ztmavne, důležité zůstane.", "spotlight");
            Settings.Set("spot.ellipse", false); Settings.Set("spot.dim", 55);
            await Pick("spotlight");
            var b = s.At["block"];
            await Drag(new PointF(b.Left - 6, b.Top - 6), new PointF(b.Right + 6, b.Bottom + 6), 650);
            await Commit();
            await Say($"Čísla kroků ({K("t.number")}) svítí i na ztmaveném: 1 nabídka, 2 přepínač.", "number");
            await Pick("number", Red);
            var m = s.At["menu"]; var tt = s.At["toggleText"];
            await ClickAt(new PointF(m.Right - 18, m.Top + m.Height / 2));
            await ClickAt(new PointF(tt.Right + 22, tt.Top + tt.Height / 2));
            await Commit();
            await Shot("pruvodce-pripad5");
            await Say($"Hotovo ({K("done")}).", "done");
            await Done();
            using (var page = TutorialScenes.Manual(Results.Last(), "Jak zapnout automatickou odpověď",
                new[] { "Nastavení → Automatická odpověď", "Zapni přepínač a vyplň Od–Do" }))
            {
                F.Canvas.Scene = page;
                await Say("Do příručky nebo prezentace: Ctrl+V. Čtenář hned vidí, kam se dívat.", "paste");
                await ShowKey("Ctrl+V");
                await Shot("pruvodce-prirucka");
                await Wait(4500);
                F.Canvas.Scene = null;
            }
        }

        async Task Outro()
        {
            var labels = new[] { "Formulář → Dr. Novák", "Návod pro kolegyni", "Úprava stránky", "Tabulka a zakrytí", "Návod se zvýrazněním" };
            int n = Results.Count;
            string count = n == 1 ? "1 obrázek" : n >= 2 && n <= 4 ? n + " obrázky" : n + " obrázků";
            using (var grid = TutorialScenes.Grid($"Hotovo: {count}, každý za pár vteřin", Results.Take(Cases).ToList(), labels.Take(Results.Count).ToList()))
            {
                F.Canvas.Scene = grid;
                await Say($"Průvodce kdykoli znovu: Nápověda → Průvodce. Všechny klávesy: {K("keys")}, vlastní klávesy: {K("shortcuts")}.", "help", "keyboard");
                await Shot("pruvodce-konec");
                await Wait(5000);
            }
            F.Canvas.Scene = null;
        }

        // ---- příprava a úklid ----
        /// <summary>Dokud průvodce hraje, klikání a kolečko v okně nic nedělají (jinak by šlo uprostřed scény otevřít nabídku nebo jiný obrázek).</summary>
        sealed class MouseBlock : IMessageFilter
        {
            public bool PreFilterMessage(ref Message m) => m.Msg >= 0x0200 && m.Msg <= 0x020E;     // WM_MOUSEFIRST … WM_MOUSELAST, jen klientská oblast
        }
        readonly MouseBlock block = new MouseBlock();

        void Setup()
        {
            bar = new CaptionBar();
            F.Controls.Add(bar);
            bar.SendToBack();                              // dokuje se jako první = úplně dole
            F.Canvas.Enabled = false; F.ToolBox.Enabled = false;   // myš průvodci nevleze do kreslení
            Application.AddMessageFilter(block);                   // ani do lišt a nabídek (rámeček okna a křížek fungují dál)
            BlockingInput = true;
            Settings.Set("text.size", 16); Settings.Set("text.bold", true); Settings.Set("text.back", 0); Settings.Set("number.pt", 14);
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                cur = new CursorOverlay();
                cur.Show(F);
                cur.Hot = F.Canvas.PointToScreen(new Point(F.Canvas.Width / 2, F.Canvas.Height / 2));
            }
        }

        void Teardown()
        {
            cur?.Close(); cur?.Dispose(); cur = null;
            Application.RemoveMessageFilter(block);
            BlockingInput = false;
            F.Canvas.Enabled = true; F.ToolBox.Enabled = true;
            if (F.IsTutorialWindow && !stop)
            {
                bar.Chapter = "Konec průvodce";
                bar.Icons = new[] { "app" };
                bar.Hint = "Esc nebo křížek zavře okno";
                Tick();
                return;
            }
            if (F.IsTutorialWindow) { F.Close(); return; }
            F.Controls.Remove(bar); bar.Dispose(); bar = null;
        }
    }
}
