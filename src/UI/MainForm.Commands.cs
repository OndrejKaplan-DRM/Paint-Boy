// Příkazy na jednom místě: text, ikona, klávesa, akce. Z nich vznikají nabídky, lišta i nápověda kláves.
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
    sealed partial class MainForm
    {
        readonly Dictionary<string, Cmd> cmds = new Dictionary<string, Cmd>();
        public IReadOnlyDictionary<string, Cmd> Commands => cmds;
        ToolStripComboBox zoomBox;
        ToolStripMenuItem recentMenu;
        /// <summary>Nabídka Nástroje (průvodce v ní ukazuje nástroje, které nejsou v panelu).</summary>
        public ToolStripMenuItem ToolsMenu { get; private set; }

        Cmd Add(string group, string id, string text, string icon, Keys keys, Action run, Func<bool> enabled = null, Func<bool> check = null, Keys keys2 = Keys.None, Keys keys3 = Keys.None)
        {
            var c = new Cmd { Group = group, Id = id, Text = text, Icon = icon, Run = run, Enabled = enabled ?? (() => true), Checked = check,
                Default = new[] { keys, keys2, keys3 }.Where(k => k != Keys.None).ToArray() };
            c.Bound.AddRange(c.Default);
            cmds[id] = c;
            return c;
        }

        SelectTool Sel => tool as SelectTool;
        bool HasSel => Sel != null && Sel.HasSelection;
        /// <summary>Právě psaný text (i v bublině, popisku a nadpisu); null = nepíše se.</summary>
        TextTool Writing => tool is TextTool t && t.Editing ? t : null;

        void BuildCommands()
        {
            Add("Soubor", "new", "Nový…", "new", Keys.Control | Keys.N, NewCmd);
            Add("Soubor", "newwin", "Nové okno", null, Keys.Control | Keys.Shift | Keys.N, NewWindowCmd);
            Add("Soubor", "open", "Otevřít…", "open", Keys.Control | Keys.O, OpenCmd);
            Add("Soubor", "save", "Uložit", "save", Keys.Control | Keys.S, () => Save());
            Add("Soubor", "saveas", "Uložit jako…", "saveas", Keys.Control | Keys.Shift | Keys.S, () => SaveAs());
            Add("Soubor", "saveover", "Uložit přes původní soubor (starý obsah do Koše)", null, Keys.None, SaveOverCmd, () => doc.Original != null && (doc.Dirty || !SamePath(doc.Path, doc.Original)));
            Add("Soubor", "openin", "Otevřít v jiném programu řady Boy…", null, Keys.None, SuiteCmd);
            Add("Soubor", "undiscard", "Vrátit zahozený obrázek", "history", Keys.None, UndiscardCmd);
            Add("Soubor", "capture", "Výřez obrazovky…", "capture", Keys.Control | Keys.Shift | Keys.A, () => CaptureCmd(true));
            Add("Soubor", "capturefull", "Celá obrazovka", "capturefull", Keys.Control | Keys.Shift | Keys.F, () => CaptureCmd(false));
            Add("Soubor", "print", "Tisk…", "print", Keys.Control | Keys.P, () => PrintCmd(false));
            Add("Soubor", "preview", "Náhled tisku…", null, Keys.None, () => PrintCmd(true));
            Add("Soubor", "props", "Vlastnosti obrázku (DPI)…", "props", Keys.Control | Keys.E, PropsCmd);
            Add("Soubor", "exit", "Konec", null, Keys.None, QuitCmd);   // i na pozadí; X okna při běhu na pozadí jen schová

            Add("Úpravy", "undo", "Zpět", "undo", Keys.Control | Keys.Z, Undo, () => doc.History.CanUndo || LiveObject);
            Add("Úpravy", "redo", "Znovu", "redo", Keys.Control | Keys.Y, Redo, () => doc.History.CanRedo || Writing?.CanRedoText == true, keys2: Keys.Control | Keys.Shift | Keys.Z);
            Add("Úpravy", "restore", "Obnovit zahozené kroky", "history", Keys.None, RestoreBranch, () => doc.History.HasAbandoned);
            Add("Úpravy", "reedit", "Upravit poslední objekt", "text", Keys.F2, ReeditCmd);
            Add("Úpravy", "cut", "Vyjmout", "cut", Keys.Control | Keys.X, CutCmd, () => HasSel || Writing?.HasTextSelection == true);
            Add("Úpravy", "copy", "Kopírovat (bez výběru celý obrázek)", "copy", Keys.Control | Keys.C, () => CopyCmd());
            Add("Úpravy", "copyall", "Kopírovat celý obrázek", "copy", Keys.Control | Keys.Shift | Keys.C, () => { tool?.Commit(); CopyImage(doc.Bmp, "celý obrázek"); });
            Add("Úpravy", "paste", "Vložit", "paste", Keys.Control | Keys.V, PasteCmd);
            Add("Úpravy", "pastenew", "Vložit jako nový obrázek", "paste", Keys.Control | Keys.Shift | Keys.V, PasteNewCmd);
            Add("Úpravy", "selectall", "Vybrat vše", "select", Keys.Control | Keys.A, () => { if (Writing != null) Writing.SelectAllText(); else { SelectTool("select"); Sel.SelectAll(); } });
            Add("Úpravy", "delete", "Smazat výběr nebo objekt", "cancel", Keys.None, () => tool?.Delete());

            Add("Obrázek", "cropsel", "Oříznout (podle výběru, jinak táhni)", "crop", Keys.Control | Keys.Shift | Keys.X, CropSelCmd);
            Add("Obrázek", "trim", "Oříznout jednobarevné okraje", "trim", Keys.Control | Keys.Shift | Keys.T, TrimCmd);
            Add("Obrázek", "resize", "Velikost obrázku…", "resize", Keys.Control | Keys.W, ResizeCmd);
            Add("Obrázek", "canvas", "Velikost plátna…", "canvas", Keys.Control | Keys.Shift | Keys.W, CanvasCmd);
            Add("Obrázek", "border", "Rámeček kolem obrázku…", "rect", Keys.None, BorderCmd);
            Add("Obrázek", "rotr", "Otočit doprava (výběr nebo vše)", "rotr", Keys.Control | Keys.R, () => Rotate(true));
            Add("Obrázek", "rotl", "Otočit doleva (výběr nebo vše)", "rotl", Keys.Control | Keys.Shift | Keys.R, () => Rotate(false));
            Add("Obrázek", "rot180", "Otočit o 180°", "rotate", Keys.None, () => WholeOp("Otočení o 180°", "rotate", b => Raster.Rotate(b, 180, true, c2)));
            Add("Obrázek", "rotangle", "Otočit o úhel…", "rotate", Keys.None, RotateAngleCmd);
            Add("Obrázek", "fliph", "Překlopit vodorovně", "fliph", Keys.None, () => Flip(true));
            Add("Obrázek", "flipv", "Překlopit svisle", "flipv", Keys.None, () => Flip(false));
            Add("Obrázek", "invert", "Invertovat barvy", null, Keys.Control | Keys.Shift | Keys.I, () => PixelOp("Invertování barev", Effects.Invert));
            Add("Obrázek", "gray", "Odstíny šedi", null, Keys.None, () => PixelOp("Odstíny šedi", Effects.Gray));

            Add("Barvy", "swap", "Prohodit barvu 1 a 2", "swap", Keys.None, SwapColors);
            Add("Barvy", "more", "Další barvy (256)…", "colors", Keys.None, () => palette.ShowGrid());
            Add("Úpravy", "symbol", "Vložit symbol…", "symbol", Keys.Control | Keys.Shift | Keys.O, SymbolCmd);
            Add("Úpravy", "bold", "Tučné písmo", "bold", Keys.Control | Keys.B, () => ToggleFont("text.bold", "tučné"), check: () => Settings.Bool("text.bold"));
            Add("Úpravy", "italic", "Kurzíva", "italic", Keys.Control | Keys.I, () => ToggleFont("text.italic", "kurzíva"), check: () => Settings.Bool("text.italic"));
            Add("Barvy", "custom", "Vlastní barva…", null, Keys.None, () => palette.PickCustom(1));
            Add("Barvy", "palreset", "Výchozí paleta", null, Keys.None, PaletteResetCmd);

            Add("Zobrazení", "zoomin", "Přiblížit", "zoomin", Keys.Control | Keys.Oemplus, () => canvas.ZoomStep(1), keys2: Keys.Control | Keys.Add, keys3: Keys.Control | Keys.PageUp);
            Add("Zobrazení", "zoomout", "Oddálit", "zoomout", Keys.Control | Keys.OemMinus, () => canvas.ZoomStep(-1), keys2: Keys.Control | Keys.Subtract, keys3: Keys.Control | Keys.PageDown);
            Add("Zobrazení", "fit", "Na velikost okna", "fit", Keys.Control | Keys.D0, () => canvas.SetZoom(canvas.FitZoom()));
            Add("Zobrazení", "actual", "Skutečná velikost (100 %)", "actual", Keys.Control | Keys.Shift | Keys.D0, () => canvas.SetZoom(1));
            Add("Zobrazení", "history", "Historie kroků", "history", Keys.F8, () => ToggleSide(true), check: () => SideShown(true));
            Add("Zobrazení", "gallery", "Galerie tvarů a značek", "shape", Keys.F9, () => ToggleSide(false), check: () => SideShown(false));

            Add("Nápověda", "findcmd", "Najít příkaz…", "search", Keys.Control | Keys.F, FindCmd);
            Add("Nápověda", "keys", "Klávesové zkratky a nápověda", "help", Keys.F1, () => Dialogs.Help(this));
            Add("Nápověda", "tutorial", $"Průvodce ({Tutorial.Minutes})", "play", Keys.Shift | Keys.F1, TutorialCmd);
            Add("Nápověda", "about", "O aplikaci", null, Keys.None, () => Dialogs.About(this));
            BuildQuickCommands();
            KeyMap.Load(cmds, Settings.Str("keys.map"));
        }

        bool LiveObject => tool is ObjTool ot && ot.Live != null || Sel?.Float != null;

        public ToolStripMenuItem MenuItem(string id)
        {
            var c = cmds[id];
            var m = new ToolStripMenuItem(c.Text) { ShortcutKeyDisplayString = c.KeyText, Tag = c };
            if (Glyphs.Has(c.Icon)) m.Image = Glyphs.Get(c.Icon, Ui.S(18));
            m.Click += (s, e) => { if (c.Enabled()) { c.Run(); RefreshCommands(); } };
            c.Items.Add(m);
            return m;
        }

        ToolStripButton Button(string id, string tip = null)
        {
            var c = cmds[id];
            var b = new ToolStripButton { Image = Glyphs.Get(c.Icon, Glyphs.IconSize), DisplayStyle = ToolStripItemDisplayStyle.Image, Tag = c, AccessibleName = c.Text,
                AutoSize = false, Size = new Size(Ui.S(28), Ui.S(26)) };
            b.Click += (s, e) => { if (c.Enabled()) { c.Run(); RefreshCommands(); canvas.Focus(); } };
            Track(b, c, tip ?? c.Text);
            return b;
        }

        /// <summary>Tlačítko s ikonou i krátkým textem (Ondřej 2026-12-10, 2a: Výřez a Vložit jako Hotovo).</summary>
        ToolStripButton Labeled(string id, string text)
        {
            var b = Button(id);
            b.AutoSize = true; b.Text = text; b.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            b.TextImageRelation = TextImageRelation.ImageBeforeText; b.Padding = new Padding(Ui.S(2), 0, Ui.S(4), 0);
            return b;
        }

        /// <summary>Málo používané varianty nástrojů v podnabídkách: celá nabídka Nástroje se tak na T460 (1080 px při 125 %) vejde pod lištu.</summary>
        static readonly (string name, string[] ids)[] MoreTools =
        {
            ("Další šipky a čáry", new[] { "arrowcurve", "arrowwave", "curve", "wave" }), ("Další tvary", new[] { "polygon", "shape" }), ("Další značky", new[] { "warn", "question" }),
        };

        void BuildMenu()
        {
            menu.Renderer = Renderer;
            menu.ImageScalingSize = new Size(Ui.S(18), Ui.S(18));      // ikony v nabídkách velké jako písmo (Ondřej 2026-12-10)
            menu.Padding = new Padding(Ui.S(4), Ui.S(1), 0, Ui.S(1));
            ToolStripMenuItem Top(string text, params string[] ids)
            {
                var t = new ToolStripMenuItem(text);
                foreach (var id in ids) t.DropDownItems.Add(id == "-" ? (ToolStripItem)new ToolStripSeparator() : MenuItem(id));
                menu.Items.Add(t);
                return t;
            }
            var file = Top("&Soubor", "new", "newwin", "open");
            suiteMenu = new ToolStripMenuItem("Otevřít v…") { ToolTipText = "Uloží obrázek a otevře ho v PicsVieweru, OCR-boyi nebo PDF-boyi" };
            suiteMenu.DropDownItems.Add(new ToolStripMenuItem("(hledám…)") { Enabled = false });
            suiteMenu.DropDownOpening += (s, e) => FillSuite();
            recentMenu = new ToolStripMenuItem("Naposledy otevřené");
            discardedMenu = new ToolStripMenuItem("Vrátit zahozený obrázek") { Image = Glyphs.Get("history", Ui.S(18)) };
            var captures = new ToolStripMenuItem("Další výřezy") { Image = Glyphs.Get("capturefull", Ui.S(18)) };
            foreach (var id in new[] { "capturelong", "capturelast", "capturedelay", "capturefull", "globalcapture" }) captures.DropDownItems.Add(MenuItem(id));
            file.DropDownItems.Add(recentMenu);
            foreach (var id in new[] { "zahozene", "-", "save", "saveas", "saveover", "outdir", "rada", "-", "done", "-", "capture", "vyrezy", "-", "print", "preview", "-", "props", "settings", "allsettings", "-", "exit" })
                file.DropDownItems.Add(id == "-" ? new ToolStripSeparator() : id == "zahozene" ? discardedMenu : id == "rada" ? (ToolStripItem)suiteMenu : id == "vyrezy" ? captures : MenuItem(id));
            file.DropDownOpening += (s, e) => { FillRecent(); FillDiscarded(); };
            Top("Ú&pravy", "undo", "redo", "restore", "-", "reedit", "duplicate", "-", "cut", "copy", "copyall", "paste", "pastenew", "symbol", "-", "selectall", "delete");
            Top("&Obrázek", "cropsel", "trim", "-", "resize", "canvas", "border", "-", "rotr", "rotl", "rot180", "rotangle", "fliph", "flipv", "-", "invert", "gray");
            var tm = ToolsMenu = new ToolStripMenuItem("&Nástroje");
            var listed = toolGroups.SelectMany(g => g).ToList();
            foreach (var g in toolGroups.Select(x => (IEnumerable<Tool>)x).Concat(new[] { tools.Where(t => !listed.Contains(t)) }).Where(x => x.Any()))
            {
                if (tm.DropDownItems.Count > 0) tm.DropDownItems.Add(new ToolStripSeparator());
                ToolStripMenuItem more = null;
                foreach (var t in g)
                {
                    var tt = t; var c = cmds["t." + t.Id];
                    var mi = new ToolStripMenuItem(t.Name, t.Image(Ui.S(18)), (s, e) => SelectTool(tt)) { ShortcutKeyDisplayString = c.KeyText, Tag = c };
                    c.Items.Add(mi);
                    var family = MoreTools.FirstOrDefault(f => f.ids.Contains(t.Id));
                    if (family.ids == null) { tm.DropDownItems.Add(mi); continue; }
                    if (more == null) more = new ToolStripMenuItem(family.name) { Image = t.Image(Ui.S(18)) };
                    more.DropDownItems.Add(mi);
                }
                if (more != null) tm.DropDownItems.Add(more);
            }
            tm.DropDownOpening += (s, e) =>
            {
                foreach (var mi in tm.DropDownItems.OfType<ToolStripMenuItem>())
                {
                    foreach (var sub in mi.DropDownItems.OfType<ToolStripMenuItem>()) sub.Checked = sub.Text == tool?.Name;
                    mi.Checked = mi.Text == tool?.Name || mi.DropDownItems.OfType<ToolStripMenuItem>().Any(x => x.Checked);
                }
            };
            menu.Items.Add(tm);
            Top("&Barvy", "swap", "more", "custom", "-", "palreset");
            Top("&Zobrazení", "zoomin", "zoomout", "fit", "actual", "-", "history", "gallery");
            menu.Items.Add(ShortcutsTab());
            Top("&Nápověda", "findcmd", "-", "tutorial", "keys", "shortcuts", "outdir", "-", "about");
        }

        void FillRecent()
        {
            recentMenu.DropDownItems.Clear();
            var list = Settings.Recent();
            foreach (var p in list)
            {
                var path = p;
                recentMenu.DropDownItems.Add(new ToolStripMenuItem(Path.GetFileName(p), null, (s, e) => Open(path, true)) { ToolTipText = p });
            }
            if (list.Count == 0) recentMenu.DropDownItems.Add(new ToolStripMenuItem("(prázdné)") { Enabled = false });
            else
            {
                recentMenu.DropDownItems.Add(new ToolStripSeparator());
                recentMenu.DropDownItems.Add(new ToolStripMenuItem("Vymazat seznam", null, (s, e) => { Settings.ClearRecent(); Settings.Save(); }));
            }
        }

        void BuildBar()
        {
            bar.Renderer = Renderer;
            bar.GripStyle = ToolStripGripStyle.Hidden;
            bar.ImageScalingSize = new Size(Glyphs.IconSize, Glyphs.IconSize);
            bar.Padding = new Padding(Ui.S(4), Ui.S(2), Ui.S(4), Ui.S(2));
            // jen to, co se dělá pořád; ořez, otáčení a velikost jsou v nabídce Obrázek (Ondřej 2026-12-10: ubrat, nic dvakrát)
            foreach (var id in new[] { "new", "open", "save", "drag", "|", "capture", "|", "paste", "copy", "|", "undo", "redo", "|" })
                bar.Items.Add(id == "|" ? new ToolStripSeparator() : id == "drag" ? DragOutButton() : id == "capture" ? Labeled(id, "Výřez") : id == "paste" ? Labeled(id, "Vložit") : (ToolStripItem)Button(id));
            AddDoneButton();
            foreach (var id in new[] { "|", "zoomout" })
                bar.Items.Add(id == "|" ? new ToolStripSeparator() : (ToolStripItem)Button(id));
            zoomBox = new ToolStripComboBox { AutoSize = false, Width = Ui.S(72), DropDownStyle = ComboBoxStyle.DropDown, FlatStyle = FlatStyle.System, ToolTipText = "Zoom (Ctrl+kolečko)" };
            zoomBox.Items.AddRange(new object[] { "Na okno", "10 %", "25 %", "50 %", "75 %", "100 %", "150 %", "200 %", "300 %", "400 %", "800 %", "1600 %" });
            zoomBox.SelectedIndexChanged += (s, e) => ApplyZoomText(zoomBox.Text);
            zoomBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { ApplyZoomText(zoomBox.Text); canvas.Focus(); e.SuppressKeyPress = true; } };
            bar.Items.Add(zoomBox);
            foreach (var id in new[] { "zoomin", "fit", "actual", "|", "history" })
                bar.Items.Add(id == "|" ? (ToolStripItem)new ToolStripSeparator() : Button(id));
            var help = Button("keys"); help.Alignment = ToolStripItemAlignment.Right;
            bar.Items.Add(help);
            var keysBtn = Button("shortcuts"); keysBtn.Alignment = ToolStripItemAlignment.Right;
            bar.Items.Add(keysBtn);
        }

        void ApplyZoomText(string t)
        {
            if (t == "Na okno") { canvas.SetZoom(canvas.FitZoom()); return; }
            if (float.TryParse(new string(t.Where(ch => char.IsDigit(ch) || ch == ',' || ch == '.').ToArray()).Replace(',', '.'),
                System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pct) && pct > 0)
                canvas.SetZoom(pct / 100f);
        }

        public void SyncZoomBox(float z) { if (zoomBox != null && !zoomBox.Focused) zoomBox.Text = $"{Math.Round(z * 100)} %"; }

        public void RefreshCommands()
        {
            if (doc == null) return;
            foreach (var c in cmds.Values)
            {
                bool en = c.Enabled(); bool? ch = c.Checked?.Invoke();
                foreach (var it in c.Items)
                {
                    it.Enabled = en;
                    if (ch.HasValue) { if (it is ToolStripButton b) b.Checked = ch.Value; else if (it is ToolStripMenuItem m) m.Checked = ch.Value; }
                }
            }
            if (cmds.TryGetValue("paste", out var p))
                foreach (var it in p.Items) if (it is ToolStripButton) it.ToolTipText = (clipHasImage ? "Vložit obrázek ze schránky" : "Vložit – schránka teď obrázek nemá") + (p.Keys != Keys.None ? $" ({p.KeyText})" : "");
            UpdateTitle();
        }

        // ---- soubor ----
        void NewCmd()
        {
            if (!AskSave()) return;
            var r = Dialogs.NewImage(this, ImageIO.ClipboardHasImage() ? ImageIO.FromClipboard(out _)?.Size : null);
            if (r == null) return;
            Settings.Set("new.width", r.Value.Width); Settings.Set("new.height", r.Value.Height);
            NewBlank(r.Value.Width, r.Value.Height, Dialogs.LastBackground);
            doc.Scratch = false;
        }

        void OpenCmd()
        {
            if (!AskSave()) return;
            using (var d = new OpenFileDialog { Filter = ImageIO.OpenFilter, Title = "Otevřít obrázek (víc najednou: každý ve vlastním okně)", InitialDirectory = Folder("folder.open"), Multiselect = true })
                if (Dialogs.Common(d, this) == DialogResult.OK) OpenMany(d.FileNames, false);
        }

        static string Folder(string key)
        {
            var f = Settings.Str(key);
            return Directory.Exists(f) ? f : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        }

        static string OutFolderOr(string key)
        {
            try { return Output.Ensure(); } catch { return Folder(key); }
        }

        public bool Open(string path, bool ask)
        {
            if (ask && !AskSave()) return false;
            try
            {
                var b = ImageIO.Load(path, out var note, out int frames, out var info);
                SetDoc(new Doc(b, path) { Frames = frames, Info = info });
                Settings.AddRecent(path);
                Settings.Set("folder.open", Path.GetDirectoryName(path));
                Status($"Otevřeno: {Path.GetFileName(path)}" + (note != null ? " · " + note : ""));
                return true;
            }
            catch (Exception ex)
            {
                Dialogs.Ask(this, "Obrázek se nepodařilo otevřít:\n" + ex.Message, "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        void PropsCmd()
        {
            tool?.Commit();
            float? dpi = Dialogs.Properties(this, doc);
            if (dpi.HasValue && Math.Abs(dpi.Value - doc.Dpi) > 0.01f)
                WholeOp($"Rozlišení {dpi.Value:0.#} DPI", "props", b => { var c = Raster.Copy(b, Raster.Bounds(b)); c.SetResolution(dpi.Value, dpi.Value); return c; });
        }

        void CaptureCmd(bool region)
        {
            if (!(doc.Scratch && doc.Untouched) && !AskSave()) return;
            var shot = ScreenCapture.Take(this, region);
            if (shot == null) { Status("Snímek obrazovky zrušen"); return; }
            SetDoc(new Doc(shot) { Fresh = true });
            Status($"Snímek obrazovky {shot.Width} × {shot.Height} · Ctrl+S uloží, Ctrl+C zkopíruje");
        }

        /// <summary>Ctrl+F: okno hledání nad všemi příkazy, nástroji a tvary galerie; zvolený příkaz se spustí až po zavření okna.</summary>
        void FindCmd()
        {
            var c = CommandSearch.Ask(this, SearchList());
            if (c == null) return;
            canvas.Focus();
            if (c.Enabled()) { c.Run(); RefreshCommands(); }
        }

        /// <summary>Všechno, co jde najít: příkazy a nástroje, k tomu varianty z galerie (Dvojitá šipka, Razítko, Vlnovka…).</summary>
        public System.Collections.Generic.List<Cmd> SearchList()
        {
            var list = cmds.Values.Where(c => c.Id != "findcmd").ToList();
            foreach (var f in gallery.Families)
                for (int i = 0; i < f.Items.Length; i++)
                {
                    var fam = f; int k = i;
                    list.Add(new Cmd { Id = $"g.{f.Name}.{i}", Group = "Galerie · " + f.Name, Text = f.Items[i].Name, Picture = px => Gallery.Icon(fam.Items[k], px), Run = () => gallery.Use(fam, k) });
                }
            return list;
        }

        void PaletteResetCmd()
        {
            string def = Settings.Schema.First(d => d.Key == "palette").Default;
            if (Settings.Str("palette") != def && Dialogs.Ask(this, "Vrátit výchozích 32 barev?\n\nBarvy, které sis v paletě změnil, se tím nahradí.", "Paint-Boy", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            Settings.Set("palette", def); palette.Reload();
        }

        // ---- úpravy ----
        /// <summary>Naposledy otevřený rozbalovací panel (samotest ho vyfotí a zavře).</summary>
        public ToolStripDropDown LastDropDown { get; private set; }

        void SymbolCmd()
        {
            var dd = SymbolPicker.Make(InsertSymbol);
            LastDropDown = dd;
            dd.Closed += (s, e) => BeginInvoke(new Action(dd.Dispose));
            var at = canvas.PointToClient(Cursor.Position);
            if (!canvas.ClientRectangle.Contains(at)) at = new Point(canvas.Width / 3, canvas.Height / 4);
            dd.Show(canvas, at);
        }

        /// <summary>Při psaní vrací po slovech; prázdný rozepsaný text jen zavře. Jinak vrátí poslední krok obrázku.</summary>
        void Undo()
        {
            if (Writing?.UndoText() == true) return;
            if (tool is ObjTool ot && ot.Live?.IsEmpty == true) { ot.Cancel(); return; }
            tool?.Commit();
            doc.History.Undo();
        }

        void Redo()
        {
            if (Writing?.UndoText(redo: true) == true) return;
            tool?.Commit(); doc.History.Redo();
        }

        void RestoreBranch()
        {
            tool?.Commit();
            int n = doc.History.Abandoned.Count;
            if (doc.History.RestoreAbandoned()) Status($"Obnoveno {n} zahozených kroků; nové kroky jsou v zahozené větvi");
        }

        void ReeditCmd()
        {
            tool?.Commit();
            var h = doc.History;
            for (int i = h.Pos - 1; i >= 0; i--)
            {
                var s = h.Steps[i];
                if (s.Whole) break;
                if (s.Obj != null && h.CanReopen(s)) { ReopenStep(s); return; }
            }
            Status("Není co upravit: poslední objekt je překrytý dalším krokem nebo žádný není");
        }

        void ToggleFont(string key, string name)
        {
            bool on = !Settings.Bool(key);
            Settings.Set(key, on); tool?.OptionsChanged(); RefreshOptions();
            Status($"Písmo textu a bublin: {name} {(on ? "zapnuto" : "vypnuto")}");
        }

        bool CopyCmd()
        {
            if (Writing?.HasTextSelection == true)
            {
                string s = Writing.SelectedText;
                bool ok = ImageIO.TextToClipboard(s);
                Status(ok ? $"Zkopírován text ({s.Length} {(s.Length == 1 ? "znak" : s.Length < 5 ? "znaky" : "znaků")}) · celý obrázek zkopíruje {cmds["copyall"].KeyText}" : NotCopied);
                return ok;
            }
            var b = Sel?.CopyContent();
            if (b != null) using (b) return CopyImage(b, "výběr");
            tool?.Commit();
            return CopyImage(doc.Bmp, "celý obrázek");
        }

        /// <summary>False = schránku drží jiný program a je v ní pořád to, co předtím; kdo volá, nesmí tvrdit, že je zkopírováno.</summary>
        bool CopyImage(Bitmap b, string what)
        {
            try { ImageIO.ToClipboard(b); Status($"Zkopírován {what} ({b.Width} × {b.Height}) – vlož ho kamkoli Ctrl+V"); clipHasImage = true; RememberClip(); return true; }
            catch (Exception) { Status(NotCopied); return false; }
        }
        const string NotCopied = "NEZKOPÍROVÁNO: schránku právě drží jiný program, zkus to za chvíli znovu";

        void CutCmd()
        {
            if (!HasSel && Writing?.HasTextSelection != true) return;
            if (CopyCmd()) tool.Delete();               // bez kopie se nic nemaže
        }

        void PasteCmd()
        {
            if (Writing != null && ImageIO.ClipboardText() is string text) { Writing.InsertText(text); return; }      // Word a Excel dávají do schránky text i obrázek
            var b = ImageIO.FromClipboard(out _);
            if (b == null) { Status(ImageIO.ClipboardProblem); return; }
            tool?.Commit();
            if (doc.Scratch && doc.Untouched) { SetDoc(new Doc(b)); Status($"Vloženo ze schránky {b.Width} × {b.Height}"); return; }
            if (b.Width > doc.Width || b.Height > doc.Height)
            {
                var r = Dialogs.Ask(this, $"Vkládaný obrázek ({b.Width} × {b.Height}) je větší než plátno ({doc.Width} × {doc.Height}).\n\nZvětšit plátno, aby se vešel?",
                    "Paint-Boy", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) { b.Dispose(); return; }
                if (r == DialogResult.Yes) ResizeCanvas(Math.Max(b.Width, doc.Width), Math.Max(b.Height, doc.Height), ContentAlignment.TopLeft, "Zvětšení plátna pro vložení");
            }
            SelectTool("select");
            var vis = canvas.VisibleImage;
            Sel.PasteFloat(b, new PointF(Math.Max(0, vis.X), Math.Max(0, vis.Y)));
            Status("Vloženo – táhni na místo; klik vedle nebo Enter položí, Del zruší");
        }

        void PasteNewCmd()
        {
            var b = ImageIO.FromClipboard(out _);
            if (b == null) { Status(ImageIO.ClipboardProblem); return; }
            if (!(doc.Scratch && doc.Untouched) && !AskSave()) { b.Dispose(); return; }
            SetDoc(new Doc(b));
            Status($"Nový obrázek ze schránky {b.Width} × {b.Height}");
        }

        // ---- obrázek ----
        public void WholeOp(string label, string icon, Func<Bitmap, Bitmap> f)
        {
            tool?.Commit();
            Sel?.Deselect();
            var b = f(doc.Bmp);
            doc.Replace(b, label, icon);
            canvas.Invalidate();
        }

        void PixelOp(string label, Action<Bitmap> f)
        {
            tool?.Commit();
            var r = HasSel && Sel.Float == null ? Sel.Sel : doc.Bounds;
            doc.History.Begin(label, "props", r);
            using (var part = Raster.Copy(doc.Bmp, r)) { f(part); Raster.Put(doc.Bmp, part, r.X, r.Y); }
            doc.Touch(r);
        }

        void Rotate(bool cw)
        {
            if (HasSel) { Sel.Rotate90(cw); return; }
            WholeOp(cw ? "Otočení doprava" : "Otočení doleva", cw ? "rotr" : "rotl", b => Raster.Rotate(b, cw ? 90 : 270, true, c2));
        }

        void Flip(bool horizontal)
        {
            if (HasSel) { Sel.Flip(horizontal); return; }
            WholeOp(horizontal ? "Překlopení vodorovně" : "Překlopení svisle", horizontal ? "fliph" : "flipv", b =>
            {
                var c = Raster.Copy(b, Raster.Bounds(b));
                c.RotateFlip(horizontal ? RotateFlipType.RotateNoneFlipX : RotateFlipType.RotateNoneFlipY);
                return c;
            });
        }

        void RotateAngleCmd()
        {
            tool?.Commit();
            var r = Dialogs.RotateAngle(this, doc.Bmp, HasSel);
            if (r == null) return;
            if (HasSel) { Sel.RotateBy(r.Value.angle); return; }
            WholeOp($"Otočení o {r.Value.angle:0.#}°", "rotate", b => Raster.Rotate(b, r.Value.angle, r.Value.expand, c2));
        }

        void CropSelCmd()
        {
            if (tool is CropTool ct && ct.HasRect) { ct.Apply(); return; }
            if (!HasSel) { if (!(tool is CropTool)) SelectTool("crop"); return; }      // jeden ořez: bez výběru se táhne nástrojem Ořez
            Sel.Commit();
            var r = Rectangle.Intersect(Sel.Sel, doc.Bounds);
            if (r.Width < 1 || r.Height < 1) return;
            WholeOp($"Ořez na {r.Width} × {r.Height}", "crop", b => Raster.Copy(b, r));
        }

        void TrimCmd()
        {
            tool?.Commit();
            var r = Raster.ContentBounds(doc.Bmp, 4);
            if (r.IsEmpty || r == doc.Bounds) { Status("Okraje obrázku nejsou jednobarevné, není co ořezat"); return; }
            WholeOp($"Ořez okrajů na {r.Width} × {r.Height}", "trim", b => Raster.Copy(b, r));
            Status($"Odříznuty okraje: {doc.Width} × {doc.Height}");
        }

        void ResizeCmd()
        {
            tool?.Commit();
            var r = Dialogs.ResizeImage(this, doc.Bmp.Size);
            if (r == null) return;
            WholeOp($"Velikost {r.Value.w} × {r.Value.h}", "resize", b => Raster.Resize(b, r.Value.w, r.Value.h, r.Value.smooth));
        }

        void BorderCmd()
        {
            tool?.Commit();
            var r = Dialogs.Border(this, doc.Bmp, c1, c2);
            if (r == null) return;
            int n = r.Value.px;
            WholeOp($"Rámeček {n} px", "rect", b => Raster.Canvas(b, b.Width + 2 * n, b.Height + 2 * n, n, n, r.Value.color));
            Status($"Rámeček {n} px kolem obrázku · Ctrl+Z vrátí");
        }

        void CanvasCmd()
        {
            tool?.Commit();
            var r = Dialogs.CanvasSize(this, doc.Bmp, c2);
            if (r == null) return;
            ResizeCanvas(r.Value.w, r.Value.h, r.Value.anchor, "Velikost plátna");
        }

        public void ResizeCanvas(int w, int h, ContentAlignment anchor, string label)
        {
            int ox = 0, oy = 0, W = doc.Width, Hh = doc.Height;
            string a = anchor.ToString();
            if (a.EndsWith("Center")) ox = (w - W) / 2; else if (a.EndsWith("Right")) ox = w - W;
            if (a.StartsWith("Middle")) oy = (h - Hh) / 2; else if (a.StartsWith("Bottom")) oy = h - Hh;
            WholeOp($"{label} {w} × {h}", "canvas", b => Raster.Canvas(b, w, h, ox, oy, c2));
            Status($"Plátno {w} × {h} px");
        }
    }
}
