using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace ChupHuongDan
{
    public enum Tool { Select, Rect, Ellipse, Badge, Arrow, Line, Text, Highlight, Blur, Spotlight, Crop }

    /// <summary>Kiểu dáng của một đánh dấu (màu, nét, số...).</summary>
    public class Style
    {
        public Color Color = Color.FromArgb(229, 57, 53);
        public float Width = 4;
        public int Dash = 0;          // 0 liền, 1 gạch, 2 chấm
        public int Fill = 0;          // 0 không, 1 nhạt, 2 đặc
        public float Radius = 6;
        public bool Shadow = true;
        public bool Numbered = false; // khung / hình tròn có kèm số
        public int NumStyle = 0;      // 0: 1 2 3, 1: A B C
        public bool BadgeSquare = false;
        public float BadgeSize = 36;
        public int BadgePos = 0;      // 0 trên trái, 1 trên phải, 2 dưới trái, 3 dưới phải
        public float FontSize = 24;

        public Style Clone() { return (Style)MemberwiseClone(); }
    }

    /// <summary>Viền bao quanh cả ảnh.</summary>
    public class FrameStyle
    {
        public int Border = 0;
        public Color BorderColor = Color.FromArgb(176, 184, 193);
        public int Radius = 0;
        public int Pad = 0;
        public Color Back = Color.White;
        public bool Transparent = false;
        public bool Shadow = false;

        // Chỗ trống tối thiểu để bóng không bị cắt
        public int Margin { get { return Border + Math.Max(Pad, Shadow ? 24 : 0); } }
    }

    public class Shape
    {
        public Tool Kind;
        public PointF A, B;
        public Style S;
        public int Number;
        public string Text = "";

        Bitmap cache; Rectangle cacheRect; Bitmap cacheSource;

        public Shape Clone()
        {
            Shape c = (Shape)MemberwiseClone();
            c.S = S.Clone();
            return c;
        }

        public bool IsLine { get { return Kind == Tool.Arrow || Kind == Tool.Line; } }
        public bool IsBox
        {
            get
            {
                return Kind == Tool.Rect || Kind == Tool.Ellipse || Kind == Tool.Highlight
                    || Kind == Tool.Blur || Kind == Tool.Spotlight;
            }
        }
        public bool HasNumber
        {
            get { return Kind == Tool.Badge || ((Kind == Tool.Rect || Kind == Tool.Ellipse) && S.Numbered); }
        }

        public RectangleF Box
        {
            get { return RectangleF.FromLTRB(Math.Min(A.X, B.X), Math.Min(A.Y, B.Y), Math.Max(A.X, B.X), Math.Max(A.Y, B.Y)); }
        }

        public RectangleF Bounds
        {
            get
            {
                if (Kind == Tool.Badge)
                    return new RectangleF(A.X - S.BadgeSize / 2, A.Y - S.BadgeSize / 2, S.BadgeSize, S.BadgeSize);
                if (Kind == Tool.Text) return new RectangleF(A, TextSize());
                return Box;
            }
        }

        public void Move(float dx, float dy)
        {
            A = new PointF(A.X + dx, A.Y + dy);
            B = new PointF(B.X + dx, B.Y + dy);
        }

        // ---------- Số thứ tự ----------
        public static string Label(int n, int style)
        {
            if (style == 0 || n < 1) return n.ToString();
            string s = "";
            while (n > 0) { n--; s = (char)('A' + n % 26) + s; n /= 26; }
            return s;
        }

        PointF BadgeCenter()
        {
            if (Kind == Tool.Badge) return A;
            RectangleF r = Box;
            float sx = (S.BadgePos & 1) == 0 ? -1 : 1, sy = S.BadgePos < 2 ? -1 : 1;
            // Với hình tròn, đặt số ngay trên đường viền
            float k = Kind == Tool.Ellipse ? 0.7071f : 1f;
            return new PointF(r.X + r.Width / 2 + sx * k * r.Width / 2, r.Y + r.Height / 2 + sy * k * r.Height / 2);
        }

        static Color Contrast(Color c)
        {
            return (c.R * 299 + c.G * 587 + c.B * 114) / 1000 > 165 ? Color.FromArgb(30, 30, 30) : Color.White;
        }

        void DrawBadge(Graphics g)
        {
            float d = S.BadgeSize;
            PointF c = BadgeCenter();
            RectangleF r = new RectangleF(c.X - d / 2, c.Y - d / 2, d, d);
            if (S.Shadow)
                for (int i = 1; i <= 3; i++)
                    using (GraphicsPath p = BadgePath(new RectangleF(r.X - i * .5f, r.Y + i * .8f, r.Width + i, r.Height + i)))
                    using (Brush b = new SolidBrush(Color.FromArgb(32, 0, 0, 0))) g.FillPath(b, p);

            Color fore = Contrast(S.Color);
            using (GraphicsPath p = BadgePath(r))
            using (Brush b = new SolidBrush(fore)) g.FillPath(b, p);
            float ring = Math.Max(1.5f, d * 0.07f);
            using (GraphicsPath p = BadgePath(RectangleF.Inflate(r, -ring, -ring)))
            using (Brush b = new SolidBrush(S.Color)) g.FillPath(b, p);

            string t = Label(Number, S.NumStyle);
            float fs = d * (t.Length <= 1 ? 0.62f : t.Length == 2 ? 0.52f : 0.38f);
            using (GraphicsPath p = new GraphicsPath())
            using (FontFamily ff = new FontFamily("Segoe UI"))
            {
                p.AddString(t, ff, (int)FontStyle.Bold, fs, PointF.Empty, StringFormat.GenericTypographic);
                RectangleF tb = p.GetBounds();
                using (Matrix m = new Matrix())
                {
                    m.Translate(c.X - tb.X - tb.Width / 2, c.Y - tb.Y - tb.Height / 2);
                    p.Transform(m);
                }
                using (Brush b = new SolidBrush(fore)) g.FillPath(b, p);
            }
        }

        GraphicsPath BadgePath(RectangleF r)
        {
            if (S.BadgeSquare) return Rounded(r, r.Width * 0.2f);
            GraphicsPath p = new GraphicsPath();
            p.AddEllipse(r);
            return p;
        }

        // ---------- Vẽ ----------
        public static GraphicsPath Rounded(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            rad = Math.Min(rad, Math.Min(r.Width, r.Height) / 2);
            if (rad < 0.5f) { p.AddRectangle(r); return p; }
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public GraphicsPath BoxPath()
        {
            RectangleF r = Box;
            if (Kind == Tool.Ellipse) { GraphicsPath p = new GraphicsPath(); p.AddEllipse(r); return p; }
            if (Kind == Tool.Rect || Kind == Tool.Spotlight) return Rounded(r, S.Radius);
            return Rounded(r, 0);
        }

        Pen MakePen(Color c)
        {
            Pen p = new Pen(c, S.Width);
            p.LineJoin = LineJoin.Round;
            if (S.Dash == 1) p.DashPattern = new float[] { 3f, 1.8f };
            else if (S.Dash == 2) { p.DashPattern = new float[] { 0.1f, 1.9f }; p.DashCap = DashCap.Round; }
            if (IsLine) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; }
            return p;
        }

        public void Draw(Graphics g, Bitmap img)
        {
            if (Kind == Tool.Highlight) { DrawHighlight(g, img); return; }
            if (Kind == Tool.Blur) { DrawBlur(g, img); return; }
            if (Kind == Tool.Spotlight) return; // vẽ chung trong Renderer
            if (Kind != Tool.Badge)
            {
                if (S.Shadow)
                    for (int i = 1; i <= 3; i++)
                    {
                        GraphicsState st = g.Save();
                        g.TranslateTransform(i * .7f, i * .9f);
                        DrawBody(g, Color.FromArgb(34, 0, 0, 0), true);
                        g.Restore(st);
                    }
                DrawBody(g, S.Color, false);
            }
            if (HasNumber) DrawBadge(g);
        }

        void DrawBody(Graphics g, Color c, bool shadow)
        {
            if (Kind == Tool.Text) { DrawText(g, c, shadow); return; }
            if (Kind == Tool.Line)
            {
                using (Pen p = MakePen(c)) g.DrawLine(p, A, B);
                return;
            }
            if (Kind == Tool.Arrow) { DrawArrow(g, c); return; }
            RectangleF r = Box;
            if (r.Width < 1 || r.Height < 1) return;
            using (GraphicsPath path = BoxPath())
            {
                if (S.Fill == 2 || (S.Fill == 1 && !shadow))
                    using (Brush b = new SolidBrush(S.Fill == 2 ? c : Color.FromArgb(50, c))) g.FillPath(b, path);
                using (Pen p = MakePen(c)) g.DrawPath(p, path);
            }
        }

        void DrawArrow(Graphics g, Color c)
        {
            float dx = B.X - A.X, dy = B.Y - A.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1) return;
            dx /= len; dy /= len;
            float head = Math.Min(len, Math.Max(14, S.Width * 4.2f)), half = head * 0.48f;
            PointF neck = new PointF(B.X - dx * head * .85f, B.Y - dy * head * .85f);
            PointF bas = new PointF(B.X - dx * head, B.Y - dy * head);
            if (len > head)
                using (Pen p = MakePen(c)) { p.EndCap = LineCap.Flat; g.DrawLine(p, A, neck); }
            using (Brush b = new SolidBrush(c))
                g.FillPolygon(b, new PointF[] { B,
                    new PointF(bas.X - dy * half, bas.Y + dx * half), neck,
                    new PointF(bas.X + dy * half, bas.Y - dx * half) });
        }

        // ---------- Chữ ----------
        static readonly Graphics measure = MakeMeasure();
        static Graphics MakeMeasure()
        {
            Bitmap b = new Bitmap(1, 1);
            b.SetResolution(96, 96);
            Graphics g = Graphics.FromImage(b);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            return g;
        }
        static StringFormat TextFormat()
        {
            StringFormat f = new StringFormat(StringFormat.GenericTypographic);
            f.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            return f;
        }
        public Font MakeFont() { return new Font("Segoe UI", S.FontSize, FontStyle.Bold, GraphicsUnit.Pixel); }
        public float TextPad { get { return S.FontSize * 0.35f; } }

        SizeF TextSize()
        {
            using (Font f = MakeFont())
            using (StringFormat sf = TextFormat())
            {
                SizeF s = measure.MeasureString(Text.Length == 0 ? " " : Text, f, PointF.Empty, sf);
                return new SizeF(s.Width + TextPad * 2, s.Height + TextPad);
            }
        }

        void DrawText(Graphics g, Color c, bool shadow)
        {
            RectangleF r = Bounds;
            Color fore = c;
            if (S.Fill > 0)
            {
                using (GraphicsPath p = Rounded(r, S.Radius))
                {
                    using (Brush b = new SolidBrush(shadow || S.Fill == 2 ? c : Color.White)) g.FillPath(b, p);
                    if (S.Fill == 1 && !shadow)
                        using (Pen pen = new Pen(c, Math.Max(1.5f, S.FontSize * 0.08f))) g.DrawPath(pen, p);
                }
                if (shadow) return;
                if (S.Fill == 2) fore = Contrast(c);
            }
            TextRenderingHint old = g.TextRenderingHint;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (Font f = MakeFont())
            using (StringFormat sf = TextFormat())
            using (Brush b = new SolidBrush(fore))
            {
                PointF at = new PointF(r.X + TextPad, r.Y + TextPad / 2);
                if (S.Fill == 0 && !shadow)
                    // Quầng tương phản để chữ đọc được trên nền rối
                    using (GraphicsPath p = new GraphicsPath())
                    using (Pen halo = new Pen(Contrast(c), S.FontSize * 0.2f))
                    {
                        halo.LineJoin = LineJoin.Round;
                        p.AddString(Text, f.FontFamily, (int)FontStyle.Bold, S.FontSize, at, sf);
                        g.DrawPath(halo, p);
                        g.FillPath(b, p);
                    }
                else g.DrawString(Text, f, b, at, sf);
            }
            g.TextRenderingHint = old;
        }

        // ---------- Tô sáng / làm mờ ----------
        Rectangle PixelRect(Bitmap img)
        {
            RectangleF b = Box;
            Rectangle r = Rectangle.FromLTRB((int)Math.Floor(b.Left), (int)Math.Floor(b.Top),
                (int)Math.Ceiling(b.Right), (int)Math.Ceiling(b.Bottom));
            return Rectangle.Intersect(r, new Rectangle(0, 0, img.Width, img.Height));
        }

        void DrawHighlight(Graphics g, Bitmap img)
        {
            Rectangle r = PixelRect(img);
            if (r.Width < 1 || r.Height < 1) return;
            // Nhân màu với ảnh gốc: chữ vẫn đậm nét như bút dạ quang
            ColorMatrix m = new ColorMatrix();
            m.Matrix00 = S.Color.R / 255f; m.Matrix11 = S.Color.G / 255f; m.Matrix22 = S.Color.B / 255f;
            using (ImageAttributes ia = new ImageAttributes())
            {
                ia.SetColorMatrix(m);
                ia.SetWrapMode(WrapMode.TileFlipXY);
                GraphicsState st = g.Save();
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(img, r, r.X, r.Y, r.Width, r.Height, GraphicsUnit.Pixel, ia);
                g.Restore(st);
            }
        }

        void DrawBlur(Graphics g, Bitmap img)
        {
            Rectangle r = PixelRect(img);
            if (r.Width < 1 || r.Height < 1) return;
            if (cache == null || cacheRect != r || cacheSource != img)
            {
                cache = Pixelate(img, r, 14);
                cacheRect = r; cacheSource = img;
            }
            GraphicsState st = g.Save();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(cache, r, 0, 0, r.Width, r.Height, GraphicsUnit.Pixel);
            g.Restore(st);
        }

        static Bitmap Pixelate(Bitmap img, Rectangle r, int block)
        {
            Bitmap bmp = img.Clone(r, PixelFormat.Format32bppArgb);
            BitmapData d = bmp.LockBits(new Rectangle(0, 0, r.Width, r.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            byte[] px = new byte[d.Stride * r.Height];
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
            for (int y0 = 0; y0 < r.Height; y0 += block)
                for (int x0 = 0; x0 < r.Width; x0 += block)
                {
                    int y1 = Math.Min(y0 + block, r.Height), x1 = Math.Min(x0 + block, r.Width);
                    int s0 = 0, s1 = 0, s2 = 0, n = (y1 - y0) * (x1 - x0);
                    for (int y = y0; y < y1; y++)
                        for (int x = x0; x < x1; x++)
                        {
                            int i = y * d.Stride + x * 4;
                            s0 += px[i]; s1 += px[i + 1]; s2 += px[i + 2];
                        }
                    byte a = (byte)(s0 / n), b = (byte)(s1 / n), c = (byte)(s2 / n);
                    for (int y = y0; y < y1; y++)
                        for (int x = x0; x < x1; x++)
                        {
                            int i = y * d.Stride + x * 4;
                            px[i] = a; px[i + 1] = b; px[i + 2] = c; px[i + 3] = 255;
                        }
                }
            System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length);
            bmp.UnlockBits(d);
            return bmp;
        }

        // ---------- Bấm trúng ----------
        /// <param name="inside">true: bấm vào lòng khung rỗng cũng tính là trúng</param>
        public bool Hit(PointF p, float tol, bool inside)
        {
            if (HasNumber)
            {
                PointF c = BadgeCenter();
                float h = S.BadgeSize / 2 + tol / 2;
                if (Math.Abs(p.X - c.X) <= h && Math.Abs(p.Y - c.Y) <= h) return true;
            }
            if (Kind == Tool.Badge) return false;
            if (Kind == Tool.Text) return RectangleF.Inflate(Bounds, tol / 2, tol / 2).Contains(p);
            using (GraphicsPath path = new GraphicsPath())
            using (Pen pen = new Pen(Color.Black, Math.Max(S.Width, 1) + tol * 2))
            {
                if (IsLine)
                {
                    if (A == B) return false;
                    path.AddLine(A, B);
                    return path.IsOutlineVisible(p, pen);
                }
                using (GraphicsPath box = BoxPath())
                    return box.IsOutlineVisible(p, pen) || (inside && box.IsVisible(p));
            }
        }

        public PointF[] Handles()
        {
            if (IsLine) return new PointF[] { A, B };
            if (!IsBox) return new PointF[0];
            RectangleF r = Box;
            float mx = r.X + r.Width / 2, my = r.Y + r.Height / 2;
            return new PointF[] {
                new PointF(r.X, r.Y), new PointF(mx, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right, my),
                new PointF(r.Right, r.Bottom), new PointF(mx, r.Bottom), new PointF(r.X, r.Bottom), new PointF(r.X, my) };
        }

        /// <summary>Kéo tay nắm số h tới vị trí p, tính từ khung ban đầu.</summary>
        public void Resize(int h, PointF p, RectangleF from)
        {
            if (IsLine) { if (h == 0) A = p; else B = p; return; }
            float l = from.Left, t = from.Top, r = from.Right, b = from.Bottom;
            if (h == 0 || h == 6 || h == 7) l = p.X;
            if (h == 2 || h == 3 || h == 4) r = p.X;
            if (h <= 2) t = p.Y;
            if (h >= 4 && h <= 6) b = p.Y;
            A = new PointF(l, t); B = new PointF(r, b);
        }
    }

    /// <summary>Vẽ ảnh, viền và đánh dấu. Màn hình sửa và file xuất dùng chung nên luôn giống nhau.</summary>
    public static class Renderer
    {
        public static Bitmap Normalize(Image src)
        {
            Bitmap b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppPArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
                g.DrawImage(src, new Rectangle(0, 0, b.Width, b.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel);
            return b;
        }

        public static Bitmap Cut(Bitmap src, Rectangle r)
        {
            Bitmap b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppPArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(src, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);
            }
            return b;
        }

        public static Size OuterSize(Bitmap img, FrameStyle f)
        {
            return new Size(img.Width + f.Margin * 2, img.Height + f.Margin * 2);
        }

        /// <summary>Vẽ nền, viền và ảnh; gốc toạ độ là góc trên trái của toàn bộ kết quả.</summary>
        public static void DrawBase(Graphics g, Bitmap img, FrameStyle f)
        {
            Size o = OuterSize(img, f);
            int m = f.Margin;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (m > f.Border && !f.Transparent)
                using (Brush b = new SolidBrush(f.Back)) g.FillRectangle(b, 0, 0, o.Width, o.Height);

            RectangleF ir = new RectangleF(m, m, img.Width, img.Height);
            RectangleF br = RectangleF.Inflate(ir, f.Border, f.Border);
            float outerRad = f.Radius > 0 ? f.Radius + f.Border : 0;
            if (f.Shadow)
                for (int i = 16; i >= 1; i--)
                {
                    RectangleF s = RectangleF.Inflate(br, i, i);
                    s.Offset(0, 5);
                    using (GraphicsPath p = Shape.Rounded(s, outerRad + i))
                    using (Brush b = new SolidBrush(Color.FromArgb(4, 0, 0, 0))) g.FillPath(b, p);
                }
            if (f.Border > 0)
                using (GraphicsPath p = Shape.Rounded(br, outerRad))
                using (Brush b = new SolidBrush(f.BorderColor)) g.FillPath(b, p);

            GraphicsState st = g.Save();
            g.PixelOffsetMode = PixelOffsetMode.Half;
            if (f.Radius > 0)
            {
                // TextureBrush cho góc bo mịn (SetClip sẽ bị răng cưa)
                using (TextureBrush tb = new TextureBrush(img, WrapMode.Clamp))
                using (GraphicsPath p = Shape.Rounded(ir, f.Radius))
                {
                    tb.TranslateTransform(m, m);
                    g.FillPath(tb, p);
                }
            }
            else g.DrawImage(img, ir, new RectangleF(0, 0, img.Width, img.Height), GraphicsUnit.Pixel);
            g.Restore(st);
        }

        /// <summary>Vẽ đánh dấu; gốc toạ độ là góc trên trái của ảnh chụp.</summary>
        public static void DrawShapes(Graphics g, Bitmap img, IEnumerable<Shape> shapes, FrameStyle f, Shape skip)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Che mờ và tô sáng nằm dưới, rồi tới vùng làm nổi, cuối cùng là các đánh dấu
            foreach (Shape s in shapes)
                if (s.Kind == Tool.Highlight || s.Kind == Tool.Blur) s.Draw(g, img);

            Region dim = null;
            foreach (Shape s in shapes)
                if (s.Kind == Tool.Spotlight)
                {
                    if (dim == null)
                        using (GraphicsPath p = Shape.Rounded(new RectangleF(0, 0, img.Width, img.Height), f.Radius)) dim = new Region(p);
                    using (GraphicsPath p = s.BoxPath()) dim.Exclude(p);
                }
            if (dim != null)
                using (dim)
                using (Brush b = new SolidBrush(Color.FromArgb(135, 0, 0, 0))) g.FillRegion(b, dim);

            foreach (Shape s in shapes)
                if (s != skip && s.Kind != Tool.Highlight && s.Kind != Tool.Blur) s.Draw(g, img);
        }

        public static Bitmap Export(Bitmap img, IEnumerable<Shape> shapes, FrameStyle f)
        {
            Size o = OuterSize(img, f);
            Bitmap b = new Bitmap(o.Width, o.Height, PixelFormat.Format32bppArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                DrawBase(g, img, f);
                g.TranslateTransform(f.Margin, f.Margin);
                DrawShapes(g, img, shapes, f, null);
            }
            return b;
        }

        public static Bitmap Flatten(Bitmap src)
        {
            Bitmap b = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.White);
                g.DrawImage(src, new Rectangle(0, 0, b.Width, b.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel);
            }
            return b;
        }
    }
}
