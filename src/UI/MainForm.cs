// Hlavní okno: nabídky, lišta příkazů, lišta voleb nástroje, nástroje vlevo (1 sloupec), plátno, galerie a historie vpravo, paleta, stav.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed partial class MainForm : Form, IHost
    {
        Doc doc;
        readonly Canvas canvas = new Canvas { Dock = DockStyle.Fill };
        Tool tool, prevTool;
        readonly List<Tool> tools = new List<Tool>();
        Color c1, c2;
        // lišty a panely se při změně měřítka monitoru staví znovu (MainForm.Scale.cs), proto nejsou readonly
        MenuStrip menu;
        ToolStrip bar;
        ToolBox toolBox;
        Gallery gallery;
        Panel side;
        OptionsBar opts;
        Palette palette;
        public Palette PaletteBar => palette;
        HistoryPanel hist;
        StatusStrip status;
        ToolStripStatusLabel stHint, stPos, stSel, stZoom, stSave;
        readonly Options opt;
        bool spaceDown, clipHasImage;
        public static readonly FlatRenderer Renderer = new FlatRenderer();

        public Bitmap CurrentBitmap => doc?.Bmp;
        public Canvas Canvas => canvas;
        public Doc Doc => doc;
        public Color C1 => c1;
        public Color C2 => c2;
        public Tool CurrentTool => tool;
        public IReadOnlyList<Tool> Tools => tools;
        public ToolStrip Bar => bar;
        public Control History => hist;

        public MainForm(Options o)
        {
            opt = o;
            stayHidden = o.Hidden;       // start s Windows: bez okna, dokud nepřijde Ctrl+PrtSc nebo další spuštění
            Text = "Paint-Boy";
            var place = SavedPlace();
            Ui.Use(Ui.ScaleAt(place) is float at && at > 0 ? at : Ui.Scale);        // okno se otevře tam, kde bylo; ten monitor může mít jiné měřítko než hlavní
            KeyPreview = true;
            AllowDrop = true;
            BackColor = Theme.Chrome;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }      // okno zůstane s obecnou ikonou
            Program.Mark("ikona okna");
            c1 = Settings.Col("color.1"); c2 = Settings.Col("color.2");
            showHist = Settings.Bool("ui.history"); showGallery = Settings.Bool("ui.gallery");
            SuspendLayout();
            BuildTools();
            Program.Mark("nástroje");
            BuildCommands();
            Program.Mark("příkazy");
            Controls.Add(canvas);
            BuildUi();
            ResumeLayout(false);
            Program.Mark("rozvržení");
            canvas.SpaceHeld = () => spaceDown;
            canvas.PointerMoved += p => stPos.Text = p.HasValue && doc != null && p.Value.X >= 0 && p.Value.Y >= 0 && p.Value.X < doc.Width && p.Value.Y < doc.Height
                ? $"{(int)Math.Floor(p.Value.X)}, {(int)Math.Floor(p.Value.Y)} px" : "";
            canvas.ObjectMenu = ObjectMenu;
            canvas.ViewChanged += () => { stZoom.Text = $"{Math.Round(canvas.Zoom * 100)} %"; opts.SyncZoom(canvas.Zoom); };
            canvas.CanvasResizeRequested += sz => ResizeCanvas(sz.Width, sz.Height, ContentAlignment.TopLeft, "Velikost plátna");
            Trouble.Show = text => { if (IsHandleCreated && !IsDisposed) try { BeginInvoke(new Action(() => Status(text))); } catch (InvalidOperationException) { } };   // okno se zrovna zavírá
            Recovery.Init(Path.Combine(Path.GetDirectoryName(Settings.FilePath) ?? Path.GetTempPath(), "obnova"));
            RestoreWindow(place);
            StartDoc();
            Program.Mark("obrázek");
            string first = transient;               // co se otevřelo (i „ze souboru jen první strana“); výběr nástroje by to přepsal
            SelectTool(tools.FirstOrDefault(t => t.Id == Settings.Str("tool")) ?? tools.First(t => t.Id == "arrow"));
            if (first != null) Status(first);
            Application.Idle += OnIdle;
        }

        /// <summary>Všechno kolem plátna v měřítku Ui.Scale: při startu a znovu, když okno přejde na monitor s jiným měřítkem.</summary>
        void BuildUi()
        {
            Font = Ui.Font;
            menu = new MenuStrip(); bar = new ToolStrip(); status = new StatusStrip();
            toolBox = new ToolBox(this, panelGroups);
            BuildMenu();
            Program.Mark("nabídky");
            BuildBar();
            Program.Mark("lišta");
            opts = new OptionsBar(this);
            Program.Mark("lišta voleb");
            palette = new Palette(this);
            Program.Mark("paleta");
            hist = new HistoryPanel(this) { Dock = DockStyle.Fill, Visible = showHist };
            gallery = new Gallery(this) { Visible = showGallery };
            side = new Panel { Dock = DockStyle.Right, Width = hist.Width, BackColor = Theme.Chrome };
            side.Controls.Add(hist);
            side.Controls.Add(gallery);
            SyncSide();
            BuildStatus();
            Program.Mark("galerie, historie a stav");
            foreach (var c in new Control[] { side, toolBox, palette, status, opts.Strip, bar, menu }) Controls.Add(c);      // pořadí = rozmístění od krajů, plátno je první a vyplní zbytek
            MainMenuStrip = menu;
            if (Ui.FontScale != 1) foreach (var ts in Controls.OfType<ToolStrip>()) ts.Font = Ui.Font;      // jinak si berou písmo nabídek ve velikosti pro hlavní monitor
        }

        void BuildTools()
        {
            Tool T(Tool t) { tools.Add(t); return t; }
            // nabídka Nástroje: všechno po skupinách
            var groups = new List<Tool[]>
            {
                new[] { T(new SelectTool(this)), T(new SelectTool(this, true)), T(new CropTool(this)), T(new PickerTool(this)) },
                new[] { T(new BrushTool(this, "pencil", "Tužka", Keys.P)), T(new BrushTool(this, "pen", "Pero", Keys.E)), T(new BrushTool(this, "marker", "Fixa", Keys.M)),
                        T(new HighlighterTool(this)), T(new BrushTool(this, "eraser", "Guma", Keys.G)), T(new FillTool(this)) },
                new[] { T(new TextTool(this)), T(new TitleTool(this)), T(new BubbleTool(this)), T(new CalloutTool(this)), T(new NumberTool(this)) },
                new[] { T(new LineTool(this, true)), T(new LineTool(this, true, 1)), T(new LineTool(this, true, 2)),
                        T(new LineTool(this, false)), T(new LineTool(this, false, 1)), T(new LineTool(this, false, 2)) },
                new[] { T(new BoxTool(this, false)), T(new BoxTool(this, true)), T(new PolygonTool(this)), T(new ShapeTool(this)),
                        T(new SpotlightTool(this)) },      // u rámečků jako v galerii (dřív poslední položka nabídky: na nízké obrazovce pod okrajem)
                new[] { T(new MarkTool(this, "ok", "Fajfka – v pořádku", Keys.V, 0, "fajfka „tohle je v pořádku“")),
                        T(new MarkTool(this, "wrong", "Křížek – špatně", Keys.X, 1, "křížek „tohle je špatně“")),
                        T(new MarkTool(this, "warn", "Vykřičník – upozornění", Keys.U, 6, "vykřičník „na tohle upozorňuji“")),
                        T(new MarkTool(this, "question", "Otazník – co je to?", Keys.Q, 7, "otazník „co je tohle?“")),
                        T(new StampTool(this)), T(new RedactTool(this)) },
            };
            toolGroups = groups;
            // panel vlevo: jen to, co se používá každý den, v jednom sloupci (Ondřej 2026-12-10: ubírat, zbytek v nabídce a galerii)
            Tool[] P(params string[] ids) => ids.Select(id => tools.First(t => t.Id == id)).ToArray();
            // nahoře nejpoužívanější u snímků (Ondřej 2026-12-10): šipka, číslo v kruhu, zvýrazňovač, rámeček, text – jako Oblíbené ve Snagitu
            panelGroups = new List<Tool[]>
            {
                P("select", "crop"), P(EverydayTools), P("pencil", "eraser", "fill", "picker"),
                P("title", "bubble", "line", "ellipse"), P("stamp", "redact"),
            };
        }

        List<Tool[]> panelGroups;
        public static readonly string[] EverydayTools = { "arrow", "number", "highlighter", "rect", "text" };
        List<Tool[]> toolGroups;
        public IReadOnlyList<Tool[]> ToolGroups => toolGroups;
        public ToolBox ToolBox => toolBox;
        public Gallery Gallery => gallery;

        /// <summary>Volba z galerie: nástroj vybere, a je-li už zvolený, převezme novou volbu i živý objekt.</summary>
        public void UseTool(string id)
        {
            var t = tools.FirstOrDefault(x => x.Id == id);
            if (t == null) return;
            if (t == tool) { opts.Show(t); t.OptionsChanged(); stHint.Text = t.Hint; toolBox.Invalidate(); gallery.Invalidate(); }
            else SelectTool(t);
            canvas.Focus();
        }

        // Viditelnost panelů vpravo si pamatujeme sami: Control.Visible vrací false, když je skrytý rodič (oba panely vypnuté),
        // a pak by se je už nepovedlo zapnout (Ondřej 2026-12-10: „zmizely ty dva panely a už se neobjevily“).
        bool showHist, showGallery;
        void SyncSide() { hist.Visible = showHist; gallery.Visible = showGallery; side.Visible = showHist || showGallery; }
        public void ToggleSide(bool history) { if (history) showHist = !showHist; else showGallery = !showGallery; SyncSide(); }
        public bool SideShown(bool history) => history ? showHist : showGallery;

        public void SelectTool(Tool t)
        {
            if (t == null) return;
            if (tool != null && tool != t) { tool.Deactivate(); if (tool.Id != "picker") prevTool = tool; }
            tool = t;
            canvas.Tool = t;
            canvas.Cursor = t.Cursor;
            LoadToolColor(t);
            t.Activate();
            toolBox.Invalidate();
            gallery?.Invalidate();
            opts.Show(t);
            stHint.Text = t.Hint;
            if (t.Id != "picker") Settings.Set("tool", t.Id);
            canvas.Invalidate();
            RefreshCommands();
        }

        public void SelectTool(string id) => SelectTool(tools.FirstOrDefault(t => t.Id == id));
        /// <summary>Symbol z lišty: do rozepsaného textu, jinak nový text uprostřed pohledu.</summary>
        public void InsertSymbol(string s)
        {
            if (tool is TextTool tt && tt.Editing) { tt.InsertText(s); canvas.Focus(); return; }
            SelectTool("text");
            var v = canvas.VisibleImage;
            var p = new PointF(v.X + v.Width / 2, v.Y + v.Height / 2);
            var t = (TextTool)tool;
            t.Down(new MouseEventArgs(MouseButtons.Left, 1, (int)canvas.ToView(p).X, (int)canvas.ToView(p).Y, 0), p);
            t.Up(new MouseEventArgs(MouseButtons.Left, 1, (int)canvas.ToView(p).X, (int)canvas.ToView(p).Y, 0), p);
            t.InsertText(s);
            canvas.Focus();
        }

        public void RestorePreviousTool() => SelectTool(prevTool ?? tools.First(t => t.Id == "arrow"));

        void BuildStatus()
        {
            status.Renderer = Renderer;
            status.SizingGrip = true;
            stHint = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Ink2 };
            stPos = new ToolStripStatusLabel { AutoSize = false, Width = Ui.S(90), TextAlign = ContentAlignment.MiddleLeft };
            stSel = new ToolStripStatusLabel { AutoSize = false, Width = Ui.S(110), TextAlign = ContentAlignment.MiddleLeft };
            stZoom = new ToolStripStatusLabel { AutoSize = false, Width = Ui.S(56), TextAlign = ContentAlignment.MiddleRight };
            stSave = new ToolStripStatusLabel { ForeColor = Color.FromArgb(30, 120, 60), ToolTipText = "Uloženo ve složce výstupů · klik ji otevře", IsLink = false, Margin = new Padding(0, 3, Ui.S(18), 2) };
            stSave.Click += (s, e) => { if (doc?.Path != null) Output.Reveal(doc.Path); };
            status.Items.AddRange(new ToolStripItem[] { stHint, stSave, stPos, stSel, stZoom });   // rozměr a jméno jsou vlevo dole u palety
        }

        // ---- IHost ----
        public void SetColor(Color c, int which)
        {
            if (which == 1 && tool is HighlighterTool) { Settings.Set("highlighter.color", c); opts.Show(tool); palette.Invalidate(); return; }
            if (which == 1) { c1 = c; RememberToolColor(c); } else c2 = c;
            Settings.Set("color.1", c1); Settings.Set("color.2", c2);
            if (tool is ObjTool ot) ot.Recolor(c1, c2);
            palette.Invalidate();
        }

        public void SwapColors() { var t = c1; c1 = c2; c2 = t; SetColor(c1, 1); SetColor(c2, 2); }

        string transient; DateTime transientAt;
        public void Status(string msg) { transient = msg; transientAt = DateTime.Now; stHint.Text = msg; }
        public string StatusText => stHint.Text;

        public void RefreshOptions() => opts.Show(tool);

        public bool Reopen(PointF p)
        {
            var s = doc.History.FindReopenable(p);
            return s != null && ReopenStep(s);
        }

        bool ReopenStep(Step s)
        {
            if (!(s.Obj is Model.Obj o)) return false;
            if (doc.History.Reopen(s) == null) return false;
            var t = ToolFor(o);
            if (t == null) return false;
            SelectTool(t);
            t.Adopt(o);
            Status($"Upravuješ: {o.Kind.ToLowerInvariant()} · táhla a volby nahoře · Esc položí");
            return true;
        }

        ObjTool ToolFor(Model.Obj o)
        {
            string id = o switch
            {
                Model.CalloutObj _ => "callout", Model.BubbleObj _ => "bubble", Model.TitleObj _ => "title", Model.TextObj _ => "text",
                Model.LineObj l => l.Arrow ? (l.Form <= 1 ? "arrow" : l.Curved ? "arrowcurve" : "arrowwave") : (l.Form <= 1 ? "line" : l.Curved ? "curve" : "wave"),   // oblouk umí i rovná (táhlo)
                Model.BoxObj b => b.Ellipse ? "ellipse" : "rect",
                Model.ShapeObj _ => "shape", Model.SpotlightObj _ => "spotlight",
                Model.PolyObj _ => "polygon", Model.NumberObj _ => "number",
                Model.StampObj st => tools.OfType<MarkTool>().FirstOrDefault(m => m.Stroke == st.Type || Model.StampObj.Badge(m.Stroke, true) == st.Type)?.Id ?? "stamp",
                Model.RedactObj _ => "redact",
                _ => null
            };
            return tools.FirstOrDefault(t => t.Id == id) as ObjTool;
        }

        public void ShowSelectionMenu(Point viewPoint)
        {
            var m = Ui.Menu(16);
            foreach (var id in new[] { "cut", "copy", "paste", "-", "cropsel", "-", "rotr", "rotl", "fliph", "flipv", "-", "delete" })
                m.Items.Add(id == "-" ? (ToolStripItem)new ToolStripSeparator() : MenuItem(id));
            // položky se při vzniku zapisují k příkazům (kvůli zapínání a vypínání): po zavření je zase odepsat, jinak by s každou
            // nabídkou přibylo devět mrtvých položek a RefreshCommands by je při běhu na pozadí procházel donekonečna
            m.Closed += (s, e) => BeginInvoke(new Action(() =>
            {
                foreach (ToolStripItem it in m.Items) (it.Tag as Cmd)?.Items.Remove(it);
                m.Dispose();
            }));
            LastObjectMenu = m;
            m.Show(canvas, viewPoint);
        }

        // ---- dokument ----
        void StartDoc()
        {
            if (opt.File != null && File.Exists(opt.File)) { if (Open(opt.File, false)) { OpenOthers(opt.More); return; } }
            if (opt.Clip) { var b = ImageIO.FromClipboard(out _); if (b != null) { SetDoc(new Doc(b)); Status("Obrázek ze schránky"); return; } }
            if (opt.Shot != null && TakeHanded(opt.Shot)) return;
            NewBlank(Settings.Int("new.width"), Settings.Int("new.height"), Color.White);
            doc.Scratch = true;
        }

        public void NewBlank(int w, int h, Color bg) => SetDoc(new Doc(Raster.New(w, h, bg)));

        public void SetDoc(Doc d)
        {
            foreach (var t in tools) if (t is SelectTool st) st.Reset(); else if (t is ObjTool ot) ot.Cancel();
            var old = doc;
            doc = d;
            doc.History.Changed += OnHistoryChanged;
            doc.Resized += UpdateTitle;
            canvas.SetDoc(doc);
            old?.Dispose();
            hist.Bind(doc);
            Recovery.Discard();
            autosaved = doc.Version;
            outSaved = doc.Version;
            if (stSave != null) stSave.Text = "";
            Settings.Set("number.next", 1);         // čísla kroků začínají u každého obrázku od 1
            UpdateTitle();
            RefreshCommands();
        }

        void OnHistoryChanged() { hist.Refresh_(); UpdateTitle(); RefreshCommands(); }

        void UpdateTitle()
        {
            if (doc == null) return;
            Text = (doc.Dirty ? "• " : "") + doc.Title + " – Paint-Boy";
            if (stSave != null && doc.Dirty) stSave.Text = "";   // „✓ Uloženo“ jen do další změny
            RefreshInfo();
        }

        void OnIdle(object s, EventArgs e)
        {
            if (doc == null) return;
            PlainLists();
            if (tool is SelectTool st && st.HasSelection) { var r = st.Region; stSel.Text = $"▭ {r.Width} × {r.Height}"; }
            else if (tool is CropTool ct && ct.HasRect) { var r = ct.Rect; stSel.Text = $"✂ {r.Width} × {r.Height}"; }
            else stSel.Text = "";
            if (transient != null && (DateTime.Now - transientAt).TotalSeconds > 6) { transient = null; stHint.Text = tool?.Hint; }
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (!hotkeysAll) RegisterHotkeys(0);              // první okno Paint-Boye se zavřelo: klávesy převezme tohle
            BeginInvoke(new Action(() => { FitMonitor(); clipHasImage = ImageIO.ClipboardHasImage(); RefreshCommands(); }));   // až po vykreslení
        }

        // ---- klávesy ----
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var tk = TutorialKeys(keyData);                                              // průvodce: mezerník, →, Esc; ostatní klávesy spolkne
            if (tk == true) return true;
            if (tk == false) return base.ProcessCmdKey(ref msg, keyData);
            var focused = Control.FromHandle(msg.HWnd);
            bool typing = focused is TextBoxBase || focused is ComboBox || focused is UpDownBase || (focused?.Parent is UpDownBase);
            Keys key = keyData & Keys.KeyCode, mods = keyData & Keys.Modifiers;
            bool editing = tool != null && tool.Editing;
            var bound = KeyMap.Find(cmds.Values.Where(c => !c.Global), keyData);      // klávesy pro celé Windows chodí přes WM_HOTKEY
            // při psaní textu patří písmena textu; Ctrl+Enter text položí, a je-li to klávesa Hotovo, rovnou i hotovo
            if (editing && (mods == Keys.None || mods == Keys.Shift || keyData == (Keys.Control | Keys.Enter) && bound == null))
                return base.ProcessCmdKey(ref msg, keyData);
            if (editing && (mods & (Keys.Control | Keys.Alt)) == (Keys.Control | Keys.Alt)) return base.ProcessCmdKey(ref msg, keyData);   // AltGr píše @ { } €
            if (editing && TextTool.Moves(key)) return base.ProcessCmdKey(ref msg, keyData);                                                // Ctrl+šipky, Ctrl+Backspace…
            if (typing && (mods == Keys.None || mods == Keys.Shift) && key != Keys.Escape && !(key >= Keys.F1 && key <= Keys.F24)) return base.ProcessCmdKey(ref msg, keyData);
            // česká a slovenská klávesnice: „+“ je na klávese 1, takže Ctrl+„+“ přijde jako Ctrl+1
            if (keyData == (Keys.Control | Keys.D1) && bound == null && CzechLayout() && cmds["zoomin"].Bound.Contains(Keys.Control | Keys.Oemplus)) { cmds["zoomin"].Run(); return true; }
            if (bound != null)
            {
                // jiný nástroj jde zvolit i uprostřed mnohoúhelníku (rozdělaný se položí); jen ne během tahu myší
                if (bound.Tool != null) { if (!typing && MouseButtons == MouseButtons.None) SelectTool(bound.Tool); }
                else if (bound.Enabled()) { bound.Run(); RefreshCommands(); }
                return true;
            }
            if (mods == Keys.None && !typing)
            {
                if (key == Keys.Escape) { if (tool != null && tool.Escape()) { RefreshCommands(); return true; } }
                if (key == Keys.Delete) { if (tool != null && tool.Delete()) { RefreshCommands(); return true; } }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        static bool CzechLayout()
        {
            try { var l = InputLanguage.CurrentInputLanguage.Culture.TwoLetterISOLanguageName; return l == "cs" || l == "sk"; } catch { return false; }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space && !(tool != null && tool.Editing) && !(ActiveControl is TextBoxBase)) { spaceDown = true; if (!canvas.Capture) canvas.Cursor = Cursors.Hand; }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) { spaceDown = false; canvas.Cursor = tool?.Cursor ?? Cursors.Default; }
            base.OnKeyUp(e);
        }

        // ---- přetažení souboru ----
        protected override void OnDragEnter(DragEventArgs e)
        {
            if (draggingOut || Dialogs.Open > 0) { e.Effect = DragDropEffects.None; base.OnDragEnter(e); return; }      // obrázek pod otevřeným dialogem se nemění
            if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] f && f.Any(ImageIO.IsImagePath))
                e.Effect = DragDropEffects.Copy;
            base.OnDragEnter(e);
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] f)
            {
                var l = f.Where(ImageIO.IsImagePath).ToList();
                if (l.Count > 0) BeginInvoke(new Action(() => OpenMany(l, true)));
            }
            base.OnDragDrop(e);
        }

        // ---- okno ----
        /// <summary>Kde okno bylo naposledy; když ten monitor není, uprostřed hlavního.</summary>
        static Rectangle SavedPlace()
        {
            var parts = Settings.Str("window.bounds").Split(',').Select(x => int.TryParse(x, out int v) ? v : int.MinValue).ToArray();
            var area = Screen.PrimaryScreen.WorkingArea;
            var r = parts.Length == 4 && parts.All(v => v != int.MinValue) ? new Rectangle(parts[0], parts[1], parts[2], parts[3]) : Rectangle.Empty;
            if (r.Width < 400 || r.Height < 300 || !Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(r)))
                r = new Rectangle(area.X + area.Width / 10, area.Y + area.Height / 10, area.Width * 4 / 5, area.Height * 4 / 5);
            return r;
        }

        void RestoreWindow(Rectangle r)
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = r;
            MinimumSize = Ui.Sz(640, 420);
            if (Settings.Bool("window.max") && opt.SelfTestDir == null) WindowState = FormWindowState.Maximized;
        }

        protected override void OnShown(EventArgs e)
        {
            Program.Mark("zobrazeno");
            base.OnShown(e);
            canvas.Focus();
            if (doc != null) canvas.FitOrActual();
            if (opt.ProbeFile != null)
            {
                EventHandler once = null;
                once = (s, a) =>
                {
                    Application.Idle -= once;
                    Program.Mark("první vykreslení");
                    try { File.WriteAllText(opt.ProbeFile, Program.Clock.ElapsedMilliseconds + "\n" + Program.Marks); } catch { }      // měření startu, chybějící soubor pozná build.py
                    Close();
                };
                Application.Idle += once;
            }
            if (opt.Tutorial) { StartTutorialWindow(); return; }
            if (opt.SelfTestDir != null) BeginInvoke(new Action(() => SelfTest.Run(this, opt.SelfTestDir)));
            if (opt.ProbeFile == null && opt.SelfTestDir == null) BeginInvoke(new Action(OfferRecovery));
            BeginInvoke(new Action(() => StartPaste()));
            RegisterHotkeys();
            ListenForShow();
            ScheduleTidy();
            ScheduleDiscardedCleanup();
            StartAutosave();
        }

        public bool SkipSavePrompt;

        /// <summary>Zkouška a měření startu se na uložení neptají – ledaže si zkouška otázky bere sama (Dialogs.AskHook).</summary>
        bool Unattended => opt.ProbeFile != null || opt.SelfTestDir != null && Dialogs.AskHook == null;

        /// <summary>Otázka před zavřením (křížek, Alt+F4, Soubor → Konec i schování na pozadí): True = smí se pokračovat.
        /// Neuložený obrázek: Ano uloží, Ne zahodí, Zrušit nechá okno, jak je.</summary>
        public bool ConfirmClose()
        {
            tool?.Commit();
            return SkipSavePrompt || Unattended || AskSave();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            bool toBackground = Resident.Owner && !quitting && e.CloseReason == CloseReason.UserClosing && !Unattended && !SkipSavePrompt;
            if (!ConfirmClose()) { e.Cancel = true; return; }
            if (toBackground) { e.Cancel = true; HideToBackground(); return; }      // běh na pozadí: X jen schová (Ctrl+PrtSc dál funguje)
            if (Visible && !opt.Tutorial) RememberWindow();
            if (opt.SelfTestDir == null && opt.ProbeFile == null && !opt.Tutorial) Settings.Save();
            autosaveTimer?.Stop();
            discardTimer?.Stop();
            UnregisterHotkeys();
            Resident.Release();
            Discarded.Wait();
            Recovery.Shutdown();
            Application.Idle -= OnIdle;
            FreeDropDowns();
            base.OnFormClosing(e);
        }

        /// <summary>Rozbalovací panely s vloženými ovládacími prvky (Zkratky, symboly) nepatří žádnému rodiči: uvolnit je při
        /// zavření. V Mono je jinak uvolňuje až finalizér v náhodném pořadí a shodí tím ukončení (NullReference v DoubleBuffer).</summary>
        void FreeDropDowns()
        {
            foreach (var dd in new[] { shortcutsDrop, opts?.SymbolDrop }) try { dd?.Dispose(); } catch { }      // konec programu
            shortcutsDrop = null;
        }

        void RememberWindow()
        {
            Settings.Set("window.max", WindowState == FormWindowState.Maximized);
            var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            Settings.Set("window.bounds", $"{b.X},{b.Y},{b.Width},{b.Height}");
            Settings.Set("ui.history", showHist);
            Settings.Set("ui.gallery", showGallery);
        }
    }
}
