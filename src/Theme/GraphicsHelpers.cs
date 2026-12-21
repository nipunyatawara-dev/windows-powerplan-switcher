using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace PowerPlanSwitcher.Theme
{
    // Shared vector geometry, squircle icon rendering, and native Windows DWM/UxTheme chrome helpers
    public static class GraphicsHelpers
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR = 36;
        private const int DWMWCP_ROUND = 2;
        private const int DWMWCP_ROUNDSMALL = 3;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        public static GraphicsPath GetRoundedRectPath(Rectangle rect, float radius)
        {
            return GetRoundedRectPath(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), radius);
        }

        public static GraphicsPath GetRoundedRectPath(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float maxRadius = Math.Min(rect.Width, rect.Height) / 2f;
            float r = Math.Max(0.5f, Math.Min(radius, maxRadius));
            float size = r * 2f;

            path.StartFigure();
            path.AddArc(rect.X, rect.Y, size, size, 180, 90);
            path.AddArc(rect.Right - size, rect.Y, size, size, 270, 90);
            path.AddArc(rect.Right - size, rect.Bottom - size, size, size, 0, 90);
            path.AddArc(rect.X, rect.Bottom - size, size, size, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static GraphicsPath GetPillPath(RectangleF rect)
        {
            GraphicsPath path = new GraphicsPath();
            float size = rect.Height;
            path.StartFigure();
            path.AddArc(rect.X, rect.Y, size, size, 90, 180);
            path.AddArc(rect.Right - size, rect.Y, size, size, 270, 180);
            path.CloseFigure();
            return path;
        }

        // Draws a cached, DPI-scaled power plan icon cleanly without any surrounding box or border
        public static void DrawPlanIcon(Graphics g, Rectangle rectIcon, string iconType, Color accentColor, float dpiScale)
        {
            Bitmap cachedIcon = IconCache.GetZoomedBitmap(IconCache.GetIconPath(iconType), rectIcon.Width);

            if (cachedIcon != null)
            {
                g.DrawImage(cachedIcon, rectIcon);
            }
            else
            {
                // Subtle circular tint + clean vector gauge emblem for custom & OEM power schemes
                using (SolidBrush tintBrush = new SolidBrush(Color.FromArgb(26, accentColor.R, accentColor.G, accentColor.B)))
                {
                    g.FillEllipse(tintBrush, rectIcon);
                }
                DrawCustomSchemeEmblem(g, rectIcon, accentColor, dpiScale);
            }
        }

        private static void DrawCustomSchemeEmblem(Graphics g, Rectangle rectIcon, Color accentColor, float dpiScale)
        {
            float cx = rectIcon.Left + rectIcon.Width / 2f;
            float cy = rectIcon.Top + rectIcon.Height / 2f;
            float r = rectIcon.Width * 0.27f;
            float stroke = Math.Max(1.8f, 2f * dpiScale);

            // Clean vector speedometer arc + needle
            RectangleF arcRect = new RectangleF(cx - r, cy - r, r * 2f, r * 2f);
            using (Pen arcPen = new Pen(accentColor, stroke))
            {
                arcPen.StartCap = LineCap.Round;
                arcPen.EndCap = LineCap.Round;
                g.DrawArc(arcPen, arcRect, 145f, 250f);
                g.DrawLine(arcPen, cx, cy + r * 0.1f, cx + r * 0.62f, cy - r * 0.45f);
            }
            float dot = Math.Max(4f, 4.5f * dpiScale);
            using (SolidBrush dotBrush = new SolidBrush(accentColor))
            {
                g.FillEllipse(dotBrush, cx - dot / 2f, cy + r * 0.1f - dot / 2f, dot, dot);
            }
        }

        public static void ApplyWindowRoundedCorners(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int cornerPreference = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPreference, sizeof(int));
            }
            catch { }
        }

        // Sets Win10/11 dark/light title bar AND seamlessly matches the Win11 caption color to WindowBackground
        public static void SetTitleBarTheme(IntPtr hwnd, bool lightMode)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int useDark = lightMode ? 0 : 1;
                int result = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));
                if (result != 0)
                {
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
                }

                // Windows 11 22H2+: match native caption bar color seamlessly to the window background
                ThemePalette palette = lightMode ? ThemePalette.Light : ThemePalette.Dark;
                int captionColorRef = ColorTranslator.ToWin32(palette.WindowBackground);
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColorRef, sizeof(int));

                int textColorRef = ColorTranslator.ToWin32(palette.TextPrimary);
                DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref textColorRef, sizeof(int));
            }
            catch { }
        }

        // Applies Windows 10/11 DarkMode_CFD or Explorer theme to native controls (such as ComboBox popups & scrollbars)
        public static void ApplyControlTheme(IntPtr hwnd, bool lightMode)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                SetWindowTheme(hwnd, lightMode ? "Explorer" : "DarkMode_CFD", null);
            }
            catch { }
        }

        // Styles a Win32 tooltip popup window with Win11 small rounded corners & dark/light border chrome
        public static void ApplyTooltipChrome(IntPtr hwnd, bool lightMode, Color borderColor)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int useDark = lightMode ? 0 : 1;
                int result = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));
                if (result != 0)
                {
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
                }

                int cornerPref = DWMWCP_ROUNDSMALL;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

                int borderColorRef = ColorTranslator.ToWin32(borderColor);
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderColorRef, sizeof(int));
            }
            catch { }
        }
    }
}
