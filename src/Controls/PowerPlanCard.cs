using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.Controls
{
    // Custom DPI-aware, keyboard-accessible power plan card with squircle icon, fixed edit button, timeout metadata, and accent active state
    public class PowerPlanCard : Control
    {
        private bool isActive = false;
        private string planName = string.Empty;
        private string description = string.Empty;
        private string timeoutSummary = string.Empty;

        public Guid PlanGuid { get; set; }
        public Color AccentColor { get; set; }
        public string IconType { get; set; } // "Leaf", "Balance", "Bolt", "Crown"

        public string PlanName
        {
            get { return planName; }
            set
            {
                planName = value ?? string.Empty;
                UpdateAccessibility();
                Invalidate();
            }
        }

        public string Description
        {
            get { return description; }
            set
            {
                description = value ?? string.Empty;
                UpdateAccessibility();
                Invalidate();
            }
        }

        public string TimeoutSummary
        {
            get { return timeoutSummary; }
            set
            {
                string next = value ?? string.Empty;
                if (timeoutSummary != next)
                {
                    timeoutSummary = next;
                    UpdateAccessibility();
                    Invalidate();
                }
            }
        }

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

        public event EventHandler EditClicked;

        private bool isHovered = false;
        private bool isPressed = false;
        private bool isEditHovered = false;
        private bool isEditPressed = false;
        private float dpiScale = 1f;
        private ToolTip sharedTooltip;
        private string activeTooltipText = null;

        public ToolTip SharedTooltip
        {
            get { return sharedTooltip; }
            set { sharedTooltip = value; }
        }

        public void UpdateDpiScale(float scale)
        {
            dpiScale = scale;
        }

        public PowerPlanCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            this.TabStop = true;
            this.Cursor = Cursors.Hand;
            this.Height = 88;
            this.Font = AppFonts.Regular85;
            this.AccessibleRole = AccessibleRole.RadioButton;
            this.dpiScale = DpiHelper.GetSystemDpi() / 96f;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dpiScale = DpiHelper.GetScaleFactor(this);
        }

        private void UpdateAccessibility()
        {
            this.AccessibleName = isActive ? (planName + " (Active)") : planName;
            this.AccessibleDescription = string.IsNullOrEmpty(timeoutSummary)
                ? description
                : (description + " " + timeoutSummary);
        }

        private Rectangle GetCheckmarkRect(float scale)
        {
            int checkSize = DpiHelper.Scale(20, scale);
            int rightMargin = DpiHelper.Scale(14, scale);
            return new Rectangle(Width - checkSize - rightMargin, (Height - checkSize) / 2, checkSize, checkSize);
        }

        // Fixed horizontal slot to the left of the checkmark so the Edit button never jumps when toggling active state
        public Rectangle GetEditButtonRect()
        {
            return GetEditButtonRect(dpiScale);
        }

        private Rectangle GetEditButtonRect(float scale)
        {
            Rectangle checkRect = GetCheckmarkRect(scale);
            int btnSize = DpiHelper.Scale(28, scale);
            int gap = DpiHelper.Scale(10, scale);
            int x = checkRect.Left - gap - btnSize;
            int y = (Height - btnSize) / 2;
            return new Rectangle(x, y, btnSize, btnSize);
        }

        private void UpdateHoverTooltip(bool overEdit)
        {
            if (sharedTooltip == null) return;
            string desired = overEdit ? "Edit plan settings (E / F2)" : null;

            if (activeTooltipText != desired)
            {
                activeTooltipText = desired;
                if (desired == null)
                {
                    sharedTooltip.SetToolTip(this, string.Empty);
                    sharedTooltip.Hide(this);
                }
                else
                {
                    sharedTooltip.SetToolTip(this, desired);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool overEdit = GetEditButtonRect().Contains(e.Location);
            UpdateHoverTooltip(overEdit);
            if (overEdit != isEditHovered)
            {
                isEditHovered = overEdit;
                Invalidate();
            }
            base.OnMouseMove(e);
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
            isEditHovered = false;
            isEditPressed = false;
            if (activeTooltipText != null && sharedTooltip != null)
            {
                activeTooltipText = null;
                sharedTooltip.SetToolTip(this, string.Empty);
                sharedTooltip.Hide(this);
            }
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

                if (GetEditButtonRect().Contains(e.Location))
                {
                    isEditPressed = true;
                    isPressed = false;
                }
                else
                {
                    isEditPressed = false;
                    isPressed = true;
                }
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (isEditPressed)
            {
                isEditPressed = false;
                Invalidate();
                if (GetEditButtonRect().Contains(e.Location))
                {
                    RaiseEditClicked();
                    return;
                }
            }
            isPressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnClick(EventArgs e)
        {
            Point pt = PointToClient(Cursor.Position);
            if (GetEditButtonRect().Contains(pt))
            {
                return;
            }
            base.OnClick(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down)
            {
                return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                base.OnClick(EventArgs.Empty);
                return;
            }
            if (e.KeyCode == Keys.E || e.KeyCode == Keys.F2)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                RaiseEditClicked();
                return;
            }
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
            {
                e.Handled = true;
                MoveCardFocus(e.KeyCode == Keys.Down);
                return;
            }
            base.OnKeyDown(e);
        }

        private void MoveCardFocus(bool forward)
        {
            if (this.Parent == null) return;
            int idx = this.Parent.Controls.IndexOf(this);
            if (idx < 0) return;

            int nextIdx = forward ? idx + 1 : idx - 1;
            if (nextIdx >= 0 && nextIdx < this.Parent.Controls.Count)
            {
                this.Parent.Controls[nextIdx].Focus();
            }
        }

        private void RaiseEditClicked()
        {
            var handler = EditClicked;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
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
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            float scale = dpiScale;
            ThemePalette palette = ThemePalette.Current;

            Color bgColor = palette.SurfaceBackground;
            Color borderColor = palette.SurfaceBorder;
            float borderWidth = Math.Max(1f, scale);

            if (isActive)
            {
                Color baseActive = isPressed ? palette.CardActivePressedBackground : palette.CardActiveBackground;
                bgColor = ThemePalette.Blend(baseActive, AccentColor, ThemeState.IsLightTheme ? 0.045f : 0.085f);
                borderColor = ThemePalette.Blend(palette.SurfaceBorder, AccentColor, ThemeState.IsLightTheme ? 0.65f : 0.72f);
                borderWidth = Math.Max(1.5f, 1.5f * scale);
            }
            else if (isHovered && !isEditHovered)
            {
                bgColor = isPressed ? palette.CardPressedBackground : palette.CardHoverBackground;
                borderColor = palette.CardHoverBorder;
            }

            float inset = Math.Max(1f, 1.5f * scale);
            RectangleF cardRect = new RectangleF(inset, inset, Math.Max(1f, Width - inset * 2f - 0.5f), Math.Max(1f, Height - inset * 2f - 0.5f));

            using (GraphicsPath path = GraphicsHelpers.GetRoundedRectPath(cardRect, 9f * scale))
            {
                using (SolidBrush brush = new SolidBrush(bgColor))
                {
                    g.FillPath(brush, path);
                }
                using (Pen pen = new Pen(borderColor, borderWidth))
                {
                    g.DrawPath(pen, path);
                }
            }

            // Keyboard focus ring (only when navigating via keyboard)
            if (this.Focused && this.ShowFocusCues)
            {
                RectangleF focusRect = new RectangleF(0.5f, 0.5f, Math.Max(1f, Width - 2f), Math.Max(1f, Height - 2f));
                using (GraphicsPath focusPath = GraphicsHelpers.GetRoundedRectPath(focusRect, 10f * scale))
                using (Pen focusPen = new Pen(palette.FocusRing, Math.Max(1.5f, 1.5f * scale)))
                {
                    g.DrawPath(focusPen, focusPath);
                }
            }

            // Plan icon on the left
            int iconSize = DpiHelper.Scale(42, scale);
            Rectangle rectIcon = new Rectangle(DpiHelper.Scale(15, scale), (Height - iconSize) / 2, iconSize, iconSize);
            GraphicsHelpers.DrawPlanIcon(g, rectIcon, IconType, AccentColor, scale);

            // Fixed right action slots (Edit button + Checkmark/Radio indicator)
            Rectangle rectEdit = GetEditButtonRect(scale);
            Rectangle rectCheck = GetCheckmarkRect(scale);

            // ClearType text column (constant width whether active or inactive)
            int textX = rectIcon.Right + DpiHelper.Scale(14, scale);
            int textWidth = Math.Max(40, rectEdit.Left - textX - DpiHelper.Scale(10, scale));

            Rectangle titleRect = new Rectangle(textX, DpiHelper.Scale(10, scale), textWidth, DpiHelper.Scale(20, scale));
            TextRenderer.DrawText(
                g,
                planName,
                AppFonts.Bold10,
                titleRect,
                palette.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            Rectangle descRect = new Rectangle(textX, DpiHelper.Scale(30, scale), textWidth, DpiHelper.Scale(32, scale));
            TextRenderer.DrawText(
                g,
                description,
                AppFonts.Regular85,
                descRect,
                palette.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            if (!string.IsNullOrEmpty(timeoutSummary))
            {
                Rectangle metaRect = new Rectangle(textX, DpiHelper.Scale(64, scale), textWidth, DpiHelper.Scale(16, scale));
                TextRenderer.DrawText(
                    g,
                    timeoutSummary,
                    AppFonts.Regular8,
                    metaRect,
                    palette.CardMetaText,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }

            // Edit button
            Color editBg = palette.EditBackground;
            Color editBorder = palette.EditBorder;
            Color editIconColor = palette.EditIcon;

            if (isEditPressed)
            {
                editBg = palette.EditBackgroundPressed;
                editBorder = palette.EditBorderPressed;
                editIconColor = palette.EditIconActive;
            }
            else if (isEditHovered)
            {
                editBg = palette.EditBackgroundHover;
                editBorder = palette.EditBorderHover;
                editIconColor = palette.EditIconActive;
            }

            using (GraphicsPath editPath = GraphicsHelpers.GetRoundedRectPath(rectEdit, 6f * scale))
            {
                using (SolidBrush ebBrush = new SolidBrush(editBg))
                {
                    g.FillPath(ebBrush, editPath);
                }
                using (Pen ebPen = new Pen(editBorder, Math.Max(1f, scale)))
                {
                    g.DrawPath(ebPen, editPath);
                }
            }

            // Crisp DPI-scaled vector sliders icon inside rectEdit
            float cx = rectEdit.Left + DpiHelper.ScaleF(6f, scale);
            float cy = rectEdit.Top + DpiHelper.ScaleF(10f, scale);
            float cw = DpiHelper.ScaleF(16f, scale);
            float rowGap = DpiHelper.ScaleF(8f, scale);
            float knobSize = DpiHelper.ScaleF(5.5f, scale);

            using (Pen p = new Pen(editIconColor, Math.Max(1.4f, 1.5f * scale)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, cx, cy, cx + cw, cy);
                g.DrawLine(p, cx, cy + rowGap, cx + cw, cy + rowGap);
            }
            using (SolidBrush knobBrush = new SolidBrush(editIconColor))
            {
                g.FillEllipse(knobBrush, cx + DpiHelper.ScaleF(3f, scale), cy - knobSize / 2f, knobSize, knobSize);
                g.FillEllipse(knobBrush, cx + DpiHelper.ScaleF(9f, scale), cy + rowGap - knobSize / 2f, knobSize, knobSize);
            }

            // Active accent checkmark OR subtle inactive radio circle
            if (isActive)
            {
                using (SolidBrush checkBg = new SolidBrush(AccentColor))
                {
                    g.FillEllipse(checkBg, rectCheck);
                }

                using (Pen checkPen = new Pen(Color.White, Math.Max(1.8f, 2f * scale)))
                {
                    checkPen.StartCap = LineCap.Round;
                    checkPen.EndCap = LineCap.Round;
                    checkPen.LineJoin = LineJoin.Round;
                    float x1 = rectCheck.Left + rectCheck.Width * 0.27f;
                    float y1 = rectCheck.Top + rectCheck.Height * 0.52f;
                    float x2 = rectCheck.Left + rectCheck.Width * 0.44f;
                    float y2 = rectCheck.Top + rectCheck.Height * 0.68f;
                    float x3 = rectCheck.Left + rectCheck.Width * 0.74f;
                    float y3 = rectCheck.Top + rectCheck.Height * 0.34f;
                    g.DrawLine(checkPen, x1, y1, x2, y2);
                    g.DrawLine(checkPen, x2, y2, x3, y3);
                }
            }
            else
            {
                RectangleF ringRect = new RectangleF(rectCheck.X + 1f, rectCheck.Y + 1f, rectCheck.Width - 2f, rectCheck.Height - 2f);
                using (Pen ringPen = new Pen(palette.InactiveRadioBorder, Math.Max(1.3f, 1.4f * scale)))
                {
                    g.DrawEllipse(ringPen, ringRect);
                }
            }
        }
    }
}
