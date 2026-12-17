using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;

namespace AutoResync.Themes
{
    public enum ThemeMode
    {
        Light = 0,
        Dark = 1
    }

    public interface IThemeable
    {
        void ApplyTheme();
    }

    /// <summary>
    /// Central design tokens for AutoResync WinForms UI.
    /// Brand Palette (Light Mode):
    ///   Navy       #141B2B (chrome: sidebar, title bar, dark surfaces, primary text)
    ///   Slate Blue #2D4F66 (secondary surfaces, hover/selected chrome, headers, grid headers)
    ///   Teal       #5E96A8 (primary accent, focus rings, active indicators, charts)
    ///   Mint       #D3EAE3 (light accents, alternating grid rows, soft backgrounds)
    /// All foreground/background pairings meet WCAG AA (>= 4.5:1 contrast).
    /// </summary>
    public static class Theme
    {
        // --- Core Brand Tokens ---
        public static readonly Color Navy = ColorTranslator.FromHtml("#141B2B");
        public static readonly Color NavyElevated = ColorTranslator.FromHtml("#1D273B");
        public static readonly Color NavyBorder = ColorTranslator.FromHtml("#2B3952");
        public static readonly Color SlateBlue = ColorTranslator.FromHtml("#2D4F66");
        public static readonly Color SlateBlueHover = ColorTranslator.FromHtml("#375F7A");
        public static readonly Color Teal = ColorTranslator.FromHtml("#5E96A8");
        public static readonly Color TealDeep = ColorTranslator.FromHtml("#3B7487");
        public static readonly Color TealPressed = ColorTranslator.FromHtml("#2C5C6D");
        public static readonly Color TealLight = ColorTranslator.FromHtml("#83B4C4");
        public static readonly Color Mint = ColorTranslator.FromHtml("#D3EAE3");
        public static readonly Color MintSoft = ColorTranslator.FromHtml("#EDF6F3");
        public static readonly Color MintHover = ColorTranslator.FromHtml("#E2F1EC");
        public static readonly Color MintBorder = ColorTranslator.FromHtml("#B9DBD0");

        // --- Dialog & Form Design System Tokens (Step 2 Shared Foundation) ---
        public static readonly Color DialogHeaderBg = ColorTranslator.FromHtml("#15192B");
        public static readonly Color DialogBodyBg = Color.White;
        public static readonly Color DialogTextPrimary = ColorTranslator.FromHtml("#0F172A");
        public static readonly Color DialogTextSecondary = ColorTranslator.FromHtml("#475569");
        public static readonly Color DialogInputBorder = ColorTranslator.FromHtml("#94A3B8");
        public static readonly Color DialogDivider = ColorTranslator.FromHtml("#E2E8F0");
        public static readonly Color DialogPrimary = ColorTranslator.FromHtml("#1D4ED8");
        public static readonly Color DialogPrimaryHover = ColorTranslator.FromHtml("#1E40AF");
        public static readonly Color DialogPrimaryPressed = ColorTranslator.FromHtml("#1E3A8A");
        public static readonly Color DialogError = ColorTranslator.FromHtml("#B91C1C");
        public static readonly Color DialogSuccess = ColorTranslator.FromHtml("#15803D");
        public static readonly Color DialogInfoStripBg = ColorTranslator.FromHtml("#F1F5F9");
        public static readonly Color DialogInfoCardBg = ColorTranslator.FromHtml("#EFF6FF");
        public static readonly Color DialogInfoCardBorder = ColorTranslator.FromHtml("#DBEAFE");
        public static readonly Color DialogPlaceholder = ColorTranslator.FromHtml("#94A3B8");

        public const int DialogPadding = 24;
        public const int FieldSpacing = 16;

        public static readonly Font DialogTitleFont = new Font("Segoe UI", 11.5f, FontStyle.Bold);
        public static readonly Font DialogSectionFont = new Font("Segoe UI", 10f, FontStyle.Bold);
        public static readonly Font DialogLabelFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font DialogInputFont = new Font("Segoe UI", 10f, FontStyle.Regular);
        public static readonly Font DialogHelperFont = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        public static readonly Font DialogButtonFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        // --- Spacing & Radius (8px grid) ---
        public const int SpaceXS = 4;
        public const int SpaceSM = 8;
        public const int SpaceMD = 16;
        public const int SpaceLG = 24;
        public const int RadiusSM = 4;
        public const int RadiusMD = 8;
        public const int RadiusLG = 12;

        // --- Mode State (Light Mode) ---
        private static ThemeMode _mode = ThemeMode.Light;

        public static ThemeMode Mode
        {
            get { return ThemeMode.Light; }
            set { _mode = ThemeMode.Light; }
        }

        public static bool IsDark { get { return false; } }

        public static void ToggleMode()
        {
            _mode = ThemeMode.Light;
        }

        // --- Surface & Text Tokens (WCAG AA Verified) ---
        public static Color CanvasBackground => MintSoft;
        public static Color Surface => Color.White;
        public static Color SurfaceAlt => Mint;
        public static Color SurfaceHover => MintHover;
        public static Color InputBackground => Color.White;
        public static Color Border => MintBorder;
        public static Color BorderSubtle => ColorTranslator.FromHtml("#D7E8E2");
        public static Color BorderFocus => TealDeep;

        // Chrome (Navy/Slate anchored for cohesive identity)
        public static Color SidebarBackground => Navy;
        public static Color SidebarHover => SlateBlue;
        public static Color SidebarActive => SlateBlue;
        public static Color SidebarActiveIndicator => Teal;
        public static Color SidebarText => Mint;
        public static Color SidebarMutedText => ColorTranslator.FromHtml("#9AB8C2");

