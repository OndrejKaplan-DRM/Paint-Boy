// Rychlá cesta: Hotovo (Ctrl+Enter), červený rámeček / šipka / bublina / popisek na liště, rychlé barvy Alt+1…9,
// Ctrl+D, uložení nového obrázku do Stažené soubory\PaintBoyOut bez dialogu, vložení ze schránky při startu, panel zkratek.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed partial class MainForm
    {
        public static readonly Color QuickRed = Color.FromArgb(224, 32, 27);
        static readonly (string Name, Color C)[] quickColors =
        {
            ("červená", QuickRed), ("černá", Color.Black), ("bílá", Color.White), ("žlutá", Color.FromArgb(255, 230, 0)), ("zelená", Color.FromArgb(34, 177, 76)),
            ("modrá", Color.FromArgb(30, 111, 217)), ("oranžová", Color.FromArgb(255, 127, 39)), ("fialová", Color.FromArgb(163, 73, 164)), ("šedá", Color.FromArgb(127, 127, 127)),
        };
        readonly Dictionary<ToolStripItem, string> tips = new Dictionary<ToolStripItem, string>();

        void BuildQuickCommands()
        {
            Add("Soubor", "done", "Hotovo: zkopírovat a uložit", "done", Keys.Control | Keys.Enter, DoneCmd);
            Add("Úpravy", "duplicate", "Duplikovat výběr nebo objekt", "duplicate", Keys.Control | Keys.D, DuplicateCmd);
            Add("Soubor", "outdir", "Otevřít složku výstupů", "outdir", Keys.Control | Keys.Shift | Keys.E,
                () => Output.Reveal(doc?.AutoNamed == true && File.Exists(doc.Path) ? doc.Path : SafeOutDir()));
            Add("Nápověda", "shortcuts", "Zkratky a výstup…", "keyboard", Keys.Control | Keys.K, ShowShortcuts);
            Add("Nástroje", "prevtool", "Předchozí nástroj", null, Keys.Tab, RestorePreviousTool);
            Add("Nástroje", "widthup", "Silnější čára", null, Keys.OemCloseBrackets, () => opts.NudgeWidth(1));
            Add("Nástroje", "widthdown", "Tenčí čára", null, Keys.OemOpenBrackets, () => opts.NudgeWidth(-1));
            for (int i = 0; i < quickColors.Length; i++)
            {
                var (name, c) = quickColors[i];
                var q = Add("Barvy", "qc" + (i + 1), "Barva 1: " + name, null, Keys.Alt | (Keys.D1 + i), () => { SetColor(c, 1); Status("Barva 1: " + name); });
                q.Swatch = c;
            }
            foreach (var t in tools)
            {
                var tt = t;
                var c = Add("Nástroje", "t." + t.Id, t.Name, t.Icon, t.Key, () => SelectTool(tt));
                c.Tool = t;
            }
        }

        string SafeOutDir() { try { return Output.Ensure(); } catch { return Output.Dir; } }

        /// <summary>Hotovo na liště: jediné tlačítko s textem, ať je jasné, co udělá.</summary>
        void AddDoneButton()
        {
            var c = cmds["done"];
            var b = new ToolStripButton("Hotovo", Glyphs.Get(c.Icon, Glyphs.IconSize, Theme.Accent)) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText, Tag = c,
                AccessibleName = c.Text, Font = Ui.Bold, ForeColor = Theme.Accent, TextImageRelation = TextImageRelation.ImageBeforeText, Padding = new Padding(Ui.S(2), 0, Ui.S(4), 0) };
            b.Click += (s, e) => { if (c.Enabled()) { c.Run(); RefreshCommands(); } };
            Track(b, c, "Hotovo: položit, zkopírovat celý obrázek a uložit");
            bar.Items.Add(b);
        }

        /// <summary>Zapamatuje si tlačítko příkazu: bublina s klávesou se obnoví po přemapování.</summary>
        public void Track(ToolStripItem it, Cmd c, string tip)
        {
            c.Items.Add(it);
            tips[it] = tip;
            it.ToolTipText = tip + (c.Keys != Keys.None ? $" ({c.KeyText})" : "");
        }

        /// <summary>Po změně kláves: texty v nabídkách, bublinách a nápovědě.</summary>
        public void ApplyKeyTexts()
        {
            foreach (var c in cmds.Values)
                foreach (var it in c.Items)
                {
                    if (it is ToolStripMenuItem m) m.ShortcutKeyDisplayString = c.KeyText;
                    else if (tips.TryGetValue(it, out var tip)) it.ToolTipText = tip + (c.Keys != Keys.None ? $" ({c.KeyText})" : "");
                }
            toolBox.Invalidate();
            RefreshCommands();
        }

        public string ToolKeyText(Tool t) => cmds.TryGetValue("t." + t.Id, out var c) ? c.KeyText : "";

        public void SaveKeys() { Settings.Set("keys.map", KeyMap.Save(cmds.Values)); Settings.Save(); ApplyKeyTexts(); }

        // ---- Hotovo ----
        /// <summary>Položí rozdělaný objekt (i ořez), zkopíruje celý obrázek a nový obrázek uloží do složky výstupů.</summary>
        public void DoneCmd()
        {
            if (tool is CropTool ct && ct.HasRect) ct.Apply();
            tool?.Commit();
            CopyImage(Raster.Copy(doc.Bmp, doc.Bounds), "celý obrázek");
            string saved = null;
            if ((doc.Path == null || doc.AutoNamed) && !(doc.Scratch && doc.Untouched) && OutSaveNow()) saved = doc.Path;
            string msg = saved != null ? $"Zkopírováno a uloženo: {Output.FolderName}\\{Path.GetFileName(saved)}"
                                       : "Zkopírováno do schránky" + (doc.Path != null ? " · otevřený soubor se sám nepřepisuje, uloží ho Ctrl+S" : "");
            Status("Hotovo: " + msg);
            canvas.Toast("✓ " + msg);
            if (Settings.Bool("done.minimize") && opt.SelfTestDir == null) WindowState = FormWindowState.Minimized;
        }

        // ---- Ctrl+D ----
        void DuplicateCmd()
        {
            if (tool is ObjTool ot && ot.Live != null) { if (ot.DuplicateLive()) Status("Kopie objektu – táhni ji na místo"); return; }
            if (tool is SelectTool st && st.HasSelection) { if (st.Duplicate()) Status("Kopie výběru – táhni ji na místo, Enter položí"); return; }
            tool?.Commit();
            var h = doc.History;
            for (int i = h.Pos - 1; i >= 0; i--)
            {
                var s = h.Steps[i];
                if (s.Whole) break;
                if (!(s.Obj is Model.Obj o) || o is Model.FloatObj) continue;
                var t = ToolFor(o);
                if (t == null) continue;
                var c = o.Clone();
                c.Move(12, 12);
                SelectTool(t);
                t.Adopt(c);
                Status($"Kopie: {o.Kind.ToLowerInvariant()} – táhni ji na místo, Esc položí");
                return;
            }
            Status("Není co duplikovat: vyber oblast nebo nakresli objekt");
        }

        // ---- nový obrázek: uložení do složky výstupů bez dialogu (Hotovo, Ctrl+S, Ano při otázce) ----
        int outSaved;

        /// <summary>Hotovo: nový obrázek (bez vlastního souboru, nebo s cestou od Paint-Boye) uloží do složky výstupů hned.</summary>
        public bool OutSaveNow()
        {
            if (doc == null || !(doc.Path == null || doc.AutoNamed)) return false;
            if (doc.AutoNamed && doc.Version == outSaved && !doc.Dirty && File.Exists(doc.Path)) return true;
            if (doc.Path == null)
                try { doc.Path = Output.NewPath(DateTime.Now); doc.AutoNamed = true; doc.Scratch = false; }
                catch (Exception ex) { Status("Složka výstupů nejde vytvořit: " + ex.Message); return false; }
            return SaveTo(doc.Path);
        }

        // ---- schránka při startu ----
        [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
        static string ClipSeq() { try { return Environment.OSVersion.Platform == PlatformID.Win32NT ? GetClipboardSequenceNumber().ToString() : ""; } catch { return ""; } }

        /// <summary>Po vlastním zkopírování: při příštím startu se tenhle obsah schránky nevloží znovu.</summary>
        void RememberClip() { var s = ClipSeq(); if (s.Length > 0) Settings.Set("clip.seq", s); }

        /// <summary>Start bez souboru: obrázek ze schránky rovnou otevře (ne ten, který Paint-Boy sám zkopíroval).</summary>
        public void StartPaste(bool test = false)
        {
            if (!Settings.Bool("start.paste") || opt.File != null || opt.Clip || opt.ProbeFile != null || opt.SelfTestDir != null && !test) return;
            if (!(doc.Scratch && doc.Untouched)) return;
            string seq = ClipSeq();
            if (seq.Length > 0 && seq == Settings.Str("clip.seq")) return;
            if (!ImageIO.ClipboardHasImage()) return;
            var b = ImageIO.FromClipboard(out _);
            if (b == null) return;
            SetDoc(new Doc(b));
            Status($"Obrázek ze schránky {b.Width} × {b.Height} · vložení při startu jde vypnout v Zkratky → Výstup");
        }

        // ---- panel zkratek ----
        ToolStripMenuItem shortcutsTab;
        ToolStripDropDown shortcutsDrop;
        public ShortcutPanel ShortcutsPanel { get; private set; }

        ToolStripMenuItem ShortcutsTab()
        {
            shortcutsTab = new ToolStripMenuItem("Z&kratky") { ToolTipText = "Klávesové zkratky, vlastní klávesy a výstup (" + cmds["shortcuts"].KeyText + ")" };
            shortcutsTab.Click += (s, e) => ShowShortcuts();
            return shortcutsTab;
        }

        public void ShowShortcuts()
        {
            if (shortcutsDrop == null)
            {
                ShortcutsPanel = new ShortcutPanel(this);
                shortcutsDrop = new ToolStripDropDown { Padding = new Padding(1), Renderer = Renderer };
                shortcutsDrop.Items.Add(new ToolStripControlHost(ShortcutsPanel) { AutoSize = false, Size = ShortcutsPanel.Size, Margin = Padding.Empty });
                shortcutsDrop.Closed += (s, e) => canvas.Focus();
            }
            ShortcutsPanel.Reset();
            LastDropDown = shortcutsDrop;
            var at = menu.PointToScreen(new Point(shortcutsTab.Bounds.Left, shortcutsTab.Bounds.Bottom));
            shortcutsDrop.Show(at);
            ShortcutsPanel.FocusSearch();
        }
    }
}
