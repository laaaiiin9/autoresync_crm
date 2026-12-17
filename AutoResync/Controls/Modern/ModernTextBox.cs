using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Modern
{
    /// <summary>
    /// Flat rounded TextBox with Teal focus ring and cross-framework placeholder text
    /// (works on both .NET Framework 4.8 and .NET 10 via EM_SETCUEBANNER).
    /// </summary>
    public class ModernTextBox : UserControl, IThemeable
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private readonly TextBox _inner;
        private string _placeholder = string.Empty;
        private int _cornerRadius = Theme.RadiusSM;
        private bool _focused;

        public ModernTextBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            Size = new Size(240, 34);
            Padding = new Padding(10, 7, 10, 7);

            _inner = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                Font = Theme.BodyFont
            };
            _inner.Enter += (s, e) => { _focused = true; Invalidate(); OnEnter(e); };
            _inner.Leave += (s, e) => { _focused = false; Invalidate(); OnLeave(e); };
            _inner.TextChanged += (s, e) => OnTextChanged(e);
            _inner.KeyDown += (s, e) => OnKeyDown(e);
            _inner.HandleCreated += (s, e) => ApplyCueBanner();

            Controls.Add(_inner);
            Click += (s, e) => _inner.Focus();
            ApplyTheme();
        }

        [Browsable(true)]
        [Category("AutoResync")]
        public override string Text
        {
            get { return _inner.Text; }
            set { _inner.Text = value ?? string.Empty; }
        }

        [Category("AutoResync")]
        [DefaultValue("")]
        public string PlaceholderText
        {
            get { return _placeholder; }
            set
            {
                _placeholder = value ?? string.Empty;
                ApplyCueBanner();
            }
        }

        [Category("AutoResync")]
        [DefaultValue(false)]
        public bool UseSystemPasswordChar
        {
            get { return _inner.UseSystemPasswordChar; }
            set { _inner.UseSystemPasswordChar = value; }
        }

        [Category("AutoResync")]
        [DefaultValue(false)]
        public bool ReadOnly
        {
            get { return _inner.ReadOnly; }
            set { _inner.ReadOnly = value; ApplyTheme(); }
        }

        [Category("AutoResync")]
        [DefaultValue(Theme.RadiusSM)]
        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(0, value); Invalidate(); }
        }

        public void ApplyTheme()
        {
            Color bg = _inner.ReadOnly ? Theme.CanvasBackground : Theme.InputBackground;
            BackColor = bg;
            _inner.BackColor = bg;
            _inner.ForeColor = Theme.TextPrimary;
            _inner.Font = Theme.BodyFont;
            Invalidate();
        }

        private void ApplyCueBanner()
        {
            if (_inner.IsHandleCreated && !string.IsNullOrEmpty(_placeholder))
            {
                try { SendMessage(_inner.Handle, EM_SETCUEBANNER, (IntPtr)1, _placeholder); }
                catch { }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : Theme.CanvasBackground;
            using (var clear = new SolidBrush(parentBg))
                g.FillRectangle(clear, ClientRectangle);

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = Theme.CreateRoundedRectPath(rect, _cornerRadius))
            {
                using (var fill = new SolidBrush(BackColor))
                    g.FillPath(fill, path);

                Color borderColor = _focused ? Theme.BorderFocus : Theme.Border;
                float borderWidth = _focused ? 1.8f : 1f;
                using (var pen = new Pen(borderColor, borderWidth))
                    g.DrawPath(pen, path);
            }
        }
    }
}
