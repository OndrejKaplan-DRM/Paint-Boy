// Okno na monitoru s jiným měřítkem (notebook 125 % a vedle monitor 100 %, připojení k doku, změna měřítka v Nastavení Windows).
// Windows by programu, který se o měřítko nestará, okno jen zvětšily nebo zmenšily jako obrázek: rozmazané písmo i to, co se
// kreslí. Paint-Boy se o něj stará sám (app.manifest: PerMonitorV2): lišty, panely a písma postaví znovu ve správné velikosti.
// Obrázek, historie, zvolený nástroj i rozepsaný text zůstanou, bod obrázku je při 100 % vždy jeden bod monitoru.
using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PaintBoy.UI
{
    sealed partial class MainForm
    {
        const int WM_DPICHANGED = 0x02E0;
        [StructLayout(LayoutKind.Sequential)] struct Edges { public int L, T, R, B; }
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);

        /// <summary>Kolikrát se okno od startu přestavělo (zkouška).</summary>
        internal int Rescales { get; private set; }

        static Size Smallest(float scale) => new Size((int)Math.Round(640 * scale), (int)Math.Round(420 * scale));

        /// <summary>Zpráva Windows: okno je na monitoru s jiným měřítkem. Přejde na velikost, kterou navrhnou (na nový monitor se tak vejde
        /// stejně), a hned potom se přestaví. False = okno se neřídí měřítkem monitoru (zkouška rozložení).</summary>
        bool MonitorScaleChanged(int dpi, IntPtr suggested)
        {
            if (Ui.Faked || dpi <= 0 || suggested == IntPtr.Zero) return false;
            var r = (Edges)Marshal.PtrToStructure(suggested, typeof(Edges));
            MinimumSize = Smallest(Math.Max(1f, dpi / 96f));        // dřív než velikost: menší monitor smí okno zmenšit
            SetWindowPos(Handle, IntPtr.Zero, r.L, r.T, r.R - r.L, r.B - r.T, 0x0004 | 0x0010);      // pořadí oken ani zaměření neměnit
            BeginInvoke(new Action(FitMonitor));
            return true;
        }

        /// <summary>Přestaví okno, když jeho měřítko neodpovídá monitoru. S otevřeným dialogem a během průvodce počká (zkusí se to zase,
        /// až bude okno aktivní).</summary>
        void FitMonitor()
        {
            if (IsDisposed || !IsHandleCreated || Dialogs.Open > 0 || tutorial != null && tutorial.Running) return;
            float scale = Ui.ScaleOf(Handle);
            if (scale > 0) Rescale(scale);
        }

        internal void Rescale(float scale)
        {
            scale = Math.Max(1f, scale);
            if (Math.Abs(scale - Ui.Scale) < 0.01f) return;
            bool typing = ContainsFocus; string saved = stSave.Text;
            if (typing) canvas.Focus();             // číslo rozepsané v liště voleb platí hned, dokud ta lišta je
            SuspendLayout();
            try
            {
                Ui.Use(scale);
                FreeDropDowns();
                var old = Controls.Cast<Control>().Where(c => c != canvas).ToList();
                foreach (var c in old) Controls.Remove(c);
                foreach (var c in cmds.Values) c.Items.Clear();
                tips.Clear();
                BuildUi();
                foreach (var c in old) c.Dispose();
            }
            finally { ResumeLayout(true); }
            MinimumSize = Smallest(Ui.Scale);
            canvas.Rescaled();
            hist.Bind(doc);
            opts.Show(tool); stHint.Text = transient ?? tool?.Hint; stSave.Text = saved;
            UpdateTitle(); RefreshInfo(); RefreshCommands();
            if (typing) canvas.Focus();
            PlainLists();
            Rescales++;
        }

        /// <summary>Windows v seznamech, do kterých jde psát (zoom, tloušťka), po změně velikosti nebo měřítka označí text, jako by ho někdo
        /// vybral. Dělají to i dodatečně, proto se to vrací hned po přestavbě a pak vždy, když okno nemá co dělat (OnIdle).</summary>
        void PlainLists()
        {
            foreach (Control c in Controls)
                if (c is ToolStrip strip)
                    foreach (ToolStripItem i in strip.Items)
                        if (i is ToolStripComboBox list && list.DropDownStyle == ComboBoxStyle.DropDown && list.ComboBox.IsHandleCreated && !list.Focused && list.SelectionLength > 0) list.SelectionLength = 0;
        }
    }
}
