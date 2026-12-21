using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.Controls
{
    // Double-buffered DPI-aware rounded-corner panel with seamless corner anti-aliasing and transparent child support
    public class RoundedPanel : Panel
    {
        public float CornerRadius { get; set; }
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }
        private float dpiScale = 1f;

        public void UpdateDpiScale(float scale)
        {
            dpiScale = scale;
        }

        public RoundedPanel()
        {
            CornerRadius = 8f;
            FillColor = Color.Empty;
            BorderColor = Color.Empty;
            dpiScale = DpiHelper.GetSystemDpi() / 96f;

            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dpiScale = DpiHelper.GetScaleFactor(this);
        }

        private RectangleF GetBorderRect()
        {
            return new RectangleF(0.5f, 0.5f, Math.Max(1f, Width - 2f), Math.Max(1f, Height - 2f));
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette palette = ThemePalette.Current;
            float scale = dpiScale;

            Color parentBg = (this.Parent != null && this.Parent.BackColor.A == 255)
                ? this.Parent.BackColor
                : palette.WindowBackground;
            g.Clear(parentBg);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = (FillColor != Color.Empty) ? FillColor : palette.SurfaceBackground;

            using (GraphicsPath path = GraphicsHelpers.GetRoundedRectPath(GetBorderRect(), CornerRadius * scale))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            ThemePalette palette = ThemePalette.Current;
            float scale = dpiScale;
            Color border = (BorderColor != Color.Empty) ? BorderColor : palette.SurfaceBorder;

            using (GraphicsPath path = GraphicsHelpers.GetRoundedRectPath(GetBorderRect(), CornerRadius * scale))
            using (Pen pen = new Pen(border, Math.Max(1f, scale)))
            {
                g.DrawPath(pen, path);
            }

            base.OnPaint(e);
        }
    }
}
