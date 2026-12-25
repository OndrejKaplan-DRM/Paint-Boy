// Údaje fotky, které mají přežít uložení (EXIF: datum pořízení, přístroj, místo): bez nich by se fotka po úpravě zařadila na jiné datum.
// Přenášejí se jen vyjmenované údaje. Zmenšený náhled a poznámky výrobce fotoaparátu nikdy: ukazovaly by obraz před úpravou
// (začerněné jméno by v náhledu zůstalo čitelné). Otočení je v pixelech, proto se zapisuje „na výšku tak, jak leží“ (1).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace PaintBoy.Core
{
    sealed class PhotoInfo
    {
        sealed class Tag { public int Id, Type, Count; public byte[] Value; }      // hodnota vždy v pořadí bajtů Intel

        readonly List<Tag> main = new List<Tag>(), exif = new List<Tag>(), gps = new List<Tag>();
        /// <summary>Víc než 8 bitů na barvu: Paint-Boy pracuje s 8, přes takový originál se proto neukládá.</summary>
        public bool Deep { get; private set; }
        public bool Any => main.Count + exif.Count + gps.Count > 0;
        public bool HasPlace => gps.Count > 0;
        /// <summary>Datum pořízení, jak je ve fotce („2023:04:17 08:30:00“), nebo null.</summary>
        public string Taken => Str(exif, 0x9003) ?? Str(exif, 0x9004) ?? Str(main, 0x0132);

        static string Str(List<Tag> l, int id)
        {
            var t = l.FirstOrDefault(x => x.Id == id && x.Type == 2);
            string s = t == null ? "" : Encoding.ASCII.GetString(t.Value).TrimEnd('\0', ' ');
            return s.Length > 0 ? s : null;
        }

        // popis, výrobce, model, datum, autor, práva, hodnocení a popisky z Průzkumníka
        static readonly HashSet<int> mainIds = new HashSet<int> { 0x010E, 0x010F, 0x0110, 0x0132, 0x013B, 0x8298, 0x4746, 0x4749, 0x9C9B, 0x9C9C, 0x9C9D, 0x9C9E, 0x9C9F };
        // vynechat: poznámky výrobce (bývá v nich náhled), odkazy na jiné bloky, rozměr a barevný prostor (zapisují se nové), výplň
        static readonly HashSet<int> skipExif = new HashSet<int> { 0x927C, 0xA005, 0xA002, 0xA003, 0xA001, 0xEA1C, 0x8769, 0x8825 };
        static readonly int[] sizes = { 0, 1, 1, 2, 4, 8, 1, 1, 2, 4, 8, 4, 8 };
        const int MaxValue = 4096, MaxTags = 200, MaxBlock = 60000;

        // ---- čtení ----
        /// <summary>Přečte údaje ze souboru (JPEG, PNG, WebP, HEIC, TIFF). Nikdy nehází: co nejde přečíst, chybí.</summary>
        public static PhotoInfo Read(byte[] file)
        {
            var p = new PhotoInfo();
            try
            {
                if (IsPng(file)) p.Deep = file.Length > 24 && file[24] == 16;
                int at = FindTiff(file, out int end);
                if (at >= 0) p.Parse(file, at, end);
            }
            catch { p.main.Clear(); p.exif.Clear(); p.gps.Clear(); }
            return p;
        }

        static bool IsPng(byte[] d) => d.Length > 33 && d[0] == 0x89 && d[1] == 'P' && d[2] == 'N' && d[3] == 'G';
        static bool IsJpeg(byte[] d) => d.Length > 4 && d[0] == 0xFF && d[1] == 0xD8;
        static bool IsTiffAt(byte[] d, int i) => i >= 0 && i + 8 <= d.Length && (d[i] == 'I' && d[i + 1] == 'I' && d[i + 2] == 42 && d[i + 3] == 0 || d[i] == 'M' && d[i + 1] == 'M' && d[i + 2] == 0 && d[i + 3] == 42);
        static bool Ascii(byte[] d, int i, string s) { if (i < 0 || i + s.Length > d.Length) return false; for (int k = 0; k < s.Length; k++) if (d[i + k] != s[k]) return false; return true; }
        static int Be32(byte[] d, int i) => d[i] << 24 | d[i + 1] << 16 | d[i + 2] << 8 | d[i + 3];

        /// <summary>Kde v souboru začíná blok EXIF (hlavička TIFF); −1 = nikde.</summary>
        static int FindTiff(byte[] d, out int end)
        {
            end = d.Length;
            if (IsTiffAt(d, 0)) return 0;
            if (IsJpeg(d))
            {
                for (int i = 2; i + 4 <= d.Length && d[i] == 0xFF;)
                {
                    int m = d[i + 1], len = d[i + 2] << 8 | d[i + 3];
                    if (m == 0xDA || m == 0xD9 || len < 2) break;                   // začátek obrazu
                    if (m == 0xE1 && Ascii(d, i + 4, "Exif\0\0") && IsTiffAt(d, i + 10)) { end = Math.Min(d.Length, i + 2 + len); return i + 10; }
                    i += 2 + len;
                }
                return -1;
            }
            if (IsPng(d))
            {
                for (long i = 8; i + 12 <= d.Length;)
                {
                    int len = Be32(d, (int)i); if (len < 0 || i + 12 + (long)len > d.Length) break;
                    if (Ascii(d, (int)i + 4, "eXIf") && IsTiffAt(d, (int)i + 8)) { end = (int)i + 8 + len; return (int)i + 8; }
                    i += 12 + (long)len;
                }
                return -1;
            }
            if (Ascii(d, 0, "RIFF") && Ascii(d, 8, "WEBP"))
            {
                for (long i = 12; i + 8 <= d.Length;)
                {
                    long len = BitConverter.ToUInt32(d, (int)i + 4); int body = (int)i + 8;
                    if (Ascii(d, (int)i, "EXIF")) { if (Ascii(d, body, "Exif\0\0")) body += 6; if (IsTiffAt(d, body)) { end = (int)Math.Min(d.Length, i + 8 + len); return body; } }
                    i += 8 + len + (len & 1);
                }
                return -1;
            }
            if (Ascii(d, 4, "ftyp"))                                                 // HEIC, HEIF, AVIF: blok EXIF leží v datech vcelku
                for (int i = 12; i + 14 <= d.Length; i++)
                    if (d[i] == 'E' && Ascii(d, i, "Exif\0\0") && IsTiffAt(d, i + 6)) return i + 6;
            return -1;
        }

        void Parse(byte[] d, int at, int end)
        {
            bool big = d[at] == 'M';
            int U16(int i) => big ? d[i] << 8 | d[i + 1] : d[i] | d[i + 1] << 8;
            long U32(int i) => big ? (uint)Be32(d, i) : BitConverter.ToUInt32(d, i);
            List<Tag> Ifd(long off)
            {
                var res = new List<Tag>();
                long p = at + off;
                if (off < 8 || p + 2 > end) return res;
                int n = U16((int)p);
                for (int k = 0; k < n && k < MaxTags; k++)
                {
                    long e = p + 2 + 12L * k; if (e + 12 > end) break;
                    int type = U16((int)e + 2); long count = U32((int)e + 4);
                    if (type < 1 || type >= sizes.Length || count < 1 || count > MaxValue) continue;
                    int bytes = (int)count * sizes[type]; if (bytes > MaxValue) continue;
                    long v = bytes <= 4 ? e + 8 : at + U32((int)e + 8);
                    if (v < 0 || v + bytes > end) continue;
                    var val = new byte[bytes]; Buffer.BlockCopy(d, (int)v, val, 0, bytes);
                    int unit = type == 5 || type == 10 ? 4 : sizes[type];
                    if (big && unit > 1) for (int i = 0; i + unit <= bytes; i += unit) Array.Reverse(val, i, unit);
                    res.Add(new Tag { Id = U16((int)e), Type = type, Count = (int)count, Value = val });
                }
                return res;
            }
            long Long(List<Tag> l, int id) { var t = l.FirstOrDefault(x => x.Id == id); return t == null ? 0 : t.Type == 4 ? BitConverter.ToUInt32(t.Value, 0) : t.Type == 3 ? BitConverter.ToUInt16(t.Value, 0) : 0; }
            var zero = Ifd(U32(at + 4));
            if (at == 0 && Long(zero, 0x0102) > 8) Deep = true;                      // TIFF s 16 bity na barvu
            main.AddRange(zero.Where(t => mainIds.Contains(t.Id)));
            if (Long(zero, 0x8769) is long x && x > 0) exif.AddRange(Ifd(x).Where(t => !skipExif.Contains(t.Id)));
            if (Long(zero, 0x8825) is long g && g > 0) gps.AddRange(Ifd(g));
        }

        // ---- zápis ----
        static Tag Short(int id, int v) => new Tag { Id = id, Type = 3, Count = 1, Value = BitConverter.GetBytes((ushort)v) };
        static Tag Long(int id, int v) => new Tag { Id = id, Type = 4, Count = 1, Value = BitConverter.GetBytes(v) };

        static int SizeOf(List<Tag> l) => 2 + 12 * l.Count + 4 + l.Sum(t => t.Value.Length > 4 ? t.Value.Length + 1 & ~1 : 0);

        static void WriteIfd(BinaryWriter w, List<Tag> l, int at, long next = 0)
        {
            int data = at + 2 + 12 * l.Count + 4;
            w.Write((ushort)l.Count);
            foreach (var t in l.OrderBy(t => t.Id))
            {
                w.Write((ushort)t.Id); w.Write((ushort)t.Type); w.Write(t.Count);
                if (t.Value.Length > 4) { w.Write(data); data += t.Value.Length + 1 & ~1; }
                else { var v = new byte[4]; t.Value.CopyTo(v, 0); w.Write(v); }
            }
            w.Write((uint)next);
            foreach (var t in l.OrderBy(t => t.Id).Where(t => t.Value.Length > 4)) { w.Write(t.Value); if ((t.Value.Length & 1) != 0) w.Write((byte)0); }
        }

        /// <summary>Údaje jako samostatné bloky: hlavní s odkazy na EXIF a GPS, které leží hned za ním; at = místo prvního bloku.</summary>
        byte[] Blocks(int at, IEnumerable<Tag> extra, int w, int h)
        {
            var e = new List<Tag>(exif) { Short(0xA001, 1), Long(0xA002, w), Long(0xA003, h) };
            var m = main.Concat(extra).ToList();
            m.Add(Long(0x8769, 0)); if (gps.Count > 0) m.Add(Long(0x8825, 0));
            int pe = at + SizeOf(m), pg = pe + SizeOf(e);
            m.First(t => t.Id == 0x8769).Value = BitConverter.GetBytes(pe);
            if (gps.Count > 0) m.First(t => t.Id == 0x8825).Value = BitConverter.GetBytes(pg);
            using (var ms = new MemoryStream()) using (var bw = new BinaryWriter(ms))
            {
                WriteIfd(bw, m, at); WriteIfd(bw, e, pe); if (gps.Count > 0) WriteIfd(bw, gps, pg);
                return ms.ToArray();
            }
        }

        byte[] Tiff(int w, int h) => new byte[] { (byte)'I', (byte)'I', 42, 0, 8, 0, 0, 0 }.Concat(Blocks(8, new[] { Short(0x0112, 1) }, w, h)).ToArray();

        /// <summary>Vloží údaje do hotového JPEG, PNG nebo TIFF; jiný formát nebo prázdné údaje = beze změny.</summary>
        public byte[] Embed(byte[] img, int w, int h)
        {
            if (!Any) return img;
            try
            {
                if (IsJpeg(img))
                {
                    var t = Tiff(w, h); if (t.Length > MaxBlock) return img;
                    int at = 2; if (img[2] == 0xFF && img[3] == 0xE0) at += 2 + (img[4] << 8 | img[5]);          // za hlavičku JFIF
                    int len = t.Length + 8;
                    return Join(img, at, new byte[] { 0xFF, 0xE1, (byte)(len >> 8), (byte)len, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0 }, t);
                }
                if (IsPng(img))
                {
                    var t = Tiff(w, h); if (t.Length > MaxBlock) return img;
                    var c = Encoding.ASCII.GetBytes("eXIf").Concat(t).ToArray();
                    byte[] Be(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
                    return Join(img, 33, Be((uint)t.Length), c, Be(Crc(c)));                                    // hned za IHDR
                }
                if (IsTiffAt(img, 0) && img[0] == 'I') return AppendToTiff(img, w, h);
            }
            catch { }      // údaje fotky se nepodařilo složit: obrázek se uloží bez nich
            return img;
        }

        /// <summary>TIFF: nový seznam značek na konec souboru (původní značky obrazu + naše údaje) a hlavička na něj ukáže.</summary>
        byte[] AppendToTiff(byte[] img, int w, int h)
        {
            int old = BitConverter.ToInt32(img, 4), n = BitConverter.ToUInt16(img, old);
            var raw = new List<Tag>();
            for (int k = 0; k < n; k++)
            {
                int e = old + 2 + 12 * k, id = BitConverter.ToUInt16(img, e), type = BitConverter.ToUInt16(img, e + 2), count = BitConverter.ToInt32(img, e + 4);
                if (mainIds.Contains(id) || id == 0x8769 || id == 0x8825) continue;
                int bytes = checked(count * sizes[type]), v = bytes <= 4 ? e + 8 : BitConverter.ToInt32(img, e + 8);
                raw.Add(new Tag { Id = id, Type = type, Count = count, Value = img.Skip(v).Take(bytes).ToArray() });
            }
            if (raw.Any(t => t.Value.Length != t.Count * sizes[t.Type])) return img;
            var pad = new byte[img.Length & 1]; int at = img.Length + pad.Length;
            var res = img.Concat(pad).Concat(Blocks(at, raw, w, h)).ToArray();
            BitConverter.GetBytes(at).CopyTo(res, 4);
            return res;
        }

        static byte[] Join(byte[] img, int at, params byte[][] parts)
        {
            using (var ms = new MemoryStream(img.Length + parts.Sum(p => p.Length)))
            {
                ms.Write(img, 0, at);
                foreach (var p in parts) ms.Write(p, 0, p.Length);
                ms.Write(img, at, img.Length - at);
                return ms.ToArray();
            }
        }

        static uint Crc(byte[] d)
        {
            uint c = 0xFFFFFFFF;
            foreach (byte b in d) { c ^= b; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; }
            return ~c;
        }
    }
}
