using System.Drawing;

namespace PowerPlanSwitcher.Theme
{
    // Lazily-allocated shared fonts (saves GDI Font handles in --minimized tray-only mode)
    public static class AppFonts
    {
        private static Font regular8;
        private static Font regular85;
        private static Font regular9;
        private static Font bold8;
        private static Font bold9;
        private static Font bold10;
        private static Font bold11;
        private static Font bold12;
        private static bool disposed = false;

        public static Font Regular8 { get { return regular8 ?? (regular8 = new Font("Segoe UI", 8F, FontStyle.Regular)); } }
        public static Font Regular85 { get { return regular85 ?? (regular85 = new Font("Segoe UI", 8.5F, FontStyle.Regular)); } }
        public static Font Regular9 { get { return regular9 ?? (regular9 = new Font("Segoe UI", 9F, FontStyle.Regular)); } }
        public static Font Bold8 { get { return bold8 ?? (bold8 = new Font("Segoe UI", 8F, FontStyle.Bold)); } }
        public static Font Bold9 { get { return bold9 ?? (bold9 = new Font("Segoe UI", 9F, FontStyle.Bold)); } }
        public static Font Bold10 { get { return bold10 ?? (bold10 = new Font("Segoe UI", 10F, FontStyle.Bold)); } }
        public static Font Bold11 { get { return bold11 ?? (bold11 = new Font("Segoe UI", 11F, FontStyle.Bold)); } }
        public static Font Bold12 { get { return bold12 ?? (bold12 = new Font("Segoe UI", 12F, FontStyle.Bold)); } }

        public static void DisposeAll()
        {
            if (disposed) return;
            disposed = true;

            DisposeFont(ref regular8);
            DisposeFont(ref regular85);
            DisposeFont(ref regular9);
            DisposeFont(ref bold8);
            DisposeFont(ref bold9);
            DisposeFont(ref bold10);
            DisposeFont(ref bold11);
            DisposeFont(ref bold12);
        }

        private static void DisposeFont(ref Font f)
        {
            if (f != null)
            {
                f.Dispose();
                f = null;
            }
        }
    }
}
