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
        public static Bitmap Load(string path, out string note) => Load(path, out note, out _, out _);

        /// <summary>Totéž; frames = kolik snímků má soubor (animace, vícestránkový TIFF) – načte se první. info = údaje fotky k zachování.</summary>
        public static Bitmap Load(string path, out string note, out int frames, out PhotoInfo info)
        {
            note = null; frames = 1;
            byte[] data = File.ReadAllBytes(path);
            info = PhotoInfo.Read(data);
            try
            {
                using (var ms = new MemoryStream(data))
                using (var img = Image.FromStream(ms, true, true))
                {
                    try { frames = img.GetFrameCount(new FrameDimension(img.FrameDimensionsList[0])); } catch { }      // formát bez snímků = jeden obraz
                    if (frames > 1) note = $"soubor má {frames} snímků, otevřen první; původní soubor se nepřepíše";
                    else if (info.Deep) note = "soubor má 16 bitů na barvu, Paint-Boy pracuje s 8; původní soubor se nepřepíše";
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
            catch { }      // poškozený údaj o otočení: obrázek zůstane, jak je
        }

        /// <summary>Uloží podle přípony. Obraz se nejdřív celý zakóduje v paměti a pak bezpečně vymění na disku (SafeFile). backup: kam odložit
        /// dosavadní obsah cíle (null = zahodit; tak se přepisuje jen soubor, který Paint-Boy sám založil). info: údaje fotky, které mají zůstat.
        /// Vrací false, když údaje fotky měly zůstat a v souboru nejsou (BMP a GIF je neumí, poškozené se nedají složit).</summary>
        public static bool Save(Bitmap b, string path, int jpegQuality, string backup = null, PhotoInfo info = null)
        {
            var data = Encode(b, Path.GetExtension(path).ToLowerInvariant(), jpegQuality);
            bool infoKept = true;
            if (info != null && info.Any) { var with = info.Embed(data, b.Width, b.Height); infoKept = with.Length > data.Length; data = with; }
            lock (saveGate) SafeFile.Write(path, data, backup);
            return infoKept;
        }

        static readonly object saveGate = new object();     // ukládání v pozadí a Ctrl+S do stejného souboru se nesmí potkat

        /// <summary>Obrázek jako obsah souboru daného typu (přípona s tečkou); neznámá přípona = PNG.</summary>
        public static byte[] Encode(Bitmap b, string ext, int jpegQuality)
        {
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
                Raster.SameDpi(out_, b);
                using (var ms = new MemoryStream())
                {
                    if (codec != null) out_.Save(ms, codec, ep); else out_.Save(ms, fmt);
                    return ms.ToArray();
                }
            }
            finally
            {
                if (own) out_.Dispose();
                ep?.Dispose();
            }
        }

        /// <summary>Proč se naposled nic nevložilo: prázdno, schránku drží jiný program, nebo obrázek nejde přečíst.</summary>
        public static string ClipboardProblem { get; private set; }
        const string Held = "Schránku právě drží jiný program – zkus to za chvíli znovu";

        /// <summary>Obrázek ze schránky: PNG (zachová průhlednost), bitmapa, nebo zkopírovaný soubor. Null = důvod je v ClipboardProblem.</summary>
        public static Bitmap FromClipboard(out string source)
        {
            source = null; ClipboardProblem = "Ve schránce není obrázek";
            IDataObject d;
            try { d = Clipboard.GetDataObject(); }                       // Windows to samy zkoušejí jednu sekundu
            catch { ClipboardProblem = Held; return null; }
            if (d == null) return null;
            try
            {
                if (d.GetDataPresent("PNG") && d.GetData("PNG") is MemoryStream ms)
                    using (var img = Image.FromStream(ms)) { source = "PNG"; return ToArgb(img); }
            }
            catch (Exception ex) { ClipboardProblem = "Obrázek ze schránky se nepodařilo přečíst: " + ex.Message; }
            try
            {
                if (Clipboard.ContainsImage())
                    using (var img = Clipboard.GetImage()) if (img != null) { source = "obrázek"; return ToArgb(img); }
            }
            catch (Exception ex) { ClipboardProblem = "Obrázek ze schránky se nepodařilo přečíst: " + ex.Message; }
            try
            {
                if (Clipboard.ContainsFileDropList())
                    foreach (string f in Clipboard.GetFileDropList())
                        if (IsImagePath(f) && File.Exists(f)) { source = Path.GetFileName(f); return Load(f, out _); }
            }
            catch (Exception ex) { ClipboardProblem = "Obrázek ze schránky se nepodařilo přečíst: " + ex.Message; }
            return null;
        }

        /// <summary>Text ze schránky; null = žádný tam není nebo ji drží jiný program (důvod je v ClipboardProblem).</summary>
        public static string ClipboardText()
        {
            ClipboardProblem = "Ve schránce není text";
            try { return Clipboard.ContainsText() ? Clipboard.GetText() : null; }
            catch { ClipboardProblem = Held; return null; }
        }

        /// <summary>Dá text do schránky; false = drží ji jiný program a zůstalo v ní, co tam bylo.</summary>
        public static bool TextToClipboard(string s)
        {
            try { Clipboard.SetDataObject(new DataObject(DataFormats.UnicodeText, s), true, 6, 120); return true; }
            catch { return false; }      // volající to řekne ve stavovém řádku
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
            catch { }      // schránku drží jiný program; důvod řekne až FromClipboard při vložení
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
            if (Environment.OSVersion.Platform == PlatformID.Win32NT) { flat.Dispose(); ms.Dispose(); }      // Windows už mají vlastní kopii; velký snímek by jinak zůstal v paměti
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
