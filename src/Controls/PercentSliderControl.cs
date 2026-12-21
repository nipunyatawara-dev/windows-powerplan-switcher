using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.Controls
{
    // Clean DPI-aware, keyboard-accessible percentage slider (0..100%) with live numeric badge for CPU processor state
    public class PercentSliderControl : Control
    {
        private int currentValue = 100;
        private int minValue = 0;
        private int maxValue = 100;
        private bool isDragging = false;
        private bool isHovered = false;
        private float dpiScale = 1f;

        public event EventHandler ValueChanged;

        public int Minimum
        {
            get { return minValue; }
            set { minValue = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return maxValue; }
            set { maxValue = value; Invalidate(); }
        }

        public int Value
        {
            get { return currentValue; }
            set
            {
                int clamped = Math.Max(minValue, Math.Min(maxValue, value));
                if (currentValue != clamped)
                {
                    currentValue = clamped;
                    UpdateAccessibility();
                    Invalidate();
                    var h = ValueChanged;
                    if (h != null) h(this, EventArgs.Empty);
                }
            }
        }

        public PercentSliderControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            this.TabStop = true;
            this.Cursor = Cursors.Hand;
            this.Height = 28;
            this.Font = AppFonts.Bold8;
            this.AccessibleRole = AccessibleRole.Slider;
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
            this.AccessibleDescription = currentValue.ToString() + "%";
        }

        private RectangleF GetTrackRect(float scale)
        {
            float padLeft = DpiHelper.ScaleF(8f, scale);
            float badgeW = DpiHelper.ScaleF(44f, scale);
            float trackH = DpiHelper.ScaleF(5f, scale);
            float trackW = Math.Max(20f, Width - padLeft - badgeW - DpiHelper.ScaleF(10f, scale));
            return new RectangleF(padLeft, (Height - trackH) / 2f, trackW, trackH);
        }

        private void UpdateValueFromX(int mouseX)
        {
            RectangleF track = GetTrackRect(dpiScale);
            float ratio = (mouseX - track.Left) / Math.Max(1f, track.Width);
            ratio = Math.Max(0f, Math.Min(1f, ratio));
            int nextVal = minValue + (int)Math.Round(ratio * (maxValue - minValue));
            Value = nextVal;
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
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (!this.Focused) this.Focus();
                isDragging = true;
                UpdateValueFromX(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (isDragging)
            {
                UpdateValueFromX(e.X);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            isDragging = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Home || keyData == Keys.End ||
                keyData == Keys.PageUp || keyData == Keys.PageDown)
            {
                return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) { Value = currentValue - 1; e.Handled = true; return; }
            if (e.KeyCode == Keys.Right) { Value = currentValue + 1; e.Handled = true; return; }
            if (e.KeyCode == Keys.PageDown) { Value = currentValue - 5; e.Handled = true; return; }
            if (e.KeyCode == Keys.PageUp) { Value = currentValue + 5; e.Handled = true; return; }
            if (e.KeyCode == Keys.Home) { Value = minValue; e.Handled = true; return; }
            if (e.KeyCode == Keys.End) { Value = maxValue; e.Handled = true; return; }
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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float scale = dpiScale;
            ThemePalette palette = ThemePalette.Current;

            g.Clear(palette.SurfaceBackground);

            RectangleF track = GetTrackRect(scale);
            float ratio = (maxValue > minValue) ? (float)(currentValue - minValue) / (maxValue - minValue) : 0f;

            // Inactive track
            using (GraphicsPath trackPath = GraphicsHelpers.GetPillPath(track))
            using (SolidBrush trackBrush = new SolidBrush(palette.ToggleOffTrack))
            {
                g.FillPath(trackBrush, trackPath);
            }

            // Active fill
            float fillW = Math.Max(track.Height, track.Width * ratio);
            if (ratio > 0f)
            {
                RectangleF fillRect = new RectangleF(track.X, track.Y, fillW, track.Height);
                using (GraphicsPath fillPath = GraphicsHelpers.GetPillPath(fillRect))
                using (SolidBrush fillBrush = new SolidBrush(ThemePalette.AccentBlue))
                {
                    g.FillPath(fillBrush, fillPath);
                }
            }

            // Thumb knob
            float thumbSize = DpiHelper.ScaleF(isDragging || isHovered ? 16f : 14f, scale);
            float thumbX = track.Left + track.Width * ratio - thumbSize / 2f;
            float thumbY = (Height - thumbSize) / 2f;
            RectangleF thumbRect = new RectangleF(thumbX, thumbY, thumbSize, thumbSize);

            using (SolidBrush thumbBrush = new SolidBrush(Color.White))
            {
                g.FillEllipse(thumbBrush, thumbRect);
            }
            Color thumbBorder = (this.Focused || isDragging) ? ThemePalette.AccentBlue : palette.ComboBorderHover;
            using (Pen thumbPen = new Pen(thumbBorder, Math.Max(1.3f, 1.4f * scale)))
            {
                g.DrawEllipse(thumbPen, thumbRect);
            }

            // Percentage readout on right
            int badgeLeft = (int)Math.Round(track.Right + DpiHelper.ScaleF(10f, scale));
            Rectangle badgeRect = new Rectangle(badgeLeft, 0, Math.Max(30, Width - badgeLeft), Height);
            TextRenderer.DrawText(
                g,
                string.Format("{0}%", currentValue),
                AppFonts.Bold8,
                badgeRect,
                palette.TextPrimary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }
}
