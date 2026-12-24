using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace ChupHuongDan
{
    /// <summary>Vùng xem và vẽ đánh dấu. Có cuộn, thu phóng, hoàn tác.</summary>
    public class Canvas : Control
    {
        class Snapshot { public Bitmap Img; public List<Shape> Shapes; public int Next; }
        enum Mode { None, Draw, Move, Resize, Crop, Pan }

        public Bitmap Img;
        public List<Shape> Shapes = new List<Shape>();
        public Shape Sel;
        public Tool Tool = Tool.Rect;
        public int Next = 1;
        public float Zoom = 1;
        public bool Dirty;
        public float Ui = 1;                 // tỉ lệ DPI
        public event EventHandler Changed;   // đổi lựa chọn, số kế tiếp, thu phóng...
        public event EventHandler EditNumber;

        readonly Stack<Snapshot> undo = new Stack<Snapshot>(), redo = new Stack<Snapshot>();
        string lastTag; Shape lastTagSel;

        readonly VScrollBar vs = new VScrollBar();
        readonly HScrollBar hs = new HScrollBar();
        bool layouting;
        bool fitPending = true, fitted;   // fitted: đang để vừa cửa sổ, đổi cỡ hay thêm viền thì tự vừa lại

        Mode mode; Shape draft; int handle; PointF last, first; RectangleF fromBox; bool moved; Point panFrom, panScroll;
        TextBox box; Shape editing; bool editingNew, closingBox;
        Bitmap baseCache; float baseZoom;

        public Canvas(Bitmap img)
        {
            Img = img;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(222, 225, 230);
            vs.Cursor = hs.Cursor = Cursors.Default;
            vs.Visible = hs.Visible = false;
            vs.TabStop = hs.TabStop = false;
            vs.ValueChanged += delegate { if (!layouting) { CommitText(); Invalidate(); } };
            hs.ValueChanged += delegate { if (!layouting) { CommitText(); Invalidate(); } };
            Controls.Add(vs); Controls.Add(hs);
        }

        void Notify() { Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); }

        // ---------- Bố cục ----------
        FrameStyle Frame { get { return Settings.Frame; } }
        int Gap { get { return (int)(20 * Ui); } }

        public void LayoutView()
        {
            if (Width < 10 || Height < 10) return;
            layouting = true;
            Size o = Renderer.OuterSize(Img, Frame);
            int w = (int)(o.Width * Zoom) + Gap * 2, h = (int)(o.Height * Zoom) + Gap * 2;
            int bar = SystemInformation.VerticalScrollBarWidth;
            bool needV = h > Height, needH = w > Width - (needV ? bar : 0);
            if (needH && !needV) needV = h > Height - bar;
            int vw = Width - (needV ? bar : 0), vh = Height - (needH ? bar : 0);
            vs.SetBounds(Width - bar, 0, bar, vh); hs.SetBounds(0, Height - bar, vw, bar);
            SetBar(vs, needV, h, vh); SetBar(hs, needH, w, vw);
            layouting = false;
            Invalidate();
        }

        static void SetBar(ScrollBar b, bool on, int content, int view)
        {
            b.Visible = on;
            if (!on) { b.Value = 0; return; }
            b.Maximum = content - 1;
            b.LargeChange = Math.Max(1, view);
            b.SmallChange = 40;
            b.Value = Math.Max(0, Math.Min(b.Value, content - view));
        }

        /// <summary>Góc trên trái của ảnh chụp trên màn hình.</summary>
        PointF Origin()
        {
            PointF o = OuterOrigin();
            return new PointF(o.X + Frame.Margin * Zoom, o.Y + Frame.Margin * Zoom);
        }
        PointF OuterOrigin()
        {
            Size o = Renderer.OuterSize(Img, Frame);
            float w = o.Width * Zoom, h = o.Height * Zoom;
            int vw = Width - (vs.Visible ? vs.Width : 0), vh = Height - (hs.Visible ? hs.Height : 0);
            return new PointF(hs.Visible ? Gap - hs.Value : (float)Math.Floor((vw - w) / 2),
                vs.Visible ? Gap - vs.Value : (float)Math.Floor((vh - h) / 2));
        }

        PointF ToImage(Point p) { PointF o = Origin(); return new PointF((p.X - o.X) / Zoom, (p.Y - o.Y) / Zoom); }
        PointF ToView(PointF p) { PointF o = Origin(); return new PointF(p.X * Zoom + o.X, p.Y * Zoom + o.Y); }

        public void Fit()
        {
            Size o = Renderer.OuterSize(Img, Frame);
            Zoom = Math.Max(0.1f, Math.Min(1f, Math.Min((Width - Gap * 2f) / o.Width, (Height - Gap * 2f) / o.Height)));
            fitted = true;
            LayoutView(); Notify();
        }

        public void SetZoom(float z, Point anchor)
        {
            CommitText();
            z = Math.Max(0.1f, Math.Min(4f, z));
            if (Math.Abs(z - 1) < 0.04f) z = 1;
            PointF at = ToImage(anchor);
            Zoom = z; fitted = false;
            LayoutView();
            PointF now = ToView(at);
            ScrollBy((int)(now.X - anchor.X), (int)(now.Y - anchor.Y));
            Notify();
        }
        public Point Middle { get { return new Point(Width / 2, Height / 2); } }

        void ScrollBy(int dx, int dy) { ScrollTo(hs.Value + dx, vs.Value + dy); }
        void ScrollTo(int x, int y)
        {
            if (hs.Visible) hs.Value = Math.Max(0, Math.Min(x, Math.Max(0, hs.Maximum - hs.LargeChange + 1)));
            if (vs.Visible) vs.Value = Math.Max(0, Math.Min(y, Math.Max(0, vs.Maximum - vs.LargeChange + 1)));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (fitPending && Width > 50 && Height > 50 && IsHandleCreated) { Fit(); return; }
            if (fitted && Width > 50 && Height > 50) { CommitText(); Fit(); return; }
            LayoutView();
        }
        public void FirstFit() { fitPending = false; Fit(); }

        public void FrameChanged() { DropCache(); if (fitted) Fit(); else LayoutView(); }
        void DropCache() { if (baseCache != null) { baseCache.Dispose(); baseCache = null; } }

        // ---------- Hoàn tác ----------
        Snapshot Snap()
        {
            Snapshot s = new Snapshot();
            s.Img = Img; s.Next = Next; s.Shapes = new List<Shape>();
            foreach (Shape x in Shapes) s.Shapes.Add(x.Clone());
            return s;
        }
        /// <param name="tag">Thay đổi liên tiếp cùng loại trên cùng một đánh dấu được gộp làm một bước</param>
        public void PushUndo(string tag)
        {
            Dirty = true;
            if (tag != null && tag == lastTag && lastTagSel == Sel) return;
            lastTag = tag; lastTagSel = Sel;
            undo.Push(Snap());
            redo.Clear();
        }
        public bool CanUndo { get { return undo.Count > 0; } }
        public bool CanRedo { get { return redo.Count > 0; } }
        public void Undo() { CommitText(); Swap(undo, redo); }
        public void Redo() { CommitText(); Swap(redo, undo); }
        void Swap(Stack<Snapshot> from, Stack<Snapshot> to)
        {
            if (from.Count == 0 || mode != Mode.None) return;
            to.Push(Snap());
            Snapshot s = from.Pop();
            bool resized = s.Img != Img;
            Img = s.Img; Shapes = s.Shapes; Next = s.Next; Sel = null; lastTag = null; Dirty = true;
            if (resized) { DropCache(); LayoutView(); }
            Notify();
        }

        // ---------- Lệnh ----------
        public void DeleteSel()
        {
            if (Sel == null) return;
            PushUndo(null);
            Shapes.Remove(Sel);
            if (Sel.HasNumber && Sel.Number == Next - 1) Next = Sel.Number;
            Sel = null;
            Notify();
        }

        public void Duplicate()
        {
            if (Sel == null) return;
            PushUndo(null);
            Shape c = Sel.Clone();
            c.Move(20, 20);
            if (c.HasNumber) c.Number = Next++;
            Shapes.Add(c); Sel = c;
            Notify();
        }

        public void Renumber()
        {
            PushUndo(null);
            int n = 1;
            foreach (Shape s in Shapes) if (s.HasNumber) s.Number = n++;
            Next = n;
            Notify();
        }

        public void SetTool(Tool t)
        {
            CommitText();
            Tool = t;
            if (t != Tool.Select) Sel = null;
            Notify();
        }

        public void Nudge(int dx, int dy)
        {
            if (Sel == null) return;
            PushUndo("nudge");
            Sel.Move(dx, dy);
            Invalidate();
        }

        void Crop(RectangleF rf)
        {
            Rectangle r = Rectangle.Intersect(Rectangle.Round(rf), new Rectangle(0, 0, Img.Width, Img.Height));
            if (r.Width < 5 || r.Height < 5) return;
            PushUndo(null);
            Img = Renderer.Cut(Img, r);
            foreach (Shape s in Shapes) s.Move(-r.X, -r.Y);
            DropCache();
            Fit();
        }

        // ---------- Chuột ----------
        Shape HitAt(PointF p, bool inside)
        {
            float tol = 6 * Ui / Zoom;
            for (int i = Shapes.Count - 1; i >= 0; i--) if (Shapes[i].Hit(p, tol, false)) return Shapes[i];
            if (inside)
                for (int i = Shapes.Count - 1; i >= 0; i--) if (Shapes[i].Hit(p, tol, true)) return Shapes[i];
            return null;
        }

        int HandleAt(Point p)
        {
            if (Sel == null) return -1;
            PointF[] h = Sel.Handles();
            for (int i = 0; i < h.Length; i++)
            {
                PointF v = ToView(h[i]);
                if (Math.Abs(v.X - p.X) <= 7 * Ui && Math.Abs(v.Y - p.Y) <= 7 * Ui) return i;
            }
            return -1;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            CommitText();
            Focus();
            if (mode != Mode.None) return;
            if (e.Button == MouseButtons.Middle)
            {
                mode = Mode.Pan; panFrom = e.Location; panScroll = new Point(hs.Value, vs.Value);
                Cursor = Cursors.SizeAll;
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            PointF p = ToImage(e.Location);
            last = first = p; moved = false;

            if (Tool != Tool.Crop)
            {
                handle = HandleAt(e.Location);
                if (handle >= 0) { mode = Mode.Resize; fromBox = Sel.Box; return; }
                // Khi đang cầm công cụ vẽ chỉ kéo được đánh dấu đang chọn, để vẽ chồng lên chỗ khác dễ dàng
                Shape hit = Tool == Tool.Select ? HitAt(p, true)
                    : Sel != null && Sel.Hit(p, 5 * Ui / Zoom, false) ? Sel : null;
                if (hit != null) { Sel = hit; mode = Mode.Move; Notify(); return; }
            }

            Sel = null;
            if (Tool == Tool.Select) { Notify(); return; }
            if (Tool == Tool.Crop) { mode = Mode.Crop; draft = null; Notify(); return; }

            Shape s = new Shape();
            s.Kind = Tool; s.A = s.B = p; s.S = Settings.Cur.Clone();
            if (Tool == Tool.Highlight) s.S.Color = Settings.HiColor;
            if (Tool == Tool.Badge)
            {
                PushUndo(null);
                s.Number = Next++;
                Shapes.Add(s); Sel = s;
                mode = Mode.Move; moved = true; // đã ghi hoàn tác
                Notify();
                return;
            }
            if (Tool == Tool.Text)
            {
                s.A = new PointF(p.X - s.TextPad, p.Y - s.S.FontSize * 0.8f);
                BeginText(s, true);
                return;
            }
            draft = s; mode = Mode.Draw;
            Notify();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            PointF p = ToImage(e.Location);
            bool shift = (ModifierKeys & Keys.Shift) != 0;
            switch (mode)
            {
                case Mode.None: UpdateCursor(e.Location, p); return;
                case Mode.Pan: ScrollTo(panScroll.X - e.X + panFrom.X, panScroll.Y - e.Y + panFrom.Y); return;
                case Mode.Draw: draft.B = shift ? Constrain(draft.A, p, draft.IsLine) : p; break;
                case Mode.Crop: last = p; break;
                case Mode.Move:
                    if (!moved && Math.Abs(p.X - first.X) + Math.Abs(p.Y - first.Y) < 3 / Zoom) return;
                    if (!moved) { PushUndo(null); moved = true; }
                    Sel.Move(p.X - last.X, p.Y - last.Y);
                    last = p;
                    break;
                case Mode.Resize:
                    if (!moved) { PushUndo(null); moved = true; }
                    if (shift && Sel.IsLine) p = Constrain(handle == 0 ? Sel.B : Sel.A, p, true);
                    Sel.Resize(handle, p, fromBox);
                    break;
            }
            Invalidate();
        }

        static PointF Constrain(PointF a, PointF p, bool line)
        {
            float dx = p.X - a.X, dy = p.Y - a.Y;
            if (!line)
            {
                float m = Math.Max(Math.Abs(dx), Math.Abs(dy));
                return new PointF(a.X + (dx < 0 ? -m : m), a.Y + (dy < 0 ? -m : m));
            }
            double len = Math.Sqrt(dx * dx + dy * dy), ang = Math.Round(Math.Atan2(dy, dx) / (Math.PI / 4)) * (Math.PI / 4);
            return new PointF(a.X + (float)(len * Math.Cos(ang)), a.Y + (float)(len * Math.Sin(ang)));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Mode m = mode;
            if (m == Mode.None || (m == Mode.Pan) != (e.Button == MouseButtons.Middle)) return;
            if (m != Mode.Pan && e.Button != MouseButtons.Left) return;
            mode = Mode.None;
            if (m == Mode.Draw)
            {
                Shape s = draft; draft = null;
                float w = Math.Abs(s.A.X - s.B.X), h = Math.Abs(s.A.Y - s.B.Y);
                if (s.IsLine ? w + h >= 5 : w >= 4 && h >= 4) // bỏ qua cú bấm nhầm
                {
                    PushUndo(null);
                    if (s.HasNumber) s.Number = Next++;
                    Shapes.Add(s); Sel = s;
                }
            }
            else if (m == Mode.Crop)
                Crop(RectangleF.FromLTRB(Math.Min(first.X, last.X), Math.Min(first.Y, last.Y), Math.Max(first.X, last.X), Math.Max(first.Y, last.Y)));
            Notify();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left || Tool != Tool.Select || Sel == null) return;
            mode = Mode.None;
            if (Sel.Kind == Tool.Text) BeginText(Sel, false);
            else if (Sel.HasNumber && EditNumber != null) EditNumber(this, EventArgs.Empty);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            HandledMouseEventArgs h = e as HandledMouseEventArgs;
            if (h != null) h.Handled = true;
            if (mode != Mode.None) return;
            if ((ModifierKeys & Keys.Control) != 0) SetZoom(Zoom * (e.Delta > 0 ? 1.15f : 1 / 1.15f), e.Location);
            else if ((ModifierKeys & Keys.Shift) != 0) ScrollBy(-e.Delta, 0);
            else ScrollBy(0, -e.Delta);
        }

        void UpdateCursor(Point v, PointF p)
        {
            int h = Tool == Tool.Crop ? -1 : HandleAt(v);
            Cursor c = Tool == Tool.Select ? Cursors.Default : Tool == Tool.Text ? Cursors.IBeam : Cursors.Cross;
            if (h >= 0)
            {
                if (Sel.IsLine) c = Cursors.SizeAll;
                else
                {
                    Cursor[] cs = { Cursors.SizeNWSE, Cursors.SizeNS, Cursors.SizeNESW, Cursors.SizeWE };
                    c = cs[h % 4];
                }
            }
            else if (Tool == Tool.Select ? HitAt(p, true) != null
                : Tool != Tool.Crop && Sel != null && Sel.Hit(p, 5 * Ui / Zoom, false)) c = Cursors.SizeAll;
            if (Cursor != c) Cursor = c;
        }

        // ---------- Nhập chữ ngay trên ảnh ----------
        public bool Typing { get { return box != null; } }

        void BeginText(Shape s, bool isNew)
        {
            editing = s; editingNew = isNew;
            box = new TextBox();
            box.Multiline = true;
            box.WordWrap = false;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Font = new Font("Segoe UI", Math.Max(8, s.S.FontSize * Zoom), FontStyle.Bold, GraphicsUnit.Pixel);
            box.ForeColor = s.S.Color.GetBrightness() > 0.8f ? Color.Black : s.S.Color;
            box.Text = s.Text.Replace("\n", "\r\n");
            box.TextChanged += delegate { SizeBox(); };
            box.LostFocus += delegate { CommitText(); };
            PointF v = ToView(s.A);
            box.Location = new Point((int)v.X, (int)v.Y);
            SizeBox();
            Controls.Add(box);
            box.BringToFront();
            box.Focus();
            box.SelectAll();
            Notify();
        }

        void SizeBox()
        {
            Size t = TextRenderer.MeasureText(box.Text + "W\r\n", box.Font);
            box.Size = new Size(Math.Max((int)(120 * Ui), t.Width + 16), t.Height - box.Font.Height + 10 + box.Font.Height / 4);
        }

        public void CommitText() { CloseBox(true); }
        public void CancelText() { CloseBox(false); }

        void CloseBox(bool keep)
        {
            if (box == null || closingBox) return;
            closingBox = true;
            string t = box.Text.Replace("\r\n", "\n").TrimEnd();
            Shape s = editing; TextBox b = box;
            box = null; editing = null;
            Controls.Remove(b); b.Dispose();
            if (keep && t != s.Text)
            {
                PushUndo(null);
                if (t.Length == 0) { Shapes.Remove(s); Sel = null; }
                else { s.Text = t; if (editingNew) Shapes.Add(s); Sel = s; }
            }
            closingBox = false;
            Notify();
        }

        // ---------- Vẽ màn hình ----------
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            PointF o = OuterOrigin();
            Size os = Renderer.OuterSize(Img, Frame);
            RectangleF or = new RectangleF(o.X, o.Y, os.Width * Zoom, os.Height * Zoom);

            if (Frame.Transparent && Frame.Margin > 0)
                using (HatchBrush hb = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.White, Color.FromArgb(236, 238, 241))) g.FillRectangle(hb, or);

            GraphicsState st = g.Save();
            if (Zoom <= 1)
            {
                // Ảnh thu nhỏ được giữ sẵn để kéo vẽ không bị giật
                if (baseCache == null || baseZoom != Zoom) { DropCache(); baseCache = MakeBase(os); baseZoom = Zoom; }
                // Chỉ rõ kích thước điểm ảnh, nếu không GDI+ tự phóng theo tỉ lệ hiển thị của Windows
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(baseCache, new Rectangle((int)o.X, (int)o.Y, baseCache.Width, baseCache.Height),
                    0, 0, baseCache.Width, baseCache.Height, GraphicsUnit.Pixel);
            }
            else
            {
                g.TranslateTransform(o.X, o.Y); g.ScaleTransform(Zoom, Zoom);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                Renderer.DrawBase(g, Img, Frame);
            }
            g.Restore(st);

            st = g.Save();
            g.SetClip(or);
            PointF i = Origin();
            g.TranslateTransform(i.X, i.Y); g.ScaleTransform(Zoom, Zoom);
            g.InterpolationMode = Zoom < 1 ? InterpolationMode.HighQualityBilinear : InterpolationMode.NearestNeighbor;
            List<Shape> all = Shapes;
            if (draft != null)
            {
                all = new List<Shape>(Shapes);
                if (draft.HasNumber) draft.Number = Next;
                all.Add(draft);
            }
            Renderer.DrawShapes(g, Img, all, Frame, editing);
            g.Restore(st);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (mode == Mode.Crop)
            {
                PointF a = ToView(first), b = ToView(last);
                RectangleF r = RectangleF.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
                using (Region rg = new Region(or))
                using (Brush br = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) { rg.Exclude(r); g.FillRegion(br, rg); }
                using (Pen p = new Pen(Color.White, 1.5f)) { p.DashStyle = DashStyle.Dash; g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height); }
            }
            if (Sel != null && editing != Sel) DrawSelection(g);
        }

        Bitmap MakeBase(Size os)
        {
            Bitmap b = new Bitmap(Math.Max(1, (int)Math.Ceiling(os.Width * Zoom)), Math.Max(1, (int)Math.Ceiling(os.Height * Zoom)), PixelFormat.Format32bppPArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.ScaleTransform(Zoom, Zoom);
                g.InterpolationMode = Zoom == 1 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                Renderer.DrawBase(g, Img, Frame);
            }
            return b;
        }

        void DrawSelection(Graphics g)
        {
            Color blue = Color.FromArgb(25, 118, 210);
            PointF[] hd = Sel.Handles();
            if (!Sel.IsLine)
            {
                RectangleF b = Sel.Bounds;
                PointF a = ToView(b.Location);
                RectangleF r = new RectangleF(a.X, a.Y, b.Width * Zoom, b.Height * Zoom);
                if (hd.Length == 0) r.Inflate(4 * Ui, 4 * Ui);
                using (Pen p = new Pen(blue, 1)) { p.DashStyle = DashStyle.Dash; g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height); }
            }
            float s = 8 * Ui;
            using (Pen p = new Pen(blue, 1.5f))
                foreach (PointF h in hd)
                {
                    PointF v = ToView(h);
                    RectangleF r = new RectangleF(v.X - s / 2, v.Y - s / 2, s, s);
                    g.FillEllipse(Brushes.White, r); g.DrawEllipse(p, r);
                }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DropCache();
            base.Dispose(disposing);
        }
    }
}
