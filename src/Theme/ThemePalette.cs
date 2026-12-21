using System;
using System.Drawing;
using PowerPlanSwitcher.Core;

namespace PowerPlanSwitcher.Theme
{
    // Centralized Light & Dark color palette eliminating scattered RGB literals
    public sealed class ThemePalette
    {
        // Shared accent colors
        public static readonly Color AccentBlue = Color.FromArgb(0, 122, 255);
        public static readonly Color AccentBlueHover = Color.FromArgb(20, 135, 255);
        public static readonly Color AccentBluePressed = Color.FromArgb(0, 100, 215);
        public static readonly Color AccentBlueBorderPressed = Color.FromArgb(0, 90, 195);
        public static readonly Color DangerRed = Color.FromArgb(255, 69, 58);

        // Plan accent colors
        public static readonly Color PlanPowerSaver = Color.FromArgb(52, 199, 89);
        public static readonly Color PlanBalanced = Color.FromArgb(0, 122, 255);
        public static readonly Color PlanHighPerformance = Color.FromArgb(255, 149, 0);
        public static readonly Color PlanUltimatePerformance = Color.FromArgb(255, 69, 58);
        public static readonly Color PlanCustom = Color.FromArgb(175, 82, 222);
        public static readonly Color KeepAwakeAmber = Color.FromArgb(255, 159, 10);

        // Surface & border colors
        public Color WindowBackground { get; private set; }
        public Color SurfaceBackground { get; private set; }
        public Color SurfaceBorder { get; private set; }
        public Color CardActiveBackground { get; private set; }
        public Color CardActivePressedBackground { get; private set; }
        public Color CardHoverBackground { get; private set; }
        public Color CardPressedBackground { get; private set; }
        public Color CardHoverBorder { get; private set; }

        // Typography colors
        public Color TextPrimary { get; private set; }
        public Color TextSecondary { get; private set; }
        public Color CardMetaText { get; private set; }
        public Color SectionHeader { get; private set; }
        public Color RowLabel { get; private set; }
        public Color ToggleText { get; private set; }
        public Color ToggleTextHover { get; private set; }

        // Edit button colors
        public Color EditBackground { get; private set; }
        public Color EditBackgroundHover { get; private set; }
        public Color EditBackgroundPressed { get; private set; }
        public Color EditBorder { get; private set; }
        public Color EditBorderHover { get; private set; }
        public Color EditBorderPressed { get; private set; }
        public Color EditIcon { get; private set; }
        public Color EditIconActive { get; private set; }

        // Secondary button colors
        public Color SecondaryButtonBg { get; private set; }
        public Color SecondaryButtonBgHover { get; private set; }
        public Color SecondaryButtonBgPressed { get; private set; }
        public Color SecondaryButtonBorder { get; private set; }
        public Color SecondaryButtonBorderHover { get; private set; }
        public Color SecondaryButtonBorderPressed { get; private set; }
        public Color SecondaryButtonText { get; private set; }

        // Control colors
        public Color ToggleOffTrack { get; private set; }
        public Color InactiveRadioBorder { get; private set; }
        public Color FocusRing { get; private set; }
        public Color SegmentedTrack { get; private set; }
        public Color SegmentedActiveBg { get; private set; }
        public Color SegmentedHoverBg { get; private set; }
        public Color SegmentedBorder { get; private set; }
        public Color ComboBackground { get; private set; }
        public Color ComboHoverBackground { get; private set; }
        public Color ComboBorder { get; private set; }
        public Color ComboBorderHover { get; private set; }
        public Color ComboArrow { get; private set; }
        public Color ComboDropBackground { get; private set; }

        // System tray menu & tooltip colors
        public Color TrayBackground { get; private set; }
        public Color TrayBorder { get; private set; }
        public Color TrayItemBorder { get; private set; }
        public Color TrayItemSelected { get; private set; }
        public Color TraySeparator { get; private set; }
        public Color TrayText { get; private set; }
        public Color TooltipBackground { get; private set; }
        public Color TooltipBorder { get; private set; }
        public Color TooltipText { get; private set; }

