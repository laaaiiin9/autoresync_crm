# AutoResync WinForms Theming & Modern UI Guide

## Design Palette (WCAG AA Verified)
| Token | Hex | Usage |
|---|---|---|
| **Navy** | `#141B2B` | Sidebar chrome, dark title bar, dark-mode surfaces, light-mode primary text |
| **Slate Blue** | `#2D4F66` | Grid headers, sidebar active/hover surfaces, secondary headers |
| **Teal** | `#5E96A8` | Focus rings, active sidebar indicator bar, charts, dark-mode primary buttons |
| **Teal Deep** | `#3B7487` | Light-mode primary button fill (5.2:1 contrast with white text) |
| **Mint / Soft Mint** | `#D3EAE3` / `#EDF6F3` | Alternating grid rows, light canvas background, dark-mode primary text |

## Multi-Targeting (`net48;net10.0-windows`)
- `AutoResync.csproj` builds for **both** `.NET Framework 4.8` (`net48`) and `.NET 10` (`net10.0-windows`) from a single codebase.
- `AutoResync.Contracts.csproj` targets `netstandard2.0;net10.0`.
- Per-Monitor V2 High DPI is enabled via `app.manifest` and `#if NET` guards in `Program.cs`.

## Applying the Theme to Any New Form or UserControl
1. Call `ThemeManager.ApplyTheme(this);` inside your Form/UserControl's `Load` event (or after `InitializeComponent()`).
2. To opt a specific control out of automatic recursive theming, set `control.Tag = "NoTheme";` or implement `IThemeable`.

## Reusable Flicker-Free Controls (`AutoResync.Controls.Modern`)
- `ModernButton` — `Variant` (`Primary`, `Secondary`, `Ghost`, `Danger`), `CornerRadius`, Teal focus ring.
- `ModernTextBox` — Rounded flat border, Teal focus outline, cross-framework `PlaceholderText` (`EM_SETCUEBANNER`).
- `ModernCard` — Rounded card container with subtle border, shadow, and optional left `AccentColor` stripe.
- `ModernTabControl` — Flat owner-drawn tab bar with Teal active underline.
- `ModernCheckBox` & `ModernProgressBar` — Rounded, double-buffered, theme-aware.

## Changing the Palette
Edit the core color constants at the top of `Themes/Theme.cs` (`Navy`, `SlateBlue`, `Teal`, `TealDeep`, `Mint`, `MintSoft`). Every Form, DataGridView, Sidebar, Header, Chart (`BiChartCard`), Modal (`BaseModalForm`), and `Modern*` control reads from `Theme` automatically.
