// Soubory a schránka: načtení (GDI+, záložně WIC z Windows), uložení přes dočasný soubor, PNG výchozí.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace PaintBoy.Core
{
    static class ImageIO
    {
        public const string OpenFilter =
            "Obrázky (PNG, JPG, BMP, GIF, TIFF, ICO, WebP…)|*.png;*.jpg;*.jpeg;*.jpe;*.jfif;*.bmp;*.dib;*.gif;*.tif;*.tiff;*.ico;*.webp;*.heic;*.heif;*.jxr;*.wdp|Všechny soubory|*.*";
        public const string SaveFilter =
            "PNG – bez ztráty kvality (*.png)|*.png|JPEG – fotky, menší soubor (*.jpg)|*.jpg;*.jpeg|BMP (*.bmp)|*.bmp|GIF – 256 barev (*.gif)|*.gif|TIFF (*.tif)|*.tif;*.tiff";
        public static readonly string[] SaveExt = { ".png", ".jpg", ".bmp", ".gif", ".tif" };
        static readonly string[] imageExt = { ".png", ".jpg", ".jpeg", ".jpe", ".jfif", ".bmp", ".dib", ".gif", ".tif", ".tiff", ".ico", ".webp", ".heic", ".heif", ".jxr", ".wdp" };

        public static bool IsImagePath(string p) => p != null && imageExt.Contains(Path.GetExtension(p).ToLowerInvariant());
        public static bool CanSave(string p) => p != null && new[] { ".png", ".jpg", ".jpeg", ".jpe", ".jfif", ".bmp", ".dib", ".gif", ".tif", ".tiff" }.Contains(Path.GetExtension(p).ToLowerInvariant());

        /// <summary>Načte obrázek do 32 bpp (soubor nezůstane otevřený). note: poznámka pro stavový řádek.</summary>
        public static Bitmap Load(string path, out string note) => Load(path, out note, out _);

        /// <summary>Totéž; frames = kolik snímků má soubor (animace, vícestránkový TIFF) – načte se první.</summary>
        public static Bitmap Load(string path, out string note, out int frames)
        {
            note = null; frames = 1;
            byte[] data = File.ReadAllBytes(path);
            try
            {
                using (var ms = new MemoryStream(data))
                using (var img = Image.FromStream(ms, true, true))
                {
                    try { frames = img.GetFrameCount(new FrameDimension(img.FrameDimensionsList[0])); } catch { }
                    if (frames > 1) note = $"soubor má {frames} snímků, otevřen první";
                    var b = ToArgb(img);
                    ApplyExifOrientation(img, b);
                    return b;
                }
            }
            catch (Exception e) when (!(e is IOException) && !(e is UnauthorizedAccessException))
            {
                var b = Wic.TryLoad(data);
                if (b != null) { note = "načteno přes kodeky Windows"; return b; }
                throw new InvalidDataException("Tento formát se nepodařilo přečíst: " + Path.GetFileName(path), e);
            }
        }

        public static Bitmap ToArgb(Image img)
        {
            var b = new Bitmap(img.Width, img.Height, Raster.Fmt);
            float dx = img.HorizontalResolution, dy = img.VerticalResolution;
            b.SetResolution(dx > 1 && dx < 10000 ? dx : 96, dy > 1 && dy < 10000 ? dy : 96);
            using (var g = Graphics.FromImage(b))
            {
                g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(img, new Rectangle(0, 0, img.Width, img.Height), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel);
            }
            return b;
        }

        static void ApplyExifOrientation(Image img, Bitmap b)
        {
            if (!img.PropertyIdList.Contains(0x0112)) return;
            try
            {
                int o = BitConverter.ToUInt16(img.GetPropertyItem(0x0112).Value, 0);
                var t = o switch
                {
                    2 => RotateFlipType.RotateNoneFlipX, 3 => RotateFlipType.Rotate180FlipNone, 4 => RotateFlipType.Rotate180FlipX,
                    5 => RotateFlipType.Rotate90FlipX, 6 => RotateFlipType.Rotate90FlipNone, 7 => RotateFlipType.Rotate270FlipX,
                    8 => RotateFlipType.Rotate270FlipNone, _ => RotateFlipType.RotateNoneFlipNone
                };
                if (t != RotateFlipType.RotateNoneFlipNone) b.RotateFlip(t);
            }
            catch { }
        }

        /// <summary>Uloží podle přípony. Zapisuje do dočasného souboru a teprve pak nahradí cíl. backup: kam odložit dosavadní obsah
        /// cíle (null = zahodit; tak se přepisuje jen soubor, který Paint-Boy sám založil).</summary>
        public static void Save(Bitmap b, string path, int jpegQuality, string backup = null)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            Bitmap out_ = b; bool own = false;
            ImageFormat fmt; EncoderParameters ep = null; ImageCodecInfo codec = null;
            bool opaque = Raster.IsOpaque(b);
            switch (ext)
            {
                case ".jpg": case ".jpeg": case ".jpe": case ".jfif":
                    out_ = Raster.To24(b, Color.White); own = true; fmt = ImageFormat.Jpeg;
                    codec = ImageCodecInfo.GetImageEncoders().FirstOrDefault(c => c.FormatID == ImageFormat.Jpeg.Guid);
                    ep = new EncoderParameters(1);
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)Math.Max(10, Math.Min(100, jpegQuality)));
                    break;
                case ".bmp": case ".dib":
                    if (opaque) { out_ = Raster.To24(b, Color.White); own = true; }
                    fmt = ImageFormat.Bmp; break;
                case ".gif":
                    out_ = Quantize.To8bpp(b); own = true; fmt = ImageFormat.Gif; break;
                case ".tif": case ".tiff":
                    fmt = ImageFormat.Tiff; break;
                default:
                    if (opaque) { out_ = Raster.To24(b, Color.White); own = true; }
                    fmt = ImageFormat.Png; break;
            }
            try
            {
                lock (saveGate) Write(out_, b, path, fmt, codec, ep, backup);
            }
            finally
            {
                if (own) out_.Dispose();
                ep?.Dispose();
            }
        }

        static readonly object saveGate = new object();     // ukládání v pozadí a Ctrl+S do stejného souboru se nesmí potkat

        static void Write(Bitmap out_, Bitmap b, string path, ImageFormat fmt, ImageCodecInfo codec, EncoderParameters ep, string backup)
        {
            Raster.SameDpi(out_, b);
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            string tmp = Path.Combine(dir, "." + Path.GetFileName(path) + ".pbtmp");
            try
            {
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                {
                    if (codec != null) out_.Save(fs, codec, ep); else out_.Save(fs, fmt);
                }
                if (!File.Exists(path)) File.Move(tmp, path);
                else
                    try { File.Replace(tmp, path, backup, true); }
                    catch (IOException)
                    {   // svazek, který výměnu souboru neumí (některé síťové a výměnné disky): hotový dočasný soubor přes cíl zkopírovat
                        if (backup != null && !File.Exists(backup)) File.Copy(path, backup);      // bez zálohy se cizí obsah nepřepíše
                        File.Copy(tmp, path, true);
                        File.Delete(tmp);
                    }
            }
            catch
            {   // nepovedené uložení po sobě nesmí nechat dočasný soubor (plný disk, zamčený cíl, cíl je složka)
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                throw;
            }
        }

        /// <summary>Obrázek ze schránky: PNG (zachová průhlednost), bitmapa, nebo zkopírovaný soubor.</summary>
        public static Bitmap FromClipboard(out string source)
        {
            source = null;
            IDataObject d;
            try { d = Clipboard.GetDataObject(); } catch { return null; }
            if (d == null) return null;
            try
            {
                if (d.GetDataPresent("PNG") && d.GetData("PNG") is MemoryStream ms)
                    using (var img = Image.FromStream(ms)) { source = "PNG"; return ToArgb(img); }
            }
            catch { }
            try
            {
                if (Clipboard.ContainsImage())
                    using (var img = Clipboard.GetImage()) if (img != null) { source = "obrázek"; return ToArgb(img); }
            }
            catch { }
            try
            {
                if (Clipboard.ContainsFileDropList())
                    foreach (string f in Clipboard.GetFileDropList())
                        if (IsImagePath(f) && File.Exists(f)) { source = Path.GetFileName(f); return Load(f, out _); }
            }
            catch { }
            return null;
        }

        public static bool ClipboardHasImage()
        {
            try
            {
                if (Clipboard.ContainsImage()) return true;
                var d = Clipboard.GetDataObject();
                if (d != null && d.GetDataPresent("PNG")) return true;
                if (Clipboard.ContainsFileDropList())
                    foreach (string f in Clipboard.GetFileDropList()) if (IsImagePath(f)) return true;
            }
            catch { }
            return false;
        }

        /// <summary>Do schránky jako bitmapa (Office, Teams, maily) i jako PNG (zachová průhlednost).</summary>
        public static void ToClipboard(Bitmap b)
        {
            var data = new DataObject();
            var flat = Raster.To24(b, Color.White);
            data.SetData(DataFormats.Bitmap, true, flat);
            var ms = new MemoryStream();
            b.Save(ms, ImageFormat.Png);
            data.SetData("PNG", false, ms);
            Clipboard.SetDataObject(data, true, 6, 120);
        }
    }

    /// <summary>Záložní čtení přes kodeky Windows (WebP, HEIC, JPEG XR). WPF se načte až při prvním použití.</summary>
    static class Wic
    {
        public static Bitmap TryLoad(byte[] data)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return null;
            try { return Decode(data); } catch { return null; }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static Bitmap Decode(byte[] data)
        {
            using (var ms = new MemoryStream(data))
            {
                var dec = System.Windows.Media.Imaging.BitmapDecoder.Create(ms,
                    System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                    System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                var src = new System.Windows.Media.Imaging.FormatConvertedBitmap(dec.Frames[0],
                    System.Windows.Media.PixelFormats.Bgra32, null, 0);
                int w = src.PixelWidth, h = src.PixelHeight;
                var px = new byte[w * h * 4];
                src.CopyPixels(px, w * 4, 0);
                var b = new Bitmap(w, h, Raster.Fmt);
                var bd = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, Raster.Fmt);
                for (int y = 0; y < h; y++)
                    System.Runtime.InteropServices.Marshal.Copy(px, y * w * 4, bd.Scan0 + y * bd.Stride, w * 4);
                b.UnlockBits(bd);
                double dpi = dec.Frames[0].DpiX;
                if (dpi > 1 && dpi < 10000) b.SetResolution((float)dpi, (float)dec.Frames[0].DpiY);
                return b;
            }
        }
    }
}
