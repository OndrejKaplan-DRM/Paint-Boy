// Zkouška 1.1.2 jen v CI: ukládání na skutečný síťový disk a na svazky FAT32 a exFAT (jako flashka). Hlídá, že starý obsah se nikdy
// neztratí: je v Koši (ověřeno počtem položek v Koši), nebo zůstal vedle. Disky připraví build.yml a předá v PAINTBOY_DISKY.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        [StructLayout(LayoutKind.Sequential)] struct BinInfo { public int Size; public long Bytes, Items; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string root, ref BinInfo info);
        static long InBin(string disk) { var b = new BinInfo { Size = Marshal.SizeOf(typeof(BinInfo)) }; return SHQueryRecycleBin(disk, ref b) == 0 ? b.Items : 0; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        /// <summary>Co by se bez pojistky stalo na disku bez Koše: 1 = Windows smažou natrvalo bez dotazu, 2 = zeptají se, 3 = opravdu do Koše,
        /// 0 = soubor zůstane.</summary>
        static int ShellAlone(string box)
        {
            string f = Path.Combine(box, "pokus.txt"), disk = Path.GetPathRoot(box); File.WriteAllText(f, "pokus"); long before = InBin(disk);
            var t = new System.Threading.Thread(() => Tidy.ShellDelete(f + "\0\0")) { IsBackground = true }; t.SetApartmentState(System.Threading.ApartmentState.STA); t.Start();
            for (int i = 0; i < 40 && t.IsAlive; i++) { Pump(); System.Threading.Thread.Sleep(100); }
            int res = t.IsAlive ? 2 : File.Exists(f) ? 0 : InBin(disk) > before ? 3 : 1;
            for (int i = 0; i < 20 && t.IsAlive; i++)
            {
                for (IntPtr h = IntPtr.Zero; (h = FindWindowEx(IntPtr.Zero, h, "#32770", null)) != IntPtr.Zero;) { GetWindowThreadProcessId(h, out uint pid); if (pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id) PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }
                Pump(); System.Threading.Thread.Sleep(100);
            }
            if (File.Exists(f)) try { File.Delete(f); } catch { }
            return res;
        }

        static void OtherDisks()
        {
            string list = Environment.GetEnvironmentVariable("PAINTBOY_DISKY");
            if (string.IsNullOrEmpty(list) || !IsWin) return;
            string name = Settings.Str("out.name"); int days = Settings.Int("out.keep.days"), count = Settings.Int("out.keep.count");
            var asked = new List<string>(); Dialogs.AskHook = (text, b) => { asked.Add(text); return DialogResult.Yes; };
            try
            {
                Settings.Set("out.name", "PaintBoyPic-{yyyyMMdd-HHmmss}"); Settings.Set("out.keep.days", 256); Settings.Set("out.keep.count", 256);
                var disks = list.Split(';').Select(d => (disk: d, off: false)).ToList();
                if (disks.Any(d => !d.disk.StartsWith(@"\\"))) disks.Add((disks.Last().disk, true));      // totéž s Košem vypnutým ve Windows
                foreach (var (disk, off) in disks)
                {
                    string box = Path.Combine(disk, "pb-" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.CreateDirectory(box);
                    string file = Path.Combine(box, "smlouva.png"), v2 = Path.Combine(box, "smlouva_v02.0.png"), old = Path.Combine(box, "PaintBoyPic-20250101-101010.png");
                    bool unc = disk.StartsWith(@"\\"); var drive = unc ? null : new DriveInfo(disk); bool local = !unc && drive.DriveType == DriveType.Fixed && !off;
                    string kind = unc ? "síťová složka" : drive.DriveType == DriveType.Network ? "síťový disk s písmenem" : "svazek " + drive.DriveFormat + (off ? " s vypnutým Košem" : "");
                    string bin = off ? Tidy.BinKey(disk) : null;
                    if (off) using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(bin)) k.SetValue("NukeOnDelete", 1);
                    var bad = new List<string>(); void Must(bool ok, string what) { if (!ok) bad.Add(what); }

                    using (var b = Raster.New(160, 100, Color.LightYellow)) ImageIO.Save(b, file, 90);
                    ulong h0 = FileHash(file); Must(Tidy.HasBin(file) == local, "poznání Koše");
                    F.Open(file, false); Scribble();
                    Must(F.Save() && SameAsFile(v2) && FileHash(file) == h0, "nová verze vedle originálu");
                    Scribble2(); Must(F.Save() && SameAsFile(v2) && Directory.GetFiles(box).Length == 2, "aktualizace vlastní verze");

                    F.Open(file, false); Scribble(); long bin0 = InBin(disk);
                    F.Commands["saveover"].Run(); Pump();
                    var kept = Directory.GetFiles(box, "smlouva_puvodni-*.png"); long bin1 = InBin(disk);
                    Must(SameAsFile(file) && FileHash(file) != h0, "přepsání originálu");
                    Must(local ? kept.Length == 0 && bin1 == bin0 + 1 && F.StatusText.Contains("Koši") : kept.Length == 1 && FileHash(kept[0]) == h0 && F.StatusText.Contains("zůstal jako"), "starý obsah po přepsání");
                    string status = F.StatusText;

                    File.Copy(file, old); File.SetLastWriteTime(old, new DateTime(2025, 1, 1));
                    int n = Tidy.Run(box, DateTime.Now); long bin2 = InBin(disk);
                    Must(local ? n == 1 && !File.Exists(old) && bin2 == bin1 + 1 : n == -1 && File.Exists(old), "úklid starých výstupů");
                    if (!local) times[(unc ? "sit" : off ? "vypnuty" : "sit_pismeno") + "_kos_primo"] = ShellAlone(box);
                    var files = Directory.GetFiles(box).Select(Path.GetFileName).ToList(); Must(!files.Any(x => x.EndsWith(".pbtmp")), "dočasné soubory");
                    Need($"ukládání, {kind}: originál zůstane, přepsaný obsah je {(local ? "opravdu v Koši" : "vedle (Koš tu není)")}, úklid {(local ? "do Koše" : "nic nesmaže")}", bad.Count == 0 && asked.Count == 0,
                        $"{(bad.Count > 0 ? "CHYBÍ: " + string.Join(", ", bad) + " · " : "")}Koš {bin0} → {bin1} → {bin2} · {status} · {string.Join(", ", files)}{(asked.Count > 0 ? " · otázky: " + string.Join(" | ", asked) : "")}");
                    if (off) using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(bin, true)) k.DeleteValue("NukeOnDelete", false);
                    F.NewBlank(100, 80, Color.White); D.MarkSaved();
                    try { Directory.Delete(box, true); } catch { }
                }
            }
            finally { Dialogs.AskHook = null; Settings.Set("out.name", name); Settings.Set("out.keep.days", days); Settings.Set("out.keep.count", count); }
        }
    }
}
