// Zkouška 1.1.3: program nesmí tvrdit, že se něco povedlo, když se to nepovedlo. Schránku drží jiný program (vzdálená plocha, správce hesel),
// záloha nemá kam zapsat, formát neudrží údaje fotky, původní soubor nejde přečíst.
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
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        static void Troubles()
        {
            BackupWithoutPlace();
            HeldClipboard();
            PhotoIntoPoorFormat();
            UnreadableOriginal();
        }

        static void BackupWithoutPlace()
        {
            string place = Path.Combine(dir, "zaloha-bez-mista"), home = Recovery.Dir, sub = Path.Combine(place, "obnova");
            if (Directory.Exists(place)) Directory.Delete(place, true);
            File.WriteAllText(place, "místo složky je tu soubor");
            Recovery.Shutdown(); Recovery.Init(sub);
            try
            {
                F.NewBlank(200, 150, Color.White); Scribble(); F.Status("nic");
                bool began = F.Autosave(), said = WaitFor(() => F.StatusText.Contains("záloha se nedaří zapsat")); string text = F.StatusText;
                F.Status("nic"); bool again = WaitFor(() => F.Autosave()); Thread.Sleep(200); Pump(); string later = F.StatusText; bool quiet = later == "nic";
                File.Delete(place);
                bool wrote = WaitFor(() => { F.Autosave(); return Directory.Exists(sub) && Directory.GetFiles(sub, "*.png").Length == 1; });
                WaitFor(() => !Recovery.Failed); bool rest = !F.Autosave();
                Need("záloha bez místa na disku: řekne se jednou a zkouší se dál i bez nové změny, dokud se nepovede", began && said && again && quiet &&
                    wrote && rest, $"{text} · {began} {said} {again} {quiet} ({later}) {wrote} {rest}");
            }
            finally { D.MarkSaved(); Recovery.Shutdown(); Recovery.Init(home); if (File.Exists(place)) File.Delete(place); }
        }

        [DllImport("user32.dll", SetLastError = true)] static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")] static extern bool CloseClipboard();

        /// <summary>Provede akci, zatímco schránku drží jiné vlákno. False = nepodařilo se ji zabrat.</summary>
        static bool WhileHeld(Action what)
        {
            bool held = false;
            using (var ready = new ManualResetEvent(false))
            using (var done = new ManualResetEvent(false))
            {
                var t = new Thread(() =>
                {
                    for (int i = 0; i < 40 && !(held = OpenClipboard(IntPtr.Zero)); i++) Thread.Sleep(50);
                    ready.Set(); done.WaitOne(60000);
                    if (held) CloseClipboard();
                }) { IsBackground = true };
                t.Start(); ready.WaitOne();
                try { if (held) what(); } finally { done.Set(); t.Join(); }
            }
            return held;
        }

        static ulong ClipHash() { using (var b = ImageIO.FromClipboard(out _)) return b == null ? 0 : Raster.Hash(b); }

        static void HeldClipboard()
        {
            if (!IsWin) return;
            ulong older; using (var b = Raster.New(77, 55, Color.Teal)) { ImageIO.ToClipboard(b); older = Raster.Hash(b); }
            var answers = new List<string>(); var hook = Dialogs.AskHook;
            Dialogs.AskHook = (text, buttons) => { answers.Add(text.Split('\n')[0]); return DialogResult.Cancel; };
            try
            {
                string done = null, toast = null, cut = null, paste = null, typed = null, saved = null; bool kept = false, whole = false, writing = false;
                bool held = WhileHeld(() =>
                {
                    F.NewBlank(220, 160, Color.White); Scribble();
                    F.DoneCmd(); done = F.StatusText; toast = F.Canvas.ToastText; saved = D.Path;
                    ulong before = Raster.Hash(D.Bmp);
                    Use("select"); Drag(new PointF(20, 20), new PointF(90, 80));
                    F.Commands["cut"].Run(); cut = F.StatusText; kept = Raster.Hash(D.Bmp) == before;
                    F.Commands["paste"].Run(); paste = F.StatusText; F.CurrentTool.Commit(); whole = Raster.Hash(D.Bmp) == before;
                    Use("text"); Click(new PointF(40, 40)); Type("abc");
                    Key(Keys.Control | Keys.V); typed = F.StatusText; writing = F.CurrentTool.Editing;
                });
                F.CurrentTool.Commit(); D.MarkSaved(); Pump();
                Need("schránka v držení jiného programu: Hotovo neřekne „Zkopírováno“, obrázek uloží a řekne obojí", held && done.StartsWith("NEZKOPÍROVÁNO") &&
                    done.Contains("uloženo") && toast.StartsWith("⚠") && saved != null && File.Exists(saved) && ClipHash() == older,
                    $"{held} · {done} · {toast}");
                Need("schránka v držení jiného programu: Vyjmout nic nesmaže a Vložit řekne proč", kept && whole && cut.StartsWith("NEZKOPÍROVÁNO") &&
                    paste.Contains("drží jiný program"), $"{kept} {whole} · {cut} · {paste}");
                Need("schránka v držení jiného programu: Ctrl+V při psaní textu nespadne a psaní pokračuje", writing && typed.Contains("drží jiný program"),
                    $"{writing} · {typed}");

                foreach (var e in Discarded.List()) e.Remove();
                F.NewBlank(150, 100, Color.White); Scribble(); answers.Clear(); F.HotkeyRegion = false;
                WhileHeld(() => { F.HotkeyCapture(); Pump(); });
                F.HotkeyRegion = true; Discarded.Wait(); var vs = SystemInformation.VirtualScreen; var left = Discarded.List();
                Need("výřez odmítnutý kvůli rozdělané práci a schránka v držení jiného programu: výřez jde vrátit", D.Width == 150 && answers.Count == 2 &&
                    left.Count == 1 && left[0].Width == vs.Width && left[0].Height == vs.Height,
                    $"{D.Width} · {string.Join(" | ", answers)} · {left.Count} {left.FirstOrDefault()?.Label}");
                foreach (var e in left) e.Remove();
                D.MarkSaved();

                F.NewBlank(220, 160, Color.White); Scribble(); F.DoneCmd();
                Need("po uvolnění schránky Hotovo zase kopíruje", F.StatusText.StartsWith("Hotovo: Zkopírováno a uloženo") && ClipHash() == Raster.Hash(D.Bmp),
                    F.StatusText);
            }
            finally { Dialogs.AskHook = hook; F.HotkeyRegion = true; }
        }

        /// <summary>JPEG s datem pořízení (nejmenší možný EXIF).</summary>
        static byte[] PhotoWithDate(Bitmap b, string date)
        {
            var jpg = ImageIO.Encode(b, ".jpg", 90); var t = new List<byte> { 0x49, 0x49, 0x2A, 0, 8, 0, 0, 0 };
            void Put(params int[] words) { foreach (int w in words) { t.Add((byte)w); t.Add((byte)(w >> 8)); } }
            Put(1, 0x8769, 4, 1, 0, 26, 0, 0, 0, 1, 0x9003, 2, 20, 0, 44, 0, 0, 0);
            t.AddRange(System.Text.Encoding.ASCII.GetBytes(date + "\0"));
            var seg = new List<byte> { 0xFF, 0xE1, (byte)((t.Count + 8) >> 8), (byte)(t.Count + 8) };
            seg.AddRange(System.Text.Encoding.ASCII.GetBytes("Exif\0\0")); seg.AddRange(t);
            return jpg.Take(2).Concat(seg).Concat(jpg.Skip(2)).ToArray();
        }

        static void PhotoIntoPoorFormat()
        {
            string photo = Path.Combine(dir, "dovolena.jpg"), bmp = Path.Combine(dir, "dovolena.bmp"), png = Path.Combine(dir, "dovolena.png");
            using (var b = Raster.New(120, 80, Color.SkyBlue)) File.WriteAllBytes(photo, PhotoWithDate(b, "2024:07:01 12:00:00"));
            foreach (var f in new[] { bmp, png }) if (File.Exists(f)) File.Delete(f);
            F.Open(photo, false); Scribble();
            bool a = F.SaveTo(png); string sa = F.StatusText; bool kept = PhotoInfo.Read(File.ReadAllBytes(png)).Taken == "2024:07:01 12:00:00";
            bool c = F.SaveTo(bmp); string sc = F.StatusText;
            Need("údaje fotky: PNG je udrží mlčky, BMP ne a uložení to řekne", a && c && kept && !sa.Contains("údajů") && sc.Contains("bez údajů fotky") &&
                sc.Contains("BMP"), $"{sa} · {sc}");
            D.MarkSaved();
        }

        static void UnreadableOriginal()
        {
            string file = Path.Combine(dir, "rozbity.png"); File.WriteAllText(file, "tohle není obrázek");
            foreach (var e in Discarded.List()) e.Remove();
            using (var b = Raster.New(90, 60, Color.Orange)) Discarded.Keep(Raster.Copy(b, new Rectangle(0, 0, 90, 60)), file, "rozbity.png");
            Discarded.Wait(); D.MarkSaved(); F.NewBlank(50, 50, Color.White); D.Scratch = true;
            F.Commands["undiscard"].Run(); Pump();
            var hook = Dialogs.AskHook; string asked = "";
            Dialogs.AskHook = (text, buttons) => { asked += text; return buttons == MessageBoxButtons.OK ? DialogResult.OK : DialogResult.Yes; };
            try { F.Commands["saveover"].Run(); Pump(); }
            finally { Dialogs.AskHook = hook; }
            Need("původní soubor, který nejde přečíst, se nepřepíše ani na výslovný příkaz", D.Width == 90 && File.ReadAllText(file) == "tohle není obrázek",
                asked.Replace("\n", " ") + " · " + F.StatusText);
            D.MarkSaved();
        }
    }
}
