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
            Add("Soubor", "globalcapture", "Výřez obrazovky odkudkoli (i z jiného okna)", "capture", Keys.Control | Keys.PrintScreen, () => HotkeyCapture()).Global = true;
            Add("Soubor", "capturelast", "Zopakovat poslední výřez (stejné místo)", "capture", Keys.Shift | Keys.PrintScreen, () => HotkeyCapture(repeat: true)).Global = true;
            Add("Soubor", "capturedelay", "Výřez se zpožděním (stihneš otevřít nabídku)", "capture", Keys.None, () => HotkeyCapture(delay: Settings.Int("capture.timer")));
            Add("Soubor", "capturelong", "Výřez dlouhé stránky (posouvá sama)…", "capturelong", Keys.None, () => HotkeyCapture(longPage: true));
            Add("Úpravy", "duplicate", "Duplikovat výběr nebo objekt", "duplicate", Keys.Control | Keys.D, DuplicateCmd);
            Add("Soubor", "outdir", "Otevřít složku výstupů", "outdir", Keys.Control | Keys.Shift | Keys.E,
                () => Output.Reveal(doc?.AutoNamed == true && File.Exists(doc.Path) ? doc.Path : SafeOutDir()));
            Add("Nápověda", "shortcuts", "Zkratky a výstup…", "keyboard", Keys.Control | Keys.K, ShowShortcuts);
            Add("Soubor", "settings", "Nastavení…", "props", Keys.Control | Keys.Oemcomma, () => { ShowShortcuts(); ShortcutsPanel.ShowTab(1); });
            Add("Soubor", "allsettings", "Všechna nastavení…", null, Keys.None, () => { using (var d = new AllSettingsForm(this)) Dialogs.Show(d, this); });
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

        public void SaveKeys() { Settings.Set("keys.map", KeyMap.Save(cmds.Values)); Settings.Save(); ApplyKeyTexts(); RegisterHotkeys(2); }

        // ---- výřez obrazovky odkudkoli: klávesa v celých Windows (výchozí Ctrl+PrtSc), Paint-Boy musí běžet ----
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        public const int WM_HOTKEY = 0x0312, HotId = 0x5042;
        static readonly string[] globalIds = { "globalcapture", "capturelast" };        // pořadí = číslo klávesy ve Windows (HotId + i)
        public bool GlobalHotkeyOk { get; private set; }
        public bool HotkeyRegion = true;            // zkouška v okně: celá obrazovka bez výběru oblasti
        bool picking, hotkeysAll = true;
        FormWindowState lastShown = FormWindowState.Normal;

        /// <summary>Klávesy platné v celých Windows. Víc oken Paint-Boye: drží je to první; když se zavře, převezme je další, jakmile na něj klikneš.</summary>
        /// <param name="say">Co říct, když klávesu drží jiný program: 0 nic, 1 jen u hlavní (Ctrl+PrtSc), 2 u všech.</param>
        public void RegisterHotkeys(int say = 1)
        {
            GlobalHotkeyOk = false; hotkeysAll = true;
            if (Environment.OSVersion.Platform != PlatformID.Win32NT || opt.ProbeFile != null || !IsHandleCreated) return;
            UnregisterHotkeys();
            for (int i = 0; i < globalIds.Length; i++)
            {
                var k = cmds[globalIds[i]].Keys;
                if (k == Keys.None) continue;
                uint mods = 0x4000 | ((k & Keys.Alt) != 0 ? 1u : 0) | ((k & Keys.Control) != 0 ? 2u : 0) | ((k & Keys.Shift) != 0 ? 4u : 0);     // 0x4000 = bez opakování
                bool ok = RegisterHotKey(Handle, HotId + i, mods, (uint)(k & Keys.KeyCode));
                if (i == 0) GlobalHotkeyOk = ok;
                if (ok) continue;
                hotkeysAll = false;
                if (say > (i == 0 ? 0 : 1) && !AnotherWindow()) Status($"Klávesu {Cmd.KeyName(k)} ({cmds[globalIds[i]].Text}) už používá jiný program – změň ji v Zkratky ({cmds["shortcuts"].KeyText})");
            }
        }

        static bool AnotherWindow()
        {
            try { using (var me = System.Diagnostics.Process.GetCurrentProcess()) return System.Diagnostics.Process.GetProcessesByName(me.ProcessName).Length > 1; }
            catch { return false; }
        }

        void UnregisterHotkeys()
        {
            if (!IsHandleCreated || Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            for (int i = 0; i < globalIds.Length; i++) try { UnregisterHotKey(Handle, HotId + i); } catch { }      // okno se zavírá, klávesu Windows uvolní samy
        }

        /// <summary>Zkouška: pošle oknu stejnou zprávu, jakou pošle Windows po stisku klávesy.</summary>
        public void SimulateHotkey() => SendMessage(Handle, WM_HOTKEY, (IntPtr)HotId, IntPtr.Zero);

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && (int)m.WParam >= HotId && (int)m.WParam < HotId + globalIds.Length) { bool again = (int)m.WParam != HotId; BeginInvoke(new Action(() => HotkeyCapture(again))); return; }
            if (m.Msg == WM_DPICHANGED && MonitorScaleChanged((int)m.WParam & 0xFFFF, m.LParam)) { m.Result = IntPtr.Zero; return; }
            base.WndProc(ref m);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState != FormWindowState.Minimized) lastShown = WindowState;
        }

        /// <summary>Výřez z jakéhokoli okna: vyfotí obrazovku, jak je, nechá vybrat oblast a otevře ji v Paint-Boyi
        /// (schovaný na liště se ukáže). Rozdělaný obrázek se zeptá na uložení; Zrušit nechá výřez ve schránce.
        /// Když je v Paint-Boyi zrovna otevřený dialog nebo otázka, dostane výřez vlastní okno.</summary>
        public void HotkeyCapture(bool repeat = false, int delay = -1, bool longPage = false)
        {
            if (picking) return;                         // oblast se zrovna vybírá
            bool aside = Dialogs.Open > 0, front = WindowState != FormWindowState.Minimized && ActiveForm == this;
            if (!aside) tool?.Commit();
            repeat = repeat && ScreenCapture.Last.Width > 0;             // napoprvé není co opakovat: normální výběr
            var end = ScrollCapture.End.Still; Bitmap shot;
            picking = true;
            try { shot = repeat ? ScreenCapture.Repeat(this, front) : longPage ? ScreenCapture.Long(this, front, out end) : ScreenCapture.Take(this, HotkeyRegion, front, delay); }
            finally { picking = false; }
            if (shot == null) { Status(repeat ? "Místo posledního výřezu už na žádném monitoru není – udělej nový výřez" : "Výřez obrazovky zrušen"); return; }
            if (aside) { OpenAside(shot); return; }
            ShowFromBackground();                        // i ze schovaného běhu na pozadí
            if (!(doc.Scratch && doc.Untouched) && !AskSave())
            {
                while (!CopyImage(shot, "výřez"))
                    if (Dialogs.Ask(this, "Výřez se nepodařilo dát do schránky, drží ji jiný program.\n\nZnovu = zkusit to ještě jednou\nZrušit = výřez zahodit" + (Discarded.On ? " (den jde vrátit: Soubor → Vrátit zahozený obrázek)" : ""),
                            "Paint-Boy", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) != DialogResult.Retry) { Discarded.Keep(shot, null, "Výřez obrazovky"); return; }
                Status($"Výřez {shot.Width} × {shot.Height} je ve schránce – Ctrl+V ho vloží");
                shot.Dispose();
                return;
            }
            SetDoc(new Doc(shot) { Fresh = true });
            Status(ShotText(repeat ? " ze stejného místa" : longPage ? ", " + ScrollCapture.Text(end) : ""));
        }

        string ShotText(string how) => $"Výřez obrazovky {doc.Width} × {doc.Height}{how} · Hotovo ({cmds["done"].KeyText}) zkopíruje a uloží";

        /// <summary>Výřez do dalšího okna Paint-Boye. Obrázek pod otevřeným dialogem se vyměnit nesmí: dialog by dál pracoval s novým
        /// (Uložit jako by pod vybrané jméno zapsalo výřez).</summary>
        void OpenAside(Bitmap shot)
        {
            string why = null;
            try
            {
                string settings = opt.SettingsPath == null ? "" : " --settings " + Suite.Quote(Path.GetFullPath(opt.SettingsPath));
                Suite.Start(Application.ExecutablePath, "--shot " + Suite.Quote(Discarded.Hand(shot, "Výřez obrazovky")) + settings, Program.ExeDir);
                Status($"Výřez {shot.Width} × {shot.Height} se otevírá ve vlastním okně");
            }
            catch (Exception ex) { why = ex.Message; }
            if (why != null)
            {
                bool copied = CopyImage(shot, "výřez");
                Dialogs.Ask(this, $"Výřez se nepodařilo otevřít v dalším okně:\n{why}\n\n" + (copied ? "Je ve schránce: až dokončíš otevřený dialog, vlož ho Ctrl+V." : "Do schránky se nedostal, drží ji jiný program. Udělej ho prosím znovu."),
                    "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            shot.Dispose();
        }

        /// <summary>Další okno: převezme výřez od okna, které mělo otevřený dialog. Je neuložený jako každý nový výřez.</summary>
        internal bool TakeHanded(string name)
        {
            var e = Discarded.Handed(name);
            if (e == null) return false;
            try { SetDoc(new Doc(ImageIO.Load(e.Image, out _)) { Fresh = true }); }
            catch (Exception ex) { Status("Výřez se nepodařilo převzít: " + ex.Message); return false; }
            e.Remove();
            Status(ShotText(""));
            return true;
        }

        // ---- Hotovo ----
        /// <summary>Položí rozdělaný objekt (i ořez), zkopíruje celý obrázek a nový obrázek uloží do složky výstupů.</summary>
        public void DoneCmd()
        {
            if (tool is CropTool ct && ct.HasRect) ct.Apply();
            tool?.Commit();
            bool copied = CopyImage(doc.Bmp, "celý obrázek");
            bool own = (doc.Path == null || doc.AutoNamed) && !(doc.Scratch && doc.Untouched);       // obrázek, který má Hotovo samo uložit
            string saved = own && OutSaveNow() ? doc.Path : null;
            bool failed = own && saved == null;
            string msg = !copied ? "NEZKOPÍROVÁNO – schránku drží jiný program a je v ní něco staršího. Zkus Ctrl+C za chvíli"
                           + (saved != null ? $" · uloženo: {Output.FolderName}\\{Path.GetFileName(saved)}" : failed ? " · ULOŽIT SE TAKY NEPOVEDLO" : "")
                       : saved != null ? $"Zkopírováno a uloženo: {Output.FolderName}\\{Path.GetFileName(saved)}"
                       : failed ? "Zkopírováno do schránky, ale ULOŽIT SE NEPOVEDLO – složka výstupů není dostupná (Ctrl+S uloží jinam)"
                       : "Zkopírováno do schránky" + (doc.Path != null ? (doc.Own ? " · soubor aktualizuje Ctrl+S" : " · Ctrl+S uloží novou verzi, původní soubor zůstane") : "");
            bool ok = copied && !failed;
            Status((ok ? "Hotovo: " : "") + msg);
            canvas.Toast((ok ? "✓ " : "⚠ ") + msg);
            if (ok && Settings.Bool("done.minimize") && opt.SelfTestDir == null) WindowState = FormWindowState.Minimized;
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
            Status($"Obrázek ze schránky {b.Width} × {b.Height} · vložení při startu jde vypnout v Nastavení ({cmds["settings"].KeyText})");
        }

        // ---- panel zkratek ----
        ToolStripMenuItem shortcutsTab;
        ToolStripDropDown shortcutsDrop;
        public ShortcutPanel ShortcutsPanel { get; private set; }

        /// <summary>Hodnota změněná v okně Všechna nastavení se projeví hned, bez nového spuštění.</summary>
        public void SettingChanged(string key)
        {
            if (key == "start.windows") ApplyAutostart();
            if (key == "recovery.sec") { autosaveTimer?.Dispose(); autosaveTimer = null; StartAutosave(); }
            tool?.OptionsChanged(); RefreshOptions(); toolBox.Invalidate(); gallery.Invalidate(); canvas.Invalidate();
        }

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
