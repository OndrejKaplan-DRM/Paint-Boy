// Dokument a historie kroků. Krok drží jen oblast, kterou změnil, a pixely druhého stavu (výměna při Zpět/Znovu).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace PaintBoy.Core
{
    /// <summary>Objekt, který jde z historie znovu otevřít k úpravě (šipka, text, bublina…).</summary>
    interface IReopenable
    {
        bool Hit(PointF p);
    }

    sealed class Step
    {
        public string Label, Icon;
        public Rectangle Area;          // změněná oblast obrazu
        public Bitmap Other;            // pixely druhého stavu: „před“, když je krok použitý; „po“, když je vrácený
        public bool Whole;              // krok mění celý obraz a jeho rozměr (ořez, otočení, velikost)
        public IReopenable Obj;         // upravitelný objekt (kopie), nebo null
        public long Bytes => Other == null ? 0 : 4L * Other.Width * Other.Height;
        public override string ToString() => Label;
    }

    /// <summary>Otisk souboru: čas, velikost a součet obsahu. Čas se na síťovém disku může posunout i beze změny, proto při jiném čase rozhoduje obsah.</summary>
    struct FileStamp
    {
        public DateTime Time; public long Length; public ulong Sum;

        public static FileStamp Of(string path)
        {
            try { var f = new System.IO.FileInfo(path); return f.Exists ? new FileStamp { Time = f.LastWriteTimeUtc, Length = f.Length, Sum = Hash(path) } : default; }
            catch { return default; }
        }

        /// <summary>Je na cestě pořád ten samý obsah?</summary>
        public bool Matches(string path)
        {
            if (Length == 0) return false;
            try
            {
                var f = new System.IO.FileInfo(path);
                return f.Exists && f.Length == Length && (f.LastWriteTimeUtc == Time || Hash(path) == Sum);
            }
            catch { return false; }
        }

        static ulong Hash(string path)
        {
            ulong h = 1469598103934665603UL;
            var buf = new byte[1 << 16]; var w = new ulong[buf.Length / 8];
            using (var f = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite))
                for (int n; (n = Fill(f, buf)) > 0;)
                {
                    if (n < buf.Length) Array.Clear(buf, n, buf.Length - n);
                    Buffer.BlockCopy(buf, 0, w, 0, buf.Length);
                    for (int i = 0; i < (n + 7) / 8; i++) { h ^= w[i]; h *= 1099511628211UL; h ^= h >> 29; }
                }
            return h;
        }

        static int Fill(System.IO.Stream f, byte[] buf)
        {
            int n = 0;
            while (n < buf.Length) { int k = f.Read(buf, n, buf.Length - n); if (k <= 0) break; n += k; }
            return n;
        }
    }

    sealed class Doc : IDisposable
    {
        public Bitmap Bmp { get; private set; }
        public string Path;
        public bool Scratch;            // prázdný obrázek po startu: první vložení ze schránky ho nahradí
        public float Dpi => Raster.Dpi(Bmp);
        public readonly History History;
        public event Action<Rectangle> Changed;     // Rectangle.Empty = celý obraz
        public event Action Resized;
        object savedMarker;

        /// <summary>Může mít průhledné pixely (plátno pak kreslí šachovnici). Počítá se při vzniku a po změně rozměru.</summary>
        public bool MayHaveAlpha { get; private set; }

        public Doc(Bitmap b, string path = null)
        {
            Bmp = b; Path = Original = path;
            MayHaveAlpha = !Raster.IsOpaque(b);
            History = new History(this);
            savedMarker = History.Marker;
        }

        public int Width => Bmp.Width;
        public int Height => Bmp.Height;
        public Rectangle Bounds => new Rectangle(0, 0, Bmp.Width, Bmp.Height);
        public bool Dirty => History.Marker != savedMarker || Recovered || Fresh;
        /// <summary>Obnovená kopie po pádu: je neuložená, i když nemá kroky historie.</summary>
        public bool Recovered;
        /// <summary>Výřez obrazovky: obsah, který nikde jinde není (ve schránce ani na disku), je neuložený hned, i bez úprav –
        /// při zavření nebo dalším výřezu se Paint-Boy zeptá (Ondřej 2026-12-10: „ani se mě to nezeptalo, jestli chci uložit ten předešlej“).</summary>
        public bool Fresh;
        /// <summary>Roste s každou změnou pixelů (průběžná záloha pozná, že je co ukládat).</summary>
        public int Version { get; private set; }
        public bool Untouched => Path == null && History.Steps.Count == 0;
        public string Title => Path == null ? "Bez názvu" : System.IO.Path.GetFileName(Path);
        public void MarkSaved() { savedMarker = History.Marker; Recovered = false; Fresh = false; }
        /// <summary>Uloženo v pozadí: platí stav historie z okamžiku, kdy vznikla kopie pro zápis.</summary>
        public void MarkSaved(object marker) { savedMarker = marker; Recovered = false; Fresh = false; }
        public object Marker => History.Marker;
        /// <summary>Cestu přidělil Paint-Boy ve složce výstupů (nový obrázek): smí se do ní ukládat bez ptaní.</summary>
        public bool AutoNamed;
        /// <summary>Soubor, ze kterého se obrázek otevřel (null = nový obrázek). Ctrl+S ho nepřepíše, uloží vedle něj novou verzi (1.0).</summary>
        public readonly string Original;
        /// <summary>Soubor na Path založil Paint-Boy z tohohle obrázku (výstup, nová verze, Uložit jako): další Ctrl+S ho aktualizuje.</summary>
        public bool Own;
        /// <summary>Otisk vlastního souboru po posledním uložení: když ho mezitím změnil jiný program, starý obsah jde do Koše.</summary>
        public FileStamp Stamp;
        /// <summary>Počet snímků v otevřeném souboru (animace, vícestránkový TIFF); otevřel se jen první, přes originál se proto neukládá.</summary>
        public int Frames = 1;
        /// <summary>Údaje otevřené fotky (datum pořízení, místo), které se vrátí do uloženého souboru; null = nový obrázek.</summary>
        public PhotoInfo Info;
        public void Touch(Rectangle r) { Version++; Changed?.Invoke(r); }

        internal void SetBitmap(Bitmap b)
        {
            Bmp = b;
            Version++;
            MayHaveAlpha = !Raster.IsOpaque(b);
            Resized?.Invoke();
            Changed?.Invoke(Rectangle.Empty);
        }

        /// <summary>Celý nový obraz (ořez, otočení, velikost) jako jeden krok historie.</summary>
        public void Replace(Bitmap b, string label, string icon)
        {
            History.PushWhole(label, icon, Bmp);
            SetBitmap(b);
        }

        public void Dispose()
        {
            History.Clear();
            Bmp?.Dispose();
        }
    }

    sealed class History
    {
        readonly Doc doc;
        readonly List<Step> steps = new List<Step>();
        readonly object baseMarker = new object();
        List<Step> abandoned;          // kroky zahozené novou akcí po návratu zpět (lze obnovit)
        int abandonedBase;
        public int Pos { get; private set; }
        public int Dropped { get; private set; }     // nejstarší kroky uvolněné kvůli paměti
        public event Action Changed;

        public History(Doc d) { doc = d; }

        public IReadOnlyList<Step> Steps => steps;
        public IReadOnlyList<Step> Abandoned => (IReadOnlyList<Step>)abandoned ?? Array.Empty<Step>();
        public object Marker => Pos == 0 ? baseMarker : steps[Pos - 1];
        public Step Top => Pos > 0 ? steps[Pos - 1] : null;
        public bool CanUndo => Pos > 0;
        public bool CanRedo => Pos < steps.Count;
        public long Bytes => steps.Sum(s => s.Bytes) + Abandoned.Sum(s => s.Bytes);
        public long BudgetBytes => (long)App.Settings.Int("history.mb") << 20;

        /// <summary>Začne krok nad oblastí: uloží pixely „před“. Kreslí se až potom.</summary>
        public Step Begin(string label, string icon, Rectangle area, IReopenable obj = null)
        {
            area.Intersect(doc.Bounds);
            var s = new Step { Label = label, Icon = icon, Area = area, Obj = obj };
            if (area.Width > 0 && area.Height > 0) s.Other = Raster.Copy(doc.Bmp, area);
            else s.Area = Rectangle.Empty;
            Push(s);
            return s;
        }

        public void PushWhole(string label, string icon, Bitmap before) =>
            Push(new Step { Label = label, Icon = icon, Whole = true, Other = before, Area = new Rectangle(0, 0, before.Width, before.Height) });

        void Push(Step s)
        {
            if (Pos < steps.Count)
            {
                DropAbandoned();
                abandoned = steps.GetRange(Pos, steps.Count - Pos);
                abandonedBase = Pos;
                steps.RemoveRange(Pos, steps.Count - Pos);
            }
            steps.Add(s);
            Pos++;
            Trim();
            Changed?.Invoke();
        }

        /// <summary>Rozšíří oblast posledního kroku; do zálohy doplní dosud nezměněné pixely.</summary>
        public void Grow(Step s, Rectangle need)
        {
            if (s != Top) throw new InvalidOperationException("Růst smí jen poslední krok.");
            need.Intersect(doc.Bounds);
            if (need.Width <= 0 || need.Height <= 0) return;
            if (s.Other == null) { s.Area = need; s.Other = Raster.Copy(doc.Bmp, need); return; }
            var u = Rectangle.Union(s.Area, need);
            if (u == s.Area) return;
            var buf = Raster.Copy(doc.Bmp, u);
            Raster.Put(buf, s.Other, s.Area.X - u.X, s.Area.Y - u.Y);
            s.Other.Dispose();
            s.Other = buf;
            s.Area = u;
        }

        /// <summary>Vrátí pixely „před“ do obrazu (živý objekt se pak nakreslí znovu); krok zůstává.</summary>
        public void Revert(Step s)
        {
            if (s.Other != null && !s.Whole) Raster.Put(doc.Bmp, s.Other, s.Area.X, s.Area.Y);
        }

        /// <summary>Zruší poslední krok úplně (prázdný text, Esc při kreslení); nevzniká zahozená větev.</summary>
        public void Cancel(Step s)
        {
            if (s == null || s != Top) return;
            Revert(s);
            steps.RemoveAt(Pos - 1);
            Pos--;
            s.Other?.Dispose();
            doc.Touch(s.Area);
            Changed?.Invoke();
        }

        /// <summary>Oznámí změnu popisku nebo obsahu posledního kroku (panel historie).</summary>
        public void Touched() => Changed?.Invoke();

        public void Undo() { if (CanUndo) { Swap(steps[Pos - 1]); Pos--; Changed?.Invoke(); } }
        public void Redo() { if (CanRedo) { Swap(steps[Pos]); Pos++; Changed?.Invoke(); } }

        public void JumpTo(int pos)
        {
            pos = Math.Max(0, Math.Min(steps.Count, pos));
            while (Pos > pos) { Swap(steps[Pos - 1]); Pos--; }
            while (Pos < pos) { Swap(steps[Pos]); Pos++; }
            Changed?.Invoke();
        }

        void Swap(Step s)
        {
            if (s.Whole)
            {
                var cur = doc.Bmp;
                doc.SetBitmap(s.Other);
                s.Other = cur;
                s.Area = new Rectangle(0, 0, cur.Width, cur.Height);
            }
            else if (s.Other != null)
            {
                var cur = Raster.Copy(doc.Bmp, s.Area);
                Raster.Put(doc.Bmp, s.Other, s.Area.X, s.Area.Y);
                s.Other.Dispose();
                s.Other = cur;
                doc.Touch(s.Area);
            }
        }

        public bool HasAbandoned => abandoned != null && abandoned.Count > 0;

        /// <summary>Obnoví kroky zahozené novou akcí: vrátí se k bodu odbočení a prohodí větve.</summary>
        public bool RestoreAbandoned()
        {
            if (!HasAbandoned || abandonedBase < 0 || abandonedBase > steps.Count) return false;
            JumpTo(abandonedBase);
            var newer = steps.GetRange(abandonedBase, steps.Count - abandonedBase);
            steps.RemoveRange(abandonedBase, newer.Count);
            steps.AddRange(abandoned);
            abandoned = newer.Count > 0 ? newer : null;
            JumpTo(steps.Count);
            return true;
        }

        /// <summary>Jde objekt kroku znovu otevřít? Jen když přes jeho oblast žádný pozdější krok nekreslil.</summary>
        public bool CanReopen(Step s)
        {
            int i = steps.IndexOf(s);
            if (i < 0 || i >= Pos || s.Obj == null || s.Whole || s.Other == null) return false;
            for (int j = i + 1; j < Pos; j++)
                if (steps[j].Whole || steps[j].Area.IntersectsWith(s.Area)) return false;
            return true;
        }

        /// <summary>Vyjme objekt z historie: vrátí pixely pod ním a krok odstraní; objekt se pak kreslí jako nový živý.</summary>
        public IReopenable Reopen(Step s)
        {
            if (!CanReopen(s)) return null;
            DropRedo();
            DropAbandoned();
            Raster.Put(doc.Bmp, s.Other, s.Area.X, s.Area.Y);
            doc.Touch(s.Area);
            steps.Remove(s);
            Pos--;
            s.Other.Dispose();
            s.Other = null;
            Changed?.Invoke();
            return s.Obj;
        }

        /// <summary>Nejvyšší objekt pod bodem, který jde znovu otevřít.</summary>
        public Step FindReopenable(PointF p)
        {
            for (int j = Pos - 1; j >= 0; j--)
            {
                var s = steps[j];
                if (s.Whole) break;
                if (s.Obj != null && s.Obj.Hit(p)) return CanReopen(s) ? s : null;
            }
            return null;
        }

        void DropRedo()
        {
            for (int j = Pos; j < steps.Count; j++) steps[j].Other?.Dispose();
            if (Pos < steps.Count) steps.RemoveRange(Pos, steps.Count - Pos);
        }

        void DropAbandoned()
        {
            if (abandoned != null) foreach (var s in abandoned) s.Other?.Dispose();
            abandoned = null;
        }

        void Trim()
        {
            long budget = BudgetBytes, total = Bytes;
            if (total <= budget) return;
            if (abandoned != null) { DropAbandoned(); total = Bytes; }
            while (total > budget && Pos > 1)
            {
                var s = steps[0];
                total -= s.Bytes;
                s.Other?.Dispose();
                steps.RemoveAt(0);
                Pos--;
                Dropped++;
                abandonedBase--;
            }
        }

        public void Clear()
        {
            foreach (var s in steps) s.Other?.Dispose();
            steps.Clear();
            DropAbandoned();
            Pos = 0;
        }
    }
}
