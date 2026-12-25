// Pravé tlačítko na nakreslený objekt (Ondřej 2026-12-10, volba 3a): malá nabídka Upravit, Kopie vedle, Do popředí, Smazat.
// Jen u výběru a nástrojů objektů; u tužky, gumy, výplně a kapátka zůstává pravé tlačítko barvou 2 jako v Malování.
// Objekty jsou v obrázku jako pixely: „Do popředí“ objekt nakreslí znovu navrch; smazat a upravit jde jen to, přes co se nekreslilo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PaintBoy.Core;

namespace PaintBoy.UI
{
    sealed partial class MainForm
    {
        public sealed class ObjAction
        {
            public string Id, Text, Icon, Keys, Why;
            public bool Enabled, Line;                      // Line = nad položkou je čára
            public Action Run;
        }

        /// <summary>Nejvyšší objekt pod bodem (i když přes něj později něco kreslilo); konec u kroku přes celý obrázek.</summary>
        Step ObjectStepAt(PointF p)
        {
            var h = doc.History;
            for (int j = h.Pos - 1; j >= 0; j--)
            {
                var s = h.Steps[j];
                if (s.Whole) break;
                if (s.Obj is Model.Obj o && o.Hit(p)) return s;
            }
            return null;
        }

        bool Covered(Step s)
        {
            var h = doc.History; int i = -1;
            for (int j = 0; j < h.Pos; j++) if (h.Steps[j] == s) { i = j; break; }
            if (i < 0) return false;
            for (int j = i + 1; j < h.Pos; j++) if (h.Steps[j].Area.IntersectsWith(s.Area)) return true;
            return false;
        }

        /// <summary>Co jde s objektem pod bodem udělat (zkouška volá přímo, nabídka z toho vzniká). Prázdné = pod bodem nic není.</summary>
        public List<ObjAction> ObjectActions(PointF p)
        {
            var list = new List<ObjAction>();
            if (doc == null || tool is BrushTool || tool is HighlighterTool || tool is FillTool || tool is PickerTool) return list;
            if (tool is SelectTool st && st.HasSelection) return list;
            string dup = cmds["duplicate"].KeyText;
            if (tool is ObjTool ot && ot.Live != null && ot.Live.Hit(p))
            {
                var o = ot.Live; bool marked = Writing?.HasTextSelection == true;
                if (Writing != null)
                {
                    void Text(string id, string text, bool on) => list.Add(new ObjAction { Id = "text-" + id, Text = text, Icon = cmds[id].Icon, Keys = cmds[id].KeyText, Enabled = on, Why = on ? null : "nejdřív text označ (tažením myší nebo Shift+šipky)", Run = cmds[id].Run });
                    Text("cut", "Vyjmout text", marked); Text("copy", "Kopírovat text", marked); Text("paste", "Vložit text", true); Text("selectall", "Označit všechen text", true);
                }
                list.Add(new ObjAction { Id = "dup", Text = "Kopie vedle", Icon = "duplicate", Keys = dup, Enabled = true, Line = Writing != null, Run = () => { ot.DuplicateLive(); Status("Kopie – táhni ji na místo"); } });
                list.Add(new ObjAction { Id = "front", Text = "Do popředí", Icon = "front", Enabled = false, Why = "rozdělaný objekt je navrchu" });
                list.Add(new ObjAction { Id = "delete", Line = true, Text = marked ? "Smazat označený text" : "Smazat", Icon = "cancel", Keys = "Del", Enabled = true,
                    Run = () => { ot.Delete(); Status(marked ? "Označený text smazán · Ctrl+Z ho vrátí" : $"Smazáno: {o.Kind.ToLowerInvariant()}"); } });
                return list;
            }
            var s = ObjectStepAt(p);
            if (!(s?.Obj is Model.Obj obj)) return list;
            bool reopen = doc.History.CanReopen(s), covered = Covered(s);
            list.Add(new ObjAction { Id = "edit", Text = "Upravit", Icon = "text", Enabled = reopen, Why = reopen ? null : "přes objekt se už kreslilo",
                Run = () => ReopenStep(s) });
            list.Add(new ObjAction { Id = "dup", Text = "Kopie vedle", Icon = "duplicate", Keys = dup, Enabled = ToolFor(obj) != null, Run = () => CopyObject(obj, 12, false) });
            bool canFront = covered && !(obj is Model.SpotlightObj) && ToolFor(obj) != null;
            list.Add(new ObjAction { Id = "front", Text = "Do popředí", Icon = "front", Enabled = canFront,
                Why = !covered ? "už je navrchu" : obj is Model.SpotlightObj ? "zvýraznění oblasti by ztmavilo dvakrát" : null,
                Run = () => CopyObject(obj, 0, true) });
            list.Add(new ObjAction { Id = "delete", Line = true, Text = "Smazat", Icon = "cancel", Keys = "Del", Enabled = reopen, Why = reopen ? null : "přes objekt se už kreslilo – vrátí ho Ctrl+Z",
                Run = () => { if (ReopenStep(s) && tool is ObjTool t2) { t2.Delete(); Status($"Smazáno: {obj.Kind.ToLowerInvariant()}"); } } });
            return list;
        }

        /// <summary>Kopie objektu jako nový živý objekt; navrch = na stejném místě a hned položit (nakreslí se přes pozdější kroky).</summary>
        void CopyObject(Model.Obj o, float offset, bool front)
        {
            var t = ToolFor(o);
            if (t == null) return;
            tool?.Commit();
            var c = o.Clone();
            if (offset != 0) c.Move(offset, offset);
            SelectTool(t);
            t.Adopt(c);
            if (front) { t.Commit(); Status($"Do popředí: {o.Kind.ToLowerInvariant()} je nakreslený znovu navrch (Ctrl+Z vrátí)"); }
            else Status($"Kopie: {o.Kind.ToLowerInvariant()} – táhni ji na místo, Esc položí");
        }

        public ContextMenuStrip LastObjectMenu { get; private set; }

        /// <summary>Pravé tlačítko na plátně: nad objektem ukáže nabídku a vrátí true (nástroj pak klik nedostane).</summary>
        bool ObjectMenu(PointF p, Point view)
        {
            var acts = ObjectActions(p);
            if (acts.Count == 0) return false;
            var m = new ContextMenuStrip { Renderer = Renderer, ImageScalingSize = new Size(Ui.S(16), Ui.S(16)), ShowItemToolTips = true };
            foreach (var a in acts)
            {
                var it = new ToolStripMenuItem(a.Text, Glyphs.Get(a.Icon, Ui.S(16))) { Enabled = a.Enabled, ShortcutKeyDisplayString = a.Keys, ToolTipText = a.Why };
                var act = a;
                it.Click += (s, e) => { act.Run?.Invoke(); canvas.Invalidate(); RefreshCommands(); };
                if (a.Line) m.Items.Add(new ToolStripSeparator());
                m.Items.Add(it);
            }
            m.Closed += (s, e) => { if (LastObjectMenu == m) LastObjectMenu = null; BeginInvoke(new Action(m.Dispose)); };
            LastObjectMenu = m;
            m.Show(canvas, view);
            return true;
        }
    }
}
