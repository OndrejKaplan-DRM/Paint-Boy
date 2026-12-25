// Údaje o obrázku v řádku palety: rozměr, DPI, velikost při tisku, počet barev (spočítá se 350 ms po poslední změně), soubor.
using System;
using System.IO;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed partial class MainForm
    {
        Timer infoTimer;
        int infoColors = -1, infoVersion = -1;
        bool infoAlpha;
        object infoDoc;

        /// <summary>Obnoví oba řádky údajů; počet barev se přepočítá s malým zpožděním, ať nebrzdí kreslení.</summary>
        public void RefreshInfo()
        {
            if (doc == null || palette == null) return;
            if (!ReferenceEquals(infoDoc, doc)) { infoDoc = doc; infoColors = -1; infoAlpha = false; infoVersion = -1; }
            long bytes = -1;
            if (doc.Path != null) try { var fi = new FileInfo(doc.Path); if (fi.Exists) bytes = fi.Length; } catch { }      // odpojený disk: údaj o velikosti se neukáže
            palette.SetInfo(ImageInfo.Size(doc, infoColors, infoAlpha), ImageInfo.File(doc, bytes), doc.Path ?? Output.Dir);
            if (infoVersion == doc.Version) return;
            if (infoTimer == null)
            {
                infoTimer = new Timer { Interval = 350 };
                infoTimer.Tick += (s, e) => { infoTimer.Stop(); CountColorsNow(); };
            }
            infoTimer.Stop(); infoTimer.Start();
        }

        /// <summary>Spočítá barvy hned (zkouška; jinak časovač).</summary>
        public void CountColorsNow()
        {
            if (doc == null || infoVersion == doc.Version) return;
            infoColors = Raster.CountColors(doc.Bmp, out infoAlpha);
            infoVersion = doc.Version;
            RefreshInfo();
        }

        public string InfoText => palette?.InfoText ?? "";
    }
}
