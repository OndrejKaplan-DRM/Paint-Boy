// Plovoucí výběr: vyjmuté (i lasem) nebo vložené pixely, které jde posunout, zvětšit, otočit a překlopit, než se položí.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using PaintBoy.Core;

namespace PaintBoy.Model
{
    sealed class FloatObj : Obj, IDisposable
    {
        public Bitmap Content;              // pixely v původní velikosti
        public RectangleF Dest;             // kam se kladou (může být zvětšené)
        public Rectangle Origin;            // odkud se vyjmuly (prázdné u vložení)
        public bool Hole = true;            // přesun: na původním místě zůstane barva 2; kopie: nezůstane nic
        public Color HoleColor = Color.White;
        public byte[] HoleMask;             // laso: díra jen uvnitř obrysu (maska velikosti Origin)
        public bool Transparent;            // barva Key se nekreslí (průhledný výběr)
        public Color Key = Color.White;
        public string What = "Přesun výběru";
        bool opaque;

        public FloatObj(Bitmap content, RectangleF dest)
        {
            Content = content; Dest = dest; Width = 0;
            opaque = Raster.IsOpaque(content);
        }

        public override string Kind => What;
        public override string Icon => "select";
        public override RectangleF Extent() => Dest;

        public override Rectangle Bounds()
        {
            var d = Rectangle.FromLTRB((int)Math.Floor(Dest.Left), (int)Math.Floor(Dest.Top), (int)Math.Ceiling(Dest.Right), (int)Math.Ceiling(Dest.Bottom));
            return Hole && !Origin.IsEmpty ? Rectangle.Union(d, Origin) : d;
        }

        public override void Paint(Bitmap target)
        {
            if (Hole && !Origin.IsEmpty)
            {
                if (HoleMask != null) Raster.FillMask(target, Origin, HoleMask, HoleColor);
                else Raster.Fill(target, Origin, HoleColor);
            }
            bool sameSize = Math.Abs(Dest.Width - Content.Width) < 0.01f && Math.Abs(Dest.Height - Content.Height) < 0.01f;
            bool integral = Math.Abs(Dest.X - Math.Round(Dest.X)) < 0.01f && Math.Abs(Dest.Y - Math.Round(Dest.Y)) < 0.01f;
            if (sameSize && integral && opaque && !Transparent)
            {
                Raster.Put(target, Content, (int)Math.Round(Dest.X), (int)Math.Round(Dest.Y));
                return;
            }
            using (var g = Graphics.FromImage(target))
            using (var ia = new ImageAttributes())
            {
                g.InterpolationMode = sameSize ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = sameSize ? PixelOffsetMode.Half : PixelOffsetMode.HighQuality;
                ia.SetWrapMode(WrapMode.TileFlipXY);
                if (Transparent) ia.SetColorKey(Key, Key);
                var d = sameSize && integral ? new RectangleF((float)Math.Round(Dest.X), (float)Math.Round(Dest.Y), Content.Width, Content.Height) : Dest;
                g.DrawImage(Content, Rectangle.Round(d), 0, 0, Content.Width, Content.Height, GraphicsUnit.Pixel, ia);
            }
        }

        protected override void Render(Graphics g, bool silhouette) { }

        public override bool Hit(PointF p) => Dest.Contains(p);
        public override IList<Handle> Handles() => BoxHandles(Dest);

        public override void Drag(int id, PointF p, Keys mods)
        {
            var r = DragBox(Dest, id, p, Keys.None);
            if ((mods & Keys.Shift) != 0 && id % 2 == 0 && Content.Height > 0)
            {
                float k = Content.Width / (float)Content.Height;
                float w = Math.Max(1, r.Width), h = w / k;
                if (id == 0 || id == 2) r = new RectangleF(r.X, r.Bottom - h, w, h); else r = new RectangleF(r.X, r.Y, w, h);
            }
            Dest = new RectangleF(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height));
        }

        public override void Move(float dx, float dy) => Dest.Offset(dx, dy);

        public void Rotate90(bool clockwise)
        {
            Content.RotateFlip(clockwise ? RotateFlipType.Rotate90FlipNone : RotateFlipType.Rotate270FlipNone);
            float cx = Dest.X + Dest.Width / 2, cy = Dest.Y + Dest.Height / 2;
            Dest = new RectangleF((float)Math.Round(cx - Dest.Height / 2), (float)Math.Round(cy - Dest.Width / 2), Dest.Height, Dest.Width);
        }

        public void Flip(bool horizontal) => Content.RotateFlip(horizontal ? RotateFlipType.RotateNoneFlipX : RotateFlipType.RotateNoneFlipY);

        public void RotateBy(double deg)
        {
            float sx = Dest.Width / Content.Width, sy = Dest.Height / Content.Height;
            var rotated = Raster.Rotate(Content, deg, true, Color.Transparent);
            Content.Dispose();
            Content = rotated;
            opaque = Raster.IsOpaque(Content);
            float cx = Dest.X + Dest.Width / 2, cy = Dest.Y + Dest.Height / 2, w = Content.Width * sx, h = Content.Height * sy;
            Dest = new RectangleF(cx - w / 2, cy - h / 2, w, h);
        }

        public void Dispose() { Content?.Dispose(); Content = null; }
    }
}
