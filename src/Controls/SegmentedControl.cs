using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.Controls
{
    // Lean DPI-aware, keyboard-accessible Segmented Control (for dialog tab switching)
    public class SegmentedControl : Control
    {
        private string[] items = new string[0];
        private int selectedIndex = 0;
        private int hoveredIndex = -1;
        private float dpiScale = 1f;

        public event EventHandler SelectedIndexChanged;

        public string[] Items
        {
            get { return items; }
            set
            {
                items = value ?? new string[0];
                if (selectedIndex >= items.Length) selectedIndex = Math.Max(0, items.Length - 1);
                Invalidate();
            }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (value < 0 || value >= items.Length) return;
                if (selectedIndex != value)
                {
                    selectedIndex = value;
                    UpdateAccessibility();
                    Invalidate();
                }
            }
        }

        public SegmentedControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            this.TabStop = true;
            this.Cursor = Cursors.Hand;
            this.Height = 34;
            this.Font = AppFonts.Regular85;
            this.AccessibleRole = AccessibleRole.Grouping;
            this.dpiScale = DpiHelper.GetSystemDpi() / 96f;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dpiScale = DpiHelper.GetScaleFactor(this);
        }

        private void UpdateAccessibility()
        {
            if (selectedIndex >= 0 && selectedIndex < items.Length)
            {
                this.AccessibleName = items[selectedIndex];
            }
        }

        private int HitTest(Point pt)
        {
            if (items.Length == 0 || Width <= 0) return -1;
            int idx = (int)((pt.X / (float)Width) * items.Length);
            if (idx < 0) idx = 0;
            if (idx >= items.Length) idx = items.Length - 1;
            return idx;
        }

        private void SelectByUser(int index)
        {
            if (index < 0 || index >= items.Length || selectedIndex == index) return;
            selectedIndex = index;
            UpdateAccessibility();
            Invalidate();

            var handler = SelectedIndexChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitTest(e.Location);
            if (idx != hoveredIndex)
            {
                hoveredIndex = idx;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoveredIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (!this.Focused) this.Focus();
                int idx = HitTest(e.Location);
                if (idx >= 0) SelectByUser(idx);
            }
            base.OnMouseDown(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left && items.Length > 0)
            {
                e.Handled = true;
                SelectByUser((selectedIndex - 1 + items.Length) % items.Length);
                return;
            }
            if (e.KeyCode == Keys.Right && items.Length > 0)
            {
                e.Handled = true;
                SelectByUser((selectedIndex + 1) % items.Length);
                return;
            }
            if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && selectedIndex >= 0)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                SelectByUser(selectedIndex);
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float scale = dpiScale;
            ThemePalette palette = ThemePalette.Current;

            Color parentBg = (this.Parent != null && this.Parent.BackColor.A == 255) ? this.Parent.BackColor : palette.WindowBackground;
            g.Clear(parentBg);

            RectangleF outerRect = new RectangleF(0.5f, 0.5f, Math.Max(1f, Width - 2f), Math.Max(1f, Height - 2f));
            float outerRadius = 8f * scale;

            using (GraphicsPath trackPath = GraphicsHelpers.GetRoundedRectPath(outerRect, outerRadius))
            {
                using (SolidBrush trackBrush = new SolidBrush(palette.SegmentedTrack))
                {
                    g.FillPath(trackBrush, trackPath);
                }
                using (Pen borderPen = new Pen(palette.SegmentedBorder, Math.Max(1f, scale)))
                {
                    g.DrawPath(borderPen, trackPath);
                }
            }

            if (items.Length == 0) return;

            float pad = DpiHelper.ScaleF(3f, scale);
            float innerW = Math.Max(1f, outerRect.Width - pad * 2f);
            float segW = innerW / items.Length;
            float segH = Math.Max(1f, outerRect.Height - pad * 2f);
            float segRadius = 6f * scale;

            for (int i = 0; i < items.Length; i++)
            {
                RectangleF segRect = new RectangleF(outerRect.X + pad + i * segW, outerRect.Y + pad, segW, segH);
                bool isSel = (i == selectedIndex);
                bool isHov = (i == hoveredIndex);

                if (isSel)
                {
                    using (GraphicsPath segPath = GraphicsHelpers.GetRoundedRectPath(segRect, segRadius))
                    {
                        using (SolidBrush sb = new SolidBrush(palette.SegmentedActiveBg))
                        {
                            g.FillPath(sb, segPath);
                        }
                        using (Pen sp = new Pen(palette.SegmentedBorder, Math.Max(1f, scale)))
                        {
                            g.DrawPath(sp, segPath);
                        }
                    }
                }
                else if (isHov)
                {
                    using (GraphicsPath segPath = GraphicsHelpers.GetRoundedRectPath(segRect, segRadius))
                    using (SolidBrush sb = new SolidBrush(palette.SegmentedHoverBg))
                    {
                        g.FillPath(sb, segPath);
                    }
                }

                Color textColor = (isSel || isHov) ? palette.TextPrimary : palette.TextSecondary;
                Font segFont = isSel ? AppFonts.Bold8 : AppFonts.Regular85;
                Rectangle textRect = new Rectangle((int)Math.Round(segRect.X), (int)Math.Round(segRect.Y), (int)Math.Round(segRect.Width), (int)Math.Round(segRect.Height));
                TextRenderer.DrawText(
                    g,
                    items[i],
                    segFont,
                    textRect,
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            if (this.Focused && this.ShowFocusCues)
            {
                using (GraphicsPath focusPath = GraphicsHelpers.GetRoundedRectPath(outerRect, outerRadius))
                using (Pen focusPen = new Pen(palette.FocusRing, Math.Max(1.5f, 1.5f * scale)))
                {
                    g.DrawPath(focusPen, focusPath);
                }
            }
        }
    }
}