        public static readonly ThemePalette Light = new ThemePalette
        {
            WindowBackground = Color.FromArgb(242, 242, 247),
            SurfaceBackground = Color.FromArgb(255, 255, 255),
            SurfaceBorder = Color.FromArgb(229, 229, 234),
            CardActiveBackground = Color.FromArgb(248, 249, 250),
            CardActivePressedBackground = Color.FromArgb(242, 242, 247),
            CardHoverBackground = Color.FromArgb(242, 242, 247),
            CardPressedBackground = Color.FromArgb(235, 235, 240),
            CardHoverBorder = Color.FromArgb(209, 209, 214),

            TextPrimary = Color.FromArgb(28, 28, 30),
            TextSecondary = Color.FromArgb(99, 99, 102),
            CardMetaText = Color.FromArgb(132, 132, 138),
            SectionHeader = Color.FromArgb(100, 100, 102),
            RowLabel = Color.FromArgb(28, 28, 30),
            ToggleText = Color.FromArgb(60, 60, 67),
            ToggleTextHover = Color.Black,

            EditBackground = Color.FromArgb(245, 245, 248),
            EditBackgroundHover = Color.FromArgb(232, 232, 237),
            EditBackgroundPressed = Color.FromArgb(215, 215, 220),
            EditBorder = Color.FromArgb(225, 225, 230),
            EditBorderHover = Color.FromArgb(200, 200, 205),
            EditBorderPressed = Color.FromArgb(190, 190, 195),
            EditIcon = Color.FromArgb(110, 110, 115),
            EditIconActive = Color.FromArgb(0, 122, 255),

            SecondaryButtonBg = Color.FromArgb(242, 242, 247),
            SecondaryButtonBgHover = Color.FromArgb(232, 232, 237),
            SecondaryButtonBgPressed = Color.FromArgb(218, 218, 222),
            SecondaryButtonBorder = Color.FromArgb(220, 220, 225),
            SecondaryButtonBorderHover = Color.FromArgb(209, 209, 214),
            SecondaryButtonBorderPressed = Color.FromArgb(190, 190, 195),
            SecondaryButtonText = Color.FromArgb(28, 28, 30),

            ToggleOffTrack = Color.FromArgb(229, 229, 234),
            InactiveRadioBorder = Color.FromArgb(204, 204, 210),
            FocusRing = Color.FromArgb(0, 122, 255),
            SegmentedTrack = Color.FromArgb(232, 232, 238),
            SegmentedActiveBg = Color.White,
            SegmentedHoverBg = Color.FromArgb(242, 242, 247),
            SegmentedBorder = Color.FromArgb(216, 216, 222),
            ComboBackground = Color.FromArgb(245, 245, 248),
            ComboHoverBackground = Color.FromArgb(236, 236, 242),
            ComboBorder = Color.FromArgb(212, 212, 218),
            ComboBorderHover = Color.FromArgb(174, 174, 182),
            ComboArrow = Color.FromArgb(99, 99, 102),
            ComboDropBackground = Color.White,

            TrayBackground = Color.FromArgb(242, 242, 247),
            TrayBorder = Color.FromArgb(209, 209, 214),
            TrayItemBorder = Color.FromArgb(199, 199, 204),
            TrayItemSelected = Color.FromArgb(229, 229, 234),
            TraySeparator = Color.FromArgb(209, 209, 214),
            TrayText = Color.FromArgb(28, 28, 30),
            TooltipBackground = Color.White,
            TooltipBorder = Color.FromArgb(212, 212, 218),
            TooltipText = Color.FromArgb(28, 28, 30)
        };

