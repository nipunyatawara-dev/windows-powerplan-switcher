using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.Controls
{
    // Custom DPI-aware, keyboard-accessible Apple macOS styled Button control
    public class AppleButton : Control, IButtonControl
    {
        public bool IsPrimary { get; set; }
        private bool isHovered = false;
        private bool isPressed = false;
        private bool isDefault = false;
        private float dpiScale = 1f;
        private DialogResult _dialogResult = DialogResult.None;

        public DialogResult DialogResult
        {
            get { return _dialogResult; }
            set { _dialogResult = value; }
        }

        public void NotifyDefault(bool value)
        {
            if (isDefault != value)
            {
                isDefault = value;
                Invalidate();
            }
        }

        public void PerformClick()
        {
            if (CanSelect)
            {
                OnClick(EventArgs.Empty);
            }
        }

        public AppleButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            this.TabStop = true;
            this.Cursor = Cursors.Hand;
            this.Height = 34;
            this.Font = AppFonts.Regular9;
            this.AccessibleRole = AccessibleRole.PushButton;
            this.dpiScale = DpiHelper.GetSystemDpi() / 96f;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dpiScale = DpiHelper.GetScaleFactor(this);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            this.AccessibleName = this.Text;
            Invalidate();
            base.OnTextChanged(e);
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
                if (!this.Focused)
                {
                    this.Focus();
                }
                isPressed = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            isPressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                PerformClick();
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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float scale = dpiScale;
            ThemePalette palette = ThemePalette.Current;
            Color bgColor;
            Color borderColor;
            Color textColor;

            if (IsPrimary)
            {
                if (isPressed)
                {
                    bgColor = ThemePalette.AccentBluePressed;
                    borderColor = ThemePalette.AccentBlueBorderPressed;
                }
                else if (isHovered)
                {
                    bgColor = ThemePalette.AccentBlueHover;
                    borderColor = ThemePalette.AccentBlue;
                }
                else
                {
                    bgColor = ThemePalette.AccentBlue;
                    borderColor = ThemePalette.AccentBlue;
                }
                textColor = Color.White;
            }
            else
            {
                if (isPressed)
                {
                    bgColor = palette.SecondaryButtonBgPressed;
                    borderColor = palette.SecondaryButtonBorderPressed;
                }
                else if (isHovered)
                {
                    bgColor = palette.SecondaryButtonBgHover;
                    borderColor = palette.SecondaryButtonBorderHover;
                }
                else
                {
                    bgColor = palette.SecondaryButtonBg;
                    borderColor = palette.SecondaryButtonBorder;
                }
                textColor = palette.SecondaryButtonText;
            }

            float inset = (this.Focused && this.ShowFocusCues) ? Math.Max(1.5f, 1.5f * scale) : 0.5f;
            RectangleF rect = new RectangleF(inset, inset, Math.Max(1f, Width - inset * 2f - 0.5f), Math.Max(1f, Height - inset * 2f - 0.5f));

            using (GraphicsPath path = GraphicsHelpers.GetRoundedRectPath(rect, 6f * scale))
            {
                using (SolidBrush brush = new SolidBrush(bgColor))
                {
                    g.FillPath(brush, path);
                }
                using (Pen pen = new Pen(borderColor, Math.Max(1f, scale)))
                {
                    g.DrawPath(pen, path);
                }
            }

            if (this.Focused && this.ShowFocusCues)
            {
                RectangleF focusRect = new RectangleF(0.5f, 0.5f, Math.Max(1f, Width - 2f), Math.Max(1f, Height - 2f));
                Color ringColor = IsPrimary ? Color.FromArgb(160, Color.White) : palette.FocusRing;
                using (GraphicsPath focusPath = GraphicsHelpers.GetRoundedRectPath(focusRect, 7f * scale))
                using (Pen focusPen = new Pen(ringColor, Math.Max(1.5f, 1.5f * scale)))
                {
                    g.DrawPath(focusPen, focusPath);
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                this.Font,
                new Rectangle(0, 0, Width, Height),
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
