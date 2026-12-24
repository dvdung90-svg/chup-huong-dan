using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ChupHuongDan
{
    /// <summary>Tên hiển thị và quy tắc hợp lệ của phím tắt.</summary>
    static class KeyText
    {
        public static string Name(Keys k)
        {
            Keys code = k & Keys.KeyCode;
            if (code == Keys.None) return "";
            string s = "";
            if ((k & Keys.Control) != 0) s += "Ctrl+";
            if ((k & Keys.Alt) != 0) s += "Alt+";
            if ((k & Keys.Shift) != 0) s += "Shift+";
            if (code >= Keys.D0 && code <= Keys.D9) return s + (char)('0' + (code - Keys.D0));
            if (code >= Keys.NumPad0 && code <= Keys.NumPad9) return s + "Num" + (code - Keys.NumPad0);
            switch (code)
            {
                case Keys.PrintScreen: return s + "PrtSc";
                case Keys.PageUp: return s + "PageUp";
                case Keys.PageDown: return s + "PageDown";
                case Keys.Oemtilde: return s + "`";
                case Keys.OemMinus: return s + "-";
                case Keys.Oemplus: return s + "=";
                case Keys.Oemcomma: return s + ",";
                case Keys.OemPeriod: return s + ".";
            }
            return s + code;
        }

        public static bool IsLetterOrDigit(Keys k)
        {
            return (k >= Keys.A && k <= Keys.Z) || (k >= Keys.D0 && k <= Keys.D9);
        }

        /// <summary>Lý do không dùng được làm phím chụp, hoặc null nếu được.</summary>
        public static string GlobalProblem(Keys k)
        {
            Keys code = k & Keys.KeyCode, mod = k & Keys.Modifiers;
            if (code == Keys.None) return null;
            if (code == Keys.PrintScreen) return null;
            if (k == (Keys.Alt | Keys.F4)) return "Alt+F4 dùng để đóng cửa sổ.";
            if (code >= Keys.F1 && code <= Keys.F24) return null;
            if ((mod & (Keys.Control | Keys.Alt)) == 0) return Name(k) + " cần kèm Ctrl hoặc Alt.";
            // Phím chụp có tác dụng ở mọi ứng dụng, nên Ctrl+C, Ctrl+V... sẽ bị chiếm mất
            if (mod == Keys.Control) return Name(k) + " trùng phím của ứng dụng khác. Hãy thêm Alt hoặc Shift.";
            return null;
        }
    }

    /// <summary>Ô nhận phím: bấm vào rồi gõ tổ hợp phím muốn dùng.</summary>
    class KeyBox : TextBox
    {
        readonly bool single;
        Keys value;
        public event EventHandler KeySet;

        public KeyBox(bool single, Keys v)
        {
            this.single = single;
            ReadOnly = true;
            BackColor = Color.White;
            TextAlign = HorizontalAlignment.Center;
            ShortcutsEnabled = false;
            ImeMode = ImeMode.Disable;
            Value = v;
        }

        public Keys Value
        {
            get { return value; }
            set { this.value = value; Text = value == Keys.None ? "(không dùng)" : KeyText.Name(value); }
        }

        void Set(Keys k)
        {
            Value = k;
            if (KeySet != null) KeySet(this, EventArgs.Empty);
        }

        protected override void OnEnter(EventArgs e) { base.OnEnter(e); BackColor = Color.FromArgb(218, 232, 252); }
        protected override void OnLeave(EventArgs e) { base.OnLeave(e); BackColor = Color.White; }

        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            Keys code = k & Keys.KeyCode;
            if (k == Keys.Tab || k == (Keys.Shift | Keys.Tab) || k == Keys.Escape || k == Keys.Enter) return base.ProcessCmdKey(ref msg, k);
            if (code == Keys.ControlKey || code == Keys.ShiftKey || code == Keys.Menu || code == Keys.LWin || code == Keys.RWin) return true;
            if (k == Keys.Back || k == Keys.Delete) Set(Keys.None);
            else if (!single) Set(k);
            else if (KeyText.IsLetterOrDigit(k)) Set(k);
            return true;
        }

        protected override void WndProc(ref Message m)
        {
            // Windows chỉ báo phím PrtSc lúc nhả ra
            if ((m.Msg == 0x101 || m.Msg == 0x105) && (Keys)m.WParam.ToInt32() == Keys.PrintScreen && !single)
                Set(Keys.PrintScreen | ModifierKeys);
            base.WndProc(ref m);
        }
    }

    class HotkeyForm : Form
    {
        readonly KeyBox[] global = new KeyBox[3], tool;
        readonly Label error = new Label();
        readonly Func<Keys, bool> available;

        public Keys[] GlobalKeys { get { return Array.ConvertAll(global, delegate(KeyBox b) { return b.Value; }); } }
        public Keys[] ToolKeys { get { return Array.ConvertAll(tool, delegate(KeyBox b) { return b.Value; }); } }

        /// <param name="available">Thử xem Windows có cho đăng ký phím này không</param>
        public HotkeyForm(Func<Keys, bool> available)
        {
            this.available = available;
            Text = "Phím tắt";
            Icon = MainForm.AppIcon();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            float k = Native.Scale(Handle);
            Func<int, int> S = delegate(int v) { return (int)Math.Round(v * k); };
            Font = new Font("Segoe UI", S(13), GraphicsUnit.Pixel);
            ClientSize = new Size(S(500), S(494));

            Action<string, int, int, int, bool> label = delegate(string t, int x, int y, int w, bool bold)
            {
                Label l = new Label();
                l.Text = t; l.TextAlign = ContentAlignment.MiddleLeft;
                if (bold) l.Font = new Font(Font, FontStyle.Bold);
                l.SetBounds(S(x), S(y), S(w), S(26));
                Controls.Add(l);
            };
            label("Bấm vào một ô rồi gõ phím muốn dùng. Backspace để bỏ trống.", 20, 12, 460, false);

            label("Chụp (dùng được ở mọi ứng dụng)", 20, 44, 460, true);
            for (int i = 0; i < 3; i++)
            {
                label(MainForm.CaptureNames[i], 20, 74 + i * 34, 220, false);
                global[i] = AddBox(false, Settings.Hotkeys[i], S(250), S(74 + i * 34), S(230));
            }

            label("Chọn công cụ khi sửa ảnh (một chữ cái hoặc chữ số)", 20, 184, 460, true);
            tool = new KeyBox[EditorForm.ToolNames.Length];
            for (int i = 0; i < tool.Length; i++)
            {
                int col = i / 6, row = i % 6;
                label(EditorForm.ToolNames[i], 20 + col * 240, 214 + row * 34, 105, false);
                tool[i] = AddBox(true, Settings.ToolKeys[i], S(130 + col * 240), S(214 + row * 34), S(110));
            }

            error.ForeColor = Color.FromArgb(197, 34, 31);
            error.SetBounds(S(20), S(418), S(460), S(24));
            error.AutoEllipsis = true;
            Controls.Add(error);

            Button reset = AddButton("Về mặc định", S(20), S(448), S(120), S(32));
            reset.Click += delegate
            {
                Keys[] g = Settings.DefaultHotkeys(), t = Settings.DefaultToolKeys();
                for (int i = 0; i < g.Length; i++) global[i].Value = g[i];
                for (int i = 0; i < t.Length; i++) tool[i].Value = t[i];
                Check();
            };
            Button cancel = AddButton("Huỷ", S(282), S(448), S(94), S(32));
            cancel.DialogResult = DialogResult.Cancel;
            FlatBtn ok = AddButton("Lưu", S(386), S(448), S(94), S(32));
            ok.Primary = true;
            ok.Click += delegate { if (Check()) DialogResult = DialogResult.OK; };
            AcceptButton = ok; CancelButton = cancel;
        }

        KeyBox AddBox(bool single, Keys v, int x, int y, int w)
        {
            KeyBox b = new KeyBox(single, v);
            b.SetBounds(x, y, w, 26);
            b.KeySet += delegate { Check(); };
            Controls.Add(b);
            return b;
        }

        FlatBtn AddButton(string t, int x, int y, int w, int h)
        {
            FlatBtn b = new FlatBtn(Native.Scale(Handle));
            b.Text = t;
            b.SetBounds(x, y, w, h);
            Controls.Add(b);
            return b;
        }

        /// <summary>Kiểm tra mọi ô, tô đỏ ô có vấn đề và nêu lý do đầu tiên.</summary>
        public bool Check()
        {
            string msg = null;
            foreach (KeyBox[] set in new KeyBox[][] { global, tool })
                for (int i = 0; i < set.Length; i++)
                {
                    Keys v = set[i].Value;
                    string p = null;
                    if (v != Keys.None)
                    {
                        for (int j = 0; j < i; j++) if (set[j].Value == v) p = "Phím " + KeyText.Name(v) + " được đặt cho hai việc.";
                        if (p == null && set == global)
                        {
                            p = KeyText.GlobalProblem(v);
                            if (p == null && !available(v)) p = KeyText.Name(v) + " đang bị Windows hoặc ứng dụng khác dùng.";
                        }
                    }
                    set[i].ForeColor = p == null ? Color.FromArgb(32, 33, 36) : error.ForeColor;
                    if (msg == null) msg = p;
                }
            error.Text = msg ?? "";
            return msg == null;
        }
    }
}
