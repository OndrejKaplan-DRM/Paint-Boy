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

        void BuildCommands()
        {
            Add("Soubor", "new", "Nový…", "new", Keys.Control | Keys.N, NewCmd);
            Add("Soubor", "open", "Otevřít…", "open", Keys.Control | Keys.O, OpenCmd);
            Add("Soubor", "save", "Uložit", "save", Keys.Control | Keys.S, () => Save());
            Add("Soubor", "saveas", "Uložit jako…", "saveas", Keys.Control | Keys.Shift | Keys.S, () => SaveAs());
            Add("Soubor", "capture", "Výřez obrazovky…", "capture", Keys.Control | Keys.Shift | Keys.A, () => CaptureCmd(true));
            Add("Soubor", "capturefull", "Celá obrazovka", "capturefull", Keys.Control | Keys.Shift | Keys.F, () => CaptureCmd(false));
            Add("Soubor", "print", "Tisk…", "print", Keys.Control | Keys.P, () => PrintCmd(false));
            Add("Soubor", "preview", "Náhled tisku…", null, Keys.None, () => PrintCmd(true));
            Add("Soubor", "props", "Vlastnosti obrázku (DPI)…", "props", Keys.Control | Keys.E, PropsCmd);
            Add("Soubor", "exit", "Konec", null, Keys.None, QuitCmd);   // i na pozadí; X okna při běhu na pozadí jen schová

            Add("Úpravy", "undo", "Zpět", "undo", Keys.Control | Keys.Z, Undo, () => doc.History.CanUndo || LiveObject);
            Add("Úpravy", "redo", "Znovu", "redo", Keys.Control | Keys.Y, Redo, () => doc.History.CanRedo, keys2: Keys.Control | Keys.Shift | Keys.Z);
            Add("Úpravy", "restore", "Obnovit zahozené kroky", "history", Keys.None, RestoreBranch, () => doc.History.HasAbandoned);
            Add("Úpravy", "reedit", "Upravit poslední objekt", "text", Keys.F2, ReeditCmd);
            Add("Úpravy", "cut", "Vyjmout", "cut", Keys.Control | Keys.X, CutCmd, () => HasSel);
            Add("Úpravy", "copy", "Kopírovat (bez výběru celý obrázek)", "copy", Keys.Control | Keys.C, CopyCmd);
            Add("Úpravy", "copyall", "Kopírovat celý obrázek", "copy", Keys.Control | Keys.Shift | Keys.C, () => { tool?.Commit(); CopyImage(Raster.Copy(doc.Bmp, doc.Bounds), "celý obrázek"); });
            Add("Úpravy", "paste", "Vložit", "paste", Keys.Control | Keys.V, PasteCmd);
            Add("Úpravy", "pastenew", "Vložit jako nový obrázek", "paste", Keys.Control | Keys.Shift | Keys.V, PasteNewCmd);
            Add("Úpravy", "selectall", "Vybrat vše", "select", Keys.Control | Keys.A, () => { SelectTool("select"); Sel.SelectAll(); });
            Add("Úpravy", "delete", "Smazat výběr nebo objekt", "cancel", Keys.None, () => tool?.Delete());

            Add("Obrázek", "cropsel", "Oříznout (podle výběru, jinak táhni)", "crop", Keys.Control | Keys.Shift | Keys.X, CropSelCmd);
            Add("Obrázek", "trim", "Oříznout jednobarevné okraje", "trim", Keys.Control | Keys.Shift | Keys.T, TrimCmd);
            Add("Obrázek", "resize", "Velikost obrázku…", "resize", Keys.Control | Keys.W, ResizeCmd);
            Add("Obrázek", "canvas", "Velikost plátna…", "canvas", Keys.Control | Keys.Shift | Keys.W, CanvasCmd);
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
            Add("Barvy", "custom", "Vlastní barva…", null, Keys.None, () => palette.PickCustom(1));
            Add("Barvy", "palreset", "Výchozí paleta", null, Keys.None, () => { Settings.Set("palette", Settings.Schema.First(d => d.Key == "palette").Default); palette.Reload(); });

            Add("Zobrazení", "zoomin", "Přiblížit", "zoomin", Keys.Control | Keys.Oemplus, () => canvas.ZoomStep(1), keys2: Keys.Control | Keys.Add, keys3: Keys.Control | Keys.PageUp);
            Add("Zobrazení", "zoomout", "Oddálit", "zoomout", Keys.Control | Keys.OemMinus, () => canvas.ZoomStep(-1), keys2: Keys.Control | Keys.Subtract, keys3: Keys.Control | Keys.PageDown);
            Add("Zobrazení", "fit", "Na velikost okna", "fit", Keys.Control | Keys.D0, () => canvas.SetZoom(canvas.FitZoom()));
            Add("Zobrazení", "actual", "Skutečná velikost (100 %)", "actual", Keys.Control | Keys.Shift | Keys.D0, () => canvas.SetZoom(1));
            Add("Zobrazení", "history", "Historie kroků", "history", Keys.F8, () => ToggleSide(true), check: () => SideShown(true));
            Add("Zobrazení", "gallery", "Galerie tvarů a značek", "shape", Keys.F9, () => ToggleSide(false), check: () => SideShown(false));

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
            var file = Top("&Soubor", "new", "open");
            recentMenu = new ToolStripMenuItem("Naposledy otevřené");
            file.DropDownItems.Add(recentMenu);
            foreach (var id in new[] { "-", "save", "saveas", "outdir", "-", "done", "-", "capture", "capturefull", "globalcapture", "-", "print", "preview", "-", "props", "-", "exit" })
                file.DropDownItems.Add(id == "-" ? (ToolStripItem)new ToolStripSeparator() : MenuItem(id));
            file.DropDownOpening += (s, e) => FillRecent();
            Top("Ú&pravy", "undo", "redo", "restore", "-", "reedit", "duplicate", "-", "cut", "copy", "copyall", "paste", "pastenew", "symbol", "-", "selectall", "delete");
            Top("&Obrázek", "cropsel", "trim", "-", "resize", "canvas", "-", "rotr", "rotl", "rot180", "rotangle", "fliph", "flipv", "-", "invert", "gray");
            var tm = ToolsMenu = new ToolStripMenuItem("&Nástroje");
            var listed = toolGroups.SelectMany(g => g).ToList();
            foreach (var g in toolGroups.Select(x => (IEnumerable<Tool>)x).Concat(new[] { tools.Where(t => !listed.Contains(t)) }))
            {
                if (tm.DropDownItems.Count > 0) tm.DropDownItems.Add(new ToolStripSeparator());
                foreach (var t in g)
                {
                    var tt = t; var c = cmds["t." + t.Id];
                    var mi = new ToolStripMenuItem(t.Name, t.Image(Ui.S(18)), (s, e) => SelectTool(tt)) { ShortcutKeyDisplayString = c.KeyText, Tag = c };
                    c.Items.Add(mi);
                    tm.DropDownItems.Add(mi);
                }
            }
            tm.DropDownOpening += (s, e) => { foreach (var mi in tm.DropDownItems.OfType<ToolStripMenuItem>()) mi.Checked = mi.Text == tool?.Name; };
            menu.Items.Add(tm);
            Top("&Barvy", "swap", "more", "custom", "-", "palreset");
            Top("&Zobrazení", "zoomin", "zoomout", "fit", "actual", "-", "history", "gallery");
            menu.Items.Add(ShortcutsTab());
            Top("&Nápověda", "tutorial", "keys", "shortcuts", "outdir", "-", "about");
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
            using (var d = new OpenFileDialog { Filter = ImageIO.OpenFilter, Title = "Otevřít obrázek", InitialDirectory = Folder("folder.open") })
                if (Dialogs.Common(d, this) == DialogResult.OK) Open(d.FileName, false);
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
                var b = ImageIO.Load(path, out var note);
                SetDoc(new Doc(b, path));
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

        public bool Save()
        {
            tool?.Commit();
            if (doc.Path != null && ImageIO.CanSave(doc.Path)) return SaveTo(doc.Path);
            if (doc.Path == null && Settings.Bool("out.quick") && SaveOut()) return true;     // nový obrázek: hned do složky výstupů, bez dialogu
            return SaveAs();
        }

        /// <summary>Nový obrázek do složky výstupů pod jménem ze šablony (PaintBoyPic-datum).</summary>
        bool SaveOut()
        {
            string path;
            try { path = Output.NewPath(DateTime.Now); }
            catch (Exception ex) { Status("Složka výstupů nejde vytvořit: " + ex.Message); return false; }
            if (!SaveTo(path)) return false;
            doc.AutoNamed = true;
            return true;
        }

        public bool SaveAs()
        {
            tool?.Commit();
            string fmt = Settings.Str("save.format");
            int idx = Math.Max(0, Array.IndexOf(ImageIO.SaveExt, "." + fmt));
            string name = doc.Path != null ? Path.GetFileNameWithoutExtension(doc.Path) : Output.Name(Settings.Str("out.name"), DateTime.Now);
            using (var d = new SaveFileDialog { Filter = ImageIO.SaveFilter, FilterIndex = idx + 1, FileName = name, AddExtension = true, OverwritePrompt = true,
                InitialDirectory = doc.Path != null ? Path.GetDirectoryName(doc.Path) : OutFolderOr("folder.save"), Title = "Uložit obrázek" })
            {
                if (Dialogs.Common(d, this) != DialogResult.OK) return false;
                string path = d.FileName;
                if (!ImageIO.CanSave(path)) path += ImageIO.SaveExt[Math.Max(0, Math.Min(ImageIO.SaveExt.Length - 1, d.FilterIndex - 1))];
                Settings.Set("save.format", Path.GetExtension(path).TrimStart('.').ToLowerInvariant().Replace("jpeg", "jpg").Replace("tiff", "tif"));
                Settings.Set("folder.save", Path.GetDirectoryName(path));
                if (!SaveTo(path)) return false;
                doc.AutoNamed = false;      // jméno zvolil uživatel: dál se ukládá jen na Ctrl+S
                return true;
            }
        }

        public bool SaveTo(string path)
        {
            try
            {
                ImageIO.Save(doc.Bmp, path, Settings.Int("jpeg.quality"));
                doc.Path = path; doc.MarkSaved(); doc.Scratch = false;
                Recovery.Discard(); autosaved = doc.Version; outSaved = doc.Version;
                Settings.AddRecent(path);
                UpdateTitle();
                Status($"Uloženo: {Path.GetFileName(path)} ({new FileInfo(path).Length / 1024.0:0.#} kB)");
                stSave.Text = "✓ Uloženo"; stSave.ToolTipText = path + " · klik otevře složku";
                canvas.Toast("✓ Uloženo: " + (doc.AutoNamed ? Output.FolderName + "\\" : "") + Path.GetFileName(path));
                return true;
            }
            catch (Exception ex)
            {
                Dialogs.Ask(this, "Uložení se nepovedlo:\n" + ex.Message, "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

        void Undo()
        {
            tool?.Commit();
            doc.History.Undo();
        }

        void Redo() { tool?.Commit(); doc.History.Redo(); }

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

        void CopyCmd()
        {
            var b = Sel?.CopyContent();
            if (b != null) { CopyImage(b, "výběr"); return; }
            tool?.Commit();
            CopyImage(Raster.Copy(doc.Bmp, doc.Bounds), "celý obrázek");
        }

        void CopyImage(Bitmap b, string what)
        {
            try { ImageIO.ToClipboard(b); Status($"Zkopírován {what} ({b.Width} × {b.Height}) – vlož ho kamkoli Ctrl+V"); clipHasImage = true; RememberClip(); }
            catch (Exception) { Status("Schránku teď používá jiný program, zkus to znovu"); }
        }

        void CutCmd()
        {
            if (!HasSel) return;
            CopyCmd();
            Sel.Delete();
        }

        void PasteCmd()
        {
            var b = ImageIO.FromClipboard(out _);
            if (b == null)
            {
                if (tool is TextTool tt && tt.Editing && Clipboard.ContainsText()) { tt.InsertText(Clipboard.GetText()); return; }
                Status("Ve schránce není obrázek"); return;
            }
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
            if (b == null) { Status("Ve schránce není obrázek"); return; }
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
