// Spolupráce s ostatními programy řady Boy (Soubor → Otevřít v…), víc obrázků najednou a nové okno.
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
        ToolStripMenuItem suiteMenu;
        const int MaxWindows = 10;              // víc oken najednou by T460 zahltilo; zbytek se ohlásí

        /// <summary>Přípona, pod kterou se obrázek uloží, než ho převezme jiný program.</summary>
        string NextFile() => doc.Path == null ? "obrazek" + Output.Ext() : doc.Dirty && !ImageIO.CanSave(doc.Path) ? "obrazek.png" : doc.Path;

        List<ToolStripItem> SuiteItems()
        {
            var res = new List<ToolStripItem>();
            foreach (var (tool, verb) in Suite.Offers(NextFile()))
            {
                var (t, v) = (tool, verb);
                res.Add(new ToolStripMenuItem(t.Label(v), null, (s, e) => OpenInSuite(t, v)) { ToolTipText = (t.Version != "" ? $"Verze {t.Version} · " : "") + t.Folder });
            }
            if (res.Count == 0) res.Add(new ToolStripMenuItem("(vedle Paint-Boye žádný další program řady Boy neleží)") { Enabled = false });
            foreach (var t in Suite.Tools().Where(t => t.Problem != null)) res.Add(new ToolStripMenuItem($"{t.Name}: {t.Problem}") { Enabled = false });
            res.Add(new ToolStripSeparator());
            res.Add(new ToolStripMenuItem("Kde se programy hledají…", null, (s, e) => SuiteHelp()));
            return res;
        }

        void FillSuite()
        {
            foreach (var old in suiteMenu.DropDownItems.Cast<ToolStripItem>().ToList()) old.Dispose();
            suiteMenu.DropDownItems.Clear();
            suiteMenu.DropDownItems.AddRange(SuiteItems().ToArray());
        }

        /// <summary>Příkaz z hledání nebo z klávesy: stejná nabídka u plátna.</summary>
        void SuiteCmd()
        {
            var m = new ContextMenuStrip { Font = Ui.Font };
            m.Items.AddRange(SuiteItems().ToArray());
            m.Closed += (s, e) => BeginInvoke(new Action(m.Dispose));
            LastObjectMenu = m;
            m.Show(canvas, new Point(Ui.S(24), Ui.S(24)));
        }

        /// <summary>Sourozenec dostane uložený soubor: neuložené úpravy se nejdřív uloží (nová verze, původní zůstane), nikdy se nepředá stará podoba.</summary>
        public bool OpenInSuite(Suite.Tool t, Suite.Verb v)
        {
            tool?.Commit();
            if ((doc.Path == null || doc.Dirty || !File.Exists(doc.Path)) && !Save()) return false;
            try { Suite.Launch(t, v, doc.Path); }
            catch (Exception ex)
            {
                Dialogs.Ask(this, $"{t.Name} se nepodařilo spustit:\n{ex.Message}\n\nObrázek je uložený: {doc.Path}", "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            Status($"{t.Name}: otevírá {doc.Title}");
            return true;
        }

        void SuiteHelp()
        {
            var found = Suite.Tools(true);
            string root = Suite.Roots().FirstOrDefault() ?? Program.ExeDir;
            Dialogs.Ask(this, "Programy řady Boy se najdou samy, když jejich složky leží vedle složky Paint-Boye. Nic se neinstaluje.\n\n" +
                $"Teď se hledá v:\n{string.Join("\n", Suite.Roots())}\n\nNalezeno: {(found.Count == 0 ? "nic" : string.Join(", ", found.Select(t => t.Name + (t.Version != "" ? " " + t.Version : ""))))}\n\n" +
                $"Další program přidáš tak, že jeho zip rozbalíš do {root}.", "Řada Boy", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ---- víc obrázků a okna ----
        void NewWindow(string file = null) =>
            Suite.Start(Application.ExecutablePath, file == null ? "--new" : Suite.Quote(file), Program.ExeDir);

        void NewWindowCmd()
        {
            try { NewWindow(); Status("Otevírá se další okno"); }
            catch (Exception ex) { Status("Další okno se nepodařilo otevřít: " + ex.Message); }
        }

        /// <summary>První obrázek sem, další každý do vlastního okna (nejvýš deset).</summary>
        public void OpenMany(IEnumerable<string> paths, bool ask)
        {
            var l = paths.Where(p => p != null).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (l.Count == 0 || !Open(l[0], ask)) return;
            OpenOthers(l.Skip(1).ToList());
        }

        void OpenOthers(List<string> rest)
        {
            if (rest.Count == 0) return;
            int n = 0, left = Math.Max(0, rest.Count - (MaxWindows - 1)); string why = "";
            foreach (var p in rest.Take(MaxWindows - 1)) try { NewWindow(p); n++; } catch (Exception ex) { why = $"; {Path.GetFileName(p)} se nepodařilo otevřít: {ex.Message}"; }
            Status($"Otevřeno: {doc.Title} a {n} {(n == 1 ? "další obrázek" : n < 5 ? "další obrázky" : "dalších obrázků")} ve vlastních oknech" + (left > 0 ? $"; {left} už ne (nejvýš {MaxWindows} najednou)" : "") + why);
        }
    }
}
