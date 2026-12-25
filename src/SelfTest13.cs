// Zkouška 1.1 jen v CI: výřez dlouhé stránky ve skutečném prohlížeči (Edge, Chrome) s jeho posouváním, pevnou lištou a bublinou v rohu.
// Spouští se, jen když proměnná PAINTBOY_PROHLIZEC obsahuje cesty k prohlížečům oddělené středníkem; běžná zkouška cizí programy nespouští.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using PaintBoy.App;
using PaintBoy.Core;
using PaintBoy.UI;

namespace PaintBoy
{
    static partial class SelfTest
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        static void BrowserScroll()
        {
            string list = Environment.GetEnvironmentVariable("PAINTBOY_PROHLIZEC");
            if (string.IsNullOrEmpty(list) || !IsWin) return;
            const int rows = 170, step = 30;
            var html = new StringBuilder("<!doctype html><meta charset=utf-8><title>Zkušební dlouhá stránka</title><style>html{background:#fff}body{margin:0;font:15px Arial}" +
                "header{position:sticky;top:0;height:48px;z-index:2;background:#37506b;color:#fff;line-height:48px;padding-left:20px}div{height:30px;line-height:30px;position:relative;padding-left:90px;white-space:nowrap;overflow:hidden}" +
                "i{position:absolute;left:20px;top:5px;width:50px;height:20px}#b{position:fixed;right:40px;bottom:40px;width:60px;height:60px;background:#c2185b;z-index:3}</style><header>Pevná lišta stránky</header><b id=b></b>");
            var r = new Random(3);
            for (int i = 0; i < rows; i++) html.Append($"<div><i style='background:rgb({i % 16 * 16},{i / 16 * 16},200)'></i>{i + 1}. řádek stránky, číslo jednací {r.Next(1000, 9999)}/{r.Next(10, 99)}</div>");
            string tmp = Path.Combine(Path.GetTempPath(), "paintboy-prohlizec-" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(tmp);
            string file = Path.Combine(tmp, "stranka.html"); File.WriteAllText(file, html.ToString(), new UTF8Encoding(true));
            var state = F.WindowState; F.WindowState = FormWindowState.Minimized; Pump();
            try
            {
                foreach (string exe in list.Split(';'))
                {
                    string name = Path.GetFileNameWithoutExtension(exe); if (!File.Exists(exe)) { times["prohlizec_" + name] = -1; continue; }
                    using (var p = Process.Start(new ProcessStartInfo(exe,
                        $"--app=\"{new Uri(file).AbsoluteUri}\" --user-data-dir=\"{Path.Combine(tmp, name)}\" --window-position=120,60 --window-size=900,820 --no-first-run --no-default-browser-check --force-device-scale-factor=1 --force-color-profile=srgb") { UseShellExecute = false }))
                        try
                        {
                            IntPtr h = IntPtr.Zero; var sw = Stopwatch.StartNew();
                            while (h == IntPtr.Zero && sw.ElapsedMilliseconds < 30000)
                            {
                                h = FindWindow(null, "Zkušební dlouhá stránka"); Pump(); Thread.Sleep(100);
                            }
                            if (h == IntPtr.Zero) { times["prohlizec_" + name] = -2; continue; }
                            SetWindowPos(h, (IntPtr)(-1), 120, 60, 900, 820, 0x40);                // navrch, na známé místo
                            for (int i = 0; i < 30; i++) { Pump(); Thread.Sleep(50); }
                            // obsah pod titulkem okna, bez posuvníku; lišta stránky je nahoře vidět jen zčásti
                            var area = new Rectangle(120 + 14, 60 + 60, 900 - 14 - 34, 820 - 60 - 16);
                            sw.Restart();
                            using (var res = ScrollCapture.Run(area, out var end))
                            {
                                long ms = sw.ElapsedMilliseconds; res.Save(Path.Combine(dir, "dlouha-" + name + ".png"));
                                string bad = CheckRows(res, rows, step, out int found, out int bubbles);
                                Need($"dlouhá stránka v prohlížeči {name}: všech {rows} řádků jednou, ve správném pořadí a na pixel správně daleko od sebe, lišta a bublina se neopakují",
                                    end == ScrollCapture.End.Bottom && bad == "" && found == rows && bubbles == 1,
                                        $"{res.Size}, {end}, řádků {found}, bublin {bubbles}, {ms} ms {bad}");
                                times["prohlizec_" + name] = ms;
                            }
                        }
                        finally
                        {
                            var w = FindWindow(null, "Zkušební dlouhá stránka"); if (w != IntPtr.Zero) PostMessage(w, 0x10, IntPtr.Zero, IntPtr.Zero);
                            if (!p.WaitForExit(6000)) try { p.Kill(); } catch { }      // proces mezitím skončil sám
                            Thread.Sleep(500);
                        }
                }
            }
            finally { F.WindowState = state; F.Activate(); Pump(); try { Directory.Delete(tmp, true); } catch { } }      // úklid zkoušky
        }

        /// <summary>Barevná značka na začátku každého řádku nese jeho číslo: sloupec značek musí dát 0, 1, 2 … s přesným rozestupem.</summary>
        static string CheckRows(Bitmap b, int rows, int step, out int found, out int bubbles)
        {
            found = 0; bubbles = 0; int x = 40, last = -1, lastY = 0; bool inside = false, inBubble = false; string bad = "";
            int right = b.Width; while (right > 0 && Raster.Pixel(b, right - 1, b.Height - 60) is var c0 &&
                !(c0.R > 170 && c0.G < 60 && c0.B < 130)) right--;       // pravý kraj bubliny na konci stránky
            var px = Raster.Read(b, Raster.Bounds(b), out _);
            for (int y = 0; y < b.Height; y++)
            {
                uint p = px[y * b.Width + x]; int cr = (int)(p >> 16 & 255), cg = (int)(p >> 8 & 255), cb = (int)(p & 255);
                bool mark = Math.Abs(cb - 200) <= 3 && cr % 16 <= 2 && cg % 16 <= 2 && cg < 200;
                if (mark && !inside)
                {
                    int n = cr / 16 + cg / 16 * 16; found++;
                    if (bad == "" && n != last + 1) bad = $"po řádku {last} je {n}";
                    if (bad == "" && last >= 0 && y - lastY != step) bad = $"řádek {n} je {y - lastY} px pod předchozím";
                    last = n; lastY = y;
                }
                inside = mark;
                if (right > 30)
                {
                    uint q = px[y * b.Width + right - 30]; bool bub = (q >> 16 & 255) > 170 && (q >> 8 & 255) < 60 && (q & 255) < 130;
                    if (bub && !inBubble) bubbles++; inBubble = bub;
                }
            }
            return bad;
        }
    }
}
