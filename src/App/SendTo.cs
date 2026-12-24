// „Odeslat do“ v Průzkumníku: zástupce „Paint-Boy – upravit“ ve složce SendTo přihlášeného uživatele. Přidává a odebírá ho uživatel
// zaškrtnutím v Nastavení; jiné soubory v té složce Paint-Boy nečte ani nemění (dohoda řady Boy: každý program jen své zástupce).
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace PaintBoy.App
{
    static class SendTo
    {
        public const string LinkName = "Paint-Boy – upravit.lnk";
        /// <summary>Zkoušky mají vlastní složku, ať nesahají na skutečnou nabídku.</summary>
        public static string FolderForTests;
        static bool Windows => Environment.OSVersion.Platform == PlatformID.Win32NT;

        static string Folder
        {
            get
            {
                if (FolderForTests != null) return FolderForTests;
                string p = Windows ? Environment.GetFolderPath(Environment.SpecialFolder.SendTo) : "";
                return p.Length > 0 && Directory.Exists(p) ? p : null;
            }
        }

        public static string LinkPath => Folder == null ? null : Path.Combine(Folder, LinkName);
        public static bool Available => Windows && Folder != null;
        /// <summary>Je v nabídce a vede na tenhle program? Složka se mohla přesunout (jiné písmeno flashky).</summary>
        public static bool On => Available && File.Exists(LinkPath) && string.Equals(Target(), System.Windows.Forms.Application.ExecutablePath, StringComparison.OrdinalIgnoreCase);

        public static void Set(bool on)
        {
            if (!Available) throw new IOException("Nabídka Odeslat do tady není.");
            if (!on) { if (File.Exists(LinkPath)) File.Delete(LinkPath); return; }
            string exe = System.Windows.Forms.Application.ExecutablePath;
            var link = (IShellLinkW)new ShellLink();
            try
            {
                link.SetPath(exe); link.SetWorkingDirectory(Path.GetDirectoryName(exe)); link.SetIconLocation(exe, 0);
                link.SetDescription("Otevře vybrané obrázky v Paint-Boyi (každý ve vlastním okně)");
                ((IPersistFile)link).Save(LinkPath, true);
            }
            finally { Marshal.FinalReleaseComObject(link); }
        }

        /// <summary>Kam zástupce vede; null = nejde přečíst.</summary>
        public static string Target()
        {
            if (!Available || !File.Exists(LinkPath)) return null;
            object link = null;
            try
            {
                link = new ShellLink();
                ((IPersistFile)link).Load(LinkPath, 0);
                var sb = new StringBuilder(1024);
                ((IShellLinkW)link).GetPath(sb, sb.Capacity, IntPtr.Zero, 4);
                return sb.ToString();
            }
            catch { return null; }
            finally { if (link != null) Marshal.FinalReleaseComObject(link); }
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int max, IntPtr findData, uint flags);
            void GetIDList(out IntPtr idl);
            void SetIDList(IntPtr idl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int max);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int max);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int max);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out short key);
            void SetHotkey(short key);
            void GetShowCmd(out int cmd);
            void SetShowCmd(int cmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int max, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
            void Resolve(IntPtr hwnd, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
        }
    }
}
