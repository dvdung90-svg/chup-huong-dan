using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChupHuongDan
{
    /// <summary>Màu dùng chung cho toàn bộ giao diện.</summary>
    static class Theme
    {
        public static readonly Color Text = Color.FromArgb(32, 33, 36);
        public static readonly Color Sub = Color.FromArgb(95, 99, 104);
        public static readonly Color Line = Color.FromArgb(218, 220, 224);
        public static readonly Color Hover = Color.FromArgb(241, 243, 244);
        public static readonly Color Accent = Color.FromArgb(25, 103, 210);
        public static readonly Color AccentDark = Color.FromArgb(21, 87, 176);
        public static readonly Color AccentSoft = Color.FromArgb(226, 237, 253);
        public static readonly Color Danger = Color.FromArgb(197, 34, 31);

        public static void Fill(Graphics g, RectangleF r, float rad, Color fill, Color border)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Shape.Rounded(r, rad))
            {
                using (Brush b = new SolidBrush(fill)) g.FillPath(b, p);
                if (border != Color.Empty) using (Pen pen = new Pen(border)) g.DrawPath(pen, p);
            }
        }

        public static void Focus(Graphics g, Control c, float rad)
        {
            if (!c.Focused) return;
            using (GraphicsPath p = Shape.Rounded(new RectangleF(1.5f, 1.5f, c.Width - 4, c.Height - 4), rad))
            using (Pen pen = new Pen(Accent, 2)) g.DrawPath(pen, p);
        }

        /// <summary>Biểu tượng nét mảnh trong khung 18 x 18.</summary>
        public static void Icon(Graphics g, string name, float x, float y, float k, Color c)
        {
            GraphicsState st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(x, y); g.ScaleTransform(k, k);
            using (Pen p = new Pen(c, 1.7f))
            {
                p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                switch (name)
                {
                    case "region":
                        g.DrawLines(p, Pts(1, 6, 1, 1, 6, 1)); g.DrawLines(p, Pts(12, 1, 17, 1, 17, 6));
                        g.DrawLines(p, Pts(17, 12, 17, 17, 12, 17)); g.DrawLines(p, Pts(6, 17, 1, 17, 1, 12));
                        g.DrawLine(p, 9, 6, 9, 12); g.DrawLine(p, 6, 9, 12, 9);
                        break;
                    case "screen": g.DrawRectangle(p, 1, 2, 16, 11); g.DrawLine(p, 9, 13, 9, 16.5f); g.DrawLine(p, 5, 16.5f, 13, 16.5f); break;
                    case "repeat": g.DrawArc(p, 2, 2, 14, 14, -30, 290); g.DrawLines(p, Pts(15.5f, 1, 15.2f, 5.6f, 10.8f, 5)); break;
                    case "image": g.DrawRectangle(p, 1, 2, 16, 14); g.DrawEllipse(p, 4, 5, 3, 3); g.DrawLines(p, Pts(2, 14, 7, 10, 10, 12.5f, 13, 8.5f, 16.5f, 13)); break;
                    case "folder": g.DrawPolygon(p, Pts(1, 3, 6.5f, 3, 8.5f, 5.5f, 17, 5.5f, 17, 15.5f, 1, 15.5f)); break;
                    case "keyboard":
                        g.DrawRectangle(p, 1, 4, 16, 10.5f);
                        for (int i = 0; i < 4; i++) g.DrawLine(p, 4 + i * 3.3f, 7.5f, 4.1f + i * 3.3f, 7.5f);
                        g.DrawLine(p, 5.5f, 11.3f, 12.5f, 11.3f);
                        break;
                    case "undo": g.DrawLines(p, Pts(5.5f, 2, 2, 5.7f, 5.5f, 9.4f)); g.DrawLine(p, 2, 5.7f, 11, 5.7f); g.DrawArc(p, 6.3f, 5.7f, 9.4f, 9.4f, -90, 180); g.DrawLine(p, 11, 15.1f, 6, 15.1f); break;
                    case "redo": g.DrawLines(p, Pts(12.5f, 2, 16, 5.7f, 12.5f, 9.4f)); g.DrawLine(p, 16, 5.7f, 7, 5.7f); g.DrawArc(p, 2.3f, 5.7f, 9.4f, 9.4f, 90, 180); g.DrawLine(p, 7, 15.1f, 12, 15.1f); break;
                    case "minus": g.DrawLine(p, 4, 9, 14, 9); break;
                    case "plus": g.DrawLine(p, 4, 9, 14, 9); g.DrawLine(p, 9, 4, 9, 14); break;
                    case "copy": g.DrawRectangle(p, 6, 6, 10.5f, 10.5f); g.DrawLines(p, Pts(3, 12, 1.5f, 12, 1.5f, 1.5f, 12, 1.5f, 12, 3)); break;
                    case "save": g.DrawLine(p, 9, 1.5f, 9, 11); g.DrawLines(p, Pts(5, 7.3f, 9, 11.3f, 13, 7.3f)); g.DrawLines(p, Pts(1.5f, 12, 1.5f, 16.5f, 16.5f, 16.5f, 16.5f, 12)); break;
                    case "trash": g.DrawLine(p, 2, 4, 16, 4); g.DrawLines(p, Pts(6.5f, 4, 6.5f, 1.5f, 11.5f, 1.5f, 11.5f, 4)); g.DrawLines(p, Pts(4, 4, 5, 16.5f, 13, 16.5f, 14, 4)); break;
                }
            }
            g.Restore(st);
        }

        static PointF[] Pts(params float[] v)
        {
            PointF[] r = new PointF[v.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = new PointF(v[i * 2], v[i * 2 + 1]);
            return r;
        }

        public const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags LeftMid = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags RightMid = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
    }

    /// <summary>Nút bo góc: có thể kèm biểu tượng, dòng giải thích và phím tắt.</summary>
    class FlatBtn : Button
    {
        public bool Primary, Quiet, Card;
        public string Glyph, Sub, Chip;
        readonly float k;
        bool hover, press;

        public FlatBtn(float k)
        {
            this.k = k;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { press = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { press = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            bool hot = Enabled && (hover || press);
            Color fill = Primary ? (hot ? Theme.AccentDark : Theme.Accent) : press ? Theme.Line : hot ? Theme.Hover : Parent.BackColor;
            if (Primary && !Enabled) fill = Theme.Line;
            Color fore = !Enabled ? Color.FromArgb(178, 182, 187) : Primary ? Color.White : Theme.Text;
            Theme.Fill(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 6 * k, fill, Primary || Quiet ? Color.Empty : Theme.Line);
            if (Focused && ShowFocusCues) Theme.Focus(g, this, 6 * k);

            float ic = 18 * k;
            if (Card)
            {
                float pad = 14 * k;
                Theme.Icon(g, Glyph, pad, (Height - ic) / 2, k, Primary ? Color.White : Theme.Accent);
                int x = (int)(pad + ic + 14 * k), right = (int)(12 * k);
                if (!string.IsNullOrEmpty(Chip))
                {
                    int cw = TextRenderer.MeasureText(Chip, Font).Width + (int)(8 * k);
                    Rectangle cr = new Rectangle(Width - right - cw, (Height - (int)(24 * k)) / 2, cw, (int)(24 * k));
                    Theme.Fill(g, cr, 4 * k, Primary ? Color.FromArgb(45, 255, 255, 255) : Theme.Hover, Color.Empty);
                    TextRenderer.DrawText(g, Chip, Font, cr, Primary ? Color.White : Theme.Sub, Theme.Center);
                    right += cw + (int)(8 * k);
                }
                int w = Width - x - right;
                if (string.IsNullOrEmpty(Sub)) TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, w, Height), fore, Theme.LeftMid);
                else
                {
                    using (Font b = new Font(Font, FontStyle.Bold))
                        TextRenderer.DrawText(g, Text, b, new Rectangle(x, (int)(Height / 2 - 21 * k), w, (int)(21 * k)), fore, Theme.LeftMid);
                    TextRenderer.DrawText(g, Sub, Font, new Rectangle(x, Height / 2, w, (int)(20 * k)), Primary ? Color.FromArgb(225, 236, 252) : Theme.Sub, Theme.LeftMid);
                }
                return;
            }
            if (Glyph == null) { TextRenderer.DrawText(g, Text, Font, ClientRectangle, fore, Theme.Center); return; }
            if (Text.Length == 0) { Theme.Icon(g, Glyph, (Width - ic) / 2, (Height - ic) / 2, k, fore); return; }
            float tw = TextRenderer.MeasureText(g, Text, Font, Size, TextFormatFlags.NoPadding).Width, gap = 7 * k, s = k * 0.9f;
            float left = (Width - tw - gap - 18 * s) / 2;
            Theme.Icon(g, Glyph, left, (Height - 18 * s) / 2, s, fore);
            TextRenderer.DrawText(g, Text, Font, new Rectangle((int)(left + 18 * s + gap), 0, Width, Height), fore, Theme.LeftMid);
        }
    }

    /// <summary>Dãy lựa chọn nhìn thấy hết cùng lúc, thay cho hộp xổ xuống.</summary>
    class Segment : Control
    {
        readonly string[] items; readonly float k;
        readonly Action<Graphics, RectangleF, Color, int> draw;
        int sel, hot = -1;
        public event EventHandler Picked;

        /// <param name="draw">Vẽ hình thay chữ; null thì hiện chữ</param>
        public Segment(string[] items, float k, Action<Graphics, RectangleF, Color, int> draw)
        {
            this.items = items; this.k = k; this.draw = draw;
            TabStop = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        }
        public int Index { get { return sel; } set { if (sel != value) { sel = value; Invalidate(); } } }

        void Pick(int i)
        {
            if (i < 0 || i >= items.Length || i == sel) return;
            Index = i;
            if (Picked != null) Picked(this, EventArgs.Empty);
        }
        int At(int x) { return Math.Max(0, Math.Min(items.Length - 1, x * items.Length / Math.Max(1, Width))); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) Pick(At(e.X)); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int h = At(e.X); if (h != hot) { hot = h; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = -1; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override bool IsInputKey(Keys d) { return d == Keys.Left || d == Keys.Right || base.IsInputKey(d); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left) Pick(sel - 1);
            if (e.KeyCode == Keys.Right) Pick(sel + 1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            Theme.Fill(g, new RectangleF(0, 0, Width - 1, Height - 1), 6 * k, Theme.Hover, Color.Empty);
            float w = (Width - 1f) / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                RectangleF r = new RectangleF(i * w + 2 * k, 2 * k, w - 4 * k, Height - 1 - 4 * k);
                if (i == sel) Theme.Fill(g, r, 5 * k, Color.White, Theme.Accent);
                else if (i == hot) Theme.Fill(g, r, 5 * k, Theme.Line, Color.Empty);
                Color c = i == sel ? Theme.Accent : Theme.Sub;
                if (draw != null) draw(g, r, c, i);
                else TextRenderer.DrawText(g, items[i], Font, Rectangle.Round(r), i == sel ? Theme.Accent : Theme.Text, Theme.Center);
            }
            Theme.Focus(g, this, 6 * k);
        }
    }

    /// <summary>Thanh kéo chọn nhanh một giá trị.</summary>
    class Slider : Control
    {
        readonly int min, max; readonly float k;
        int val; bool drag;
        public event EventHandler Moved;

        public Slider(int min, int max, float k)
        {
            this.min = min; this.max = max; this.k = k;
            val = min; TabStop = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        }
        public int Value { get { return val; } set { int v = Math.Max(min, Math.Min(max, value)); if (v != val) { val = v; Invalidate(); } } }

        float R { get { return 7 * k; } }
        void Set(int v)
        {
            int old = val; Value = v;
            if (val != old && Moved != null) Moved(this, EventArgs.Empty);
        }
        void FromX(int x) { Set(min + (int)Math.Round((x - R - 1) / Math.Max(1f, Width - 2 * R - 2) * (max - min))); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { drag = true; FromX(e.X); } }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (drag) FromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); drag = false; }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override bool IsInputKey(Keys d) { return d == Keys.Left || d == Keys.Right || base.IsInputKey(d); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left) Set(val - 1);
            if (e.KeyCode == Keys.Right) Set(val + 1);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            float x = R + 1 + (Width - 2 * R - 2) * (val - min) / Math.Max(1f, max - min), y = Height / 2f, t = 4 * k;
            Theme.Fill(g, new RectangleF(R, y - t / 2, Width - 2 * R, t), t / 2, Theme.Line, Color.Empty);
            if (x > R + 1) Theme.Fill(g, new RectangleF(R, y - t / 2, x - R, t), t / 2, Theme.Accent, Color.Empty);
            using (Brush b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, x - R, y - R, 2 * R, 2 * R);
            if (Focused) using (Pen p = new Pen(Color.FromArgb(110, Theme.Accent), 3)) g.DrawEllipse(p, x - R, y - R, 2 * R, 2 * R);
        }
    }

    /// <summary>Công tắc bật tắt, bấm được cả dòng chữ.</summary>
    class Switch : CheckBox
    {
        readonly float k;
        public Switch(float k)
        {
            this.k = k;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            TextRenderer.DrawText(g, Text, Font, new Rectangle((int)(3 * k), 0, Width - (int)(45 * k), Height), Theme.Text, Theme.LeftMid);
            float w = 34 * k, h = 18 * k, x = Width - w - 2, y = (Height - h) / 2;
            Theme.Fill(g, new RectangleF(x, y, w, h), h / 2, Checked ? Theme.Accent : Color.FromArgb(154, 160, 166), Color.Empty);
            float d = h - 5 * k;
            g.FillEllipse(Brushes.White, Checked ? x + w - d - 2.5f * k : x + 2.5f * k, y + 2.5f * k, d, d);
            if (Focused && ShowFocusCues) Theme.Focus(g, this, 4 * k);
        }
    }

    /// <summary>Hàng màu chọn nhanh, ô cuối mở bảng màu đầy đủ.</summary>
    class Swatches : Control
    {
        readonly Color[] colors; readonly float k;
        Color cur; int hot = -1;
        public event Action<Color> Picked;
        public event EventHandler More;

        public Swatches(Color[] colors, float k)
        {
            this.colors = colors; this.k = k;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }
        public Color Current { get { return cur; } set { if (cur != value) { cur = value; Invalidate(); } } }
        int At(int x) { return Math.Max(0, Math.Min(colors.Length, x * (colors.Length + 1) / Math.Max(1, Width))); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int h = At(e.X); if (h != hot) { hot = h; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = -1; Invalidate(); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int i = At(e.X);
            if (i < colors.Length) { if (Picked != null) Picked(colors[i]); }
            else if (More != null) More(this, EventArgs.Empty);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float w = (float)Width / (colors.Length + 1), d = 18 * k, cy = Height / 2f;
            bool known = false;
            for (int i = 0; i <= colors.Length; i++)
            {
                float cx = w * i + w / 2, r = d / 2 + (i == hot ? k : 0);
                bool more = i == colors.Length, on = more ? !known : colors[i].ToArgb() == cur.ToArgb();
                if (!more && on) known = true;
                Color fill = more ? (on ? cur : Color.White) : colors[i];
                using (Brush b = new SolidBrush(fill)) g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r);
                using (Pen p = new Pen(Color.FromArgb(60, 0, 0, 0))) g.DrawEllipse(p, cx - r, cy - r, 2 * r, 2 * r);
                if (more) Theme.Icon(g, "plus", cx - 6 * k, cy - 6 * k, k * 0.67f, fill.GetBrightness() > 0.6f ? Theme.Sub : Color.White);
                if (on) using (Pen p = new Pen(Theme.Accent, 2 * k)) g.DrawEllipse(p, cx - r - 2.5f * k, cy - r - 2.5f * k, 2 * r + 5 * k, 2 * r + 5 * k);
            }
        }
    }

    /// <summary>Mẫu viền xem trước, vẽ bằng chính bộ xuất ảnh.</summary>
    class FrameThumb : Control
    {
        readonly FrameStyle style; readonly float k;
        bool on, hover;
        static Bitmap sample;

        public FrameThumb(string name, FrameStyle style, float k)
        {
            Text = name; this.style = style; this.k = k;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }
        public bool On { get { return on; } set { if (on != value) { on = value; Invalidate(); } } }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        static Bitmap Sample()
        {
            if (sample != null) return sample;
            sample = new Bitmap(260, 150, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            sample.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(sample))
            using (Brush head = new SolidBrush(Color.FromArgb(95, 125, 155)))
            using (Brush line = new SolidBrush(Color.FromArgb(222, 226, 231)))
            {
                g.Clear(Color.White);
                g.FillRectangle(head, 0, 0, 260, 34);
                for (int i = 0; i < 3; i++) g.FillRectangle(line, 22, 56 + i * 28, i == 2 ? 130 : 216, 12);
            }
            return sample;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            int cap = (int)(24 * k);
            Rectangle box = new Rectangle(1, 1, Width - 3, Height - cap - 3);
            Theme.Fill(g, box, 6 * k, Color.FromArgb(232, 234, 237), on ? Theme.Accent : hover ? Theme.Sub : Theme.Line);
            if (on) using (GraphicsPath p = Shape.Rounded(box, 6 * k)) using (Pen pen = new Pen(Theme.Accent, 2 * k)) g.DrawPath(pen, p);
            Size o = Renderer.OuterSize(Sample(), style);
            float z = Math.Min((box.Width - 14 * k) / o.Width, (box.Height - 12 * k) / o.Height);
            GraphicsState st = g.Save();
            g.TranslateTransform(box.X + (box.Width - o.Width * z) / 2, box.Y + (box.Height - o.Height * z) / 2);
            g.ScaleTransform(z, z);
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            Renderer.DrawBase(g, Sample(), style);
            g.Restore(st);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, Height - cap, Width, cap), on ? Theme.Accent : Theme.Text, Theme.Center);
        }
    }
}
