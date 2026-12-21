using System;
using System.Drawing;
using System.Windows.Forms;
using PowerPlanSwitcher.Controls;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.UI
{
    // Small theme-adaptive modal dialog for entering a custom timeout duration in minutes
    public class CustomTimeoutDialog : Form
    {
        private TextBox txtMinutes;
        public uint SelectedSeconds { get; private set; }

        public CustomTimeoutDialog(uint currentSeconds)
        {
            InitializeDialog(currentSeconds);
        }

        private void InitializeDialog(uint currentSeconds)
        {
            float scale = DpiHelper.GetScaleFactor(this);
            ThemePalette palette = ThemePalette.Current;

            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = "Custom Timeout";
            this.BackColor = palette.WindowBackground;
            this.DoubleBuffered = true;

            int pad = DpiHelper.Scale(16, scale);
            int clientW = DpiHelper.Scale(300, scale);

            Label lblPrompt = new Label
            {
                Text = "Enter timeout duration in minutes (1–1440):",
                Font = AppFonts.Regular9,
                ForeColor = palette.TextPrimary,
                AutoSize = true,
                Left = pad,
                Top = pad
            };
            this.Controls.Add(lblPrompt);

            uint initialMinutes = (currentSeconds >= 60 && currentSeconds != uint.MaxValue) ? (currentSeconds / 60) : 10;
            if (initialMinutes < 1) initialMinutes = 1;
            if (initialMinutes > 1440) initialMinutes = 1440;

            txtMinutes = new TextBox
            {
                Text = initialMinutes.ToString(),
                Font = AppFonts.Regular9,
                BackColor = palette.ComboBackground,
                ForeColor = palette.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Left = pad,
                Top = lblPrompt.Bottom + DpiHelper.Scale(10, scale),
                Width = clientW - pad * 2
            };
            txtMinutes.SelectAll();
            this.Controls.Add(txtMinutes);

            int btnY = txtMinutes.Bottom + DpiHelper.Scale(16, scale);
            int btnH = DpiHelper.Scale(32, scale);
            int okW = DpiHelper.Scale(106, scale);
            int cancelW = DpiHelper.Scale(84, scale);
            int gap = DpiHelper.Scale(8, scale);

            AppleButton btnCancel = new AppleButton
            {
                Text = "Cancel",
                IsPrimary = false,
                Left = clientW - pad - okW - gap - cancelW,
                Top = btnY,
                Width = cancelW,
                Height = btnH
            };
            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            this.Controls.Add(btnCancel);

            AppleButton btnOk = new AppleButton
            {
                Text = "Apply",
                IsPrimary = true,
                Left = clientW - pad - okW,
                Top = btnY,
                Width = okW,
                Height = btnH
            };
            btnOk.Click += (s, e) =>
            {
                uint mins;
                if (uint.TryParse(txtMinutes.Text.Trim(), out mins) && mins >= 1 && mins <= 1440)
                {
                    SelectedSeconds = mins * 60;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    MessageBox.Show(this, "Please enter a whole number between 1 and 1440 minutes.", "Invalid Duration", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txtMinutes.Focus();
                    txtMinutes.SelectAll();
                }
            };
            this.Controls.Add(btnOk);

            this.ClientSize = new Size(clientW, btnOk.Bottom + pad);
            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            GraphicsHelpers.ApplyWindowRoundedCorners(this.Handle);
            GraphicsHelpers.SetTitleBarTheme(this.Handle, ThemeState.IsLightTheme);
        }
    }
}
