using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PowerPlanSwitcher.Core;

namespace PowerPlanSwitcher.Theme
{
    // Lean, stream-safe pre-scaled icon cache with zero retained full-size source bitmaps and zero GDI leaks
    public static class IconCache
    {
        private const string ResourcePrefix = "PowerPlanSwitcher.";

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        private static readonly object syncLock = new object();
        private static readonly Dictionary<string, Bitmap> zoomedBitmaps = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Bitmap> menuBitmaps = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Icon> planIcons = new Dictionary<string, Icon>(StringComparer.OrdinalIgnoreCase);
        private static Icon defaultAppIcon = null;

        public static string GetIconPath(string iconType)
        {
            if (iconType == "Leaf") return "icons/power-saver.png";
            if (iconType == "Balance") return "icons/balanced.png";
            if (iconType == "Bolt") return "icons/high-performance.png";
            if (iconType == "Crown") return "icons/ultimate-performance.png";
            return null;
        }

        public static string GetIconPathForGuid(Guid guid, Guid resolvedUltimate)
        {
            if (guid == PowerManager.PowerSaverGuid) return "icons/power-saver.png";
            if (guid == PowerManager.BalancedGuid) return "icons/balanced.png";
            if (guid == PowerManager.HighPerformanceGuid) return "icons/high-performance.png";
            if (resolvedUltimate != Guid.Empty && guid == resolvedUltimate) return "icons/ultimate-performance.png";
            return null;
        }

        // Decodes a local file or embedded manifest PNG into a temporary zoomed Bitmap (no retained full-res source cache)
        private static Bitmap LoadAndRenderZoomed(string filepath, int size)
        {
            if (string.IsNullOrEmpty(filepath) || size <= 0) return null;

            try
            {
                if (File.Exists(filepath))
                {
                    using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    using (Image raw = Image.FromStream(fs))
                    {
                        return RenderZoomedBitmap(raw, size);
                    }
                }

                string resourceName = ResourcePrefix + filepath.Replace('/', '.').Replace('\\', '.');
                Assembly assembly = Assembly.GetExecutingAssembly();
                using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream != null)
                    {
                        using (Image raw = Image.FromStream(stream))
                        {
                            return RenderZoomedBitmap(raw, size);
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        private static Bitmap RenderZoomedBitmap(Image image, int size)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);

                // Zoom in by 1.55x and center to crop transparent margins around the icon
                float zoom = 1.55f;
                int zoomedSize = (int)(size * zoom);
                int offset = (zoomedSize - size) / 2;
                g.DrawImage(image, new Rectangle(-offset, -offset, zoomedSize, zoomedSize));
            }
            return bmp;
        }

        // Returns a cached, pre-scaled zoomed Bitmap for cards, dialogs, and tray menus
        public static Bitmap GetZoomedBitmap(string filepath, int size)
        {
            if (string.IsNullOrEmpty(filepath) || size <= 0) return null;

            string key = filepath + "|" + size.ToString();
            lock (syncLock)
            {
                Bitmap cached;
                if (zoomedBitmaps.TryGetValue(key, out cached))
                {
                    return cached;
                }

                Bitmap scaled = LoadAndRenderZoomed(filepath, size);
                zoomedBitmaps[key] = scaled;
                return scaled;
            }
        }

        // Returns a cached DPI-scaled tray menu Bitmap (reuses zoomed Bitmap directly when inactive!)
        public static Bitmap GetMenuIcon(Guid guid, bool isActive, Guid resolvedUltimate, Color fallbackAccent)
        {
            int size = Math.Max(16, SystemInformation.SmallIconSize.Width);
            string pngPath = GetIconPathForGuid(guid, resolvedUltimate);

            // Fast path: inactive PNG menu items reuse the cached zoomed bitmap directly (zero duplicate copy)
            if (!isActive && pngPath != null)
            {
                Bitmap zoomedDirect = GetZoomedBitmap(pngPath, size);
                if (zoomedDirect != null)
                {
                    return zoomedDirect;
                }
            }

            string key = (pngPath ?? ("color:" + fallbackAccent.ToArgb().ToString())) + "|" + size.ToString() + "|" + (isActive ? "1" : "0");
            lock (syncLock)
            {
                Bitmap cached;
                if (menuBitmaps.TryGetValue(key, out cached))
                {
                    return cached;
                }

                Bitmap menuBmp;
                Bitmap zoomed = GetZoomedBitmap(pngPath, size);
                if (zoomed != null)
                {
                    menuBmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(menuBmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.Clear(Color.Transparent);
                        g.DrawImage(zoomed, 0, 0, size, size);

                        float scale = size / 16f;
                        int checkSize = (int)Math.Round(9f * scale);
                        Rectangle rectCheck = new Rectangle(size - checkSize, size - checkSize, checkSize, checkSize);
                        using (SolidBrush checkBg = new SolidBrush(ThemePalette.AccentBlue))
                        {
                            g.FillEllipse(checkBg, rectCheck);
                        }
                        using (Pen checkPen = new Pen(Color.White, Math.Max(1.2f, 1.2f * scale)))
                        {
                            checkPen.StartCap = LineCap.Round;
                            checkPen.EndCap = LineCap.Round;
                            g.DrawLine(checkPen, rectCheck.Left + 2f * scale, rectCheck.Top + 4.5f * scale, rectCheck.Left + 4f * scale, rectCheck.Top + 6.5f * scale);
                            g.DrawLine(checkPen, rectCheck.Left + 4f * scale, rectCheck.Top + 6.5f * scale, rectCheck.Left + 7.5f * scale, rectCheck.Top + 2.5f * scale);
                        }
                    }
                }
                else
                {
                    menuBmp = CreateMenuCircle(fallbackAccent, isActive, size);
                }

                menuBitmaps[key] = menuBmp;
                return menuBmp;
            }
        }