        public static readonly ThemePalette Dark = new ThemePalette
        {
            WindowBackground = Color.FromArgb(30, 30, 30),
            SurfaceBackground = Color.FromArgb(37, 37, 38),
            SurfaceBorder = Color.FromArgb(50, 50, 52),
            CardActiveBackground = Color.FromArgb(46, 46, 48),
            CardActivePressedBackground = Color.FromArgb(55, 55, 57),
            CardHoverBackground = Color.FromArgb(48, 48, 50),
            CardPressedBackground = Color.FromArgb(42, 42, 44),
            CardHoverBorder = Color.FromArgb(63, 63, 65),

            TextPrimary = Color.White,
            TextSecondary = Color.FromArgb(152, 152, 157),
            CardMetaText = Color.FromArgb(118, 118, 124),
            SectionHeader = Color.FromArgb(142, 142, 147),
            RowLabel = Color.FromArgb(235, 235, 240),
            ToggleText = Color.FromArgb(220, 220, 224),
            ToggleTextHover = Color.White,

            EditBackground = Color.FromArgb(44, 44, 47),
            EditBackgroundHover = Color.FromArgb(50, 50, 54),
            EditBackgroundPressed = Color.FromArgb(60, 60, 64),
            EditBorder = Color.FromArgb(55, 55, 58),
            EditBorderHover = Color.FromArgb(68, 68, 72),
            EditBorderPressed = Color.FromArgb(75, 75, 80),
            EditIcon = Color.FromArgb(150, 150, 155),
            EditIconActive = Color.FromArgb(10, 132, 255),

            SecondaryButtonBg = Color.FromArgb(42, 42, 44),
            SecondaryButtonBgHover = Color.FromArgb(50, 50, 52),
            SecondaryButtonBgPressed = Color.FromArgb(58, 58, 60),
            SecondaryButtonBorder = Color.FromArgb(54, 54, 56),
            SecondaryButtonBorderHover = Color.FromArgb(63, 63, 65),
            SecondaryButtonBorderPressed = Color.FromArgb(70, 70, 72),
            SecondaryButtonText = Color.FromArgb(235, 235, 240),

            ToggleOffTrack = Color.FromArgb(72, 72, 74),
            InactiveRadioBorder = Color.FromArgb(84, 84, 88),
            FocusRing = Color.FromArgb(10, 132, 255),
            SegmentedTrack = Color.FromArgb(37, 37, 39),
            SegmentedActiveBg = Color.FromArgb(58, 58, 62),
            SegmentedHoverBg = Color.FromArgb(46, 46, 50),
            SegmentedBorder = Color.FromArgb(54, 54, 58),
            ComboBackground = Color.FromArgb(46, 46, 50),
            ComboHoverBackground = Color.FromArgb(54, 54, 58),
            ComboBorder = Color.FromArgb(66, 66, 70),
            ComboBorderHover = Color.FromArgb(92, 92, 98),
            ComboArrow = Color.FromArgb(180, 180, 186),
            ComboDropBackground = Color.FromArgb(42, 42, 46),

            TrayBackground = Color.FromArgb(20, 20, 22),
            TrayBorder = Color.FromArgb(39, 39, 42),
            TrayItemBorder = Color.FromArgb(63, 63, 70),
            TrayItemSelected = Color.FromArgb(39, 39, 42),
            TraySeparator = Color.FromArgb(39, 39, 42),
            TrayText = Color.White,
            TooltipBackground = Color.FromArgb(40, 40, 44),
            TooltipBorder = Color.FromArgb(72, 72, 78),
            TooltipText = Color.FromArgb(242, 242, 247)
        };

        public static ThemePalette Current
        {
            get { return ThemeState.IsLightTheme ? Light : Dark; }
        }

        public static Color GetPlanAccent(Guid guid, Guid resolvedUltimate)
        {
            if (guid == PowerManager.PowerSaverGuid) return PlanPowerSaver;
            if (guid == PowerManager.BalancedGuid) return PlanBalanced;
            if (guid == PowerManager.HighPerformanceGuid) return PlanHighPerformance;
            if (guid == PowerManager.UltimatePerformanceGuid || (resolvedUltimate != Guid.Empty && guid == resolvedUltimate))
            {
                return PlanUltimatePerformance;
            }
            return PlanCustom;
        }

        // Adapts bright accent colors for accessible legibility on light backgrounds
        public static Color GetReadableBannerAccent(Color accent)
        {
            if (!ThemeState.IsLightTheme)
            {
                return accent;
            }

            if (accent == PlanPowerSaver) return Color.FromArgb(34, 139, 34);
            if (accent == PlanHighPerformance) return Color.FromArgb(204, 102, 0);
            if (accent == PlanUltimatePerformance) return Color.FromArgb(200, 0, 0);
            if (accent == PlanCustom) return Color.FromArgb(137, 48, 184);
            return accent;
        }

        // Linearly blends an overlay color over a base surface color (amount in 0..1)
        public static Color Blend(Color baseColor, Color overlay, float amount)
        {
            if (amount <= 0f) return baseColor;
            if (amount >= 1f) return overlay;
            int r = (int)Math.Round(baseColor.R + (overlay.R - baseColor.R) * amount);
            int g = (int)Math.Round(baseColor.G + (overlay.G - baseColor.G) * amount);
            int b = (int)Math.Round(baseColor.B + (overlay.B - baseColor.B) * amount);
            return Color.FromArgb(r, g, b);
        }
    }
}
