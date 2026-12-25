// Obrázek ven z okna: tisk (na stránku, dlouhý na víc stránek), náhled tisku, přetažení do Outlooku či Teams; průběžná záloha a obnova po pádu.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed partial class MainForm
    {
        // ---- tisk ----
        void PrintCmd(bool preview)
        {
            tool?.Commit();
            Bitmap img;
            using (var part = Sel?.CopyContent() ?? Raster.Copy(doc.Bmp, doc.Bounds)) img = Raster.To24(part, Color.White);      // průhledné = papír, ovladače tiskáren průhlednost neumějí
            try
            {
                int sent = 0;
                using (var pd = PrintJob(img, doc.Title, doc.Dpi, () => sent++))
                {
                    int pages = PrintLayout.Pages(img, doc.Dpi, PageRoom(pd.DefaultPageSettings)).Count;
                    if (preview)
                        using (var d = new PrintPreviewDialog { Document = pd, UseAntiAlias = true, Width = Ui.S(900), Height = Ui.S(700), ShowIcon = false })
                        {
                            d.PrintPreviewControl.Columns = Math.Min(3, pages); d.PrintPreviewControl.Rows = pages > 3 ? 2 : 1;
                            Dialogs.Show(d, this);
                        }
                    else
                        using (var d = new PrintDialog { Document = pd, UseEXDialog = true, AllowSomePages = pages > 1 })
                        {
                            if (pages > 1) { var p = pd.PrinterSettings; p.MinimumPage = p.FromPage = 1; p.MaximumPage = p.ToPage = pages; }
                            if (Dialogs.Common(d, this) != DialogResult.OK) return;
                            pd.Print();
                            Status($"Odesláno na tiskárnu: {pd.PrinterSettings.PrinterName}" + (sent > 1 ? $" ({sent} {(sent < 5 ? "strany" : "stran")})" : ""));
                        }
                }
            }
            catch (Exception ex) { Dialogs.Ask(this, "Tisk se nepovedl:\n" + ex.Message, "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            finally { img.Dispose(); }
        }

        /// <summary>Tisková úloha. Na stránky se obrázek rozloží až podle tiskárny a papíru, které člověk vybral.</summary>
        internal static PrintDocument PrintJob(Bitmap img, string title, float dpi, Action printed)
        {
            var pd = new PrintDocument { DocumentName = title };
            pd.DefaultPageSettings.Landscape = PrintLayout.Landscape(img.Size);
            List<PrintLayout.Page> pages = null; int next = 0, last = 0;
            pd.BeginPrint += (s, e) => pages = null;                    // tisk z náhledu jde znovu od začátku
            pd.PrintPage += (s, e) =>
            {
                if (pages == null)
                {
                    pages = PrintLayout.Pages(img, dpi, PageRoom(e.PageSettings));
                    var p = e.PageSettings.PrinterSettings; bool some = p.PrintRange == PrintRange.SomePages;
                    next = some ? Math.Max(0, Math.Min(p.FromPage, pages.Count) - 1) : 0; last = some ? Math.Max(next, Math.Min(p.ToPage, pages.Count) - 1) : pages.Count - 1;
                }
                var g = e.Graphics;
                if (!pd.PrintController.IsPreview) g.TranslateTransform(-e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY);      // tiskárna začíná až za okrajem, na který nedosáhne
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;      // jen náhled: tiskárna dostane obrázek v jeho bodech a zvětší si ho sama
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(img, pages[next].Place, pages[next].Part, GraphicsUnit.Pixel);
                printed?.Invoke();
                e.HasMorePages = next++ < last;
            };
            return pd;
        }

        /// <summary>Místo pro obrázek na stránce: okraj aspoň takový, kam tiskárna dosáhne ze všech stran.</summary>
        static RectangleF PageRoom(PageSettings p)
        {
            RectangleF page = p.Bounds, can = p.PrintableArea; float w = Math.Min(page.Width, page.Height), h = Math.Max(page.Width, page.Height);      // PrintableArea je vždy na výšku
            float edge = Math.Max(PrintLayout.Margin, Math.Max(Math.Max(can.X, can.Y), Math.Max(w - can.Right, h - can.Bottom)));
            return RectangleF.Inflate(page, -Math.Min(edge, w / 4), -Math.Min(edge, w / 4));
        }

        // ---- přetažení ven ----
        bool draggingOut, dragArmed;
        Point dragFrom;

        ToolStripButton DragOutButton()
        {
            var b = new ToolStripButton
            {
                Image = Glyphs.Get("dragout", Glyphs.IconSize), DisplayStyle = ToolStripItemDisplayStyle.Image, AutoSize = false, Size = new Size(Ui.S(28), Ui.S(26)),
                ToolTipText = "Přetáhni do Outlooku, Teams nebo složky (obrázek PNG; s výběrem jen výběr)", AccessibleName = "Přetáhnout obrázek ven",
            };
            b.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { dragArmed = true; dragFrom = e.Location; } };
            b.MouseMove += (s, e) =>
            {
                if (!dragArmed) return;
                var d = SystemInformation.DragSize;
                if (Math.Abs(e.X - dragFrom.X) > d.Width / 2 || Math.Abs(e.Y - dragFrom.Y) > d.Height / 2) { dragArmed = false; DragOut(); }
            };
            b.MouseUp += (s, e) =>
            {
                if (dragArmed) Status("Tlačítko chyť a táhni do Outlooku, Teams nebo do složky – přenese obrázek jako PNG");
                dragArmed = false;
            };
            return b;
        }

        /// <summary>Soubor PNG pro přetažení: vlastní podsložka v TEMP, aby měl čisté jméno; starší než den se uklidí.</summary>
        internal static string DragFile(Bitmap b, string title)
        {
            string root = Path.Combine(Path.GetTempPath(), "PaintBoy-tazeni");
            try
            {
                if (Directory.Exists(root))
                    foreach (var d in Directory.GetDirectories(root))
                        if (Directory.GetCreationTime(d) < DateTime.Now.AddDays(-1)) Directory.Delete(d, true);
            }
            catch { }      // staré dočasné soubory uklidí příští tažení
            string dir = Path.Combine(root, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(dir);
            string name = string.Concat((Path.GetFileNameWithoutExtension(title ?? "") ?? "").Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim();
            if (name.Length == 0 || name == "Bez názvu") name = "Obrázek " + DateTime.Now.ToString("yyyy-MM-dd HHmmss");
            string path = Path.Combine(dir, name + ".png");
            b.Save(path, ImageFormat.Png);
            return path;
        }

        void DragOut()
        {
            tool?.Commit();
            var b = Sel?.CopyContent() ?? Raster.Copy(doc.Bmp, doc.Bounds);
            try
            {
                string path = DragFile(b, doc.Title);
                var data = new DataObject();
                data.SetData(DataFormats.FileDrop, new[] { path });
                data.SetData(DataFormats.Bitmap, true, Raster.To24(b, Color.White));
                var ms = new MemoryStream(); b.Save(ms, ImageFormat.Png);
                data.SetData("PNG", false, ms);
                draggingOut = true;
                var r = DoDragDrop(data, DragDropEffects.Copy);
                Status(r == DragDropEffects.None ? "Přetažení zrušeno" : $"Přetaženo: {Path.GetFileName(path)} ({b.Width} × {b.Height})");
            }
            catch (Exception ex) { Status("Přetažení se nepovedlo: " + ex.Message); }
            finally { draggingOut = false; b.Dispose(); }
        }

        // ---- průběžná záloha a obnova po pádu ----
        Timer autosaveTimer;
        int autosaved;

        void StartAutosave()
        {
            int sec = Settings.Int("recovery.sec");
            if (sec <= 0 || opt.ProbeFile != null) return;
            autosaveTimer = new Timer { Interval = Math.Max(5, sec) * 1000 };
            autosaveTimer.Tick += (s, e) => Autosave();
            autosaveTimer.Start();
        }

        /// <summary>Zapíše zálohu, když je obrázek neuložený a od minula změněný (ne uprostřed tahu myší).</summary>
        public bool Autosave()
        {
            if (doc == null || !doc.Dirty || doc.Version == autosaved && !Recovery.Failed) return false;
            if (MouseButtons != MouseButtons.None || (tool?.Busy ?? false)) return false;
            if (!Recovery.SaveAsync(Raster.Copy(doc.Bmp, doc.Bounds), doc.Path, doc.Title)) return false;
            autosaved = doc.Version;
            return true;
        }

        internal void OfferRecovery()
        {
            var list = Recovery.Orphans();
            if (list.Count == 0) return;
            var e = list[0];
            string what = (e.Title ?? "Bez názvu") + ", " + e.Time.ToString("d. M. H:mm");
            string more = list.Count > 1 ? $"\n\n(Ve složce obnovy je ještě {list.Count - 1} starší záloha: {Recovery.Dir})" : "";
            var r = Dialogs.Ask(this, $"Paint-Boy minule skončil bez uložení práce: {what}.\n\nAno = otevřít zálohu (pak ji ulož)\nNe = zálohu smazat\nZrušit = nechat na příště{more}",
                "Paint-Boy – obnova po pádu", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return;
            if (r == DialogResult.No) { Recovery.Remove(e); return; }
            if (!(doc.Scratch && doc.Untouched) && !AskSave()) return;
            try
            {
                var b = ImageIO.Load(e.Image, out _);
                var d = Reopened(b, e.Original);
                SetDoc(d);
                Recovery.Remove(e);
                autosaved = -1;
                Autosave();
                UpdateTitle();
                Status("Obnovená práce z " + e.Time.ToString("d. M. H:mm") + " · Ctrl+S ji uloží" + (d.Path != null ? " jako novou verzi vedle " + Path.GetFileName(d.Path) : ""));
            }
            catch (Exception ex) { Dialogs.Ask(this, "Zálohu se nepodařilo otevřít:\n" + ex.Message, "Paint-Boy", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
    }
}
