using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Modern
{
    public enum ModernButtonVariant
    {
        Primary,
        Secondary,
        Ghost,
        Danger
    }

    /// <summary>
    /// Flicker-free rounded button supporting Primary, Secondary, Ghost, and Danger variants
    /// with hover, pressed, disabled, and keyboard focus states using <see cref="Theme"/> tokens.
    /// </summary>
    public class ModernButton : Button, IThemeable
    {
        private ModernButtonVariant _variant = ModernButtonVariant.Primary;
        private int _cornerRadius = Theme.RadiusSM;
        private bool _isHovered;
        private bool _isPressed;

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = Theme.ButtonFont;
            Size = new Size(120, 36);
            ApplyTheme();
        }

        [Category("AutoResync")]
        [DefaultValue(ModernButtonVariant.Primary)]
        public ModernButtonVariant Variant
        {
            get { return _variant; }
            set { _variant = value; Invalidate(); }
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
            Font = _variant == ModernButtonVariant.Primary ? Theme.ButtonFont : Theme.BodyFont;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            _isPressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _isPressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _isPressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : Theme.CanvasBackground;
            using (var clearBrush = new SolidBrush(parentBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            Color fill, border, text;
            ResolveColors(out fill, out border, out text);

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = Theme.CreateRoundedRectPath(rect, _cornerRadius))
            {
                if (fill != Color.Transparent)
                {
                    using (var brush = new SolidBrush(fill))
                        g.FillPath(brush, path);
                }

                if (border != Color.Transparent)
                {
                    using (var pen = new Pen(border, 1f))
                        g.DrawPath(pen, path);
                }

                // Keyboard focus ring in Teal
                if (Focused && ShowFocusCues && Enabled)
                {
                    Rectangle focusRect = new Rectangle(0, 0, Width - 1, Height - 1);
                    using (GraphicsPath focusPath = Theme.CreateRoundedRectPath(focusRect, _cornerRadius + 1))
                    using (var focusPen = new Pen(Theme.Teal, 1.5f))
                    {
                        g.DrawPath(focusPen, focusPath);
                    }
                }
            }

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g, Text, Font, rect, text, flags);
        }

        private void ResolveColors(out Color fill, out Color border, out Color text)
        {
            if (!Enabled)
            {
                fill = Theme.IsDark ? Theme.NavyElevated : Theme.MintSoft;
                border = Theme.Border;
                text = Theme.TextDisabled;
                return;
            }

            switch (_variant)
            {
                case ModernButtonVariant.Primary:
                    fill = _isPressed ? Theme.PrimaryButtonPressed : (_isHovered ? Theme.PrimaryButtonHover : Theme.PrimaryButtonBg);
                    border = Color.Transparent;
                    text = Theme.PrimaryButtonText;
                    break;

                case ModernButtonVariant.Danger:
                    fill = _isPressed ? Theme.DangerHover : (_isHovered ? Theme.DangerHover : Theme.Danger);
                    border = Color.Transparent;
                    text = Color.White;
                    break;

                case ModernButtonVariant.Ghost:
                    fill = _isPressed ? Theme.SurfaceAlt : (_isHovered ? Theme.SurfaceHover : Color.Transparent);
                    border = Color.Transparent;
                    text = Theme.TextPrimary;
                    break;

                default: // Secondary
                    fill = _isPressed ? Theme.SurfaceAlt : (_isHovered ? Theme.SurfaceHover : Theme.Surface);
                    border = _isHovered ? Theme.Teal : Theme.Border;
                    text = Theme.TextPrimary;
                    break;
            }
        }
    }
}
