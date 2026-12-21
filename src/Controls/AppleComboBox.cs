using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.Controls
{
    // Theme-adaptive rounded ComboBox with native Windows DarkMode_CFD dropdown list & clean vector chevron
    public class AppleComboBox : ComboBox
    {
        private const int WM_PAINT = 0x000F;
        private bool isHovered = false;
        private float dpiScale = 1f;

        public AppleComboBox()
        {
            this.DropDownStyle = ComboBoxStyle.DropDownList;
            this.DrawMode = DrawMode.OwnerDrawFixed;
            this.FlatStyle = FlatStyle.Flat;
            this.Font = AppFonts.Regular9;
            this.Cursor = Cursors.Hand;
            this.dpiScale = DpiHelper.GetSystemDpi() / 96f;
            ApplyThemeColors();
        }

        public void ApplyThemeColors()
        {
            ThemePalette palette = ThemePalette.Current;
            this.BackColor = palette.ComboDropBackground;
            this.ForeColor = palette.TextPrimary;
            if (this.IsHandleCreated)
            {
                GraphicsHelpers.ApplyControlTheme(this.Handle, ThemeState.IsLightTheme);
                this.Invalidate();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dpiScale = DpiHelper.GetScaleFactor(this);
            this.ItemHeight = DpiHelper.Scale(22, dpiScale);
            GraphicsHelpers.ApplyControlTheme(this.Handle, ThemeState.IsLightTheme);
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

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= this.Items.Count) return;

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            ThemePalette palette = ThemePalette.Current;

            Color bg = isSelected ? ThemePalette.AccentBlue : palette.ComboDropBackground;
            Color fg = isSelected ? Color.White : palette.TextPrimary;

            using (SolidBrush sbBg = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(sbBg, e.Bounds);
            }

            int padX = DpiHelper.Scale(6, dpiScale);
            string text = this.Items[e.Index].ToString();
            TextRenderer.DrawText(
                e.Graphics,
                text,
                this.Font,
                new Rectangle(e.Bounds.Left + padX, e.Bounds.Top, Math.Max(10, e.Bounds.Width - padX * 2), e.Bounds.Height),
                fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == WM_PAINT)
            {
                PaintCustomFrame();
            }
        }

        private void PaintCustomFrame()
        {
            if (Width <= 2 || Height <= 2) return;

            using (Graphics targetG = Graphics.FromHwnd(this.Handle))
            using (BufferedGraphics buffer = BufferedGraphicsManager.Current.Allocate(targetG, this.ClientRectangle))
            {
                Graphics g = buffer.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float scale = dpiScale;
                ThemePalette palette = ThemePalette.Current;

                // Clear entire control face using parent card surface so rounded corners blend cleanly
                g.Clear(palette.SurfaceBackground);

                Color fill = isHovered ? palette.ComboHoverBackground : palette.ComboBackground;
                Color border = this.Focused ? palette.FocusRing : (isHovered ? palette.ComboBorderHover : palette.ComboBorder);
                float borderW = this.Focused ? Math.Max(1.4f, 1.4f * scale) : Math.Max(1f, scale);

                RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(1f, Width - 2f), Math.Max(1f, Height - 2f));
                using (GraphicsPath path = GraphicsHelpers.GetRoundedRectPath(rect, 6f * scale))
                {
                    using (SolidBrush bgBrush = new SolidBrush(fill))
                    {
                        g.FillPath(bgBrush, path);
                    }
                    using (Pen borderPen = new Pen(border, borderW))
                    {
                        g.DrawPath(borderPen, path);
                    }
                }

                // Draw selected text cleanly with ClearType
                int chevronZone = DpiHelper.Scale(26, scale);
                int padLeft = DpiHelper.Scale(10, scale);
                string selectedText = (this.SelectedItem != null) ? this.SelectedItem.ToString() : string.Empty;
                Rectangle textRect = new Rectangle(padLeft, 0, Math.Max(10, Width - padLeft - chevronZone), Height);

                TextRenderer.DrawText(
                    g,
                    selectedText,
                    this.Font,
                    textRect,
                    palette.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                // Draw crisp anti-aliased chevron arrow
                float arrowW = DpiHelper.ScaleF(8f, scale);
                float arrowH = DpiHelper.ScaleF(4.5f, scale);
                float centerX = Width - chevronZone / 2f;
                float centerY = Height / 2f;
                using (Pen arrowPen = new Pen(palette.ComboArrow, Math.Max(1.4f, 1.5f * scale)))
                {
                    arrowPen.StartCap = LineCap.Round;
                    arrowPen.EndCap = LineCap.Round;
                    arrowPen.LineJoin = LineJoin.Round;
                    g.DrawLine(arrowPen, centerX - arrowW / 2f, centerY - arrowH / 2f, centerX, centerY + arrowH / 2f);
                    g.DrawLine(arrowPen, centerX, centerY + arrowH / 2f, centerX + arrowW / 2f, centerY - arrowH / 2f);
                }

                buffer.Render(targetG);
            }
        }
    }
}