        private static Bitmap CreateMenuCircle(Color color, bool isActive, int size)
        {
            float scale = size / 16f;
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                if (isActive)
                {
                    using (SolidBrush b = new SolidBrush(color))
                    {
                        g.FillEllipse(b, 1f * scale, 1f * scale, 14f * scale, 14f * scale);
                    }
                    using (Pen p = new Pen(Color.White, 1.8f * scale))
                    {
                        p.StartCap = LineCap.Round;
                        p.EndCap = LineCap.Round;
                        g.DrawLine(p, 5f * scale, 8f * scale, 7f * scale, 10f * scale);
                        g.DrawLine(p, 7f * scale, 10f * scale, 11f * scale, 5f * scale);
                    }
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(color))
                    {
                        g.FillEllipse(b, 3f * scale, 3f * scale, 10f * scale, 10f * scale);
                    }
                }
            }
            return bmp;
        }

        // Returns a cached self-owning managed Icon using a transient Bitmap (never retains unused large Bitmaps in RAM)
        public static Icon GetPlanIcon(string filepath, int size)
        {
            if (string.IsNullOrEmpty(filepath) || size <= 0) return null;

            string key = filepath + "|" + size.ToString();
            lock (syncLock)
            {
                Icon cached;
                if (planIcons.TryGetValue(key, out cached))
                {
                    return cached;
                }

                Icon ownedIcon = null;
                using (Bitmap tempBmp = LoadAndRenderZoomed(filepath, size))
                {
                    if (tempBmp == null)
                    {
                        planIcons[key] = null;
                        return null;
                    }

                    IntPtr hIcon = tempBmp.GetHicon();
                    try
                    {
                        using (Icon temp = Icon.FromHandle(hIcon))
                        {
                            ownedIcon = (Icon)temp.Clone();
                        }
                    }
                    finally
                    {
                        if (hIcon != IntPtr.Zero)
                        {
                            DestroyIcon(hIcon);
                        }
                    }
                }

                planIcons[key] = ownedIcon;
                return ownedIcon;
            }
        }

        // Loads the default application icon from local app.ico or the executable's embedded Win32 icon resource
        public static Icon GetDefaultAppIcon()
        {
            lock (syncLock)
            {
                if (defaultAppIcon != null)
                {
                    return defaultAppIcon;
                }

                try
                {
                    if (File.Exists("app.ico"))
                    {
                        defaultAppIcon = new Icon("app.ico");
                        return defaultAppIcon;
                    }
                }
                catch { }

                try
                {
                    Icon associated = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    if (associated != null)
                    {
                        defaultAppIcon = associated;
                        return defaultAppIcon;
                    }
                }
                catch { }

                defaultAppIcon = (Icon)SystemIcons.Application.Clone();
                return defaultAppIcon;
            }
        }

        public static void DisposeAll()
        {
            lock (syncLock)
            {
                foreach (var kv in planIcons)
                {
                    if (kv.Value != null) kv.Value.Dispose();
                }
                planIcons.Clear();

                foreach (var kv in menuBitmaps)
                {
                    if (kv.Value != null) kv.Value.Dispose();
                }
                menuBitmaps.Clear();

                foreach (var kv in zoomedBitmaps)
                {
                    if (kv.Value != null) kv.Value.Dispose();
                }
                zoomedBitmaps.Clear();

                if (defaultAppIcon != null)
                {
                    defaultAppIcon.Dispose();
                    defaultAppIcon = null;
                }
            }
        }
    }
}
