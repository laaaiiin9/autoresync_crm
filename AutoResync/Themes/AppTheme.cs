using System.Drawing;

namespace AutoResync.Themes
{
    /// <summary>
    /// Backward-compatible bridge to <see cref="Theme"/> so all existing controls and modals
    /// automatically use the Navy / Slate Blue / Teal / Mint design tokens and Light/Dark modes.
    /// </summary>
    public static class AppTheme
    {
        public static Color Primary => Theme.PrimaryButtonBg;
        public static Color PrimaryHover => Theme.PrimaryButtonHover;
        public static Color Background => Theme.CanvasBackground;
        public static Color Surface => Theme.Surface;
        public static Color MainText => Theme.TextPrimary;
        public static Color SecondaryText => Theme.TextSecondary;
        public static Color Border => Theme.Border;
        public static Color Success => Theme.Success;
        public static Color Warning => Theme.Warning;
        public static Color Danger => Theme.Danger;
        public static Color Disabled => Theme.TextDisabled;

        public static Font HeadingFont => Theme.TitleFont;
        public static Font SubheadingFont => Theme.SubheadingFont;
        public static Font BodyFont => Theme.BodyFont;
        public static Font ButtonFont => Theme.ButtonFont;
    }
}
