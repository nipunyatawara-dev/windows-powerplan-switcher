using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.Controls
{
    // Minimalist DPI-aware icon-only Keep Awake (Caffeine) toggle button (left-click toggles, right-click opens timer presets)
    public class KeepAwakePill : Control
    {
        private bool isActive = false;
        private string statusLabel = string.Empty;
        private bool isHovered = false;
        private bool isPressed = false;
        private float dpiScale = 1f;
        private ToolTip sharedTooltip;

        public ToolTip SharedTooltip
        {
            get { return sharedTooltip; }
            set { sharedTooltip = value; }
        }

        public void UpdateDpiScale(float scale)
        {
            dpiScale = scale;
        }

        public event EventHandler ToggleRequested;
        public event EventHandler MenuRequested;

        public bool IsActive
        {
            get { return isActive; }
            set
            {
                if (isActive != value)
                {
                    isActive = value;
                    UpdateAccessibility();
                    Invalidate();
                }
            }
        }

        public string LabelText
        {
            get { return statusLabel; }
            set
            {
                string next = value ?? string.Empty;
                if (statusLabel != next)
                {
                    statusLabel = next;
                    UpdateAccessibility();
                }
            }
        }

        public void SetTooltipText(string text)
        {
            if (sharedTooltip != null)
            {
                sharedTooltip.SetToolTip(this, text);
            }
        }

        public KeepAwakePill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            this.TabStop = true;
            this.Cursor = Cursors.Hand;
            this.Size = new Size(34, 34);
            this.AccessibleRole = AccessibleRole.PushButton;
            this.dpiScale = DpiHelper.GetSystemDpi() / 96f;
            UpdateAccessibility();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dpiScale = DpiHelper.GetScaleFactor(this);
        }

        private void UpdateAccessibility()
        {
            this.AccessibleName = isActive ? ("Keep Awake On (" + statusLabel + ")") : "Keep Awake Off";
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            isHovered = false;
            isPressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (!this.Focused) this.Focus();
                isPressed = true;
                Invalidate();
            }
            else if (e.Button == MouseButtons.Right)
            {
                RaiseMenuRequested();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (isPressed && e.Button == MouseButtons.Left)
            {
                isPressed = false;
                Invalidate();
                if (ClientRectangle.Contains(e.Location))
                {
                    RaiseToggleRequested();
                }
                return;
            }
            isPressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                RaiseToggleRequested();
                return;
            }
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Apps)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                RaiseMenuRequested();
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        private void RaiseToggleRequested()
        {
            var h = ToggleRequested;
            if (h != null) h(this, EventArgs.Empty);
        }

        private void RaiseMenuRequested()
        {
            var h = MenuRequested;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float scale = dpiScale;
            ThemePalette palette = ThemePalette.Current;

            g.Clear(palette.SurfaceBackground);

            Color fill;
            Color border;
            Color iconColor;

            if (isActive)
            {
                Color amber = ThemePalette.KeepAwakeAmber;
                float tint = isPressed ? 0.30f : (isHovered ? 0.24f : 0.17f);
                fill = ThemePalette.Blend(palette.SurfaceBackground, amber, tint);
                border = ThemePalette.Blend(palette.SurfaceBorder, amber, 0.72f);
                iconColor = ThemeState.IsLightTheme ? Color.FromArgb(196, 102, 0) : Color.FromArgb(255, 186, 66);
            }
            else
            {
                fill = isPressed ? palette.EditBackgroundPressed : (isHovered ? palette.EditBackgroundHover : palette.EditBackground);
                border = isPressed ? palette.EditBorderPressed : (isHovered ? palette.EditBorderHover : palette.EditBorder);
                iconColor = isHovered ? palette.TextPrimary : palette.EditIcon;
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(1f, Width - 2f), Math.Max(1f, Height - 2f));
            float radius = 8f * scale;
            using (GraphicsPath path = GraphicsHelpers.GetRoundedRectPath(rect, radius))
            {
                using (SolidBrush sb = new SolidBrush(fill))
                {
                    g.FillPath(sb, path);
                }
                using (Pen pen = new Pen(border, Math.Max(1f, scale)))
                {
                    g.DrawPath(pen, path);
                }
            }

            if (this.Focused && this.ShowFocusCues)
            {
                using (GraphicsPath fp = GraphicsHelpers.GetRoundedRectPath(rect, radius))
                using (Pen focusPen = new Pen(palette.FocusRing, Math.Max(1.4f, 1.4f * scale)))
                {
                    g.DrawPath(focusPen, fp);
                }
            }

            // Centered crisp vector coffee-cup icon (with steam wisps when Keep Awake is active)
            float cupW = DpiHelper.ScaleF(11.5f, scale);
            float cupH = DpiHelper.ScaleF(10f, scale);
            float handleW = DpiHelper.ScaleF(4f, scale);
            float totalW = cupW + handleW * 0.7f;
            float cupLeft = (Width - totalW) / 2f;
            float cupTop = (Height - cupH) / 2f + DpiHelper.ScaleF(2.2f, scale);
            float stroke = Math.Max(1.4f, 1.55f * scale);

            using (Pen p = new Pen(iconColor, stroke))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                // Mug body (rounded bottom, crisp open top)
                RectangleF cupBody = new RectangleF(cupLeft, cupTop, cupW, cupH);
                using (GraphicsPath cupPath = GraphicsHelpers.GetRoundedRectPath(cupBody, DpiHelper.ScaleF(2.5f, scale)))
                {
                    if (isActive)
                    {
                        using (SolidBrush fillCup = new SolidBrush(Color.FromArgb(60, iconColor)))
                        {
                            g.FillPath(fillCup, cupPath);
                        }
                    }
                    g.DrawPath(p, cupPath);
                }

                // Mug handle
                g.DrawArc(
                    p,
                    cupLeft + cupW - DpiHelper.ScaleF(1.2f, scale),
                    cupTop + DpiHelper.ScaleF(1.8f, scale),
                    handleW,
                    DpiHelper.ScaleF(5.8f, scale),
                    -90f,
                    180f);

                // Subtle saucer base line
                float saucerY = cupTop + cupH + DpiHelper.ScaleF(2.2f, scale);
                g.DrawLine(p, cupLeft + DpiHelper.ScaleF(1f, scale), saucerY, cupLeft + cupW - DpiHelper.ScaleF(1f, scale), saucerY);

                // Steam wisps above mug when active
                if (isActive)
                {
                    float sBottom = cupTop - DpiHelper.ScaleF(2.0f, scale);
                    float sTop = cupTop - DpiHelper.ScaleF(5.5f, scale);
                    g.DrawLine(p, cupLeft + cupW * 0.28f, sBottom, cupLeft + cupW * 0.28f, sTop);
                    g.DrawLine(p, cupLeft + cupW * 0.52f, sBottom - DpiHelper.ScaleF(0.8f, scale), cupLeft + cupW * 0.52f, sTop - DpiHelper.ScaleF(0.8f, scale));
                    g.DrawLine(p, cupLeft + cupW * 0.76f, sBottom, cupLeft + cupW * 0.76f, sTop);
                }
            }
        }
    }
}
