using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PowerPlanSwitcher.Controls;
using PowerPlanSwitcher.Core;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.UI
{
    // Expanded DPI-aware, desktop-adaptive tabbed dialog for Display, Sleep, Hibernate, CPU Min/Max, Lid Action & Reset Defaults
    public class EditPlanDialog : Form
    {
        private const int WM_SETTINGCHANGE = 0x001A;
        private const int WM_DPICHANGED = 0x02E0;

        private readonly Guid planGuid;
        private readonly string planName;
        private readonly string iconType;
        private readonly Color accentColor;
        private readonly PlanSettings initialSettings;
        private readonly bool hasBattery;
        private readonly bool hasAdvancedTab;

        private RoundedPanel headerPanel;
        private Label lblPlanTitle;
        private SegmentedControl tabSwitcher;

        private Panel tabTimeoutsPanel;
        private Panel tabAdvancedPanel;

        private readonly List<Label> sectionHeaderLabels = new List<Label>();
        private readonly List<Label> rowLabels = new List<Label>();
        private readonly List<Label> hintLabels = new List<Label>();
        private readonly List<AppleComboBox> allCombos = new List<AppleComboBox>();
        private readonly Dictionary<AppleComboBox, uint> lastValidTimeoutByCombo = new Dictionary<AppleComboBox, uint>();
        private bool suppressComboPrompt = false;

        // Tab 1: Sleep & Display
        private AppleComboBox cboDisplayDc;
        private AppleComboBox cboDisplayAc;
        private AppleComboBox cboSleepDc;
        private AppleComboBox cboSleepAc;
        private AppleComboBox cboHibernateDc;
        private AppleComboBox cboHibernateAc;

        // Tab 2: CPU & Power
        private PercentSliderControl sldCpuMinDc;
        private PercentSliderControl sldCpuMaxDc;
        private PercentSliderControl sldCpuMinAc;
        private PercentSliderControl sldCpuMaxAc;
        private AppleComboBox cboLidDc;
        private AppleComboBox cboLidAc;

        private Label lblStatus;
        private AppleButton btnReset;
        private AppleButton btnCancel;
        private AppleButton btnSave;

        public EditPlanDialog(Guid guid, string name, string icon, Color accent, PlanSettings settings)
        {
            this.planGuid = guid;
            this.planName = name;
            this.iconType = icon;
            this.accentColor = accent;
            this.initialSettings = settings ?? new PlanSettings();
            this.hasBattery = (SystemInformation.PowerStatus.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0;
            this.hasAdvancedTab = initialSettings.HasProcessorState || (hasBattery && initialSettings.HasLidAction);

            InitializeDialog();
        }

        private void InitializeDialog()
        {
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = "Edit Plan Settings";
            this.DoubleBuffered = true;

            float scale = DpiHelper.GetScaleFactor(this);
            ThemePalette palette = ThemePalette.Current;
            this.BackColor = palette.WindowBackground;

            int clientW = DpiHelper.Scale(424, scale);
            int pad = DpiHelper.Scale(16, scale);
            int innerW = clientW - pad * 2;
            int gap = DpiHelper.Scale(10, scale);

            // 1. Header Banner (clean icon + vertically centered plan title)
            headerPanel = new RoundedPanel
            {
                Top = pad,
                Left = pad,
                Width = innerW,
                Height = DpiHelper.Scale(60, scale),
                CornerRadius = 8f
            };
            headerPanel.Paint += (s, e) =>
            {
                float sc = DpiHelper.GetScaleFactor(headerPanel);
                int iconSize = DpiHelper.Scale(38, sc);
                Rectangle rectIcon = new Rectangle(DpiHelper.Scale(12, sc), (headerPanel.Height - iconSize) / 2, iconSize, iconSize);
                GraphicsHelpers.DrawPlanIcon(e.Graphics, rectIcon, iconType, accentColor, sc);
            };

            int titleLeft = DpiHelper.Scale(62, scale);
            lblPlanTitle = new Label
            {
                Text = planName,
                Font = AppFonts.Bold11,
                ForeColor = palette.TextPrimary,
                BackColor = Color.Transparent,
                AutoSize = false,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Left = titleLeft,
                Top = 0,
                Width = innerW - titleLeft - DpiHelper.Scale(12, scale),
                Height = headerPanel.Height
            };
            headerPanel.Controls.Add(lblPlanTitle);
            this.Controls.Add(headerPanel);

            int contentTop = headerPanel.Bottom + gap;

            // 2. Tab Switcher
            if (hasAdvancedTab)
            {
                tabSwitcher = new SegmentedControl
                {
                    Items = new string[] { "Sleep & Display", "CPU & Power" },
                    SelectedIndex = 0,
                    Left = pad,
                    Top = contentTop,
                    Width = innerW,
                    Height = DpiHelper.Scale(34, scale)
                };
                tabSwitcher.SelectedIndexChanged += (s, e) => UpdateVisibleTab();
                this.Controls.Add(tabSwitcher);
                contentTop = tabSwitcher.Bottom + gap;
            }

            // 3. Build Tab 1: Sleep & Display (+ Hibernate)
            tabTimeoutsPanel = new Panel
            {
                Left = pad,
                Top = contentTop,
                Width = innerW,
                BackColor = palette.WindowBackground
            };

            int tY = 0;
            RoundedPanel panelDisplay = CreateTimeoutSection(
                tY, innerW, scale, "TURN OFF DISPLAY AFTER",
                initialSettings.DcDisplaySeconds, initialSettings.AcDisplaySeconds,
                out cboDisplayDc, out cboDisplayAc);
            tabTimeoutsPanel.Controls.Add(panelDisplay);
            tY = panelDisplay.Bottom + gap;

            RoundedPanel panelSleep = CreateTimeoutSection(
                tY, innerW, scale, "PUT COMPUTER TO SLEEP AFTER",
                initialSettings.DcSleepSeconds, initialSettings.AcSleepSeconds,
                out cboSleepDc, out cboSleepAc);
            tabTimeoutsPanel.Controls.Add(panelSleep);
            tY = panelSleep.Bottom + gap;

            if (initialSettings.HasHibernate)
            {
                RoundedPanel panelHibernate = CreateTimeoutSection(
                    tY, innerW, scale, "HIBERNATE AFTER",
                    initialSettings.DcHibernateSeconds, initialSettings.AcHibernateSeconds,
                    out cboHibernateDc, out cboHibernateAc);
                tabTimeoutsPanel.Controls.Add(panelHibernate);
                tY = panelHibernate.Bottom;
            }
            else
            {
                tY = panelSleep.Bottom;
            }

            tabTimeoutsPanel.Height = tY;
            this.Controls.Add(tabTimeoutsPanel);

            // 4. Build Tab 2: CPU & Power
            int maxTabHeight = tabTimeoutsPanel.Height;
            if (hasAdvancedTab)
            {
                tabAdvancedPanel = new Panel
                {
                    Left = pad,
                    Top = contentTop,
                    Width = innerW,
                    BackColor = palette.WindowBackground,
                    Visible = false
                };

                int aY = 0;
                if (initialSettings.HasProcessorState)
                {
                    RoundedPanel panelCpu = CreateCpuSection(aY, innerW, scale);
                    tabAdvancedPanel.Controls.Add(panelCpu);
                    aY = panelCpu.Bottom + gap;
                }

                if (hasBattery && initialSettings.HasLidAction)
                {
                    RoundedPanel panelLid = CreateLidSection(aY, innerW, scale);
                    tabAdvancedPanel.Controls.Add(panelLid);
                    aY = panelLid.Bottom;
                }
                else if (aY > gap)
                {
                    aY -= gap;
                }

                tabAdvancedPanel.Height = Math.Max(aY, maxTabHeight);
                maxTabHeight = Math.Max(maxTabHeight, aY);
                tabTimeoutsPanel.Height = maxTabHeight;
                this.Controls.Add(tabAdvancedPanel);
            }

            // 5. Status hint label (for Reset Defaults feedback)
            lblStatus = new Label
            {
                Text = string.Empty,
                Font = AppFonts.Regular8,
                ForeColor = ThemePalette.AccentBlue,
                AutoSize = true,
                Left = pad + DpiHelper.Scale(2, scale),
                Top = contentTop + maxTabHeight + DpiHelper.Scale(8, scale)
            };
            this.Controls.Add(lblStatus);

            // 6. Action Buttons
            int btnTop = lblStatus.Top + DpiHelper.Scale(22, scale);
            int btnH = DpiHelper.Scale(34, scale);
            int resetW = DpiHelper.Scale(116, scale);
            int saveW = DpiHelper.Scale(124, scale);
            int cancelW = DpiHelper.Scale(88, scale);
            int btnGap = DpiHelper.Scale(8, scale);

            btnReset = new AppleButton
            {
                Text = "Reset Defaults",
                IsPrimary = false,
                Left = pad,
                Top = btnTop,
                Width = resetW,
                Height = btnH
            };
            btnReset.Click += OnResetDefaultsClick;
            this.Controls.Add(btnReset);

            btnCancel = new AppleButton
            {
                Text = "Cancel",
                IsPrimary = false,
                Left = clientW - pad - saveW - btnGap - cancelW,
                Top = btnTop,
                Width = cancelW,
                Height = btnH
            };
            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            this.Controls.Add(btnCancel);

            btnSave = new AppleButton
            {
                Text = "Save Changes",
                IsPrimary = true,
                Left = clientW - pad - saveW,
                Top = btnTop,
                Width = saveW,
                Height = btnH
            };
            btnSave.Click += OnSaveClick;
            this.Controls.Add(btnSave);

            this.ClientSize = new Size(clientW, btnSave.Bottom + pad);
            this.CancelButton = btnCancel;
            this.AcceptButton = btnSave;
        }

        private void UpdateVisibleTab()
        {
            if (tabSwitcher == null || tabAdvancedPanel == null) return;
            bool showAdvanced = (tabSwitcher.SelectedIndex == 1);
            tabTimeoutsPanel.Visible = !showAdvanced;
            tabAdvancedPanel.Visible = showAdvanced;
        }

        private RoundedPanel CreateTimeoutSection(
            int top,
            int width,
            float scale,
            string headerText,
            uint dcSeconds,
            uint acSeconds,
            out AppleComboBox cboDc,
            out AppleComboBox cboAc)
        {
            ThemePalette palette = ThemePalette.Current;
            int sectionHeight = hasBattery ? DpiHelper.Scale(116, scale) : DpiHelper.Scale(78, scale);

            RoundedPanel section = new RoundedPanel
            {
                Top = top,
                Left = 0,
                Width = width,
                Height = sectionHeight,
                CornerRadius = 8f
            };

            int padX = DpiHelper.Scale(14, scale);
            int comboLeft = DpiHelper.Scale(116, scale);
            int comboWidth = width - comboLeft - padX;
            int comboHeight = DpiHelper.Scale(28, scale);

            Label lblHeader = new Label
            {
                Text = headerText,
                Font = AppFonts.Bold8,
                ForeColor = palette.SectionHeader,
                BackColor = Color.Transparent,
                AutoSize = true,
                Left = padX,
                Top = DpiHelper.Scale(10, scale)
            };
            sectionHeaderLabels.Add(lblHeader);
            section.Controls.Add(lblHeader);

            int currentY = DpiHelper.Scale(34, scale);
            int rowStep = DpiHelper.Scale(38, scale);

            if (hasBattery)
            {
                Label lblDc = new Label
                {
                    Text = "On battery:",
                    Font = AppFonts.Regular9,
                    ForeColor = palette.RowLabel,
                    BackColor = Color.Transparent,
                    AutoSize = true,
                    Left = padX,
                    Top = currentY + DpiHelper.Scale(5, scale)
                };
                rowLabels.Add(lblDc);
                section.Controls.Add(lblDc);

                cboDc = CreateTimeoutComboBox(comboLeft, currentY, comboWidth, comboHeight, dcSeconds);
                section.Controls.Add(cboDc);
                currentY += rowStep;
            }
            else
            {
                cboDc = null;
            }

            Label lblAc = new Label
            {
                Text = "Plugged in:",
                Font = AppFonts.Regular9,
                ForeColor = palette.RowLabel,
                BackColor = Color.Transparent,
                AutoSize = true,
                Left = padX,
                Top = currentY + DpiHelper.Scale(5, scale)
            };
            rowLabels.Add(lblAc);
            section.Controls.Add(lblAc);

            cboAc = CreateTimeoutComboBox(comboLeft, currentY, comboWidth, comboHeight, acSeconds);
            section.Controls.Add(cboAc);

            return section;
        }

        private AppleComboBox CreateTimeoutComboBox(int left, int top, int width, int height, uint initialSeconds)
        {
            var cb = new AppleComboBox
            {
                Left = left,
                Top = top,
                Width = width,
                Height = height
            };
            allCombos.Add(cb);
            PopulateTimeoutComboBox(cb, initialSeconds);
            cb.SelectedIndexChanged += OnTimeoutComboSelectedIndexChanged;
            return cb;
        }

        private void PopulateTimeoutComboBox(AppleComboBox cb, uint currentSeconds)
        {
            suppressComboPrompt = true;
            try
            {
                var options = TimeoutOption.GetStandardOptions(currentSeconds, true);
                cb.Items.Clear();
                int selectedIndex = 0;
                for (int i = 0; i < options.Count; i++)
                {
                    cb.Items.Add(options[i]);
                    if (options[i].Seconds == currentSeconds)
                    {
                        selectedIndex = i;
                    }
                }
                cb.SelectedIndex = selectedIndex;
                lastValidTimeoutByCombo[cb] = currentSeconds;
            }
            finally
            {
                suppressComboPrompt = false;
            }
        }

        private void OnTimeoutComboSelectedIndexChanged(object sender, EventArgs e)
        {
            if (suppressComboPrompt) return;
            AppleComboBox cb = sender as AppleComboBox;
            if (cb == null) return;

            TimeoutOption selected = cb.SelectedItem as TimeoutOption;
            if (selected == null) return;

            if (selected.IsCustomPrompt)
            {
                uint prevSeconds;
                if (!lastValidTimeoutByCombo.TryGetValue(cb, out prevSeconds)) prevSeconds = 600;

                using (CustomTimeoutDialog dlg = new CustomTimeoutDialog(prevSeconds))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        PopulateTimeoutComboBox(cb, dlg.SelectedSeconds);
                    }
                    else
                    {
                        PopulateTimeoutComboBox(cb, prevSeconds);
                    }
                }
            }
            else
            {
                lastValidTimeoutByCombo[cb] = selected.Seconds;
            }
        }

        private RoundedPanel CreateCpuSection(int top, int width, float scale)
        {
            ThemePalette palette = ThemePalette.Current;
            int padX = DpiHelper.Scale(14, scale);
            int sliderLeft = DpiHelper.Scale(136, scale);
            int sliderW = width - sliderLeft - padX;
            int sliderH = DpiHelper.Scale(26, scale);

            int rowCount = hasBattery ? 4 : 2;
            int sectionH = DpiHelper.Scale(36 + rowCount * 34 + 34, scale);

            RoundedPanel section = new RoundedPanel
            {
                Top = top,
                Left = 0,
                Width = width,
                Height = sectionH,
                CornerRadius = 8f
            };

            Label lblHeader = new Label
            {
                Text = "PROCESSOR POWER MANAGEMENT",
                Font = AppFonts.Bold8,
                ForeColor = palette.SectionHeader,
                BackColor = Color.Transparent,
                AutoSize = true,
                Left = padX,
                Top = DpiHelper.Scale(10, scale)
            };
            sectionHeaderLabels.Add(lblHeader);
            section.Controls.Add(lblHeader);

            int y = DpiHelper.Scale(34, scale);
            int step = DpiHelper.Scale(34, scale);

            // Plugged in Min & Max
            sldCpuMinAc = AddSliderRow(section, padX, y, sliderLeft, sliderW, sliderH, scale, hasBattery ? "Min (Plugged in):" : "Minimum CPU:", (int)initialSettings.AcMinCpuPercent);
            y += step;
            sldCpuMaxAc = AddSliderRow(section, padX, y, sliderLeft, sliderW, sliderH, scale, hasBattery ? "Max (Plugged in):" : "Maximum CPU:", (int)initialSettings.AcMaxCpuPercent);
            y += step;

            sldCpuMinAc.ValueChanged += (s, e) => { if (sldCpuMaxAc.Value < sldCpuMinAc.Value) sldCpuMaxAc.Value = sldCpuMinAc.Value; };
            sldCpuMaxAc.ValueChanged += (s, e) => { if (sldCpuMinAc.Value > sldCpuMaxAc.Value) sldCpuMinAc.Value = sldCpuMaxAc.Value; };

            if (hasBattery)
            {
                sldCpuMinDc = AddSliderRow(section, padX, y, sliderLeft, sliderW, sliderH, scale, "Min (Battery):", (int)initialSettings.DcMinCpuPercent);
                y += step;
                sldCpuMaxDc = AddSliderRow(section, padX, y, sliderLeft, sliderW, sliderH, scale, "Max (Battery):", (int)initialSettings.DcMaxCpuPercent);
                y += step;

                sldCpuMinDc.ValueChanged += (s, e) => { if (sldCpuMaxDc.Value < sldCpuMinDc.Value) sldCpuMaxDc.Value = sldCpuMinDc.Value; };
                sldCpuMaxDc.ValueChanged += (s, e) => { if (sldCpuMinDc.Value > sldCpuMaxDc.Value) sldCpuMinDc.Value = sldCpuMaxDc.Value; };
            }

            Label lblTip = new Label
            {
                Text = "Tip: Cap Maximum CPU to 99% to disable Turbo Boost for cooler, quieter operation.",
                Font = AppFonts.Regular8,
                ForeColor = palette.CardMetaText,
                BackColor = Color.Transparent,
                AutoSize = false,
                Left = padX,
                Top = y + DpiHelper.Scale(2, scale),
                Width = width - padX * 2,
                Height = DpiHelper.Scale(28, scale)
            };
            hintLabels.Add(lblTip);
            section.Controls.Add(lblTip);

            return section;
        }

        private PercentSliderControl AddSliderRow(Panel parent, int padX, int y, int sliderLeft, int sliderW, int sliderH, float scale, string labelText, int initialValue)
        {
            Label lbl = new Label
            {
                Text = labelText,
                Font = AppFonts.Regular9,
                ForeColor = ThemePalette.Current.RowLabel,
                BackColor = Color.Transparent,
                AutoSize = true,
                Left = padX,
                Top = y + DpiHelper.Scale(4, scale)
            };
            rowLabels.Add(lbl);
            parent.Controls.Add(lbl);

            var slider = new PercentSliderControl
            {
                Minimum = 0,
                Maximum = 100,
                Value = Math.Max(0, Math.Min(100, initialValue)),
                Left = sliderLeft,
                Top = y,
                Width = sliderW,
                Height = sliderH
            };
            parent.Controls.Add(slider);
            return slider;
        }

        private RoundedPanel CreateLidSection(int top, int width, float scale)
        {
            ThemePalette palette = ThemePalette.Current;
            int padX = DpiHelper.Scale(14, scale);
            int comboLeft = DpiHelper.Scale(116, scale);
            int comboWidth = width - comboLeft - padX;
            int comboHeight = DpiHelper.Scale(28, scale);

            RoundedPanel section = new RoundedPanel
            {
                Top = top,
                Left = 0,
                Width = width,
                Height = DpiHelper.Scale(116, scale),
                CornerRadius = 8f
            };

            Label lblHeader = new Label
            {
                Text = "WHEN I CLOSE THE LID",
                Font = AppFonts.Bold8,
                ForeColor = palette.SectionHeader,
                BackColor = Color.Transparent,
                AutoSize = true,
                Left = padX,
                Top = DpiHelper.Scale(10, scale)
            };
            sectionHeaderLabels.Add(lblHeader);
            section.Controls.Add(lblHeader);

            int y = DpiHelper.Scale(34, scale);
            int step = DpiHelper.Scale(38, scale);

            Label lblDc = new Label
            {
                Text = "On battery:",
                Font = AppFonts.Regular9,
                ForeColor = palette.RowLabel,
                BackColor = Color.Transparent,
                AutoSize = true,
                Left = padX,
                Top = y + DpiHelper.Scale(5, scale)
            };
            rowLabels.Add(lblDc);
            section.Controls.Add(lblDc);

            cboLidDc = CreateLidComboBox(comboLeft, y, comboWidth, comboHeight, initialSettings.DcLidAction);
            section.Controls.Add(cboLidDc);

            y += step;
            Label lblAc = new Label
            {
                Text = "Plugged in:",
                Font = AppFonts.Regular9,
                ForeColor = palette.RowLabel,
                BackColor = Color.Transparent,
                AutoSize = true,
                Left = padX,
                Top = y + DpiHelper.Scale(5, scale)
            };
            rowLabels.Add(lblAc);
            section.Controls.Add(lblAc);

            cboLidAc = CreateLidComboBox(comboLeft, y, comboWidth, comboHeight, initialSettings.AcLidAction);
            section.Controls.Add(cboLidAc);

            return section;
        }

        private AppleComboBox CreateLidComboBox(int left, int top, int width, int height, uint currentValue)
        {
            var cb = new AppleComboBox
            {
                Left = left,
                Top = top,
                Width = width,
                Height = height
            };
            allCombos.Add(cb);
            PopulateLidComboBox(cb, currentValue);
            return cb;
        }

        private void PopulateLidComboBox(AppleComboBox cb, uint currentValue)
        {
            var options = LidActionOption.GetStandardOptions();
            cb.Items.Clear();
            int selIdx = 0;
            for (int i = 0; i < options.Count; i++)
            {
                cb.Items.Add(options[i]);
                if (options[i].Value == currentValue) selIdx = i;
            }
            cb.SelectedIndex = selIdx;
        }

        private void OnResetDefaultsClick(object sender, EventArgs e)
        {
            PlanSettings defaults;
            if (!PowerManager.GetDefaultPlanSettings(planGuid, out defaults))
            {
                MessageBox.Show(this, "Windows factory default values could not be read for this custom scheme.", "Defaults Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            PopulateTimeoutComboBox(cboDisplayAc, defaults.AcDisplaySeconds);
            if (cboDisplayDc != null) PopulateTimeoutComboBox(cboDisplayDc, defaults.DcDisplaySeconds);

            PopulateTimeoutComboBox(cboSleepAc, defaults.AcSleepSeconds);
            if (cboSleepDc != null) PopulateTimeoutComboBox(cboSleepDc, defaults.DcSleepSeconds);

            if (defaults.HasHibernate && cboHibernateAc != null)
            {
                PopulateTimeoutComboBox(cboHibernateAc, defaults.AcHibernateSeconds);
                if (cboHibernateDc != null) PopulateTimeoutComboBox(cboHibernateDc, defaults.DcHibernateSeconds);
            }

            if (defaults.HasProcessorState && sldCpuMinAc != null && sldCpuMaxAc != null)
            {
                sldCpuMinAc.Value = 0;
                sldCpuMaxAc.Value = (int)defaults.AcMaxCpuPercent;
                sldCpuMinAc.Value = (int)defaults.AcMinCpuPercent;

                if (sldCpuMinDc != null && sldCpuMaxDc != null)
                {
                    sldCpuMinDc.Value = 0;
                    sldCpuMaxDc.Value = (int)defaults.DcMaxCpuPercent;
                    sldCpuMinDc.Value = (int)defaults.DcMinCpuPercent;
                }
            }

            if (defaults.HasLidAction && cboLidAc != null && cboLidDc != null)
            {
                PopulateLidComboBox(cboLidAc, defaults.AcLidAction);
                PopulateLidComboBox(cboLidDc, defaults.DcLidAction);
            }

            lblStatus.Text = "Windows defaults loaded \u2014 click Save Changes to apply.";
        }

        private uint ReadTimeoutFromCombo(AppleComboBox cb, uint fallback)
        {
            if (cb == null) return fallback;
            TimeoutOption opt = cb.SelectedItem as TimeoutOption;
            if (opt != null && !opt.IsCustomPrompt) return opt.Seconds;
            uint stored;
            return lastValidTimeoutByCombo.TryGetValue(cb, out stored) ? stored : fallback;
        }

        private uint ReadLidFromCombo(AppleComboBox cb, uint fallback)
        {
            if (cb == null) return fallback;
            LidActionOption opt = cb.SelectedItem as LidActionOption;
            return (opt != null) ? opt.Value : fallback;
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            var updated = new PlanSettings
            {
                AcDisplaySeconds = ReadTimeoutFromCombo(cboDisplayAc, initialSettings.AcDisplaySeconds),
                DcDisplaySeconds = ReadTimeoutFromCombo(cboDisplayDc, initialSettings.DcDisplaySeconds),
                AcSleepSeconds = ReadTimeoutFromCombo(cboSleepAc, initialSettings.AcSleepSeconds),
                DcSleepSeconds = ReadTimeoutFromCombo(cboSleepDc, initialSettings.DcSleepSeconds),

                HasHibernate = initialSettings.HasHibernate,
                AcHibernateSeconds = ReadTimeoutFromCombo(cboHibernateAc, initialSettings.AcHibernateSeconds),
                DcHibernateSeconds = ReadTimeoutFromCombo(cboHibernateDc, initialSettings.DcHibernateSeconds),

                HasProcessorState = initialSettings.HasProcessorState,
                AcMinCpuPercent = (sldCpuMinAc != null) ? (uint)sldCpuMinAc.Value : initialSettings.AcMinCpuPercent,
                AcMaxCpuPercent = (sldCpuMaxAc != null) ? (uint)sldCpuMaxAc.Value : initialSettings.AcMaxCpuPercent,
                DcMinCpuPercent = (sldCpuMinDc != null) ? (uint)sldCpuMinDc.Value : initialSettings.DcMinCpuPercent,
                DcMaxCpuPercent = (sldCpuMaxDc != null) ? (uint)sldCpuMaxDc.Value : initialSettings.DcMaxCpuPercent,

                HasLidAction = hasBattery && initialSettings.HasLidAction,
                AcLidAction = ReadLidFromCombo(cboLidAc, initialSettings.AcLidAction),
                DcLidAction = ReadLidFromCombo(cboLidDc, initialSettings.DcLidAction)
            };

            uint errorCode;
            bool saved = PowerManager.SetPlanSettings(planGuid, updated, out errorCode);
            if (saved)
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                MessageBox.Show(
                    this,
                    "Could not save power plan settings.\n\n" + PowerManager.FormatErrorMessage(errorCode),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ApplyLiveTheme()
        {
            ThemePalette palette = ThemePalette.Current;
            this.BackColor = palette.WindowBackground;
            if (tabTimeoutsPanel != null) tabTimeoutsPanel.BackColor = palette.WindowBackground;
            if (tabAdvancedPanel != null) tabAdvancedPanel.BackColor = palette.WindowBackground;

            if (this.IsHandleCreated)
            {
                GraphicsHelpers.SetTitleBarTheme(this.Handle, ThemeState.IsLightTheme);
            }

            if (lblPlanTitle != null) lblPlanTitle.ForeColor = palette.TextPrimary;

            foreach (Label lbl in sectionHeaderLabels) lbl.ForeColor = palette.SectionHeader;
            foreach (Label lbl in rowLabels) lbl.ForeColor = palette.RowLabel;
            foreach (Label lbl in hintLabels) lbl.ForeColor = palette.CardMetaText;
            foreach (AppleComboBox cb in allCombos) cb.ApplyThemeColors();

            this.Invalidate(true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            GraphicsHelpers.ApplyWindowRoundedCorners(this.Handle);
            GraphicsHelpers.SetTitleBarTheme(this.Handle, ThemeState.IsLightTheme);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_SETTINGCHANGE && m.LParam != IntPtr.Zero)
            {
                string setting = Marshal.PtrToStringUni(m.LParam);
                if (string.Equals(setting, "ImmersiveColorSet", StringComparison.OrdinalIgnoreCase))
                {
                    bool currentLight = ThemeState.CheckWindowsLightTheme();
                    if (ThemeState.IsLightTheme != currentLight)
                    {
                        ThemeState.IsLightTheme = currentLight;
                    }
                    ApplyLiveTheme();
                }
            }
            else if (m.Msg == WM_DPICHANGED)
            {
                this.Invalidate(true);
            }
            base.WndProc(ref m);
        }
    }
}
