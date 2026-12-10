// Čárové ikony kreslené kódem na mřížce 24 × 24: žádné soubory, ostré v každém měřítku (125 % na T460).
// Barevné jsou jen tahy, které říkají, co nástroj v obrázku zanechá (zvýrazňovač, fixa, výplň, zakrytí).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace PaintBoy.UI
{
    static class Glyphs
    {
        sealed class G
        {
            public Graphics g; public float s; public Pen pen; public Color ink;
            PointF P(float x, float y) => new PointF(x * s, y * s);
            public void L(float x1, float y1, float x2, float y2) => g.DrawLine(pen, P(x1, y1), P(x2, y2));
            public void Pl(params float[] xy) { var a = Pts(xy); g.DrawLines(pen, a); }
            public void Pg(params float[] xy) { var a = Pts(xy); g.DrawPolygon(pen, a); }
            public void Fp(Color c, params float[] xy) { using (var b = new SolidBrush(c)) g.FillPolygon(b, Pts(xy)); }
            public void R(float x, float y, float w, float h, float r = 0)
            {
                if (r <= 0) { g.DrawRectangle(pen, x * s, y * s, w * s, h * s); return; }
                using (var p = FlatRenderer.Round(new Rectangle((int)(x * s), (int)(y * s), (int)(w * s), (int)(h * s)), (int)(r * s))) g.DrawPath(pen, p);
            }
            public void Fr(Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x * s, y * s, w * s, h * s); }
            public void C(float cx, float cy, float r) => g.DrawEllipse(pen, (cx - r) * s, (cy - r) * s, 2 * r * s, 2 * r * s);
            public void Fc(Color c, float cx, float cy, float r) { using (var b = new SolidBrush(c)) g.FillEllipse(b, (cx - r) * s, (cy - r) * s, 2 * r * s, 2 * r * s); }
            public void A(float x, float y, float w, float h, float a0, float sw) => g.DrawArc(pen, x * s, y * s, w * s, h * s, a0, sw);
            public void Bz(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4) => g.DrawBezier(pen, P(x1, y1), P(x2, y2), P(x3, y3), P(x4, y4));
            /// <summary>Křivka podle funkce: x od x0 do x1, y = f(x) (vlnovky a klikatice v ikonách).</summary>
            public void Fn(float x0, float x1, Func<float, float> f, float step = 0.5f)
            {
                var pts = new List<PointF>();
                for (float x = x0; x <= x1 + 1e-3f; x += step) pts.Add(P(x, f(x)));
                if (pts.Count > 1) g.DrawLines(pen, pts.ToArray());
            }
            public void Bar(Color c, float x1, float y1, float x2, float y2, float w)
            { using (var p = new Pen(c, w * s) { StartCap = LineCap.Flat, EndCap = LineCap.Flat }) g.DrawLine(p, P(x1, y1), P(x2, y2)); }
            public void T(string txt, float x, float y, float em, bool bold, Color c)
            {
                using (var path = new GraphicsPath())
                {
                    var fam = Model.Fonts.Family(txt == "T" || txt == "Ω" ? "Segoe UI" : "Segoe UI");
                    path.AddString(txt, fam, (int)Model.Fonts.Style(fam, bold, false), em * s, PointF.Empty, StringFormat.GenericTypographic);
                    var b = path.GetBounds();
                    using (var m = new Matrix()) { m.Translate(x * s - b.X - b.Width / 2, y * s - b.Y - b.Height / 2); path.Transform(m); }
                    using (var br = new SolidBrush(c)) g.FillPath(br, path);
                }
            }
            PointF[] Pts(float[] xy) { var a = new PointF[xy.Length / 2]; for (int i = 0; i < a.Length; i++) a[i] = P(xy[2 * i], xy[2 * i + 1]); return a; }
        }

        static readonly Color Red = Color.FromArgb(224, 32, 27), Yellow = Color.FromArgb(255, 214, 0), Blue = Color.FromArgb(36, 89, 192);
        static readonly Dictionary<string, Action<G>> draw = new Dictionary<string, Action<G>>
        {
            ["new"] = g => { g.Pl(14, 3.5f, 5.5f, 3.5f, 5.5f, 20.5f, 18.5f, 20.5f, 18.5f, 8); g.Pl(14, 3.5f, 18.5f, 8, 14, 8, 14, 3.5f); },
            ["open"] = g => { g.Pl(3.5f, 18.5f, 3.5f, 5.5f, 9, 5.5f, 11.2f, 8.2f, 19, 8.2f, 19, 11); g.Pg(3.5f, 18.5f, 6.5f, 11, 21.5f, 11, 18.5f, 18.5f); },
            ["save"] = g => { g.Pg(4, 4, 16.5f, 4, 20, 7.5f, 20, 20, 4, 20); g.Pl(8, 4, 8, 9, 15, 9, 15, 4); g.Pl(7.5f, 20, 7.5f, 14, 16.5f, 14, 16.5f, 20); },
            ["saveas"] = g => { g.Pg(4, 4, 14.5f, 4, 18, 7.5f, 18, 12); g.Pl(4, 4, 4, 20, 11, 20); g.Pl(8, 4, 8, 9, 13, 9, 13, 4); g.L(13.5f, 20.5f, 21, 13); g.L(13.5f, 20.5f, 13.5f, 18.2f); },
            ["capture"] = g => { g.Pl(3.5f, 8, 3.5f, 3.5f, 8, 3.5f); g.Pl(16, 3.5f, 20.5f, 3.5f, 20.5f, 8); g.Pl(20.5f, 16, 20.5f, 20.5f, 16, 20.5f); g.Pl(8, 20.5f, 3.5f, 20.5f, 3.5f, 16); g.L(12, 8.5f, 12, 15.5f); g.L(8.5f, 12, 15.5f, 12); },
            ["capturefull"] = g => { g.R(3.5f, 4.5f, 17, 12, 1.5f); g.L(9, 20, 15, 20); g.L(12, 16.5f, 12, 20); },
            ["paste"] = g => { g.Pl(8.5f, 5, 5, 5, 5, 20.5f, 19, 20.5f, 19, 5, 15.5f, 5); g.R(8.5f, 3, 7, 4, 1); g.L(9, 12, 15, 12); g.L(9, 15.5f, 13.5f, 15.5f); },
            ["copy"] = g => { g.R(8, 8, 12, 12.5f, 1.5f); g.Pl(5, 16, 4, 16, 4, 4, 16, 4, 16, 5); },
            ["cut"] = g => { g.C(7.5f, 17, 3); g.C(16.5f, 17, 3); g.L(9.5f, 14.8f, 17, 3.5f); g.L(14.5f, 14.8f, 7, 3.5f); },
            ["undo"] = g => { g.Pl(8, 4.5f, 4, 8.5f, 8, 12.5f); g.L(4, 8.5f, 14.5f, 8.5f); g.A(9.5f, 8.5f, 10, 10, 270, 180); g.L(14.5f, 18.5f, 9.5f, 18.5f); },
            ["redo"] = g => { g.Pl(16, 4.5f, 20, 8.5f, 16, 12.5f); g.L(20, 8.5f, 9.5f, 8.5f); g.A(4.5f, 8.5f, 10, 10, 90, 180); g.L(9.5f, 18.5f, 14.5f, 18.5f); },
            ["history"] = g => { g.A(4, 4, 16, 16, 120, 300); g.Pl(3.2f, 8.5f, 4.4f, 12.6f, 8, 10.6f); g.Pl(12, 7.5f, 12, 12, 15, 14); },
            ["crop"] = g => { g.Pl(7, 2.5f, 7, 17, 21.5f, 17); g.Pl(2.5f, 7, 17, 7, 17, 21.5f); },
            ["trim"] = g => { g.R(3.5f, 3.5f, 17, 17, 1.5f); g.Fr(g.ink, 8, 8, 8, 8); },
            ["rotl"] = g => { g.A(5, 5, 14, 14, 200, 250); g.Pl(3.5f, 6.5f, 5.3f, 10.6f, 9.3f, 8.8f); },
            ["rotr"] = g => { g.A(5, 5, 14, 14, -70, 250); g.Pl(20.5f, 6.5f, 18.7f, 10.6f, 14.7f, 8.8f); },
            ["rotate"] = g => { g.R(7, 7, 10, 10); g.A(3, 3, 18, 18, 200, 110); g.Pl(13.5f, 1.8f, 16.6f, 3.6f, 14.4f, 6.4f); },
            ["fliph"] = g => { g.L(12, 3, 12, 21); g.Pg(9.5f, 6, 3.5f, 18, 9.5f, 18); g.Fp(g.ink, 14.5f, 6, 20.5f, 18, 14.5f, 18); },
            ["flipv"] = g => { g.L(3, 12, 21, 12); g.Pg(6, 9.5f, 18, 3.5f, 18, 9.5f); g.Fp(g.ink, 6, 14.5f, 18, 20.5f, 18, 14.5f); },
            ["resize"] = g => { g.R(3.5f, 9.5f, 11, 11, 1); g.Pl(11.5f, 3.5f, 20.5f, 3.5f, 20.5f, 12.5f); g.L(20.5f, 3.5f, 13, 11); },
            ["canvas"] = g => { g.R(7.5f, 7.5f, 9, 9); g.Pl(3.5f, 7, 3.5f, 3.5f, 7, 3.5f); g.Pl(17, 3.5f, 20.5f, 3.5f, 20.5f, 7); g.Pl(20.5f, 17, 20.5f, 20.5f, 17, 20.5f); g.Pl(7, 20.5f, 3.5f, 20.5f, 3.5f, 17); },
            ["zoomin"] = g => { g.C(10.5f, 10.5f, 6); g.L(15, 15, 20, 20); g.L(8, 10.5f, 13, 10.5f); g.L(10.5f, 8, 10.5f, 13); },
            ["zoomout"] = g => { g.C(10.5f, 10.5f, 6); g.L(15, 15, 20, 20); g.L(8, 10.5f, 13, 10.5f); },
            ["fit"] = g => { g.Pl(3.5f, 8, 3.5f, 3.5f, 8, 3.5f); g.Pl(16, 3.5f, 20.5f, 3.5f, 20.5f, 8); g.Pl(20.5f, 16, 20.5f, 20.5f, 16, 20.5f); g.Pl(8, 20.5f, 3.5f, 20.5f, 3.5f, 16); g.R(8, 8, 8, 8, 1); },
            ["actual"] = g => { g.R(2, 5.5f, 20, 13, 2); g.T("1:1", 12, 12, 8.4f, true, g.ink); },
            ["help"] = g => { g.C(12, 12, 8.5f); g.T("?", 12, 12, 12, true, g.ink); },
            ["props"] = g => { g.R(4, 3.5f, 16, 17, 1.5f); g.L(8, 8.5f, 16, 8.5f); g.L(8, 12, 16, 12); g.L(8, 15.5f, 13, 15.5f); },
            ["swap"] = g => { g.Pl(5, 9, 5, 5, 15, 5); g.Pl(12.5f, 2.5f, 15, 5, 12.5f, 7.5f); g.Pl(19, 15, 19, 19, 9, 19); g.Pl(11.5f, 16.5f, 9, 19, 11.5f, 21.5f); },
            ["colors"] = g => { for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) g.Fr(Color.FromArgb(255, 60 + i * 60, 40 + j * 60, 220 - i * 50), 4 + i * 4, 4 + j * 4, 3.4f, 3.4f); },
            // nástroje (levý sloupec)
            ["select"] = g => { g.pen.DashStyle = DashStyle.Dash; g.R(3.5f, 4.5f, 17, 15); g.pen.DashStyle = DashStyle.Solid; },
            ["pencil"] = g => { g.Pg(4, 20, 5, 15.5f, 16.5f, 4, 20, 7.5f, 8.5f, 19); g.L(14, 6.5f, 17.5f, 10); g.L(5, 15.5f, 8.5f, 19); },
            ["pen"] = g => { g.Pg(4, 20, 6, 13, 15, 4, 20, 9, 11, 18); g.L(4, 20, 9.2f, 14.8f); g.Fc(g.ink, 10, 14, 1.1f); },
            ["marker"] = g => { g.Bar(Red, 4, 20.3f, 13, 20.3f, 3.2f); g.Pg(19.1f, 9.1f, 14.9f, 4.9f, 7.4f, 12.4f, 11.6f, 16.6f); g.Pl(8.3f, 13.3f, 5.6f, 18.2f, 10.7f, 15.7f); },
            ["highlighter"] = g => { g.Bar(Yellow, 3.5f, 20.3f, 20.5f, 20.3f, 3.6f); g.Pg(18.6f, 8.6f, 14.4f, 4.4f, 7.4f, 11.4f, 11.6f, 15.6f); g.Pl(8.3f, 12.3f, 6.2f, 16.8f, 10.7f, 14.7f); },
            ["eraser"] = g => {
                g.Fp(Color.FromArgb(244, 154, 193), 9, 19.5f, 3.5f, 14, 8.3f, 9.2f, 15.8f, 16.7f, 13, 19.5f);
                g.Pg(9, 19.5f, 3.5f, 14, 13, 4.5f, 20.5f, 12, 13, 19.5f); g.L(8.3f, 9.2f, 15.8f, 16.7f); g.L(9, 19.5f, 20.5f, 19.5f);
            },
            ["fill"] = g => {
                var st = g.g.Save();
                g.g.TranslateTransform(11 * g.s, 12 * g.s); g.g.RotateTransform(35); g.g.TranslateTransform(-11 * g.s, -12 * g.s);
                g.Fp(Blue, 6.6f, 12.5f, 15.4f, 12.5f, 14.6f, 19, 7.4f, 19);
                g.Pg(5.5f, 7.5f, 16.5f, 7.5f, 14.6f, 19, 7.4f, 19); g.A(6.5f, 2.5f, 9, 9, 180, 180);
                g.g.Restore(st);
                g.Fp(Blue, 19.3f, 12.5f, 21.3f, 16.8f, 20.3f, 18.6f, 18.3f, 18.6f, 17.3f, 16.8f);
            },
            ["picker"] = g => {
                g.Fp(Blue, 7.9f, 14.1f, 9.9f, 16.1f, 6.2f, 19.6f, 4.4f, 17.8f);
                g.Pg(13.1f, 9.1f, 14.9f, 10.9f, 6.2f, 19.6f, 4.4f, 17.8f); g.L(4.6f, 19.4f, 3.2f, 20.8f);
                g.Bar(g.ink, 12.3f, 8.3f, 15.7f, 11.7f, 2.6f);
                using (var p = new Pen(g.ink, 5.6f * g.s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.g.DrawLine(p, 16.3f * g.s, 7.7f * g.s, 19 * g.s, 5 * g.s);
            },
            ["text"] = g => { g.L(6.5f, 6, 17.5f, 6); g.L(12, 6, 12, 18.5f); g.L(9.5f, 18.5f, 14.5f, 18.5f); g.L(6.5f, 6, 6.5f, 8.3f); g.L(17.5f, 6, 17.5f, 8.3f); },
            ["bubble"] = g => { g.Pg(4, 4.8f, 20, 4.8f, 20, 15.8f, 12.6f, 15.8f, 8, 20, 8, 15.8f, 4, 15.8f); g.L(8, 8.6f, 16, 8.6f); g.L(8, 12, 13.5f, 12); },
            ["arrow"] = g => { g.L(4.5f, 19.5f, 16.5f, 7.5f); g.Fp(g.ink, 20, 4, 18.6f, 12.4f, 11.6f, 5.4f); },
            ["line"] = g => { g.L(4, 20, 20, 4); },
            ["rect"] = g => { g.R(3.5f, 5.5f, 17, 13); },
            ["ellipse"] = g => { g.g.DrawEllipse(g.pen, 3.5f * g.s, 5.5f * g.s, 17 * g.s, 13 * g.s); },
            ["polygon"] = g => { g.Pg(4, 17, 8, 5, 19, 8, 20, 18, 11, 20.5f); },
            ["number"] = g => { g.Fc(Blue, 12, 12, 8.5f); g.T("1", 12, 12, 11, true, Color.White); },
            ["stamp"] = g => { g.Pl(4.5f, 12.5f, 9.5f, 17.5f, 19.5f, 6.5f); },
            ["redact"] = g => { g.L(4, 6, 20, 6); g.Fr(g.ink, 3.5f, 9.6f, 17, 5); g.L(4, 18.2f, 14, 18.2f); },
            ["redact1"] = g => { g.L(4, 6, 20, 6); g.R(3.5f, 9.6f, 17, 5); g.L(4, 18.2f, 14, 18.2f); },
            ["pixelate"] = g => { for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) g.Fr(Color.FromArgb(70 + ((i * 3 + j * 5) % 4) * 45, g.ink), 4 + i * 4, 4 + j * 4, 4, 4); },
            ["blur"] = g => { for (int i = 3; i >= 1; i--) g.Fc(Color.FromArgb(60 + (3 - i) * 50, g.ink), 12, 12, 2.8f * i); },
            ["lasso"] = g => { g.pen.DashStyle = DashStyle.Dash; g.g.DrawEllipse(g.pen, 3.5f * g.s, 3.5f * g.s, 17 * g.s, 11 * g.s); g.pen.DashStyle = DashStyle.Solid; g.Pl(8.5f, 14.2f, 7.2f, 17.5f, 9.6f, 20.5f); g.Fc(g.ink, 8.3f, 15.2f, 1.2f); },
            ["arrowcurve"] = g => { g.Bz(4, 20, 4.5f, 10, 10, 6.5f, 16, 7.2f); g.Fp(g.ink, 21, 8, 15.2f, 3.8f, 15.4f, 11.6f); },
            ["arrowwave"] = g => { g.Fn(3, 15, x => 15.5f - (x - 3) * 0.45f + 2.6f * (float)Math.Sin((x - 3) * 1.15f)); g.Fp(g.ink, 21, 6.6f, 14.2f, 6.2f, 17.8f, 12.2f); },
            ["curve"] = g => { g.Bz(3.5f, 20, 5, 6, 13, 4, 20.5f, 4.5f); },
            ["wave"] = g => { g.Fn(3, 21, x => 12 + 4 * (float)Math.Sin((x - 3) * 0.95f)); },
            ["curve1"] = g => { g.Bz(3, 17, 7, 5, 17, 5, 21, 17); },
            ["curve2"] = g => { g.Bz(3, 18, 12, 0, 12, 24, 21, 6); },
            ["curve6"] = g => { g.Bz(3, 19, 6, 3, 18, 21, 21, 5); g.pen.DashStyle = DashStyle.Dot; g.L(3, 19, 6, 4); g.L(21, 5, 18, 20); g.pen.DashStyle = DashStyle.Solid; g.Fc(g.ink, 6, 4, 1.4f); g.Fc(g.ink, 18, 20, 1.4f); },
            ["wave3"] = g => { g.Fn(3, 21, x => 12 + 3.8f * (float)Math.Sin((x - 3) * 0.7f)); },
            ["wave4"] = g => { g.Pl(3, 12, 6, 7.5f, 9, 16.5f, 12, 7.5f, 15, 16.5f, 18, 7.5f, 21, 12); },
            ["wave5"] = g => { var pts = new List<PointF>(); for (int i = 0; i <= 90; i++) { double t = i / 90.0 * 3 * 2 * Math.PI; pts.Add(new PointF((float)(3 + 18 * i / 90.0 - 2.6 * Math.Sin(t)) * g.s, (float)(12 - 4 * Math.Cos(t)) * g.s)); } g.g.DrawLines(g.pen, pts.ToArray()); },
            ["title"] = g => { g.T("A", 12, 10.2f, 20, true, g.ink); g.Bar(g.ink, 3, 21.2f, 21, 21.2f, 2.4f); },
            ["shape"] = g => { var pts = new float[20]; for (int i = 0; i < 10; i++) { double a = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 == 0 ? 9 : 3.8; pts[2 * i] = 12 + (float)(Math.Cos(a) * r); pts[2 * i + 1] = 12.8f + (float)(Math.Sin(a) * r); } g.Pg(pts); },
            ["spotlight"] = g => { g.Fr(Theme.Ink3, 3.5f, 4.5f, 17, 15); g.Fr(Color.White, 8, 8.5f, 8, 7); g.R(3.5f, 4.5f, 17, 15); g.R(8, 8.5f, 8, 7); },
            ["spotellipse"] = g => { g.Fr(Theme.Ink3, 3.5f, 4.5f, 17, 15); g.Fc(Color.White, 12, 12, 5); g.R(3.5f, 4.5f, 17, 15); g.C(12, 12, 5); },
            ["badge"] = g => { g.C(12, 12, 8.5f); g.Pl(8, 12.4f, 11, 15.4f, 16.2f, 9.2f); },
            ["print"] = g => { g.R(3.5f, 9, 17, 8, 1.5f); g.Pl(7, 9, 7, 3.5f, 17, 3.5f, 17, 9); g.R(7, 14, 10, 6.5f); g.Fc(g.ink, 17.4f, 11.6f, 0.9f); },
            ["dragout"] = g => { g.Pl(10, 8, 3.5f, 8, 3.5f, 20.5f, 16, 20.5f, 16, 14); g.Pl(5.5f, 18.5f, 8.5f, 15, 10.5f, 17, 12.5f, 15.5f, 14, 17); g.L(11.5f, 12.5f, 20.5f, 3.5f); g.Pl(14.5f, 3.5f, 20.5f, 3.5f, 20.5f, 9.5f); },
            // volby
            ["outline"] = g => { g.R(4.5f, 5.5f, 15, 13, 1); },
            ["filled"] = g => { g.Fr(g.ink, 4.5f, 5.5f, 15, 13); },
            ["both"] = g => { g.Fr(Theme.Ink3, 4.5f, 5.5f, 15, 13); g.R(4.5f, 5.5f, 15, 13, 0); },
            ["round"] = g => { g.R(4.5f, 5.5f, 15, 13, 4); },
            ["shadow"] = g => { g.Fr(Theme.Ink3, 7, 8, 14, 12); g.Fr(Color.White, 3.5f, 4.5f, 14, 12); g.R(3.5f, 4.5f, 14, 12); },
            ["head0"] = g => { g.L(3, 12, 15, 12); g.Fp(g.ink, 21, 12, 14, 7.5f, 14, 16.5f); },
            ["head1"] = g => { g.L(3, 12, 20.5f, 12); g.Pl(15, 6.5f, 20.5f, 12, 15, 17.5f); },
            ["head2"] = g => { g.L(8, 12, 16, 12); g.Fp(g.ink, 21, 12, 15, 8, 15, 16); g.Fp(g.ink, 3, 12, 9, 8, 9, 16); },
            ["head3"] = g => { g.Fp(g.ink, 3, 9.5f, 13, 9.5f, 13, 5.5f, 21, 12, 13, 18.5f, 13, 14.5f, 3, 14.5f); },
            ["dash0"] = g => { g.L(3, 12, 21, 12); },
            ["dash1"] = g => { g.L(3, 12, 7, 12); g.L(10, 12, 14, 12); g.L(17, 12, 21, 12); },
            ["dash2"] = g => { for (int i = 0; i < 6; i++) g.Fc(g.ink, 3.5f + i * 3.4f, 12, 0.9f); },
            ["bold"] = g => { g.T("B", 12, 12, 15, true, g.ink); },
            ["italic"] = g => { g.L(10, 5, 16, 5); g.L(8, 19, 14, 19); g.L(13, 5, 11, 19); },
            ["symbol"] = g => { g.T("Ω", 12, 12.5f, 13, false, g.ink); },
            ["transparent"] = g => { for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) if ((i + j) % 2 == 0) g.Fr(Theme.Ink3, 4 + i * 4, 4 + j * 4, 4, 4); g.R(4, 4, 16, 16); },
            ["apply"] = g => { g.Pl(4.5f, 12.5f, 9.5f, 17.5f, 19.5f, 6.5f); },
            ["done"] = g => { g.R(4, 5, 16, 15.5f, 2); g.Pl(9, 5, 9, 3.5f, 15, 3.5f, 15, 5); g.Pl(7.8f, 12.8f, 10.8f, 15.8f, 16.4f, 9.6f); },
            ["keyboard"] = g =>
            {
                g.R(2.5f, 6.5f, 19, 11.5f, 1.5f);
                foreach (float x in new[] { 6f, 9.3f, 12.6f, 15.9f }) { g.L(x, 9.8f, x + 0.6f, 9.8f); g.L(x + 1.6f, 12.4f, x + 2.2f, 12.4f); }
                g.L(19, 9.8f, 19.4f, 9.8f); g.L(8, 15, 16, 15);
            },
            ["callout"] = g => {
                g.R(3, 12.5f, 8.5f, 8.5f);
                g.R(10.5f, 2.5f, 11, 7.5f, 2);
                g.Pl(12.6f, 10, 10.2f, 13.2f, 15.4f, 10);
            },
            ["duplicate"] = g => { g.R(3.5f, 3.5f, 11.5f, 11.5f, 1.5f); g.R(9, 9, 11.5f, 11.5f, 1.5f); g.L(14.75f, 12.5f, 14.75f, 17); g.L(12.5f, 14.75f, 17, 14.75f); },
            ["outdir"] = g => { g.Pl(3.5f, 18.5f, 3.5f, 5.5f, 9, 5.5f, 11.2f, 8.2f, 20.5f, 8.2f, 20.5f, 18.5f, 3.5f, 18.5f); g.L(12, 10.5f, 12, 16.5f); g.Pl(9.4f, 14, 12, 16.6f, 14.6f, 14); },
            ["cancel"] = g => { g.L(6.5f, 6.5f, 17.5f, 17.5f); g.L(17.5f, 6.5f, 6.5f, 17.5f); },
            ["app"] = g => {
                using (var p = FlatRenderer.Round(new Rectangle(0, 0, (int)(24 * g.s), (int)(24 * g.s)), (int)(5 * g.s)))
                using (var b = new SolidBrush(Color.FromArgb(30, 111, 217))) g.g.FillPath(b, p);
                using (var bub = new GraphicsPath())
                {
                    var r = new RectangleF(3 * g.s, 3.5f * g.s, 14.5f * g.s, 10 * g.s); float d = 5 * g.s;
                    bub.AddArc(r.Left, r.Top, d, d, 180, 90); bub.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                    bub.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    bub.AddLine(10.5f * g.s, r.Bottom, 5.5f * g.s, 18 * g.s); bub.AddLine(5.5f * g.s, 18 * g.s, 6.5f * g.s, r.Bottom);
                    bub.AddArc(r.Left, r.Bottom - d, d, d, 90, 90); bub.CloseFigure();
                    g.g.FillPath(Brushes.White, bub);
                }
                g.Bar(Color.FromArgb(160, 185, 225), 6, 7, 14.5f, 7, 1.5f); g.Bar(Color.FromArgb(160, 185, 225), 6, 10.2f, 11.8f, 10.2f, 1.5f);
                using (var w = new Pen(Color.White, 4.6f * g.s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.g.DrawLine(w, 20.6f * g.s, 20.6f * g.s, 15.2f * g.s, 15.2f * g.s);
                g.Fp(Color.White, 11.2f, 11.2f, 19.4f, 13, 13, 19.4f);
                using (var r = new Pen(Red, 2.6f * g.s) { StartCap = LineCap.Round }) g.g.DrawLine(r, 20.4f * g.s, 20.4f * g.s, 15.6f * g.s, 15.6f * g.s);
                g.Fp(Red, 12.4f, 12.4f, 18.2f, 13.7f, 13.7f, 18.2f);
            },
        };

        static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();

        public static bool Has(string name) => name != null && draw.ContainsKey(name);
        public static IEnumerable<string> Names => draw.Keys;

        /// <summary>Arch všech ikon ve třech velikostech (16, 20, 24 px) pro kontrolu vzhledu; píše ho zkouška v okně.</summary>
        public static Bitmap Sheet(Color ink)
        {
            var names = new List<string>(draw.Keys);
            int cols = 8, cw = 150, ch = 34;
            var b = new Bitmap(cols * cw, ((names.Count + cols - 1) / cols) * ch, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            using (var f = new Font("Segoe UI", 8f))
            {
                g.Clear(Color.White);
                for (int i = 0; i < names.Count; i++)
                {
                    int x = (i % cols) * cw, y = (i / cols) * ch;
                    g.DrawImage(Get(names[i], 16, ink), x + 2, y + 9);
                    g.DrawImage(Get(names[i], 20, ink), x + 22, y + 7);
                    g.DrawImage(Get(names[i], 24, ink), x + 46, y + 5);
                    g.DrawString(names[i], f, Brushes.DimGray, x + 74, y + 10);
                }
            }
            return b;
        }

        public static Bitmap Get(string name, int size, Color? ink = null)
        {
            var c = ink ?? Theme.Ink2;
            string key = name + "|" + size + "|" + c.ToArgb();
            if (cache.TryGetValue(key, out var b)) return b;
            b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) Draw(g, name, size, c);
            cache[key] = b;
            return b;
        }

        public static void Draw(Graphics gr, string name, float size, Color ink)
        {
            if (!draw.TryGetValue(name ?? "", out var f)) return;
            gr.SmoothingMode = SmoothingMode.AntiAlias;
            gr.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float s = size / 24f;
            using (var pen = new Pen(ink, Math.Max(1f, 1.6f * s)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                f(new G { g = gr, s = s, pen = pen, ink = ink });
        }

        public static int IconSize => Ui.S(20);

        /// <summary>Ikona aplikace (.ico s obrázky PNG 16–256 px); vyrábí ji příkaz --make-icon.</summary>
        public static bool WriteAppIcon(string path)
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            var pngs = new List<byte[]>();
            foreach (int sz in sizes)
                using (var bmp = new Bitmap(sz, sz, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(bmp)) Draw(g, "app", sz, Color.White);
                    using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); pngs.Add(ms.ToArray()); }
                }
            using (var fs = File.Create(path))
            using (var w = new BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (var p in pngs) w.Write(p);
            }
            return true;
        }
    }
}
