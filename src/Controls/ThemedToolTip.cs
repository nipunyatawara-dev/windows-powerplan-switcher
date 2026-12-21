using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.Controls
{
    // Theme-adaptive owner-drawn ToolTip: dark surface in Dark Mode, crisp white surface in Light Mode
    public class ThemedToolTip : ToolTip
    {
        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromDC(IntPtr hDC);

        private IntPtr themedHwnd = IntPtr.Zero;
        private bool lastAppliedLightMode = false;

        public ThemedToolTip()
        {
            this.OwnerDraw = true;
            this.Popup += OnPopup;
            this.Draw += OnDraw;
            ApplyThemeColors();
        }

        public void ApplyThemeColors()
        {
            ThemePalette palette = ThemePalette.Current;
            this.BackColor = palette.TooltipBackground;
            this.ForeColor = palette.TooltipText;

            if (themedHwnd != IntPtr.Zero && lastAppliedLightMode != ThemeState.IsLightTheme)
            {
                lastAppliedLightMode = ThemeState.IsLightTheme;
                GraphicsHelpers.ApplyTooltipChrome(themedHwnd, lastAppliedLightMode, palette.TooltipBorder);
            }
        }

        private void OnPopup(object sender, PopupEventArgs e)
        {
            string text = (e.AssociatedControl != null) ? this.GetToolTip(e.AssociatedControl) : null;
            if (string.IsNullOrEmpty(text))
            {
                e.Cancel = true;
                return;
            }

            float scale = (e.AssociatedControl != null)
                ? DpiHelper.GetScaleFactor(e.AssociatedControl)
                : (DpiHelper.GetSystemDpi() / 96f);

            int maxWidth = DpiHelper.Scale(300, scale);
            int padX = DpiHelper.Scale(10, scale);
            int padY = DpiHelper.Scale(6, scale);

            Size textSize = TextRenderer.MeasureText(
                text,
                AppFonts.Regular85,
                new Size(maxWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);

            e.ToolTipSize = new Size(
                Math.Max(DpiHelper.Scale(32, scale), textSize.Width + padX * 2 + 2),
                Math.Max(DpiHelper.Scale(22, scale), textSize.Height + padY * 2 + 2));
        }

        private void OnDraw(object sender, DrawToolTipEventArgs e)
        {
            bool lightMode = ThemeState.IsLightTheme;
            ThemePalette palette = ThemePalette.Current;

            // Apply Windows 11 DWM rounded corners & dark/light border chrome to the native tooltip window
            IntPtr hdc = IntPtr.Zero;
            try
            {
                hdc = e.Graphics.GetHdc();
                IntPtr hwnd = WindowFromDC(hdc);
                if (hwnd != IntPtr.Zero && (hwnd != themedHwnd || lastAppliedLightMode != lightMode))
                {
                    themedHwnd = hwnd;
                    lastAppliedLightMode = lightMode;
                    GraphicsHelpers.ApplyTooltipChrome(hwnd, lightMode, palette.TooltipBorder);
                }
            }
            catch { }
            finally
            {
                if (hdc != IntPtr.Zero)
                {
                    e.Graphics.ReleaseHdc(hdc);
                }
            }

            float scale = (e.AssociatedControl != null)
                ? DpiHelper.GetScaleFactor(e.AssociatedControl)
                : (DpiHelper.GetSystemDpi() / 96f);

            using (SolidBrush bgBrush = new SolidBrush(palette.TooltipBackground))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            using (Pen borderPen = new Pen(palette.TooltipBorder, 1f))
            {
                e.Graphics.DrawRectangle(borderPen, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
            }

            int padX = DpiHelper.Scale(10, scale);
            int padY = DpiHelper.Scale(6, scale);
            Rectangle textRect = new Rectangle(
                e.Bounds.X + padX + 1,
                e.Bounds.Y + padY + 1,
                Math.Max(10, e.Bounds.Width - (padX + 1) * 2),
                Math.Max(10, e.Bounds.Height - (padY + 1) * 2));

            TextRenderer.DrawText(
                e.Graphics,
                e.ToolTipText,
                AppFonts.Regular85,
                textRect,
                palette.TooltipText,
                palette.TooltipBackground,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
        }
    }
}
