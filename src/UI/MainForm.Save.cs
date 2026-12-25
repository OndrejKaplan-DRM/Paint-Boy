// Ukládání, které nic omylem nepřepíše (1.0; Ondřej 2026-12-24: „nesmí si nic omylem přepsat nebo smazat“):
// otevřený soubor zůstává, Ctrl+S uloží vedle něj novou verzi (Foto_v02.0.png, stejně jako PicsViewer) a dál aktualizuje tu;
// přepsat originál jde jen vlastním příkazem a dosavadní obsah jde do Koše. Obrázek zahozený na otázku „Ne“ jde den vrátit.
using System;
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
        /// <summary>Ctrl+S a Ano při otázce: nový obrázek do složky výstupů, vlastní soubor aktualizuje, otevřený uloží jako novou verzi.</summary>
        public bool Save()
        {
            tool?.Commit();
            if (doc.Path == null) return Settings.Bool("out.quick") && SaveOut() || SaveAs();      // nový obrázek: hned, bez dialogu
            if (doc.Own) return ImageIO.CanSave(doc.Path) ? SaveTo(doc.Path) : SaveAs();
            if (!doc.Dirty && File.Exists(doc.Path)) { Status($"{doc.Title}: beze změn od otevření, není co ukládat"); return true; }
            return SavesOver ? SaveTo(doc.Path) : SaveVersion();
        }

        /// <summary>Přepíše Ctrl+S otevřený soubor? Jen když si to uživatel zapnul a nic se tím neztratí.</summary>
        bool SavesOver => !Settings.Bool("save.version") && LossIfOver(doc.Path) == null;

        /// <summary>O co by soubor přišel, kdyby se přes něj uložil otevřený obrázek; null = o nic.</summary>
        string LossIfOver(string path) =>
            doc.Frames == 0 ? "Soubor při otevření zálohy nešel přečíst, takže není jisté, o co by přišel."
            : doc.Frames > 1 ? $"Soubor má {doc.Frames} snímků a Paint-Boy otevřel jen první. Přepsáním by se ostatní ztratily."
            : doc.Info?.Deep == true ? "Soubor má 16 bitů na barvu a Paint-Boy ukládá 8. Přepsáním by ztratil jemné odstíny."
            : !ImageIO.CanSave(path) ? $"Do formátu {Path.GetExtension(path)} Windows zapisovat neumí." : null;

        /// <summary>Kam půjde nová verze otevřeného souboru: vedle něj; ze složky pro dočasné soubory (příloha mailu, zip) do složky výstupů.</summary>
        string VersionPath()
        {
            string ext = ImageIO.CanSave(doc.Path) ? null : ".png";       // WebP, HEIC a ICO Windows neumí zapsat
            return Output.IsTemporary(doc.Path) ? Versions.NextPath(Path.Combine(Output.Ensure(), Path.GetFileName(doc.Path)), ext) : Versions.NextPath(doc.Path, ext);
        }

        bool SaveVersion()
        {
            string from = doc.Title, path;
            try { path = VersionPath(); }
            catch (Exception ex) { Status("Složka nejde použít: " + ex.Message); return SaveAs(); }
            if (!Writable(Path.GetDirectoryName(path)))
            {   // síťová složka nebo disk jen pro čtení: do složky výstupů, bez chybového okna
                try { path = Versions.NextPath(Path.Combine(Output.Ensure(), Path.GetFileName(doc.Path)), Path.GetExtension(path)); }
                catch { return SaveAs(); }
            }
            string dir = Path.GetDirectoryName(path);
            bool beside = string.Equals(dir, Path.GetDirectoryName(Path.GetFullPath(doc.Path)), StringComparison.OrdinalIgnoreCase);
            return SaveTo(path, beside ? $"✓ Uloženo jako nová verze: {Path.GetFileName(path)} · původní {from} zůstal"
                                       : $"✓ Uloženo do {Path.GetFileName(dir)}\\{Path.GetFileName(path)} · původní {from} zůstal");
        }

        static bool Writable(string dir)
        {
            string probe = Path.Combine(dir, ".pb-" + Guid.NewGuid().ToString("N") + ".tmp");
            try { using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { } return true; }
            catch { return false; }
        }

        /// <summary>Uložit přes původní soubor: vlastní příkaz, ne Ctrl+S. Dosavadní obsah jde do Koše.</summary>
        void SaveOverCmd()
        {
            tool?.Commit();
            string path = doc.Original;
            if (path == null) return;
            string why = LossIfOver(path);
            if (why != null)
            {
                Dialogs.Ask(this, $"Přes „{Path.GetFileName(path)}“ uložit nejde.\n{why}\n\nCtrl+S uloží úpravy jako novou verzi vedle něj.", "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            SaveTo(path);
        }

        /// <summary>Nový obrázek do složky výstupů pod jménem ze šablony (PaintBoyPic-datum).</summary>
        bool SaveOut()
        {
            string path;
            try { path = Output.NewPath(DateTime.Now); }
            catch (Exception ex) { Status("Složka výstupů nejde vytvořit: " + ex.Message); return false; }
            if (!SaveTo(path, "✓ Uloženo: " + Output.FolderName + "\\" + Path.GetFileName(path))) return false;
            doc.AutoNamed = true;
            return true;
        }

        public bool SaveAs()
        {
            tool?.Commit();
            string fmt = Settings.Str("save.format");
            int idx = Math.Max(0, Array.IndexOf(ImageIO.SaveExt, "." + fmt));
            string name = doc.Path != null ? Path.GetFileNameWithoutExtension(doc.Path) : Output.Name(Settings.Str("out.name"), DateTime.Now);
            string FullName(FileDialog f) => ImageIO.CanSave(f.FileName) ? f.FileName : f.FileName + ImageIO.SaveExt[Math.Max(0, Math.Min(ImageIO.SaveExt.Length - 1, f.FilterIndex - 1))];
            // „foto 24.12.2026“: příponu doplňuje až Paint-Boy, takže se na existující soubor musí zeptat sám (okno Windows zná jen jméno bez ní)
            string agreed = null;
            bool Free(FileDialog f)
            {
                string p = FullName(f);
                if (p == f.FileName || p == agreed || !File.Exists(p)) return true;
                if (Dialogs.Ask(this, $"„{Path.GetFileName(p)}“ už existuje. Nahradit ho?\n\n{OldGoes(p)}", "Uložit obrázek", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return false;
                agreed = p;
                return true;
            }
            using (var d = new SaveFileDialog { Filter = ImageIO.SaveFilter, FilterIndex = idx + 1, FileName = name, AddExtension = true, OverwritePrompt = true,
                InitialDirectory = doc.Path != null && !Output.IsTemporary(doc.Path) ? Path.GetDirectoryName(doc.Path) : OutFolderOr("folder.save"), Title = "Uložit obrázek" })
            {
                d.FileOk += (s, e) => e.Cancel = !Free(d);             // Ne = okno zůstane otevřené a jméno jde změnit
                if (Dialogs.Common(d, this) != DialogResult.OK || !Free(d)) return false;
                string path = FullName(d);
                Settings.Set("save.format", Path.GetExtension(path).TrimStart('.').ToLowerInvariant().Replace("jpeg", "jpg").Replace("tiff", "tif"));
                Settings.Set("folder.save", Path.GetDirectoryName(path));
                if (!SaveTo(path)) return false;
                doc.AutoNamed = false;      // jméno zvolil uživatel: dál se ukládá jen na Ctrl+S
                return true;
            }
        }

        static bool SamePath(string a, string b)
        {
            try { return a != null && b != null && string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); } catch { return false; }
        }

        static string OldGoes(string path) => Tidy.HasBin(path) ? "Původní obsah půjde do Koše." : "Původní obsah zůstane vedle pod jiným jménem (Koš tu není nebo je vypnutý).";

        /// <summary>Zapíše obrázek na cestu. Cizí obsah, který by se tím přepsal (originál, soubor vybraný v Uložit jako, vlastní soubor
        /// změněný mezitím jiným programem), jde do Koše; kde Koš není, zůstane vedle jako jméno_puvodni-datum.</summary>
        public bool SaveTo(string path, string toast = null)
        {
            try
            {
                bool mine = doc.Own && SamePath(path, doc.Path) && doc.Stamp.Matches(path);
                string backup = File.Exists(path) && !mine
                    ? Output.NextPath(Path.GetDirectoryName(Path.GetFullPath(path)), $"{Path.GetFileNameWithoutExtension(path)}_puvodni-{DateTime.Now:yyyyMMdd-HHmmss}", Path.GetExtension(path)) : null;
                string note = ImageIO.Save(doc.Bmp, path, Settings.Int("jpeg.quality"), backup, Settings.Bool("save.info") ? doc.Info : null)
                    ? null : $"bez údajů fotky (datum, přístroj), {Path.GetExtension(path).TrimStart('.').ToUpperInvariant()} je neudrží";
                if (backup != null && File.Exists(backup))
                    note = (Tidy.Recycle(new[] { backup }) && !File.Exists(backup) ? "původní obsah je v Koši" : "původní obsah zůstal jako " + Path.GetFileName(backup)) + (note != null ? " · " + note : "");
                doc.Path = path; doc.Own = true; doc.Stamp = FileStamp.Of(path); doc.MarkSaved(); doc.Scratch = false;
                Recovery.Discard(); autosaved = doc.Version; outSaved = doc.Version;
                Settings.AddRecent(path);
                UpdateTitle();
                Status($"Uloženo: {Path.GetFileName(path)} ({new FileInfo(path).Length / 1024.0:0.#} kB)" + (note != null ? " · " + note : ""));
                stSave.Text = "✓ Uloženo"; stSave.ToolTipText = path + " · klik otevře složku";
                canvas.Toast(toast ?? "✓ Uloženo: " + (doc.AutoNamed ? Output.FolderName + "\\" : "") + Path.GetFileName(path) + (note != null ? " · " + note : ""));
                return true;
            }
            catch (Exception ex)
            {
                Dialogs.Ask(this, $"Uložení se nepovedlo:\n{ex.Message}\n\nObrázek zůstal otevřený a neuložený. Zkus ho uložit jinam: Soubor → Uložit jako.", "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        // ---- otázka na uložení ----
        /// <summary>Neuložené změny: Ano = uložit, Ne = zahodit (den jde vrátit), Zrušit = nic. Vrací true, když se smí pokračovat.</summary>
        public bool AskSave()
        {
            tool?.Commit();
            if (doc == null) return true;
            if (!doc.Dirty) return true;
            var r = Dialogs.Ask(this, SaveQuestion(), "Paint-Boy", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return false;
            if (r != DialogResult.No) return Save();
            Discarded.Keep(Raster.Copy(doc.Bmp, doc.Bounds), doc.Path ?? doc.Original, doc.Title);
            return true;
        }

        /// <summary>Otázka přesně říká, co udělá Ano (kam a pod jakým jménem) a co Ne.</summary>
        string SaveQuestion()
        {
            string q;
            if (doc.Path == null) q = Settings.Bool("out.quick") ? $"Tenhle obrázek ještě není uložený.\n\nUložit ho do složky {Output.FolderName}?" : "Tenhle obrázek ještě není uložený.\n\nUložit ho?";
            else if (doc.Own) q = $"Uložit změny v souboru „{doc.Title}“?";
            else if (SavesOver) q = $"Uložit změny přes soubor „{doc.Title}“? {OldGoes(doc.Path)}";
            else
            {
                string next = null; try { next = Path.GetFileName(VersionPath()); } catch { }      // otázka se položí bez jména nové verze
                q = $"Uložit úpravy obrázku „{doc.Title}“?\n\nAno = nová verze{(next != null ? " „" + next + "“" : "")}, původní soubor zůstane, jak je.";
            }
            return q + (Discarded.On ? $"\nNe = zahodit ({Discarded.Hours} hodin půjde vrátit: Soubor → Vrátit zahozený obrázek)." : "\nNe = zahodit.");
        }

        // ---- vrátit zahozený obrázek ----
        ToolStripMenuItem discardedMenu;

        void FillDiscarded()
        {
            var list = Discarded.List();
            foreach (var old in discardedMenu.DropDownItems.Cast<ToolStripItem>().ToList()) old.Dispose();
            discardedMenu.DropDownItems.Clear();
            foreach (var e in list) { var x = e; discardedMenu.DropDownItems.Add(new ToolStripMenuItem(e.Label, null, (s, a) => { RestoreDiscarded(x); RefreshCommands(); })); }
            discardedMenu.Enabled = list.Count > 0;
            discardedMenu.ToolTipText = list.Count > 0 ? null : Discarded.On ? $"Obrázky zahozené odpovědí Ne se tu drží {Discarded.Hours} hodin" : "Vypnuto v nastavení";
        }

        void UndiscardCmd()
        {
            var e = Discarded.List().FirstOrDefault();
            if (e == null) { Status(Discarded.On ? $"Žádný zahozený obrázek (drží se {Discarded.Hours} hodin, nejvýš {Discarded.Max})" : "Odkládání zahozených obrázků je vypnuté (Nastavení)"); return; }
            RestoreDiscarded(e);
        }

        /// <summary>Obrázek ze zálohy (po pádu, zahozený): patří k původnímu souboru, takže Ctrl+S uloží novou verzi vedle něj i s údaji fotky.</summary>
        static Doc Reopened(Bitmap b, string original)
        {
            if (original == null || !File.Exists(original)) return new Doc(b) { Recovered = true };
            int frames = 1; PhotoInfo info = null;
            try { ImageIO.Load(original, out _, out frames, out info).Dispose(); } catch { frames = 0; }      // nejde přečíst: přepsat ho pak nejde (LossIfOver)
            return new Doc(b, original) { Recovered = true, Frames = frames, Info = info };
        }

        bool RestoreDiscarded(Discarded.Entry e)
        {
            try
            {
                var b = ImageIO.Load(e.Image, out _);            // dřív než otázka: její „Ne“ odkládá další obrázek a nejstarší z pěti maže
                if (!(doc.Scratch && doc.Untouched) && !AskSave()) { b.Dispose(); return false; }
                SetDoc(Reopened(b, e.Original));
                e.Remove();
                autosaved = -1;
                UpdateTitle();
                Status($"Vrácený obrázek z {e.Time:H:mm} · je neuložený, Ctrl+S ho uloží");
                return true;
            }
            catch (Exception ex) { Dialogs.Ask(this, "Zahozený obrázek se nepodařilo otevřít:\n" + ex.Message, "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
        }
    }
}
