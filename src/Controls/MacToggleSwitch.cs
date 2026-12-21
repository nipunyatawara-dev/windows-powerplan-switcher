using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.Controls
{
    // DPI-aware, keyboard-accessible macOS-style Pill Toggle Switch with smooth 150ms eased animation (0 idle CPU)
    public class MacToggleSwitch : Control
    {
        private const double AnimationDurationMs = 150.0;

        private bool _checked = false;
        private float animProgress = 0f; // 0 = off, 1 = on
        private float animFrom = 0f;
        private float animTo = 0f;
        private DateTime animStartUtc;
        private Timer animTimer;
        private string displayText = string.Empty;
        private bool isHovered = false;
        private float dpiScale = 1f;

        public void UpdateDpiScale(float scale)
        {
            dpiScale = scale;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                UpdateAccessibility();

                if (this.IsHandleCreated && this.Visible)
                {
                    StartAnimation(_checked ? 1f : 0f);
                }
                else
                {
                    StopAnimation();
                    animProgress = _checked ? 1f : 0f;
                    Invalidate();
                }
            }
        }

        public string DisplayText
        {
            get { return displayText; }
            set
            {
                displayText = value ?? string.Empty;
                UpdateAccessibility();
                Invalidate();
            }
        }

        public event EventHandler CheckedChanged;

        public MacToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            this.TabStop = true;
            this.Cursor = Cursors.Hand;
            this.Height = 26;
            this.Font = AppFonts.Regular9;
            this.AccessibleRole = AccessibleRole.CheckButton;
            this.dpiScale = DpiHelper.GetSystemDpi() / 96f;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dpiScale = DpiHelper.GetScaleFactor(this);
        }

        private void UpdateAccessibility()
        {
            this.AccessibleName = displayText;
            this.AccessibleDescription = _checked ? "On" : "Off";
        }

        private void StartAnimation(float target)
        {
            animFrom = animProgress;
            animTo = target;
            animStartUtc = DateTime.UtcNow;

            if (animTimer == null)
            {
                animTimer = new Timer();
                animTimer.Interval = 15;
                animTimer.Tick += OnAnimationTick;
            }
            if (!animTimer.Enabled)
            {
                animTimer.Start();
            }
        }

        private void StopAnimation()
        {
            if (animTimer != null && animTimer.Enabled)
            {
                animTimer.Stop();
            }
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - animStartUtc).TotalMilliseconds;
            double t = Math.Min(1.0, Math.Max(0.0, elapsed / AnimationDurationMs));

            // Cubic ease-out
            double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
            animProgress = animFrom + (float)((animTo - animFrom) * eased);
            Invalidate();

            if (t >= 1.0)
            {
                animProgress = animTo;
                StopAnimation();
            }
        }

        private void ToggleByUser()
        {
            Checked = !Checked;
            var handler = CheckedChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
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

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (!this.Focused)
                {
                    this.Focus();
                }
                ToggleByUser();
            }
            base.OnMouseClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ToggleByUser();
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

        protected override void Dispose(bool disposing)
        {
            if (disposing && animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
                animTimer = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float scale = dpiScale;
            ThemePalette palette = ThemePalette.Current;

            float pillWidth = DpiHelper.ScaleF(38f, scale);
            float pillHeight = DpiHelper.ScaleF(20f, scale);
            float pillX = DpiHelper.ScaleF(2f, scale);
            float pillY = (Height - pillHeight) / 2f;
            RectangleF pillRect = new RectangleF(pillX, pillY, pillWidth, pillHeight);

            Color pillColor = ThemePalette.Blend(palette.ToggleOffTrack, ThemePalette.AccentBlue, animProgress);

            using (GraphicsPath path = GraphicsHelpers.GetPillPath(pillRect))
            using (SolidBrush b = new SolidBrush(pillColor))
            {
                g.FillPath(b, path);
            }

            // Keyboard focus ring around the pill
            if (this.Focused && this.ShowFocusCues)
            {
                RectangleF focusRect = new RectangleF(pillRect.X - 1.5f, pillRect.Y - 1.5f, pillRect.Width + 3f, pillRect.Height + 3f);
                using (GraphicsPath focusPath = GraphicsHelpers.GetPillPath(focusRect))
                using (Pen focusPen = new Pen(palette.FocusRing, Math.Max(1.4f, 1.4f * scale)))
                {
                    g.DrawPath(focusPen, focusPath);
                }
            }

            // Sliding white thumb
            float pad = DpiHelper.ScaleF(2f, scale);
            float thumbSize = pillHeight - pad * 2f;
            float minX = pillRect.Left + pad;
            float maxX = pillRect.Right - thumbSize - pad;
            float thumbX = minX + (maxX - minX) * animProgress;
            float thumbY = pillRect.Top + pad;

            RectangleF thumbRect = new RectangleF(thumbX, thumbY, thumbSize, thumbSize);
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillEllipse(b, thumbRect);
            }

            // ClearType label text aligned vertically with the pill
            int textX = (int)Math.Round(pillRect.Right + DpiHelper.ScaleF(10f, scale));
            Rectangle textRect = new Rectangle(textX, 0, Math.Max(20, Width - textX), Height);
            Color textColor = isHovered ? palette.ToggleTextHover : palette.ToggleText;
            TextRenderer.DrawText(
                g,
                displayText,
                this.Font,
                textRect,
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }
}
