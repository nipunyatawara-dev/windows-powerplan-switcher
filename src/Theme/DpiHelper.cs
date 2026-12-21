using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PowerPlanSwitcher.Theme
{
    // Cached per-monitor DPI scaling helpers (eliminates repeated Win32 P/Invokes during mouse move & paint)
    public static class DpiHelper
    {
        private const int LOGPIXELSX = 88;
        private static int cachedSystemDpi = 0;

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

        public static int GetSystemDpi()
        {
            if (cachedSystemDpi >= 96) return cachedSystemDpi;

            IntPtr hdc = GetDC(IntPtr.Zero);
            if (hdc != IntPtr.Zero)
            {
                try
                {
                    int dpi = GetDeviceCaps(hdc, LOGPIXELSX);
                    if (dpi >= 96)
                    {
                        cachedSystemDpi = dpi;
                        return dpi;
                    }
                }
                finally
                {
                    ReleaseDC(IntPtr.Zero, hdc);
                }
            }
            cachedSystemDpi = 96;
            return 96;
        }

        public static int GetWindowDpi(IntPtr hwnd)
        {
            if (hwnd != IntPtr.Zero)
            {
                try
                {
                    uint dpi = GetDpiForWindow(hwnd);
                    if (dpi >= 96) return (int)dpi;
                }
                catch { }
            }
            return GetSystemDpi();
        }

        public static float GetScaleFactor(Control control)
        {
            if (control != null && control.IsHandleCreated)
            {
                return GetWindowDpi(control.Handle) / 96f;
            }
            return GetSystemDpi() / 96f;
        }

        public static int Scale(int logicalPx, float scale)
        {
            return (int)Math.Round(logicalPx * scale);
        }

        public static float ScaleF(float logicalPx, float scale)
        {
            return logicalPx * scale;
        }
    }
}
