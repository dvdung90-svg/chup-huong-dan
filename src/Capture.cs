using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Chụp Hướng Dẫn")]
[assembly: AssemblyProduct("Chụp Hướng Dẫn")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

namespace ChupHuongDan
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int L, T, R, B; }
        public delegate bool EnumProc(IntPtr h, IntPtr l);

        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int size);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);

        public const int WM_HOTKEY = 0x312, WM_DPICHANGED = 0x2E0;

        public static float Scale(IntPtr h)
        {
            try { uint d = GetDpiForWindow(h); return d == 0 ? 1f : d / 96f; }
            catch (EntryPointNotFoundException) { return 1f; }
        }

        /// <summary>Khung các cửa sổ đang hiện, từ trên xuống dưới.</summary>
        public static List<Rectangle> VisibleWindows()
        {
            List<Rectangle> list = new List<Rectangle>();
            Rectangle vs = SystemInformation.VirtualScreen;
            EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h) || IsIconic(h)) return true;
                int cloaked;
                if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                if ((GetWindowLong(h, -20) & 0x20) != 0) return true; // cửa sổ trong suốt với chuột
                RECT r;
                if (DwmGetWindowAttribute(h, 9, out r, 16) != 0) return true;
                Rectangle b = Rectangle.Intersect(vs, Rectangle.FromLTRB(r.L, r.T, r.R, r.B));
                if (b.Width > 20 && b.Height > 20) list.Add(b);
                return true;
            }, IntPtr.Zero);
            return list;
        }
    }

    static class Settings
    {
        public static Style Cur = new Style();
        public static FrameStyle Frame = new FrameStyle();
        public static Color HiColor = Color.FromArgb(255, 235, 59);
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ChupHuongDan");
        public static Rectangle LastRegion = Rectangle.Empty;
        public static int Delay = 0;
        public static Keys[] Hotkeys = DefaultHotkeys();     // theo thứ tự CaptureKind
        public static Keys[] ToolKeys = DefaultToolKeys();   // theo thứ tự EditorForm.ToolIds

        public static Keys[] DefaultHotkeys()
        {
            Keys m = Keys.Control | Keys.Alt;
            return new Keys[] { m | Keys.D1, m | Keys.D2, m | Keys.D3 };
        }
        public static Keys[] DefaultToolKeys()
        {
            return new Keys[] { Keys.V, Keys.R, Keys.O, Keys.N, Keys.A, Keys.L, Keys.T, Keys.H, Keys.B, Keys.S, Keys.C };
        }
        static void LoadKeys(Keys[] keys, string prefix, Dictionary<string, string> d)
        {
            string v; int n;
            for (int i = 0; i < keys.Length; i++)
                if (d.TryGetValue(prefix + i, out v) && int.TryParse(v, out n)) keys[i] = (Keys)n;
        }

        static string FilePath { get { return Path.Combine(Application.StartupPath, "settings.ini"); } }

        public static void Load()
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            try
            {
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) d[line.Substring(0, i)] = line.Substring(i + 1);
                }
            }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }
            LoadFields(Cur, "style.", d);
            LoadKeys(Hotkeys, "hotkey.", d);
            LoadKeys(ToolKeys, "toolkey.", d);
            LoadFields(Frame, "frame.", d);
            string v; int n;
            if (d.TryGetValue("highlight", out v) && int.TryParse(v, out n)) HiColor = Color.FromArgb(n);
            if (d.TryGetValue("folder", out v) && v.Length > 0) Folder = v;
            if (d.TryGetValue("delay", out v) && int.TryParse(v, out n)) Delay = n;
            if (d.TryGetValue("region", out v))
            {
                string[] p = v.Split(',');
                int x, y, w, h;
                if (p.Length == 4 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y) && int.TryParse(p[2], out w) && int.TryParse(p[3], out h))
                    LastRegion = new Rectangle(x, y, w, h);
            }
        }

        static void LoadFields(object o, string prefix, Dictionary<string, string> d)
        {
            foreach (FieldInfo f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                string v;
                if (!d.TryGetValue(prefix + f.Name, out v)) continue;
                try
                {
                    if (f.FieldType == typeof(Color)) f.SetValue(o, Color.FromArgb(int.Parse(v)));
                    else f.SetValue(o, Convert.ChangeType(v, f.FieldType, CultureInfo.InvariantCulture));
                }
                catch (FormatException) { } // giá trị hỏng: giữ mặc định
                catch (OverflowException) { }
            }
        }

        static void SaveFields(object o, string prefix, StringBuilder sb)
        {
            foreach (FieldInfo f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object v = f.GetValue(o);
                if (v is Color) v = ((Color)v).ToArgb();
                sb.AppendLine(prefix + f.Name + "=" + Convert.ToString(v, CultureInfo.InvariantCulture));
            }
        }

        public static void Save()
        {
            StringBuilder sb = new StringBuilder();
            SaveFields(Cur, "style.", sb);
            SaveFields(Frame, "frame.", sb);
            for (int i = 0; i < Hotkeys.Length; i++) sb.AppendLine("hotkey." + i + "=" + (int)Hotkeys[i]);
            for (int i = 0; i < ToolKeys.Length; i++) sb.AppendLine("toolkey." + i + "=" + (int)ToolKeys[i]);
            sb.AppendLine("highlight=" + HiColor.ToArgb());
            sb.AppendLine("folder=" + Folder);
            sb.AppendLine("delay=" + Delay);
            sb.AppendLine("region=" + LastRegion.X + "," + LastRegion.Y + "," + LastRegion.Width + "," + LastRegion.Height);
            try { File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { } // thư mục chỉ đọc: chạy không lưu cài đặt
        }
    }

    /// <summary>Màn hình đóng băng để kéo chọn vùng hoặc bấm chọn cửa sổ.</summary>
    public class Overlay : Form
    {
        readonly Bitmap shot, dark;
        readonly Point origin;
        readonly List<Rectangle> windows = new List<Rectangle>();
        Point start, cur;
        bool down, dragging;
        Rectangle lastDirty;
        public Rectangle Result; // toạ độ trong ảnh chụp

        public Overlay(Bitmap shot, Rectangle virt, List<Rectangle> wins)
        {
            this.shot = shot;
            origin = virt.Location;
            foreach (Rectangle w in wins) { Rectangle r = w; r.Offset(-virt.X, -virt.Y); windows.Add(r); }
            foreach (Screen s in Screen.AllScreens) { Rectangle r = s.Bounds; r.Offset(-virt.X, -virt.Y); windows.Add(r); }
            dark = new Bitmap(shot.Width, shot.Height, PixelFormat.Format32bppPArgb);
            dark.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(dark))
            {
                g.DrawImageUnscaled(shot, 0, 0);
                using (Brush b = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillRectangle(b, 0, 0, dark.Width, dark.Height);
            }
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            Cursor = Cursors.Cross;
            Bounds = virt;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Opaque, true);
            Point c = Cursor.Position;
            cur = new Point(c.X - origin.X, c.Y - origin.Y);
            PlaceHint();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_DPICHANGED) return; // phủ nhiều màn hình, không co giãn
            base.WndProc(ref m);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Native.SetForegroundWindow(Handle);
            Activate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) dark.Dispose();
            base.Dispose(disposing);
        }

        Rectangle Sel()
        {
            if (dragging)
                return Rectangle.Intersect(new Rectangle(0, 0, shot.Width, shot.Height), Rectangle.FromLTRB(
                    Math.Min(start.X, cur.X), Math.Min(start.Y, cur.Y), Math.Max(start.X, cur.X), Math.Max(start.Y, cur.Y)));
            foreach (Rectangle w in windows) if (w.Contains(cur)) return w;
            return Rectangle.Empty;
        }

        Rectangle MagRect()
        {
            Rectangle scr = new Rectangle(0, 0, shot.Width, shot.Height);
            foreach (Screen s in Screen.AllScreens)
            {
                Rectangle b = s.Bounds; b.Offset(-origin.X, -origin.Y);
                if (b.Contains(cur)) scr = b;
            }
            Rectangle r = new Rectangle(cur.X + 24, cur.Y + 24, 144, 176);
            if (r.Right > scr.Right) r.X = cur.X - 24 - r.Width;
            if (r.Bottom > scr.Bottom) r.Y = cur.Y - 24 - r.Height;
            return r;
        }

        const string HintText = "Kéo để chọn vùng   ·   Bấm để chụp cửa sổ đang sáng   ·   Esc để huỷ";
        Rectangle hint;

        void PlaceHint()
        {
            Rectangle scr = Screen.FromPoint(new Point(cur.X + origin.X, cur.Y + origin.Y)).Bounds;
            scr.Offset(-origin.X, -origin.Y);
            using (Font f = new Font("Segoe UI", 16, GraphicsUnit.Pixel))
            {
                int w = TextRenderer.MeasureText(HintText, f).Width + 40;
                hint = new Rectangle(scr.X + (scr.Width - w) / 2, scr.Y + 32, w, 44);
            }
        }

        void Redraw()
        {
            if (dragging && !hint.IsEmpty) { Invalidate(Rectangle.Inflate(hint, 2, 2)); hint = Rectangle.Empty; }
            Rectangle d = Rectangle.Inflate(Sel(), 6, 6);
            d = Rectangle.Union(d, Rectangle.Inflate(MagRect(), 4, 4));
            Invalidate(lastDirty);
            Invalidate(d);
            lastDirty = d;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(dark, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
            Rectangle s = Sel();
            if (s.Width > 0 && s.Height > 0) g.DrawImage(shot, s, s, GraphicsUnit.Pixel);
            g.CompositingMode = CompositingMode.SourceOver;
            using (Pen p = new Pen(Color.FromArgb(33, 150, 243), 2)) g.DrawRectangle(p, s);

            if (!hint.IsEmpty)
            {
                Theme.Fill(g, hint, 10, Color.FromArgb(235, 32, 33, 36), Color.Empty);
                using (Font f = new Font("Segoe UI", 16, GraphicsUnit.Pixel))
                    TextRenderer.DrawText(g, HintText, f, hint, Color.White, Theme.Center);
                g.SmoothingMode = SmoothingMode.None;
            }

            Rectangle m = MagRect();
            using (Brush b = new SolidBrush(Color.FromArgb(32, 33, 36))) g.FillRectangle(b, m);
            Rectangle lens = new Rectangle(m.X, m.Y, 144, 144);
            GraphicsState st = g.Save();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.SetClip(lens);
            g.DrawImage(shot, lens, new Rectangle(cur.X - 8, cur.Y - 8, 16, 16), GraphicsUnit.Pixel);
            g.Restore(st);
            using (Pen p = new Pen(Color.FromArgb(200, 33, 150, 243)))
            {
                g.DrawLine(p, lens.X, lens.Y + 76, lens.Right, lens.Y + 76);
                g.DrawLine(p, lens.X + 76, lens.Y, lens.X + 76, lens.Bottom);
                g.DrawRectangle(p, m);
            }
            using (Font f = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                g.DrawString(s.Width + " × " + s.Height, f, Brushes.White, new RectangleF(m.X, m.Y + 145, m.Width, 30), sf);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Close(); return; }
            if (e.Button != MouseButtons.Left) return;
            down = true; start = cur = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            cur = e.Location;
            if (down && !dragging && (Math.Abs(cur.X - start.X) > 4 || Math.Abs(cur.Y - start.Y) > 4)) dragging = true;
            Redraw();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !down) return;
            cur = e.Location;
            Accept();
        }

        void Accept()
        {
            Rectangle r = Sel();
            down = false;
            if (r.Width < 2 || r.Height < 2) { dragging = false; Invalidate(); return; }
            Result = r;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            Point p = Cursor.Position;
            if (k == Keys.Escape) Close();
            else if (k == Keys.Enter) Accept();
            else if (k == Keys.Left) Cursor.Position = new Point(p.X - 1, p.Y);
            else if (k == Keys.Right) Cursor.Position = new Point(p.X + 1, p.Y);
            else if (k == Keys.Up) Cursor.Position = new Point(p.X, p.Y - 1);
            else if (k == Keys.Down) Cursor.Position = new Point(p.X, p.Y + 1);
            else return base.ProcessCmdKey(ref msg, k);
            return true;
        }
    }

    public enum CaptureKind { Region, Screen, Repeat }

    /// <summary>Cửa sổ khởi động nhỏ, biểu tượng khay hệ thống và phím tắt toàn cục.</summary>
    public class MainForm : Form
    {
        public static MainForm Instance;
        public static readonly string[] CaptureNames = { "Chụp vùng hoặc cửa sổ", "Chụp cả màn hình", "Chụp lại vùng vừa rồi" };
        readonly NotifyIcon tray = new NotifyIcon();
        readonly List<string> failedKeys = new List<string>();
        readonly EventWaitHandle showSignal;
        bool busy, quitting, balloonShown;

        public MainForm(EventWaitHandle showSignal)
        {
            Instance = this;
            this.showSignal = showSignal;
            Text = "Chụp Hướng Dẫn";
            Icon = AppIcon();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;

            IntPtr created = Handle; // tạo cửa sổ ngay để đăng ký phím tắt
            RegisterKeys();

            BuildUi();
            BuildTray();
            if (showSignal != null)
                ThreadPool.RegisterWaitForSingleObject(showSignal, delegate
                {
                    try { BeginInvoke((MethodInvoker)ShowMain); }
                    catch (InvalidOperationException) { } // đang thoát
                }, null, -1, false);
        }

        // ---------- Phím tắt ----------
        bool Register(int id, Keys k)
        {
            uint mod = 0x4000; // giữ phím không chụp liên tục
            if ((k & Keys.Alt) != 0) mod |= 1;
            if ((k & Keys.Control) != 0) mod |= 2;
            if ((k & Keys.Shift) != 0) mod |= 4;
            return Native.RegisterHotKey(Handle, id, mod, (uint)(k & Keys.KeyCode));
        }

        void RegisterKeys()
        {
            failedKeys.Clear();
            for (int i = 0; i < Settings.Hotkeys.Length; i++)
                if (Settings.Hotkeys[i] != Keys.None && !Register(i + 1, Settings.Hotkeys[i])) failedKeys.Add(KeyText.Name(Settings.Hotkeys[i]));
        }

        void UnregisterKeys() { for (int i = 1; i <= Settings.Hotkeys.Length; i++) Native.UnregisterHotKey(Handle, i); }

        bool KeyAvailable(Keys k)
        {
            const int probe = 100;
            if (!Register(probe, k)) return false;
            Native.UnregisterHotKey(Handle, probe);
            return true;
        }

        public void EditHotkeys(IWin32Window owner)
        {
            if (busy) return;
            busy = true;
            UnregisterKeys(); // để gõ lại được chính phím đang dùng
            try
            {
                using (HotkeyForm f = new HotkeyForm(KeyAvailable))
                    if (f.ShowDialog(owner) == DialogResult.OK)
                    {
                        Settings.Hotkeys = f.GlobalKeys;
                        Settings.ToolKeys = f.ToolKeys;
                        Settings.Save();
                    }
            }
            finally { RegisterKeys(); busy = false; }
            BuildUi();
            BuildTrayMenu();
            foreach (Form f in Application.OpenForms)
            {
                EditorForm e = f as EditorForm;
                if (e != null) e.KeysChanged();
            }
        }

        public static Icon AppIcon()
        {
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (ArgumentException) { return SystemIcons.Application; } // chạy từ ổ mạng
        }

        void BuildUi()
        {
            float k = Native.Scale(Handle);
            Func<int, int> S = delegate(int v) { return (int)Math.Round(v * k); };
            while (Controls.Count > 0) Controls[0].Dispose();
            Font = new Font("Segoe UI", S(13), GraphicsUnit.Pixel);
            ClientSize = new Size(S(400), S(failedKeys.Count > 0 ? 452 : 420));

            string[] sub = { "Kéo chọn vùng, hoặc bấm cửa sổ", "Màn hình đang có con trỏ chuột", "Đúng vị trí và kích thước lần trước" };
            string[] glyph = { "region", "screen", "repeat" };
            int[] top = { 20, 98, 164 };
            for (int i = 0; i < 3; i++)
            {
                CaptureKind kind = (CaptureKind)i;
                FlatBtn b = new FlatBtn(k);
                b.Card = true; b.Primary = i == 0;
                b.Text = CaptureNames[i]; b.Sub = sub[i]; b.Glyph = glyph[i];
                b.Chip = KeyText.Name(Settings.Hotkeys[i]);
                b.SetBounds(S(20), S(top[i]), S(360), S(i == 0 ? 68 : 58));
                b.Click += delegate { StartCapture(kind, null); };
                Controls.Add(b);
            }

            Label l = new Label();
            l.Text = "Chờ trước khi chụp (để kịp mở menu)";
            l.ForeColor = Theme.Text;
            l.SetBounds(S(20), S(240), S(360), S(22));
            Controls.Add(l);
            int[] secs = { 0, 3, 5, 10 };
            Segment d = new Segment(new string[] { "Không chờ", "3 giây", "5 giây", "10 giây" }, k, null);
            d.Index = Math.Max(0, Array.IndexOf(secs, Settings.Delay));
            d.SetBounds(S(20), S(264), S(360), S(34));
            d.Picked += delegate { Settings.Delay = secs[d.Index]; Settings.Save(); };
            Controls.Add(d);

            string[] more = { "Mở ảnh", "Thư mục ảnh", "Phím tắt" }, moreIcon = { "image", "folder", "keyboard" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                FlatBtn b = new FlatBtn(k);
                b.Text = more[i]; b.Glyph = moreIcon[i];
                b.SetBounds(S(20 + i * 122), S(318), S(116), S(36));
                b.Click += delegate
                {
                    if (idx == 0) EditorForm.OpenFile(this);
                    else if (idx == 1) OpenFolder();
                    else BeginInvoke((MethodInvoker)delegate { EditHotkeys(this); });
                };
                Controls.Add(b);
            }

            Label n = new Label();
            n.ForeColor = failedKeys.Count > 0 ? Theme.Danger : Theme.Sub;
            n.Text = failedKeys.Count > 0
                ? "Phím " + string.Join(", ", failedKeys.ToArray()) + " đang bị ứng dụng khác dùng. Bấm “Phím tắt” để chọn phím khác."
                : "Đóng cửa sổ này thì công cụ vẫn chạy ở khay hệ thống, cạnh đồng hồ.";
            n.SetBounds(S(20), S(368), S(360), S(failedKeys.Count > 0 ? 70 : 44));
            Controls.Add(n);
        }

        void BuildTray()
        {
            BuildTrayMenu();
            tray.Icon = Icon;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) StartCapture(CaptureKind.Region, null); };
            tray.Visible = true;
        }

        void BuildTrayMenu()
        {
            ContextMenuStrip m = new ContextMenuStrip();
            for (int i = 0; i < CaptureNames.Length; i++)
            {
                CaptureKind kind = (CaptureKind)i;
                ToolStripMenuItem it = new ToolStripMenuItem(CaptureNames[i], null, delegate { StartCapture(kind, null); });
                it.ShortcutKeyDisplayString = KeyText.Name(Settings.Hotkeys[i]);
                m.Items.Add(it);
            }
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Mở cửa sổ chính", null, delegate { ShowMain(); });
            m.Items.Add("Đổi phím tắt…", null, delegate { EditHotkeys(null); });
            m.Items.Add("Mở thư mục ảnh", null, delegate { OpenFolder(); });
            m.Items.Add("Thoát", null, delegate { Quit(); });
            string key = KeyText.Name(Settings.Hotkeys[0]);
            tray.Text = "Chụp Hướng Dẫn" + (key == "" ? "" : " (" + key + ")");
            tray.ContextMenuStrip = m;
        }

        public static void OpenFolder()
        {
            Directory.CreateDirectory(Settings.Folder);
            System.Diagnostics.Process.Start("explorer.exe", "\"" + Settings.Folder + "\"");
        }

        void ShowMain() { Show(); WindowState = FormWindowState.Normal; Activate(); }

        void Quit()
        {
            // Hỏi các ảnh chưa lưu trước khi thoát
            foreach (Form f in new List<Form>(EnumerateForms()))
                if (f is EditorForm) { f.Close(); if (!f.IsDisposed) return; }
            quitting = true;
            Close();
        }

        static IEnumerable<Form> EnumerateForms() { foreach (Form f in Application.OpenForms) yield return f; }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!quitting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                if (!balloonShown)
                {
                    balloonShown = true;
                    tray.ShowBalloonTip(3000, "Chụp Hướng Dẫn vẫn đang chạy", Settings.Hotkeys[0] == Keys.None ? "Bấm biểu tượng này để chụp." : "Bấm " + KeyText.Name(Settings.Hotkeys[0]) + " để chụp.", ToolTipIcon.Info);
                }
                return;
            }
            tray.Visible = false;
            UnregisterKeys();
            Settings.Save();
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY) StartCapture((CaptureKind)(m.WParam.ToInt32() - 1), null);
            base.WndProc(ref m);
            if (m.Msg == Native.WM_DPICHANGED) BuildUi();
        }

        /// <param name="hide">Cửa sổ sửa ảnh cần ẩn đi trong lúc chụp</param>
        public void StartCapture(CaptureKind kind, Form hide)
        {
            if (busy) return;
            busy = true;
            bool mainWas = Visible;
            if (mainWas) Hide();
            if (hide != null) hide.Hide();
            int wait = Math.Max(Settings.Delay * 1000, mainWas || hide != null ? 300 : 0);
            MethodInvoker go = delegate
            {
                Bitmap result = null;
                try { result = Grab(kind); }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    MessageBox.Show("Windows không cho chụp lúc này: " + ex.Message, "Chụp Hướng Dẫn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                finally
                {
                    busy = false;
                    if (hide != null) hide.Show();
                    if (mainWas && result == null) ShowMain();
                }
                if (result != null)
                {
                    EditorForm ed = new EditorForm(result);
                    ed.Show();
                    Native.SetForegroundWindow(ed.Handle);
                    ed.Activate();
                }
            };
            if (wait == 0) { go(); return; }
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = wait;
            t.Tick += delegate { t.Dispose(); go(); };
            t.Start();
        }

        static Bitmap Grab(CaptureKind kind)
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            Rectangle want = Rectangle.Empty; // toạ độ màn hình
            if (kind == CaptureKind.Screen) want = Screen.FromPoint(Cursor.Position).Bounds;
            else if (kind == CaptureKind.Repeat) want = Rectangle.Intersect(vs, Settings.LastRegion);

            using (Bitmap shot = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppRgb))
            {
                shot.SetResolution(96, 96);
                using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(vs.Location, Point.Empty, vs.Size);
                if (want.Width < 2 || want.Height < 2)
                {
                    using (Bitmap fast = shot.Clone(new Rectangle(0, 0, vs.Width, vs.Height), PixelFormat.Format32bppPArgb))
                    using (Overlay o = new Overlay(fast, vs, Native.VisibleWindows()))
                    {
                        if (o.ShowDialog() != DialogResult.OK) return null;
                        want = o.Result;
                        want.Offset(vs.Location);
                    }
                    Settings.LastRegion = want;
                    Settings.Save();
                }
                want.Offset(-vs.X, -vs.Y);
                return Renderer.Cut(shot, want);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tray.Dispose();
            base.Dispose(disposing);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first;
            using (Mutex mx = new Mutex(true, "ChupHuongDan.Instance", out first))
            using (EventWaitHandle sig = new EventWaitHandle(false, EventResetMode.AutoReset, "ChupHuongDan.Show"))
            {
                if (!first) { sig.Set(); return; } // đã chạy sẵn: gọi cửa sổ cũ lên
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Settings.Load();
                Application.Run(new MainForm(sig));
            }
        }
    }
}
