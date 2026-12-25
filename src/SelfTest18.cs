// Zkouška 1.3: okno na monitoru s jiným měřítkem se přestaví (UI/MainForm.Scale.cs), vypadá jako čerstvě spuštěné a nic rozdělaného
// se neztratí. Skutečnou zprávu Windows zkouší MixedScale (SelfTest14.cs) přepnutím měřítka obrazovky v CI.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        /// <summary>Vnitřek okna, jak je na obrazovce, bez polohy myši, dobíhajícího oznámení a s dopočítaným počtem barev.
        /// V Mono i bez lišt: jejich výšku a mezery počítá pokaždé jinak.</summary>
        static Bitmap WindowPixels()
        {
            var screen = Screen.PrimaryScreen.Bounds; Cursor.Position = new Point(screen.Right - 1, screen.Bottom - 1);      // tlačítko pod myší je zvýrazněné
            F.Activate(); F.Canvas.Focus(); for (int i = 0; i < 4; i++) { Pump(); System.Threading.Thread.Sleep(30); }
            typeof(Canvas).GetField("toast", Hidden).SetValue(F.Canvas, null); F.CountColorsNow();
            ((ToolStripItem)typeof(MainForm).GetField("stPos", Hidden).GetValue(F)).Text = ""; F.Refresh(); Pump();
            var r = F.RectangleToScreen(F.ClientRectangle); var b = Raster.New(r.Width, r.Height, Color.White);
            using (var g = Graphics.FromImage(b))
            {
                if (!ScreenBlt(g, r)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                if (!IsWin) foreach (var s in F.Controls.OfType<ToolStrip>()) g.FillRectangle(Brushes.White, s.Bounds);
            }
            return b;
        }

        /// <summary>Které tlačítko horní lišty je zvýrazněné, i když na něm myš není (má být žádné).</summary>
        static string LitButton()
        {
            var i = F.Bar.Items.Cast<ToolStripItem>().FirstOrDefault(x => x.Selected);
            return i == null ? "" : $"{i.Text}{i.ToolTipText} v {F.Bar.RectangleToScreen(i.Bounds)}, myš {Cursor.Position}, pod myší {(F.Bar.RectangleToScreen(i.Bounds).Contains(Cursor.Position) ? "ano" : "NE")}";
        }

        /// <summary>Kolik bodů se liší a kde; prázdný text = nic.</summary>
        static string Difference(Bitmap a, Bitmap b)
        {
            if (a.Size != b.Size) return $"velikost {a.Size} × {b.Size}";
            int n = 0; var box = Rectangle.Empty; uint[] p = Raster.Read(a, Raster.Bounds(a), out int stride), q = Raster.Read(b, Raster.Bounds(b), out _);
            for (int y = 0; y < a.Height; y++)
                for (int x = 0; x < a.Width; x++)
                    if (((p[y * stride + x] ^ q[y * stride + x]) & 0xFFFFFF) != 0) box = n++ == 0 ? new Rectangle(x, y, 1, 1)
                        : Rectangle.Union(box, new Rectangle(x, y, 1, 1));
            return n == 0 ? "" : $"{n} bodů v {box}";
        }

        /// <summary>Každá položka každého seznamu na lištách se vejde a má stejné písmo jako popisky vedle. Vyvolá volby všech nástrojů.</summary>
        static void ListsFit(string what)
        {
            var bad = new System.Collections.Generic.List<string>(); int n = 0; string id = F.CurrentTool.Id;
            foreach (var t in F.Tools.ToList())
            {
                Use(t.Id); Application.RaiseIdle(EventArgs.Empty);
                foreach (var c in F.Controls.OfType<ToolStrip>().SelectMany(s => s.Items.OfType<ToolStripComboBox>()).Where(c => c.Available))
                {
                    n++; int room = c.ComboBox.ClientSize.Width - Ui.BarWidth - Ui.S(4);
                    if (c.DropDownStyle == ComboBoxStyle.DropDown && !c.Focused && c.SelectionLength > 0) bad.Add($"{t.Id}: označený text „{c.Text}“");
                    if (c.Font.Name != Ui.Font.Name ||
                        Math.Abs(c.Font.Size - Ui.Font.Size) > 0.01f) bad.Add($"{t.Id}: písmo {c.Font.Name} {c.Font.Size} místo {Ui.Font.Size}");
                    foreach (var i in c.Items)
                    {
                        int w = TextRenderer.MeasureText(i.ToString(), c.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
                        if (w > room) bad.Add($"{t.Id}: „{i}“ {w} > {room}");
                    }
                }
            }
            Use(id);
            Need($"seznamy na lištách při {what}: písmo jako popisky, každá položka se vejde celá a text není označený", bad.Count == 0 && n > 40,
                $"{n} seznamů; {string.Join(" · ", bad.Distinct().Take(8))}");
        }

        static void Rescaling()
        {
            const Keys C = Keys.Control, S = Keys.Shift;
            float was = Ui.Scale; int Items() => F.Commands.Values.Sum(c => c.Items.Count);
            void Scene()
            {
                F.NewBlank(520, 300, Color.White); Use("rect"); Drag(new PointF(20, 20), new PointF(120, 90)); F.CurrentTool.Commit(); Use("arrow");
                F.Status(F.CurrentTool.Hint); F.Canvas.SetZoom(1); Pump();
            }
            Scene();
            using (var before = WindowPixels())
            {
                Use("text"); Click(new PointF(40, 150)); Type("Rozepsaný text"); Press(C | S | Keys.Left);
                var live = Text; int steps = D.History.Pos, items = Items(), box = F.ToolBox.Width, bar = F.Bar.Height, side = F.History.Width;
                ulong pic = Raster.Hash(D.Bmp);
                var sw = Stopwatch.StartNew(); F.Rescale(was * 1.5f); times["prestavba_ms"] = sw.Elapsed.TotalMilliseconds; Pump();
                bool kept = F.CurrentTool.Id == "text" && F.CurrentTool.Editing && Text == live && Text.Selected == "text" && D.History.Pos == steps &&
                    Raster.Hash(D.Bmp) == pic && F.Canvas.Zoom == 1;
                Type("popisek"); string typed = Text.Text; Press(C | Keys.Z); Press(C | Keys.Z);
                Need("jiné měřítko: rozepsaný text, označení, historie, nástroj i zoom zůstanou a jde psát dál", kept && typed == "Rozepsaný popisek" &&
                    Text.Text == "Rozepsaný text", $"{kept} | {typed} | {Text?.Text}");
                bool Bigger(int now, int old) => Math.Abs(now - old * 1.5) <= 3;
                Need("jiné měřítko: lišta, panel nástrojů a historie jsou o polovinu větší",
                    Math.Abs(F.ToolBox.Width - 1.5 * was * (9 + 30 * F.ToolBox.Columns)) <= 3 && (!IsWin || Bigger(F.Bar.Height, bar)) &&
                    Bigger(F.History.Width, side), $"panel {box} → {F.ToolBox.Width} ({F.ToolBox.Columns} sl.), lišta {bar} → {F.Bar.Height}, historie {side} → {F.History.Width}");
                var dead = F.Commands.Values.SelectMany(c => c.Items).Where(i => i.IsDisposed).ToList();
                Need("jiné měřítko: příkazy ovládají jen nové nabídky a tlačítka", Items() <= items && dead.Count == 0 &&
                    F.Commands["undo"].Items.OfType<ToolStripButton>().Any(b => b.Owner == F.Bar && b.Enabled),
                    $"{items} → {Items()}, uvolněných {dead.Count}");
                F.CurrentTool.Commit(); ShotWindow("okno-150.png"); ListsFit("150 %");
                F.ShowShortcuts(); Pump(); int drop = F.ShortcutsPanel.Width; F.LastDropDown.Close(); Pump();
                F.Rescale(was); Pump();
                F.ShowShortcuts(); Pump(); int small = F.ShortcutsPanel.Width; F.LastDropDown.Close(); Pump();
                Need("jiné měřítko: panel Zkratky se staví ve stejné velikosti jako okno", Bigger(drop, small), $"{small} → {drop}");
                Scene();
                using (var after = WindowPixels())
                {
                    string d = Difference(before, after); Need("jiné měřítko: po návratu je okno na bod stejné jako předtím", d == "", d);
                    if (d != "")
                    {
                        before.Save(System.IO.Path.Combine(dir, "prestavba-pred.png")); after.Save(System.IO.Path.Combine(dir, "prestavba-po.png"));
                    }
                }
            }
            int gdi = 0, user = 0;
            for (int i = 0; i < 12; i++)
            {
                F.Rescale(was * (i % 3 == 0 ? 1.25f : i % 3 == 1 ? 1.75f : 1f)); Pump();
                if (i == 5 || i == 11)
                {
                    for (int k = 0; k < 3; k++) { GC.Collect(); GC.WaitForPendingFinalizers(); } Pump(); int g = GuiObjects(0), u = GuiObjects(1);
                    if (i == 11 && IsWin) Need("jiné měřítko: dvanáct přestaveb nenechá v paměti stará okna", g - gdi <= 12 && u - user <= 12,
                        $"GDI {gdi} → {g}, USER {user} → {u}"); gdi = g; user = u;
                }
            }
            F.Rescale(was); D.MarkSaved(); Pump();
        }
    }
}