        // Typography Colors
        public static Color TextPrimary => Navy;
        public static Color TextSecondary => SlateBlue;
        public static Color TextMuted => ColorTranslator.FromHtml("#4F6A7B");
        public static Color TextDisabled => ColorTranslator.FromHtml("#8AA0AD");

        // Interactive Accents (WCAG AA >= 4.5:1)
        public static Color PrimaryButtonBg => TealDeep;
        public static Color PrimaryButtonHover => SlateBlue;
        public static Color PrimaryButtonPressed => TealPressed;
        public static Color PrimaryButtonText => Color.White;

        // Grid Tokens (Navy header + Teal underline; soft Mint active row with Navy text = 13.8:1 WCAG AAA)
        public static Color GridHeaderBg => Navy;
        public static Color GridHeaderText => Color.White;
        public static Color GridRowBg => Color.White;
        public static Color GridAltRowBg => ColorTranslator.FromHtml("#F4FAF8");
        public static Color GridHoverRowBg => ColorTranslator.FromHtml("#E6F4EF");
        public static Color GridSelectionBg => Mint;
        public static Color GridSelectionText => Navy;
        public static Color GridLine => ColorTranslator.FromHtml("#D7E8E2");

        // Semantic Palette (Clear Green for Success, Clear Red for Validation/Error)
        public static Color Success => ColorTranslator.FromHtml("#16A34A");
        public static Color Warning => ColorTranslator.FromHtml("#D97706");
        public static Color Danger => ColorTranslator.FromHtml("#DC2626");
        public static Color DangerHover => ColorTranslator.FromHtml("#B91C1C");
        public static Color Info => ColorTranslator.FromHtml("#2D6A8E");

        public static Color ErrorBannerBg => ColorTranslator.FromHtml("#FEE2E2");
        public static Color ErrorBannerText => ColorTranslator.FromHtml("#991B1B");
        public static Color SuccessBannerBg => ColorTranslator.FromHtml("#DCFCE7");
        public static Color WarningBannerBg => ColorTranslator.FromHtml("#FEF3C7");
        public static Color InfoBannerBg => ColorTranslator.FromHtml("#EAF3F8");

        // Chart Series Palette (Cohesive Navy / Slate Blue / Teal / Seafoam-Mint System Palette)
        public static readonly Color[] ChartPalette = new[]
        {
            ColorTranslator.FromHtml("#3B7487"), // Teal Deep
            ColorTranslator.FromHtml("#5E96A8"), // Teal
            ColorTranslator.FromHtml("#2D4F66"), // Slate Blue
            ColorTranslator.FromHtml("#2E8B7A"), // Seafoam Green
            ColorTranslator.FromHtml("#141B2B"), // Navy
            ColorTranslator.FromHtml("#83B4C4")  // Light Teal
        };

        // --- Typography ---
        private static readonly string PrimaryFontFamily = ResolveFontFamily();
        public static string FontFamilyName => PrimaryFontFamily;
        public static string IconFontFamily => HasFont("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

        public static readonly Font TitleFont = new Font(PrimaryFontFamily, 16f, FontStyle.Bold);
        public static readonly Font SectionFont = new Font(PrimaryFontFamily, 11.5f, FontStyle.Bold);
        public static readonly Font SubheadingFont = new Font(PrimaryFontFamily, 10.5f, FontStyle.Regular);
        public static readonly Font BodyFont = new Font(PrimaryFontFamily, 9.5f, FontStyle.Regular);
        public static readonly Font BodyBoldFont = new Font(PrimaryFontFamily, 9.5f, FontStyle.Bold);
        public static readonly Font ButtonFont = new Font(PrimaryFontFamily, 9.5f, FontStyle.Bold);
        public static readonly Font CaptionFont = new Font(PrimaryFontFamily, 8.5f, FontStyle.Regular);
        public static readonly Font CaptionBoldFont = new Font(PrimaryFontFamily, 8.5f, FontStyle.Bold);
        public static readonly Font IconFont = new Font(IconFontFamily, 11f, FontStyle.Regular);
        public const int RadiusMedium = 6;
        public const int RadiusLarge = 10;

        private static string ResolveFontFamily()
        {
            if (HasFont("Segoe UI Variable Text")) return "Segoe UI Variable Text";
            if (HasFont("Segoe UI Variable")) return "Segoe UI Variable";
            return "Segoe UI";
        }

        private static bool HasFont(string familyName)
        {
            try
            {
                using (var fonts = new InstalledFontCollection())
                {
                    return fonts.Families.Any(f => string.Equals(f.Name, familyName, StringComparison.OrdinalIgnoreCase));
                }
            }
            catch
            {
                return false;
            }
        }

        // --- Drawing Helpers ---
        public static GraphicsPath CreateRoundedRectPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            int d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (d <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // --- User Preference Persistence (works identically on net48 and net10) ---
        private static string PreferenceFilePath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoResync");
                return Path.Combine(dir, "theme.pref");
            }
        }

        public static void LoadPreference()
        {
            try
            {
                string path = PreferenceFilePath;
                if (File.Exists(path))
                {
                    string raw = File.ReadAllText(path).Trim();
                    if (string.Equals(raw, "Dark", StringComparison.OrdinalIgnoreCase))
                        _mode = ThemeMode.Dark;
                    else
                        _mode = ThemeMode.Light;
                }
            }
            catch { }
        }

        public static void SavePreference()
        {
            try
            {
                string path = PreferenceFilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, _mode.ToString());
            }
            catch { }
        }
    }
}
