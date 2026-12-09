// Panel historie vpravo: všechny kroky; klik skočí na krok, vrácené kroky jsou šedé, zahozenou větev jde obnovit.
using System;
using System.Drawing;
using System.Windows.Forms;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed class HistoryPanel : Panel
    {
        readonly MainForm F;
        readonly ListBox list = new ListBox();
        readonly Label head = new Label();
        Doc doc;

        // řádek seznamu: index kroku (0 = původní obrázek), nebo -1 = zahozená větev, -2 = uvolněné kroky
        sealed class Row { public int Pos; public string Text; public string Icon; }

        public HistoryPanel(MainForm f)
        {
            F = f;
            Width = Ui.S(200);
            BackColor = Theme.Chrome;
            Padding = new Padding(Ui.S(1), 0, 0, 0);
            head.Text = "Historie (F8)";
            head.Dock = DockStyle.Top;
            head.Height = Ui.S(24);
            head.Font = Ui.Bold;
            head.ForeColor = Theme.Ink2;
            head.Padding = new Padding(Ui.S(6), Ui.S(4), 0, 0);
            list.Dock = DockStyle.Fill;
            list.BorderStyle = BorderStyle.None;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = Ui.S(22);
            list.IntegralHeight = false;
            list.BackColor = Theme.Paper;
            list.DrawItem += DrawRow;
            list.MouseClick += (s, e) => Pick(list.IndexFromPoint(e.Location));
            list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Pick(list.SelectedIndex); };
            Controls.Add(list);
            Controls.Add(head);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 0, 0, 0, Height);
        }

        public void Bind(Doc d) { doc = d; Refresh_(); }

        public void Refresh_()
        {
            if (doc == null) return;
            var h = doc.History;
            list.BeginUpdate();
            list.Items.Clear();
            if (h.Dropped > 0) list.Items.Add(new Row { Pos = -2, Text = $"… {h.Dropped} nejstarších kroků uvolněno (paměť)" });
            list.Items.Add(new Row { Pos = 0, Text = doc.Path != null ? "Otevřený obrázek" : "Začátek", Icon = "open" });
            for (int i = 0; i < h.Steps.Count; i++) list.Items.Add(new Row { Pos = i + 1, Text = h.Steps[i].Label, Icon = h.Steps[i].Icon });
            if (h.HasAbandoned) list.Items.Add(new Row { Pos = -1, Text = $"↶ Zahozená větev: {h.Abandoned.Count} kroků – obnovit", Icon = "history" });
            list.EndUpdate();
            int cur = h.Pos + (h.Dropped > 0 ? 1 : 0);
            if (cur < list.Items.Count) list.TopIndex = Math.Max(0, cur - list.ClientSize.Height / list.ItemHeight + 2);
            head.Text = $"Historie · {h.Pos}/{h.Steps.Count} (F8)";
            list.Invalidate();
        }

        void Pick(int index)
        {
            if (index < 0 || index >= list.Items.Count || doc == null) return;
            var r = (Row)list.Items[index];
            if (r.Pos == -2) return;
            F.CurrentTool?.Commit();
            if (r.Pos == -1) { F.Commands["restore"].Run(); return; }
            doc.History.JumpTo(r.Pos);
            F.Status(r.Pos == 0 ? "Zpět na začátek; kroky jsou šedé a jdou vrátit kliknutím" : $"Krok {r.Pos}: {r.Text}");
            F.Canvas.Focus();
        }

        void DrawRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var r = (Row)list.Items[e.Index];
            int pos = doc?.History.Pos ?? 0;
            bool current = r.Pos == pos, undone = r.Pos > pos;
            var g = e.Graphics;
            using (var b = new SolidBrush(current ? Theme.AccentSoft : Theme.Paper)) g.FillRectangle(b, e.Bounds);
            if (current) using (var p = new SolidBrush(Theme.Accent)) g.FillRectangle(p, e.Bounds.X, e.Bounds.Y, Ui.S(3), e.Bounds.Height);
            var ink = r.Pos < 0 ? Theme.Accent : undone ? Theme.Ink3 : Theme.Ink;
            int x = e.Bounds.X + Ui.S(8);
            if (r.Icon != null && Glyphs.Has(r.Icon)) { g.DrawImage(Glyphs.Get(r.Icon, Ui.S(16), ink), x, e.Bounds.Y + (e.Bounds.Height - Ui.S(16)) / 2); }
            x += Ui.S(22);
            string num = r.Pos > 0 ? r.Pos + ". " : "";
            var font = current ? Ui.Bold : Ui.Font;
            TextRenderer.DrawText(g, num + r.Text, font, new Rectangle(x, e.Bounds.Y, e.Bounds.Right - x - Ui.S(4), e.Bounds.Height), ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
