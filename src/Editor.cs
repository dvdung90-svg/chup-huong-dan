using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ChupHuongDan
{
    /// <summary>Nút công cụ có biểu tượng vẽ sẵn, tên và phím tắt.</summary>
    class ToolButton : Control
    {
        public readonly Tool Tool;
        public bool On;
        readonly string key; readonly float k;
        bool hover;

        public ToolButton(Tool t, string text, string key, float k)
        {
            Tool = t; Text = text; this.key = key; this.k = k;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent.BackColor);
            Color fore = On ? Theme.Accent : Theme.Text;
            if (On || hover)
                using (GraphicsPath p = Shape.Rounded(new RectangleF(0, 0, Width - 1, Height - 1), 6 * k))
                using (Brush b = new SolidBrush(On ? Theme.AccentSoft : Theme.Hover)) g.FillPath(b, p);
            GraphicsState st = g.Save();
            g.TranslateTransform(9 * k, (Height - 18 * k) / 2);
            g.ScaleTransform(k, k);
            DrawIcon(g, fore);
            g.Restore(st);
            TextRenderer.DrawText(g, Text, Font, new Rectangle((int)(35 * k), 0, Width - (int)(35 * k), Height), fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, key, Font, new Rectangle(0, 0, Width - (int)(9 * k), Height), Color.FromArgb(128, 134, 139),
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPadding);
        }

        // Khung biểu tượng 18 x 18
        void DrawIcon(Graphics g, Color c)
        {
            using (Pen p = new Pen(c, 1.8f))
            using (Brush b = new SolidBrush(c))
            using (Brush soft = new SolidBrush(Color.FromArgb(70, c)))
            {
                p.LineJoin = LineJoin.Round; p.StartCap = p.EndCap = LineCap.Round;
                switch (Tool)
                {
                    case Tool.Select:
                        g.FillPolygon(b, new PointF[] { new PointF(4, 1), new PointF(4, 15), new PointF(7.6f, 11.8f), new PointF(10, 17), new PointF(12.4f, 16), new PointF(10, 10.8f), new PointF(14.5f, 10.4f) });
                        break;
                    case Tool.Rect: using (GraphicsPath r = Shape.Rounded(new RectangleF(1.5f, 3, 15, 12), 2)) g.DrawPath(p, r); break;
                    case Tool.Ellipse: g.DrawEllipse(p, 1.5f, 3, 15, 12); break;
                    case Tool.Badge:
                        g.FillEllipse(b, 1, 1, 16, 16);
                        using (Pen w = new Pen(Color.White, 1.8f)) g.DrawLines(w, new PointF[] { new PointF(6.8f, 6.8f), new PointF(9.4f, 5), new PointF(9.4f, 13.4f) });
                        break;
                    case Tool.Arrow:
                        g.DrawLine(p, 2, 16, 14, 4);
                        g.DrawLines(p, new PointF[] { new PointF(7.5f, 3), new PointF(15, 3), new PointF(15, 10.5f) });
                        break;
                    case Tool.Line: g.DrawLine(p, 2, 16, 16, 2); break;
                    case Tool.Text: g.DrawLine(p, 3, 3, 15, 3); g.DrawLine(p, 9, 3, 9, 16); break;
                    case Tool.Highlight: g.FillRectangle(soft, 1, 5, 16, 8); g.DrawLine(p, 1.5f, 15, 16.5f, 15); break;
                    case Tool.Blur:
                        for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) g.FillRectangle((x + y) % 2 == 0 ? b : soft, 1.5f + x * 5, 1.5f + y * 5, 5, 5);
                        break;
                    case Tool.Spotlight:
                        g.FillRectangle(b, 1, 2, 16, 14);
                        using (Brush w = new SolidBrush(Color.White)) g.FillRectangle(w, 5, 6, 8, 6);
                        break;
                    case Tool.Crop:
                        g.DrawLines(p, new PointF[] { new PointF(4.5f, 1), new PointF(4.5f, 13.5f), new PointF(17, 13.5f) });
                        g.DrawLines(p, new PointF[] { new PointF(1, 4.5f), new PointF(13.5f, 4.5f), new PointF(13.5f, 17) });
                        break;
                }
            }
        }
    }

    public class EditorForm : Form
    {
        static readonly Color[] Palette = {
            Color.FromArgb(229, 57, 53), Color.FromArgb(251, 140, 0), Color.FromArgb(255, 235, 59), Color.FromArgb(67, 160, 71),
            Color.FromArgb(30, 136, 229), Color.FromArgb(142, 36, 170), Color.FromArgb(33, 33, 33), Color.White };

        readonly Canvas cv;
        readonly List<ToolButton> tools = new List<ToolButton>();
        readonly ToolTip tip = new ToolTip();
        Panel top, left, right, body;
        Label status, title, subtitle, help, numLabel;
        Segment tabs, cDash, cFill, cNumStyle, cShape, cPos, cBack;
        FlatBtn btnUndo, btnRedo, btnZoom;
        Button btnBorderColor, btnBack;
        Swatches swatches;
        NumericUpDown nWidth, nRadius, nNumber, nBadge, nFont, nfBorder, nfRadius, nfPad;
        Switch kShadow, kNumbered, kfShadow;
        bool loading;
        float k = 1;
        string savedPath;

        public Canvas View { get { return cv; } }

        public EditorForm(Bitmap img)
        {
            cv = new Canvas(Renderer.Normalize(img));
            img.Dispose();
            Text = "Đánh dấu ảnh – Chụp Hướng Dẫn";
            Icon = MainForm.AppIcon();
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            BackColor = Color.White;
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(wa.X + 20, wa.Y + 20); // để tạo cửa sổ đúng màn hình, lấy đúng DPI
            k = Native.Scale(Handle);
            // Vừa với ảnh, nhưng không nhỏ hơn mức dùng được và không quá màn hình
            Size s = new Size(Math.Min((int)(wa.Width * .95), Math.Max(S(1080), cv.Img.Width + S(530))),
                Math.Min((int)(wa.Height * .95), Math.Max(S(800), cv.Img.Height + S(190))));
            Bounds = new Rectangle(wa.X + (wa.Width - s.Width) / 2, wa.Y + (wa.Height - s.Height) / 2, s.Width, s.Height);
            MinimumSize = new Size(Math.Min(S(860), wa.Width), Math.Min(S(480), wa.Height));

            cv.Changed += delegate { Sync(); };
            cv.EditNumber += delegate { nNumber.Focus(); nNumber.Select(0, 9); };
            BuildUi();
        }

        int S(int v) { return (int)Math.Round(v * k); }

        protected override void OnShown(EventArgs e) { base.OnShown(e); cv.FirstFit(); cv.Focus(); }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == Native.WM_DPICHANGED && cv != null && top != null)
            {
                k = (m.WParam.ToInt64() & 0xFFFF) / 96f;
                BuildUi();
            }
        }

        // ---------- Dựng giao diện ----------
        void BuildUi()
        {
            SuspendLayout();
            CloseToast();
            Controls.Remove(cv);
            while (Controls.Count > 0) Controls[0].Dispose();
            tools.Clear(); rows.Clear(); thumbs.Clear();
            Font = new Font("Segoe UI", S(13), GraphicsUnit.Pixel);
            cv.Ui = k;

            top = new Panel(); top.Dock = DockStyle.Top; top.Height = S(56);
            left = new Panel(); left.Dock = DockStyle.Left; left.Width = S(172); left.AutoScroll = true;
            right = new Panel(); right.Dock = DockStyle.Right; right.Width = S(PanelWidth);
            status = new Label(); status.Dock = DockStyle.Bottom; status.Height = S(32);
            status.TextAlign = ContentAlignment.MiddleLeft; status.Padding = new Padding(S(16), 0, 0, 0); status.ForeColor = Theme.Sub;
            status.AutoEllipsis = true;
            top.BackColor = left.BackColor = right.BackColor = status.BackColor = Color.White;
            cv.Dock = DockStyle.Fill;
            Controls.Add(cv); Controls.Add(left); Controls.Add(right); Controls.Add(status); Controls.Add(top);

            BuildTop(); BuildTools(); BuildProps();
            ResumeLayout(true);
            Sync();
        }

        FlatBtn Btn(Control parent, string glyph, string text, int x, int y, int w, int h, string hint, EventHandler click)
        {
            FlatBtn b = new FlatBtn(k);
            b.Text = text; b.Glyph = glyph;
            b.SetBounds(S(x), S(y), S(w), S(h));
            if (hint != null) { tip.SetToolTip(b, hint); b.AccessibleName = text.Length > 0 ? text : hint; }
            b.Click += click;
            parent.Controls.Add(b);
            return b;
        }

        void BuildTop()
        {
            Btn(top, "region", "Chụp mới", 12, 11, 112, 34, "Ẩn cửa sổ này và chụp ảnh khác", delegate { MainForm.Instance.StartCapture(CaptureKind.Region, this); });
            Btn(top, "image", "", 130, 11, 36, 34, "Mở ảnh có sẵn (Ctrl+O)", delegate { OpenFile(this); });
            btnUndo = Btn(top, "undo", "", 184, 11, 36, 34, "Hoàn tác (Ctrl+Z)", delegate { cv.Undo(); });
            btnRedo = Btn(top, "redo", "", 222, 11, 36, 34, "Làm lại (Ctrl+Y)", delegate { cv.Redo(); });
            FlatBtn zo = Btn(top, "minus", "", 276, 11, 32, 34, "Thu nhỏ (Ctrl+lăn chuột)", delegate { cv.SetZoom(cv.Zoom / 1.25f, cv.Middle); });
            btnZoom = Btn(top, null, "100%", 310, 11, 58, 34, "Đổi giữa vừa cửa sổ và cỡ thật", delegate
            {
                if (cv.Zoom == 1) cv.Fit(); else cv.SetZoom(1, cv.Middle);
            });
            FlatBtn zi = Btn(top, "plus", "", 370, 11, 32, 34, "Phóng to (Ctrl+lăn chuột)", delegate { cv.SetZoom(cv.Zoom * 1.25f, cv.Middle); });
            foreach (FlatBtn b in new FlatBtn[] { btnUndo, btnRedo, zo, btnZoom, zi }) b.Quiet = true;

            Panel p = new Panel(); p.Dock = DockStyle.Right; p.Width = S(364);
            top.Controls.Add(p);
            Btn(p, null, "Lưu thành…", 0, 11, 98, 34, "Chọn tên, thư mục, PNG hoặc JPG (Ctrl+Shift+S)", delegate { SaveAs(); }).Quiet = true;
            Btn(p, "save", "Lưu", 104, 11, 88, 34, "Lưu ngay vào thư mục ảnh (Ctrl+S)", delegate { QuickSave(); });
            Btn(p, "copy", "Sao chép ảnh", 200, 11, 148, 34, "Rồi dán vào Word, Google Docs… (Ctrl+C)", delegate { CopyImage(); }).Primary = true;
        }

        static readonly Tool[] ToolIds = { Tool.Select, Tool.Rect, Tool.Ellipse, Tool.Badge, Tool.Arrow, Tool.Line, Tool.Text, Tool.Highlight, Tool.Blur, Tool.Spotlight, Tool.Crop };
        public static readonly string[] ToolNames = { "Chọn", "Khung vuông", "Hình tròn", "Số thứ tự", "Mũi tên", "Đường kẻ", "Chữ", "Tô sáng", "Che mờ", "Làm nổi", "Cắt ảnh" };
        static readonly string[] ToolHints = {
            "Bấm vào một đánh dấu để di chuyển hoặc đổi kiểu. Bấm đúp vào chữ để sửa chữ.",
            "Kéo chuột quanh chỗ cần chỉ. Giữ Shift để ra hình vuông.",
            "Kéo chuột quanh chỗ cần chỉ. Giữ Shift để ra hình tròn đều.",
            "Bấm vào từng chỗ theo thứ tự các bước, số tự tăng.",
            "Kéo từ chỗ trống tới chỗ cần chỉ. Giữ Shift để mũi tên thẳng.",
            "Kéo để kẻ đường. Giữ Shift để đường thẳng ngang, dọc hoặc chéo.",
            "Bấm vào chỗ muốn ghi chú rồi gõ. Bấm ra ngoài khi xong.",
            "Kéo qua dòng chữ cần tô như bút dạ quang.",
            "Kéo qua tên, số điện thoại… cần che.",
            "Kéo quanh vùng cần người đọc chú ý, phần còn lại sẽ tối đi.",
            "Kéo chọn phần muốn giữ lại. Cắt nhầm thì bấm Ctrl+Z." };

        public void KeysChanged() { cv.CommitText(); BuildUi(); }

        void BuildTools()
        {
            int ty = 8;
            for (int i = 0; i < ToolIds.Length; i++)
            {
                // Tách nhóm: chọn | vẽ thêm | xử lý vùng ảnh | cắt
                if (i == 1 || i == 7 || i == 10)
                {
                    Panel line = new Panel(); line.BackColor = Theme.Line;
                    line.SetBounds(S(18), S(ty + 6), S(132), 1);
                    left.Controls.Add(line);
                    ty += 13;
                }
                ToolButton b = new ToolButton(ToolIds[i], ToolNames[i], KeyText.Name(Settings.ToolKeys[i]), k);
                b.SetBounds(S(10), S(ty), S(150), S(36));
                b.AccessibleName = ToolNames[i];
                tip.SetToolTip(b, ToolHints[i]);
                b.Click += delegate(object o, EventArgs e) { cv.SetTool(((ToolButton)o).Tool); cv.Focus(); };
                left.Controls.Add(b); tools.Add(b);
                ty += 38;
            }
        }

        // ---------- Bảng bên phải: chỉ hiện dòng liên quan ----------
        const int PanelWidth = 296, RowWidth = 252;
        class Row { public Panel P; public int H; public Func<bool> Show; }
        readonly List<Row> rows = new List<Row>();
        readonly List<FrameThumb> thumbs = new List<FrameThumb>();

        Panel AddRow(int h, Func<bool> show)
        {
            Row r = new Row();
            r.P = new Panel(); r.P.BackColor = Color.White; r.P.Visible = false;
            r.P.Size = new Size(S(RowWidth), S(h));
            r.H = h; r.Show = show;
            body.Controls.Add(r.P);
            rows.Add(r);
            return r.P;
        }
        Label Lbl(Panel p, string t, int x, int y, int w, int h, Color c, bool bold)
        {
            Label l = new Label();
            l.Text = t; l.ForeColor = c; l.TextAlign = ContentAlignment.MiddleLeft;
            l.UseMnemonic = false;
            if (bold) l.Font = new Font(Font, FontStyle.Bold);
            l.SetBounds(S(x), S(y), S(w), S(h));
            p.Controls.Add(l);
            return l;
        }
        void Head(string t, Func<bool> show) { Lbl(AddRow(34, show), t, 0, 10, RowWidth, 22, Theme.Text, true); }

        NumericUpDown NumBox(Panel p, int x, int w, int min, int max, Action<int> set)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = min; n.Maximum = max;
            n.SetBounds(S(x), S(4), S(w), S(26));
            n.ValueChanged += delegate { if (!loading) set((int)n.Value); };
            p.Controls.Add(n);
            return n;
        }
        /// <summary>Thanh kéo để chỉnh nhanh, ô số bên cạnh để nhập chính xác.</summary>
        NumericUpDown Num(string name, int min, int max, int slideMax, Action<int> set, Func<bool> show)
        {
            Panel p = AddRow(36, show);
            Lbl(p, name, 0, 4, 88, 26, Theme.Text, false);
            NumericUpDown n = NumBox(p, RowWidth - 54, 54, min, max, set);
            Slider s = new Slider(min, slideMax, k);
            s.AccessibleName = n.AccessibleName = name;
            s.SetBounds(S(88), S(4), S(104), S(26));
            s.Moved += delegate { if (!loading) n.Value = s.Value; };
            n.ValueChanged += delegate { s.Value = (int)n.Value; };
            p.Controls.Add(s);
            return n;
        }
        Segment Seg(string name, string[] items, Action<Graphics, RectangleF, Color, int> draw, Action<int> set, Func<bool> show)
        {
            Panel p = AddRow(38, show);
            Lbl(p, name, 0, 4, 88, 28, Theme.Text, false);
            Segment s = new Segment(items, k, draw);
            s.AccessibleName = name;
            s.SetBounds(S(88), S(4), S(RowWidth - 88), S(28));
            s.Picked += delegate { if (!loading) set(s.Index); };
            p.Controls.Add(s);
            if (draw != null) tip.SetToolTip(s, string.Join("  ·  ", items));
            return s;
        }
        Switch Check(string name, Action<bool> set, Func<bool> show)
        {
            Switch c = new Switch(k);
            c.Text = name;
            c.SetBounds(0, S(3), S(RowWidth), S(26));
            c.CheckedChanged += delegate { if (!loading) set(c.Checked); };
            AddRow(33, show).Controls.Add(c);
            return c;
        }
        Button ColorRow(string name, Func<Color> get, Action<Color> set, Func<bool> show)
        {
            Panel p = AddRow(36, show);
            Lbl(p, name, 0, 4, 88, 26, Theme.Text, false);
            Button b = new Button();
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Theme.Line;
            b.AccessibleName = name;
            b.SetBounds(S(88), S(4), S(RowWidth - 88), S(26));
            b.Click += delegate { Color c; if (PickColor(get(), out c)) set(c); };
            p.Controls.Add(b);
            return b;
        }

        // Hình minh hoạ cho các lựa chọn
        void DrawDash(Graphics g, RectangleF r, Color c, int i)
        {
            using (Pen p = new Pen(c, 2.4f * k))
            {
                if (i == 1) p.DashPattern = new float[] { 2.6f, 1.6f };
                if (i == 2) { p.DashPattern = new float[] { 0.1f, 2f }; p.DashCap = DashCap.Round; }
                g.DrawLine(p, r.X + 9 * k, r.Y + r.Height / 2, r.Right - 9 * k, r.Y + r.Height / 2);
            }
        }
        void DrawFill(Graphics g, RectangleF r, Color c, int i)
        {
            float w = 22 * k, h = 13 * k;
            Theme.Fill(g, new RectangleF(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h), 3 * k,
                i == 0 ? Color.Transparent : i == 1 ? Color.FromArgb(70, c) : c, c);
        }
        void DrawBadgeShape(Graphics g, RectangleF r, Color c, int i)
        {
            float d = 18 * k;
            RectangleF b = new RectangleF(r.X + (r.Width - d) / 2, r.Y + (r.Height - d) / 2, d, d);
            Theme.Fill(g, b, i == 0 ? d / 2 : 4 * k, c, Color.Empty);
            using (Font f = new Font("Segoe UI", 11 * k, FontStyle.Bold, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, "1", f, Rectangle.Round(b), Color.White, Theme.Center);
        }
        void DrawCorner(Graphics g, RectangleF r, Color c, int i)
        {
            float w = 18 * k, h = 11 * k, d = 7 * k;
            RectangleF b = new RectangleF(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
            using (Pen p = new Pen(c, 1.4f * k)) g.DrawRectangle(p, b.X, b.Y, b.Width, b.Height);
            using (Brush br = new SolidBrush(c))
                g.FillEllipse(br, ((i & 1) == 0 ? b.X : b.Right) - d / 2, (i < 2 ? b.Y : b.Bottom) - d / 2, d, d);
        }

        Tool Ctx { get { return cv.Sel != null ? cv.Sel.Kind : cv.Tool; } }
        bool Is(params Tool[] t) { return tabs.Index == 0 && Array.IndexOf(t, Ctx) >= 0; }
        bool Boxy { get { return Is(Tool.Rect, Tool.Ellipse); } }
        bool NumberOn { get { return Is(Tool.Badge) || (Boxy && (cv.Sel != null ? cv.Sel.S : Settings.Cur).Numbered); } }
        bool OnFrame { get { return tabs.Index == 1; } }

        void BuildProps()
        {
            loading = true;
            tabs = new Segment(new string[] { "Đánh dấu", "Viền ảnh" }, k, null);
            tabs.SetBounds(S(16), S(10), S(RowWidth), S(34));
            tabs.Picked += delegate { Arrange(); };
            right.Controls.Add(tabs);
            body = new Panel(); body.AutoScroll = true; body.BackColor = Color.White;
            body.SetBounds(0, S(50), S(PanelWidth), right.Height - S(50));
            body.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            right.Controls.Add(body);

            Panel p = AddRow(50, delegate { return !OnFrame; });
            title = Lbl(p, "", 0, 6, RowWidth, 22, Theme.Text, true);
            subtitle = Lbl(p, "", 0, 27, RowWidth, 20, Theme.Sub, false);

            p = AddRow(84, delegate { return Is(Tool.Select, Tool.Blur, Tool.Crop) && cv.Sel == null; });
            help = Lbl(p, "", 0, 2, RowWidth, 78, Theme.Sub, false);
            help.TextAlign = ContentAlignment.TopLeft;

            Func<bool> stroke = delegate { return Is(Tool.Rect, Tool.Ellipse, Tool.Arrow, Tool.Line); };
            p = AddRow(38, delegate { return tabs.Index == 0 && !Is(Tool.Select, Tool.Blur, Tool.Spotlight, Tool.Crop); });
            swatches = new Swatches(Palette, k);
            swatches.SetBounds(0, S(2), S(RowWidth), S(32));
            swatches.Picked += SetColor;
            swatches.More += delegate { Color c; if (PickColor(CurrentColor(), out c)) SetColor(c); };
            tip.SetToolTip(swatches, "Màu. Bấm dấu + để chọn màu khác");
            p.Controls.Add(swatches);

            nFont = Num("Cỡ chữ", 8, 200, 80, delegate(int v) { Apply("font", delegate(Style s) { s.FontSize = v; }); }, delegate { return Is(Tool.Text); });
            nWidth = Num("Độ dày nét", 1, 40, 16, delegate(int v) { Apply("width", delegate(Style s) { s.Width = v; }); }, stroke);
            cDash = Seg("Kiểu nét", new string[] { "Liền", "Gạch", "Chấm" }, DrawDash, delegate(int v) { Apply("dash", delegate(Style s) { s.Dash = v; }); }, stroke);
            cFill = Seg("Tô nền", new string[] { "Không", "Nhạt", "Đặc" }, DrawFill, delegate(int v) { Apply("fill", delegate(Style s) { s.Fill = v; }); },
                delegate { return Is(Tool.Rect, Tool.Ellipse, Tool.Text); });
            nRadius = Num("Bo góc", 0, 100, 40, delegate(int v) { Apply("radius", delegate(Style s) { s.Radius = v; }); }, delegate
            {
                return Is(Tool.Rect, Tool.Spotlight) || (Is(Tool.Text) && (cv.Sel != null ? cv.Sel.S : Settings.Cur).Fill > 0);
            });
            kShadow = Check("Đổ bóng", delegate(bool v) { Apply("shadow", delegate(Style s) { s.Shadow = v; }); },
                delegate { return tabs.Index == 0 && !Is(Tool.Select, Tool.Highlight, Tool.Blur, Tool.Spotlight, Tool.Crop); });
            kNumbered = Check("Kèm số thứ tự", SetNumbered, delegate { return Boxy; });

            Func<bool> num = delegate { return NumberOn; };
            p = AddRow(36, num);
            numLabel = Lbl(p, "", 0, 4, 88, 26, Theme.Text, false);
            nNumber = NumBox(p, 88, 60, 1, 999, SetNumber);
            FlatBtn re = Btn(p, null, "Đánh lại từ 1", 156, 3, RowWidth - 156, 28, "Đánh số lại từ 1 theo thứ tự đã vẽ", delegate { cv.Renumber(); });
            cShape = Seg("Hình số", new string[] { "Tròn", "Vuông" }, DrawBadgeShape, delegate(int v) { Apply("bshape", delegate(Style s) { s.BadgeSquare = v == 1; }); }, num);
            cNumStyle = Seg("Kiểu số", new string[] { "1, 2, 3", "A, B, C" }, null, delegate(int v) { Apply("nstyle", delegate(Style s) { s.NumStyle = v; }); }, num);
            nBadge = Num("Cỡ số", 14, 200, 90, delegate(int v) { Apply("bsize", delegate(Style s) { s.BadgeSize = v; }); }, num);
            cPos = Seg("Vị trí số", new string[] { "Trên trái", "Trên phải", "Dưới trái", "Dưới phải" }, DrawCorner, delegate(int v) { Apply("bpos", delegate(Style s) { s.BadgePos = v; }); },
                delegate { return Boxy && NumberOn; });

            p = AddRow(48, delegate { return !OnFrame && cv.Sel != null; });
            Btn(p, "copy", "Nhân đôi", 0, 10, 122, 32, "Ctrl+D", delegate { cv.Duplicate(); cv.Focus(); });
            Btn(p, "trash", "Xoá", 130, 10, 122, 32, "Delete", delegate { cv.DeleteSel(); cv.Focus(); });

            // ----- Viền ảnh -----
            Func<bool> fr = delegate { return OnFrame; };
            Lbl(AddRow(46, fr), "Viền được giữ cho các ảnh sau, để cả tài liệu đồng bộ.", 0, 4, RowWidth, 40, Theme.Sub, false);
            for (int i = 0; i < PresetNames.Length; i += 2)
            {
                p = AddRow(104, fr);
                for (int j = i; j < Math.Min(i + 2, PresetNames.Length); j++)
                {
                    int id = j;
                    FrameThumb t = new FrameThumb(PresetNames[j], Preset(j), k);
                    t.AccessibleName = PresetNames[j];
                    t.SetBounds(S((j - i) * 130), S(2), S(122), S(98));
                    t.Click += delegate { SetPreset(id); };
                    p.Controls.Add(t); thumbs.Add(t);
                }
            }
            Head("Tinh chỉnh", fr);
            nfBorder = Num("Độ dày viền", 0, 60, 20, delegate(int v) { Settings.Frame.Border = v; FrameEdited(); }, fr);
            btnBorderColor = ColorRow("Màu viền", delegate { return Settings.Frame.BorderColor; }, delegate(Color c) { Settings.Frame.BorderColor = c; FrameEdited(); },
                delegate { return OnFrame && Settings.Frame.Border > 0; });
            nfRadius = Num("Bo góc", 0, 100, 40, delegate(int v) { Settings.Frame.Radius = v; FrameEdited(); }, fr);
            nfPad = Num("Khoảng đệm", 0, 200, 100, delegate(int v) { Settings.Frame.Pad = v; FrameEdited(); }, fr);
            Func<bool> hasBack = delegate { return OnFrame && Settings.Frame.Margin > Settings.Frame.Border; };
            cBack = Seg("Nền", new string[] { "Có màu", "Trong suốt" }, null, delegate(int v) { Settings.Frame.Transparent = v == 1; FrameEdited(); }, hasBack);
            btnBack = ColorRow("Màu nền", delegate { return Settings.Frame.Back; }, delegate(Color c) { Settings.Frame.Back = c; FrameEdited(); },
                delegate { return hasBack() && !Settings.Frame.Transparent; });
            kfShadow = Check("Đổ bóng cho ảnh", delegate(bool v) { Settings.Frame.Shadow = v; FrameEdited(); }, fr);
            loading = false;
        }

        string layoutKey;
        /// <summary>Xếp lại các dòng cần hiện từ trên xuống.</summary>
        void Arrange()
        {
            string key = "";
            foreach (Row r in rows) key += r.Show() ? '1' : '0';
            key += tabs.Index;
            if (key == layoutKey && rows[0].P.Tag != null) return;
            layoutKey = key; rows[0].P.Tag = this;
            body.SuspendLayout();
            body.AutoScrollPosition = Point.Empty;
            int y = 4;
            for (int i = 0; i < rows.Count; i++)
            {
                bool on = key[i] == '1';
                if (on) { rows[i].P.Location = new Point(S(16), S(y)); y += rows[i].H; }
                rows[i].P.Visible = on;
            }
            body.ResumeLayout(true);
        }

        // ---------- Đồng bộ bảng thuộc tính ----------
        bool Highlighting { get { return Ctx == Tool.Highlight; } }
        Color CurrentColor() { return cv.Sel != null ? cv.Sel.S.Color : Highlighting ? Settings.HiColor : Settings.Cur.Color; }

        static void SetNum(NumericUpDown n, float v) { n.Value = Math.Max(n.Minimum, Math.Min(n.Maximum, (decimal)Math.Round(v))); }

        Shape seenSel; Tool seenTool = Tool.Rect;

        void Sync()
        {
            loading = true;
            Shape sel = cv.Sel;
            Style s = sel != null ? sel.S : Settings.Cur;
            // Vừa chọn đánh dấu hoặc đổi công cụ: chuyển về đúng thẻ
            if ((sel != null && sel != seenSel) || cv.Tool != seenTool) tabs.Index = 0;
            seenSel = sel; seenTool = cv.Tool;

            foreach (ToolButton b in tools) { bool on = b.Tool == cv.Tool; if (b.On != on) { b.On = on; b.Invalidate(); } }
            int ti = Array.IndexOf(ToolIds, Ctx);
            title.Text = ToolNames[ti];
            subtitle.Text = sel != null ? "Đang sửa đánh dấu đã chọn" : cv.Tool == Tool.Select ? "Chưa chọn đánh dấu nào"
                : cv.Tool == Tool.Blur || cv.Tool == Tool.Crop ? "Kéo chuột trên ảnh để dùng" : "Kiểu cho lần vẽ tới";
            help.Text = ToolHints[ti];
            status.Text = ToolHints[Array.IndexOf(ToolIds, cv.Tool)];

            swatches.Current = CurrentColor();
            SetNum(nWidth, s.Width); cDash.Index = s.Dash; cFill.Index = s.Fill;
            SetNum(nRadius, s.Radius); SetNum(nFont, s.FontSize); kShadow.Checked = s.Shadow;
            kNumbered.Checked = s.Numbered;
            SetNum(nNumber, sel != null && sel.HasNumber ? sel.Number : cv.Next);
            numLabel.Text = sel != null && sel.HasNumber ? "Số này là" : "Số kế tiếp";
            cShape.Index = s.BadgeSquare ? 1 : 0; cNumStyle.Index = s.NumStyle;
            SetNum(nBadge, s.BadgeSize); cPos.Index = s.BadgePos;

            FrameStyle f = Settings.Frame;
            int preset = PresetOf(f);
            for (int i = 0; i < thumbs.Count; i++) thumbs[i].On = i == preset;
            SetNum(nfBorder, f.Border); SetNum(nfRadius, f.Radius); SetNum(nfPad, f.Pad);
            btnBorderColor.BackColor = f.BorderColor; btnBack.BackColor = f.Back;
            cBack.Index = f.Transparent ? 1 : 0; kfShadow.Checked = f.Shadow;

            btnUndo.Enabled = cv.CanUndo; btnRedo.Enabled = cv.CanRedo;
            btnZoom.Text = Math.Round(cv.Zoom * 100) + "%";
            loading = false;
            Arrange();
        }

        /// <summary>Áp kiểu cho đánh dấu đang chọn và nhớ làm mặc định cho lần vẽ sau.</summary>
        void Apply(string tag, Action<Style> set)
        {
            set(Settings.Cur);
            if (cv.Sel != null) { cv.PushUndo(tag); set(cv.Sel.S); }
            cv.Invalidate();
            Sync();
        }

        void SetColor(Color c)
        {
            if (Highlighting)
            {
                Settings.HiColor = c;
                if (cv.Sel != null) { cv.PushUndo("color"); cv.Sel.S.Color = c; }
                cv.Invalidate(); Sync();
            }
            else Apply("color", delegate(Style s) { s.Color = c; });
        }

        void SetNumbered(bool on)
        {
            Shape s = cv.Sel;
            Settings.Cur.Numbered = on;
            if (s != null && (s.Kind == Tool.Rect || s.Kind == Tool.Ellipse))
            {
                cv.PushUndo(null);
                s.S.Numbered = on;
                if (on) s.Number = cv.Next++;
                else if (s.Number == cv.Next - 1) cv.Next = s.Number;
            }
            cv.Invalidate(); Sync();
        }

        void SetNumber(int n)
        {
            if (cv.Sel != null && cv.Sel.HasNumber) { cv.PushUndo("number"); cv.Sel.Number = n; cv.Next = n + 1; }
            else cv.Next = n;
            cv.Invalidate(); Sync();
        }

        static readonly string[] PresetNames = { "Không viền", "Viền mảnh", "Viền đậm", "Bo góc + bóng", "Nền màu", "Nền xám" };
        static FrameStyle Preset(int i)
        {
            FrameStyle f = new FrameStyle();
            if (i == 1) f.Border = 1;
            else if (i == 2) { f.Border = 5; f.BorderColor = Color.FromArgb(30, 136, 229); }
            else if (i == 3) { f.Border = 1; f.Radius = 12; f.Pad = 28; f.Shadow = true; }
            else if (i == 4) { f.Radius = 12; f.Pad = 48; f.Shadow = true; f.Back = Color.FromArgb(187, 214, 251); }
            else if (i == 5) { f.Border = 1; f.Pad = 32; f.Back = Color.FromArgb(241, 243, 244); }
            return f;
        }
        /// <returns>-1 khi người dùng đã tự chỉnh</returns>
        static int PresetOf(FrameStyle f)
        {
            for (int i = 0; i < PresetNames.Length; i++)
            {
                FrameStyle p = Preset(i);
                if (p.Border == f.Border && p.Radius == f.Radius && p.Pad == f.Pad && p.Shadow == f.Shadow && p.Transparent == f.Transparent
                    && p.Back.ToArgb() == f.Back.ToArgb() && p.BorderColor.ToArgb() == f.BorderColor.ToArgb()) return i;
            }
            return -1;
        }
        void SetPreset(int i) { Settings.Frame = Preset(i); FrameEdited(); }

        void FrameEdited()
        {
            // Viền dùng chung cho mọi cửa sổ sửa đang mở, để ảnh trong một tài liệu đồng bộ
            foreach (Form f in Application.OpenForms)
            {
                EditorForm e = f as EditorForm;
                if (e != null) { e.cv.CommitText(); e.cv.FrameChanged(); e.Sync(); }
            }
        }

        bool PickColor(Color cur, out Color c)
        {
            using (ColorDialog d = new ColorDialog())
            {
                d.FullOpen = true; d.Color = cur;
                bool ok = d.ShowDialog(this) == DialogResult.OK;
                c = d.Color;
                return ok;
            }
        }

        // ---------- Thông báo ngắn nổi trên ảnh ----------
        Panel toast; Timer toastTimer;

        void CloseToast()
        {
            if (toastTimer != null) { toastTimer.Dispose(); toastTimer = null; }
            if (toast != null) { toast.Dispose(); toast = null; }
        }

        /// <param name="folder">true: kèm nút mở thư mục chứa ảnh vừa lưu</param>
        void Toast(string text, bool folder)
        {
            CloseToast();
            toast = new Panel();
            toast.BackColor = Theme.Text;
            Label l = new Label();
            l.Text = text; l.ForeColor = Color.White; l.UseMnemonic = false; l.AutoEllipsis = true;
            l.TextAlign = ContentAlignment.MiddleLeft;
            int link = folder ? S(116) : 0;
            int w = Math.Min(TextRenderer.MeasureText(text, Font).Width + S(12), Math.Max(S(200), cv.Width - link - S(80)));
            l.SetBounds(S(16), 0, w, S(44));
            toast.Controls.Add(l);
            if (folder)
            {
                string path = savedPath;
                Button b = new Button();
                b.Text = "Mở thư mục"; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 64, 67);
                b.ForeColor = Color.FromArgb(138, 180, 248); b.Font = new Font(Font, FontStyle.Bold);
                b.SetBounds(S(16) + w, S(6), S(108), S(32));
                b.Click += delegate { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\""); };
                toast.Controls.Add(b);
            }
            toast.Size = new Size(w + link + S(24), S(44));
            using (GraphicsPath p = Shape.Rounded(new RectangleF(0, 0, toast.Width, toast.Height), S(8))) toast.Region = new Region(p);
            toast.Location = new Point(cv.Left + (cv.Width - toast.Width) / 2, cv.Bottom - toast.Height - S(28));
            Controls.Add(toast);
            toast.BringToFront();
            toastTimer = new Timer();
            toastTimer.Interval = folder ? 6000 : 4000;
            toastTimer.Tick += delegate { CloseToast(); };
            toastTimer.Start();
        }

        // ---------- Xuất ảnh ----------
        Bitmap Result() { cv.CommitText(); return Renderer.Export(cv.Img, cv.Shapes, Settings.Frame); }

        void CopyImage()
        {
            using (Bitmap b = Result())
            using (Bitmap flat = Renderer.Flatten(b))
            using (MemoryStream png = new MemoryStream())
            {
                b.Save(png, ImageFormat.Png);
                DataObject d = new DataObject();
                d.SetData("PNG", false, png);  // giữ nền trong suốt nếu ứng dụng hỗ trợ
                d.SetData(DataFormats.Bitmap, true, flat);
                try { Clipboard.SetDataObject(d, true, 5, 100); }
                catch (ExternalException) { Toast("Chưa sao chép được vì ứng dụng khác đang giữ bộ nhớ tạm. Hãy thử lại.", false); return; }
                cv.Dirty = false;
                Toast("Đã sao chép. Bấm Ctrl+V trong tài liệu để dán.", false);
            }
        }

        static string NewName() { return "huong-dan-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png"; }

        bool SaveTo(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (Bitmap b = Result())
                {
                    string ext = Path.GetExtension(path).ToLowerInvariant();
                    if (ext == ".jpg" || ext == ".jpeg")
                        using (Bitmap flat = Renderer.Flatten(b))
                        using (EncoderParameters ep = new EncoderParameters(1))
                        {
                            ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 94L);
                            flat.Save(path, Array.Find(ImageCodecInfo.GetImageEncoders(), delegate(ImageCodecInfo c) { return c.FormatID == ImageFormat.Jpeg.Guid; }), ep);
                        }
                    else b.Save(path, ImageFormat.Png);
                }
            }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException || ex is ExternalException)) throw;
                MessageBox.Show(this, "Không lưu được vào:\n" + path + "\n\n" + ex.Message, "Chụp Hướng Dẫn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            savedPath = path;
            cv.Dirty = false;
            Toast("Đã lưu " + Path.GetFileName(path), true);
            return true;
        }

        bool QuickSave() { return SaveTo(savedPath ?? Path.Combine(Settings.Folder, NewName())); }

        void SaveAs()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Ảnh PNG|*.png|Ảnh JPG|*.jpg";
                d.FileName = savedPath != null ? Path.GetFileName(savedPath) : NewName();
                if (Directory.Exists(Settings.Folder)) d.InitialDirectory = Settings.Folder;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (SaveTo(d.FileName)) { Settings.Folder = Path.GetDirectoryName(d.FileName); Settings.Save(); }
            }
        }

        public static void OpenFile(IWin32Window owner)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Ảnh|*.png;*.jpg;*.jpeg;*.bmp;*.gif";
                if (d.ShowDialog(owner) != DialogResult.OK) return;
                Bitmap b;
                try
                {
                    using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(d.FileName)))
                    using (Image i = Image.FromStream(ms)) b = Renderer.Normalize(i);
                }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException || ex is OutOfMemoryException)) throw;
                    MessageBox.Show("Không mở được ảnh này: " + ex.Message, "Chụp Hướng Dẫn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                new EditorForm(b).Show();
            }
        }

        void PasteImage()
        {
            Image i = Clipboard.GetImage();
            if (i == null) { Toast("Bộ nhớ tạm không có ảnh để dán.", false); return; }
            using (i) new EditorForm(Renderer.Normalize(i)).Show();
        }

        // ---------- Phím ----------
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (cv.Typing)
            {
                if (key == Keys.Escape) { cv.CancelText(); cv.Focus(); return true; }
                if (key == (Keys.Control | Keys.Enter)) { cv.CommitText(); cv.Focus(); return true; }
                if (key == (Keys.Control | Keys.S)) { QuickSave(); return true; }
                return base.ProcessCmdKey(ref msg, key);
            }
            switch (key)
            {
                case Keys.Control | Keys.Z: cv.Undo(); return true;
                case Keys.Control | Keys.Y:
                case Keys.Control | Keys.Shift | Keys.Z: cv.Redo(); return true;
                case Keys.Control | Keys.C: CopyImage(); return true;
                case Keys.Control | Keys.V: PasteImage(); return true;
                case Keys.Control | Keys.S: QuickSave(); return true;
                case Keys.Control | Keys.Shift | Keys.S: SaveAs(); return true;
                case Keys.Control | Keys.O: OpenFile(this); return true;
                case Keys.Control | Keys.D: cv.Duplicate(); return true;
                case Keys.Control | Keys.D0: cv.Fit(); return true;
                case Keys.Control | Keys.D1: cv.SetZoom(1, cv.Middle); return true;
                case Keys.Control | Keys.Oemplus: cv.SetZoom(cv.Zoom * 1.25f, cv.Middle); return true;
                case Keys.Control | Keys.OemMinus: cv.SetZoom(cv.Zoom / 1.25f, cv.Middle); return true;
                case Keys.Escape: cv.SetTool(Tool.Select); cv.Sel = null; Sync(); cv.Focus(); return true;
            }
            // Các phím dưới đây nhường cho ô nhập khi đang gõ ở bảng bên phải
            Control a = ActiveControl;
            if (a is UpDownBase && (key == Keys.Enter)) { cv.Focus(); return true; }
            if (a is UpDownBase || a is Segment || a is Slider) return base.ProcessCmdKey(ref msg, key);
            if (key == Keys.Delete || key == Keys.Back) { cv.DeleteSel(); return true; }
            int step = (key & Keys.Shift) != 0 ? 10 : 1;
            if (cv.Sel != null)
                switch (key & ~Keys.Shift)
                {
                    case Keys.Left: cv.Nudge(-step, 0); return true;
                    case Keys.Right: cv.Nudge(step, 0); return true;
                    case Keys.Up: cv.Nudge(0, -step); return true;
                    case Keys.Down: cv.Nudge(0, step); return true;
                }
            int t = Array.IndexOf(Settings.ToolKeys, key);
            if (t >= 0) { cv.SetTool(ToolIds[t]); return true; }
            return base.ProcessCmdKey(ref msg, key);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            cv.CommitText();
            if (cv.Dirty && e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult r = MessageBox.Show(this, "Ảnh này có đánh dấu chưa lưu. Lưu trước khi đóng?", "Chụp Hướng Dẫn",
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel || (r == DialogResult.Yes && !QuickSave())) { e.Cancel = true; return; }
            }
            Settings.Save();
            base.OnFormClosing(e);
        }
    }
}
