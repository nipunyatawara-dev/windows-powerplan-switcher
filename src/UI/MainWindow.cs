using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using PowerPlanSwitcher.Controls;
using PowerPlanSwitcher.Core;
using PowerPlanSwitcher.Theme;

namespace PowerPlanSwitcher.UI
{
    // DPI-aware Main Form with Dynamic Custom/OEM Plans, Windows 11 Power Modes, Keep Awake, Flyout Mode & Portable Config
    public class MainWindow : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr RegisterPowerSettingNotification(IntPtr hRecipient, ref Guid PowerSettingGuid, int Flags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterPowerSettingNotification(IntPtr Handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);

        private const int WM_SETTINGCHANGE = 0x001A;
        private const int WM_SETICON = 0x0080;
        private const int WM_POWERBROADCAST = 0x0218;
        private const int WM_DPICHANGED = 0x02E0;
        private const int PBT_APMPOWERSTATUSCHANGE = 0x000A;
        private const int PBT_POWERSETTINGCHANGE = 0x8013;
        private const int DEVICE_NOTIFY_WINDOW_HANDLE = 0;
        private const int ICON_BIG = 1;

        private static readonly Guid GUID_POWERSCHEME_PERSONALITY = new Guid("245d8541-3943-4422-b025-13a784f679b7");

        private IntPtr powerNotifyHandle = IntPtr.Zero;
        private Guid lastActiveGuid = Guid.Empty;
        private Guid lastResolvedUltimate = Guid.Empty;
        private string lastSchemeListSignature = string.Empty;
        private float currentDpiScale = 1f;
        private bool isSyncing = false;
        private bool isExiting = false;
        private bool isUpdatingStartupToggle = false;
        private bool isModalDialogOpen = false;
        private bool isPopupMenuOpen = false;
        private bool isFlyoutMode = false;
        private bool timeoutsDirty = true;
        private DateTime lastFlyoutDeactivateUtc = DateTime.MinValue;
        private readonly bool supportsPowerMode;

        // UI Controls
        private ThemedToolTip sharedTooltip;
        private RoundedPanel activeBanner;
        private Label lblActiveHeader;
        private Label lblActivePlan;
        private KeepAwakePill keepAwakePill;

        private Label lblSelect;
        private FlowLayoutPanel cardContainer;
        private MacToggleSwitch chkMinimizeToTray;
        private MacToggleSwitch chkStartWithWindows;
        private MacToggleSwitch chkFlyoutMode;
        private LinkLabel lnkConfigMode;

        // System Tray & Submenus
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private ContextMenuStrip keepAwakePopupMenu;
        private ToolStripMenuItem trayPowerModeRoot;
        private ToolStripMenuItem trayKeepAwakeRoot;
        private ToolStripMenuItem trayFlyoutItem;
        private ToolStripMenuItem trayPortableConfigItem;

        // Core background managers
        private SystemEventWatcher eventWatcher;
        private KeepAwakeManager keepAwakeManager;

        private readonly List<PowerPlanCard> cards = new List<PowerPlanCard>();

        public MainWindow()
        {
            this.supportsPowerMode = PowerManager.IsPowerModeSupported();
            this.isFlyoutMode = AppConfig.GetBool("FlyoutMode", false);
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "PowerPlan Switcher";
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.Icon = IconCache.GetDefaultAppIcon();

            // Shared single theme-aware ToolTip window across header and edit controls (saves native HWNDs)
            sharedTooltip = new ThemedToolTip
            {
                InitialDelay = 380,
                ReshowDelay = 120,
                AutoPopDelay = 6000
            };

            // Initialize Keep Awake manager
            keepAwakeManager = new KeepAwakeManager();
            keepAwakeManager.StateChanged += (s, e) => UpdateKeepAwakeUI();

            // 1. Active Mode Display Banner
            activeBanner = new RoundedPanel { CornerRadius = 8f };

            lblActiveHeader = new Label
            {
                Text = "CURRENT ACTIVE PLAN",
                Font = AppFonts.Bold8,
                ForeColor = ThemePalette.Current.SectionHeader,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            activeBanner.Controls.Add(lblActiveHeader);

            lblActivePlan = new Label
            {
                Text = "Scanning...",
                Font = AppFonts.Bold12,
                ForeColor = ThemePalette.Current.TextPrimary,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                AutoSize = false
            };
            activeBanner.Controls.Add(lblActivePlan);

            keepAwakePill = new KeepAwakePill { TabIndex = 0, SharedTooltip = sharedTooltip };
            keepAwakePill.ToggleRequested += (s, e) => keepAwakeManager.Toggle();
            keepAwakePill.MenuRequested += ShowKeepAwakeMenu;
            activeBanner.Controls.Add(keepAwakePill);

            this.Controls.Add(activeBanner);

            // 2. Selection Title Label
            lblSelect = new Label
            {
                Text = "SELECT POWER PLAN",
                Font = AppFonts.Bold8,
                ForeColor = ThemePalette.Current.SectionHeader,
                AutoSize = true
            };
            this.Controls.Add(lblSelect);

            // 4. Dynamic Power Plan Cards Container
            cardContainer = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            this.Controls.Add(cardContainer);

            // 5. Bottom Settings Toggles & Portable Config Indicator
            chkMinimizeToTray = new MacToggleSwitch
            {
                DisplayText = "Minimize to System Tray on Close",
                Checked = AppConfig.GetBool("MinimizeToTray", true),
                TabIndex = 10
            };
            chkMinimizeToTray.CheckedChanged += (s, e) => AppConfig.SetBool("MinimizeToTray", chkMinimizeToTray.Checked);
            this.Controls.Add(chkMinimizeToTray);

            chkStartWithWindows = new MacToggleSwitch
            {
                DisplayText = "Start with Windows (Minimized)",
                Checked = StartupManager.IsEnabled(),
                TabIndex = 11
            };
            chkStartWithWindows.CheckedChanged += ToggleStartup;
            this.Controls.Add(chkStartWithWindows);

            chkFlyoutMode = new MacToggleSwitch
            {
                DisplayText = "Tray Flyout Mode (Anchor near Taskbar)",
                Checked = isFlyoutMode,
                TabIndex = 12
            };
            chkFlyoutMode.CheckedChanged += (s, e) => SetFlyoutMode(chkFlyoutMode.Checked);
            this.Controls.Add(chkFlyoutMode);

            lnkConfigMode = new LinkLabel
            {
                Font = AppFonts.Regular8,
                AutoSize = true,
                LinkBehavior = LinkBehavior.HoverUnderline,
                TabIndex = 13
            };
            lnkConfigMode.LinkClicked += (s, e) => TogglePortableConfigMode();
            this.Controls.Add(lnkConfigMode);
            UpdateConfigModeLabel();

            // Set initial theme & DPI scale
            ThemeState.IsLightTheme = ThemeState.CheckWindowsLightTheme();
            currentDpiScale = DpiHelper.GetScaleFactor(this);

            // Single-pass startup: setup menus, apply theme visuals, sync once (builds cards + layout + tray)
            SetupKeepAwakePopupMenu();
            SetupSystemTray();
            ApplyThemeVisuals();
            SyncActivePlan(true);
            UpdateKeepAwakeUI();

            // Apply initial flyout window style if enabled
            if (isFlyoutMode)
            {
                this.TopMost = true;
                this.ShowInTaskbar = false;
            }

            // 6. Event-driven system watcher (zero polling, 0% idle CPU, works even when started --minimized)
            SynchronizationContext uiContext = SynchronizationContext.Current;
            if (uiContext == null)
            {
                uiContext = new WindowsFormsSynchronizationContext();
                SynchronizationContext.SetSynchronizationContext(uiContext);
            }
            eventWatcher = new SystemEventWatcher(uiContext, HandleExternalPowerChange, HandleExternalThemeChange);
        }

        private void ApplyDpiLayout(float scale)
        {
            currentDpiScale = scale;
            this.SuspendLayout();
            try
            {
                int clientW = DpiHelper.Scale(444, scale);
                int padX = DpiHelper.Scale(20, scale);
                int contentW = clientW - padX * 2;
                int y = DpiHelper.Scale(14, scale);

                // 1. Active Banner
                int bannerH = DpiHelper.Scale(64, scale);
                activeBanner.UpdateDpiScale(scale);
                activeBanner.SetBounds(padX, y, contentW, bannerH);

                int pillSize = DpiHelper.Scale(34, scale);
                int pillRight = DpiHelper.Scale(14, scale);
                keepAwakePill.UpdateDpiScale(scale);
                keepAwakePill.SetBounds(
                    activeBanner.Width - pillSize - pillRight,
                    (bannerH - pillSize) / 2,
                    pillSize,
                    pillSize);

                int textLeft = DpiHelper.Scale(15, scale);
                int maxBannerTextW = Math.Max(80, keepAwakePill.Left - textLeft - DpiHelper.Scale(12, scale));
                lblActiveHeader.Location = new Point(textLeft + 1, DpiHelper.Scale(11, scale));
                lblActivePlan.SetBounds(textLeft, DpiHelper.Scale(27, scale), maxBannerTextW, DpiHelper.Scale(26, scale));

                y = activeBanner.Bottom + DpiHelper.Scale(14, scale);

                // 2. Select Power Plan Section
                lblSelect.Location = new Point(padX + DpiHelper.Scale(2, scale), y);
                y = lblSelect.Bottom + DpiHelper.Scale(7, scale);

                // 4. Dynamic Cards Container (scrollable when > 4 plans exist)
                int cardH = DpiHelper.Scale(86, scale);
                int cardGap = DpiHelper.Scale(8, scale);
                bool needsScroll = cards.Count > 4;
                int visibleCards = Math.Min(Math.Max(cards.Count, 1), 4);
                int containerH = needsScroll
                    ? (int)Math.Round(4.25f * cardH) + (4 * cardGap)
                    : (visibleCards * cardH) + Math.Max(0, visibleCards - 1) * cardGap + DpiHelper.Scale(2, scale);

                cardContainer.AutoScroll = needsScroll;
                cardContainer.HorizontalScroll.Enabled = false;
                cardContainer.HorizontalScroll.Visible = false;
                cardContainer.SetBounds(padX, y, contentW, containerH);

                int cardW = needsScroll ? (contentW - SystemInformation.VerticalScrollBarWidth - DpiHelper.Scale(4, scale)) : contentW;
                for (int i = 0; i < cards.Count; i++)
                {
                    PowerPlanCard card = cards[i];
                    card.UpdateDpiScale(scale);
                    card.Width = cardW;
                    card.Height = cardH;
                    card.Margin = new Padding(0, 0, 0, (i < cards.Count - 1) ? cardGap : 0);
                }

                y = cardContainer.Bottom + DpiHelper.Scale(10, scale);

                // 5. Toggles & Footer
                int toggleH = DpiHelper.Scale(25, scale);
                int toggleX = padX + DpiHelper.Scale(2, scale);
                int toggleW = contentW - DpiHelper.Scale(4, scale);

                chkMinimizeToTray.UpdateDpiScale(scale);
                chkStartWithWindows.UpdateDpiScale(scale);
                chkFlyoutMode.UpdateDpiScale(scale);
                chkMinimizeToTray.SetBounds(toggleX, y, toggleW, toggleH);
                chkStartWithWindows.SetBounds(toggleX, chkMinimizeToTray.Bottom + DpiHelper.Scale(5, scale), toggleW, toggleH);
                chkFlyoutMode.SetBounds(toggleX, chkStartWithWindows.Bottom + DpiHelper.Scale(5, scale), toggleW, toggleH);

                lnkConfigMode.Location = new Point(toggleX + DpiHelper.Scale(2, scale), chkFlyoutMode.Bottom + DpiHelper.Scale(8, scale));

                this.ClientSize = new Size(clientW, lnkConfigMode.Bottom + DpiHelper.Scale(14, scale));
            }
            finally
            {
                this.ResumeLayout(true);
            }

            if (this.IsHandleCreated)
            {
                GraphicsHelpers.ApplyControlTheme(cardContainer.Handle, ThemeState.IsLightTheme);
                this.Invalidate(true);
            }
        }

        private void HandleExternalPowerChange()
        {
            if (this.IsDisposed || isExiting) return;
            timeoutsDirty = true;
            SyncActivePlan(false);
            if (this.Visible && timeoutsDirty)
            {
                RefreshCardTimeouts();
            }
            SyncTrayPowerModeMenu();
        }

        private void HandleExternalThemeChange()
        {
            if (this.IsDisposed || isExiting) return;

            bool currentTheme = ThemeState.CheckWindowsLightTheme();
            if (ThemeState.IsLightTheme != currentTheme)
            {
                ThemeState.IsLightTheme = currentTheme;
                ApplyTheme();
            }
        }

        private void SetTitleBarTheme(bool lightMode)
        {
            if (!this.IsHandleCreated) return;
            GraphicsHelpers.SetTitleBarTheme(this.Handle, lightMode);
        }

        private void StyleContextMenu(ContextMenuStrip menu, bool lightMode, ThemePalette palette)
        {
            if (menu == null) return;
            menu.Renderer = TrayRenderers.Get(lightMode);
            menu.ForeColor = palette.TrayText;
            StyleToolStripItems(menu.Items, palette);
        }

        private void StyleToolStripItems(ToolStripItemCollection items, ThemePalette palette)
        {
            foreach (ToolStripItem toolItem in items)
            {
                ToolStripMenuItem item = toolItem as ToolStripMenuItem;
                if (item != null)
                {
                    item.ForeColor = (item.Text == "Exit") ? ThemePalette.DangerRed : palette.TrayText;
                    if (item.HasDropDownItems)
                    {
                        item.DropDown.BackColor = palette.TrayBackground;
                        item.DropDown.ForeColor = palette.TrayText;
                        StyleToolStripItems(item.DropDownItems, palette);
                    }
                }
            }
        }

        // Applies colors & theme renderers without forcing a redundant PowerManager rescan
        private void ApplyThemeVisuals()
        {
            bool lightMode = ThemeState.IsLightTheme;
            ThemePalette palette = ThemePalette.Current;

            SetTitleBarTheme(lightMode);
            this.BackColor = palette.WindowBackground;

            if (sharedTooltip != null)
            {
                sharedTooltip.ApplyThemeColors();
            }

            if (activeBanner != null && activeBanner.IsHandleCreated)
            {
                activeBanner.Invalidate(true);
            }

            if (lblActiveHeader != null) lblActiveHeader.ForeColor = palette.SectionHeader;
            if (lblSelect != null) lblSelect.ForeColor = palette.SectionHeader;

            if (lnkConfigMode != null)
            {
                lnkConfigMode.LinkColor = palette.CardMetaText;
                lnkConfigMode.ActiveLinkColor = ThemePalette.AccentBlue;
                lnkConfigMode.VisitedLinkColor = palette.CardMetaText;
                lnkConfigMode.ForeColor = palette.CardMetaText;
            }

            if (cardContainer != null && cardContainer.IsHandleCreated)
            {
                GraphicsHelpers.ApplyControlTheme(cardContainer.Handle, lightMode);
            }

            StyleContextMenu(trayMenu, lightMode, palette);
            StyleContextMenu(keepAwakePopupMenu, lightMode, palette);
        }

        // Programmatic Real-Time theme applicator
        private void ApplyTheme()
        {
            ApplyThemeVisuals();

            // Update active banner accent readability for the new Light/Dark theme
            Color activeAccent = ThemePalette.GetPlanAccent(lastActiveGuid, lastResolvedUltimate);
            if (lblActivePlan != null)
            {
                lblActivePlan.ForeColor = ThemePalette.GetReadableBannerAccent(activeAccent);
            }

            if (this.IsHandleCreated)
            {
                this.Invalidate(true);
            }
        }

        // Builds a signature of installed plans so cards & tray menu dynamically rebuild if plans are added/removed/renamed
        private string ComputeSchemeListSignature(List<PowerPlan> plans, Guid resolvedUltimate)
        {
            var sb = new StringBuilder();
            sb.Append(resolvedUltimate.ToString("N"));
            foreach (var p in plans)
            {
                sb.Append('|').Append(p.Guid.ToString("N")).Append('=').Append(p.Name);
            }
            return sb.ToString();
        }

        private void RebuildDynamicPlanCards(List<PowerPlan> plans, Guid resolvedUltimate)
        {
            cardContainer.SuspendLayout();
            try
            {
                foreach (var oldCard in cards)
                {
                    cardContainer.Controls.Remove(oldCard);
                    oldCard.Dispose();
                }
                cards.Clear();

                PowerPlan saverPlan = null;
                PowerPlan balancedPlan = null;
                PowerPlan highPlan = null;
                PowerPlan ultimatePlan = null;
                var customPlans = new List<PowerPlan>();

                foreach (var p in plans)
                {
                    if (p.Guid == PowerManager.PowerSaverGuid) saverPlan = p;
                    else if (p.Guid == PowerManager.BalancedGuid) balancedPlan = p;
                    else if (p.Guid == PowerManager.HighPerformanceGuid) highPlan = p;
                    else if (resolvedUltimate != Guid.Empty && p.Guid == resolvedUltimate) ultimatePlan = p;
                    else customPlans.Add(p);
                }

                customPlans.Sort(delegate(PowerPlan a, PowerPlan b)
                {
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });

                int tabIdx = 2;

                // 1. Installed Standard Plans in canonical order
                if (saverPlan != null)
                {
                    AddStandardCard(PowerManager.PowerSaverGuid, "Power Saver",
                        "Maximizes battery life & energy savings by limiting system performance.",
                        ThemePalette.PlanPowerSaver, "Leaf", tabIdx++);
                }

                if (balancedPlan != null)
                {
                    AddStandardCard(PowerManager.BalancedGuid, "Balanced",
                        "Optimizes energy usage and performance dynamically based on system load.",
                        ThemePalette.PlanBalanced, "Balance", tabIdx++);
                }

                if (highPlan != null)
                {
                    AddStandardCard(PowerManager.HighPerformanceGuid, "High Performance",
                        "Favors raw CPU speed and system responsiveness over energy efficiency.",
                        ThemePalette.PlanHighPerformance, "Bolt", tabIdx++);
                }

                // 2. Always include Ultimate Performance (uses installed GUID or self-heals/unlocks on click)
                AddUltimateCard(ultimatePlan != null ? ultimatePlan.Guid : Guid.Empty, tabIdx++);

                // 3. Dynamic Custom & OEM Power Plans (lazy description load only for non-standard schemes)
                foreach (var custom in customPlans)
                {
                    string rawDesc = !string.IsNullOrEmpty(custom.Description)
                        ? custom.Description
                        : PowerManager.ReadDescription(custom.Guid);
                    string desc = !string.IsNullOrWhiteSpace(rawDesc)
                        ? rawDesc
                        : "Custom or OEM Windows power scheme.";
                    AddStandardCard(custom.Guid, custom.Name, desc, ThemePalette.PlanCustom, "Custom", tabIdx++);
                }

                // Fallback: if enumeration returned nothing on an unusual system, show standard 3 + Ultimate
                if (cards.Count <= 1 && plans.Count == 0)
                {
                    AddStandardCard(PowerManager.PowerSaverGuid, "Power Saver",
                        "Maximizes battery life & energy savings by limiting system performance.",
                        ThemePalette.PlanPowerSaver, "Leaf", tabIdx++);
                    AddStandardCard(PowerManager.BalancedGuid, "Balanced",
                        "Optimizes energy usage and performance dynamically based on system load.",
                        ThemePalette.PlanBalanced, "Balance", tabIdx++);
                    AddStandardCard(PowerManager.HighPerformanceGuid, "High Performance",
                        "Favors raw CPU speed and system responsiveness over energy efficiency.",
                        ThemePalette.PlanHighPerformance, "Bolt", tabIdx++);
                }

                foreach (var card in cards)
                {
                    cardContainer.Controls.Add(card);
                }
            }
            finally
            {
                cardContainer.ResumeLayout(true);
            }

            ApplyDpiLayout(currentDpiScale);
            RebuildTrayMenuItems(resolvedUltimate);
        }

        private void AddStandardCard(Guid guid, string name, string description, Color accent, string iconType, int tabIndex)
        {
            var card = new PowerPlanCard
            {
                PlanGuid = guid,
                PlanName = name,
                Description = description,
                AccentColor = accent,
                IconType = iconType,
                TabIndex = tabIndex,
                SharedTooltip = sharedTooltip
            };
            card.Click += (s, e) => SetActivePlan(card.PlanGuid, card.PlanName);
            card.EditClicked += (s, e) => OpenPlanEditor(card.PlanGuid, card.PlanName, card.IconType, card.AccentColor);
            cards.Add(card);
        }

        private void AddUltimateCard(Guid existingGuid, int tabIndex)
        {
            var cardUltimate = new PowerPlanCard
            {
                PlanGuid = existingGuid,
                PlanName = "Ultimate Performance",
                Description = "Delivers absolute maximum response speeds and raw power for high-end systems.",
                AccentColor = ThemePalette.PlanUltimatePerformance,
                IconType = "Crown",
                TabIndex = tabIndex,
                SharedTooltip = sharedTooltip
            };
            cardUltimate.Click += (s, e) =>
            {
                Guid ultGuid = ResolveOrEnsureUltimatePlan(cardUltimate);
                if (ultGuid != Guid.Empty)
                {
                    SetActivePlan(ultGuid, cardUltimate.PlanName);
                }
            };
            cardUltimate.EditClicked += (s, e) =>
            {
                Guid ultGuid = ResolveOrEnsureUltimatePlan(cardUltimate);
                if (ultGuid != Guid.Empty)
                {
                    OpenPlanEditor(ultGuid, cardUltimate.PlanName, cardUltimate.IconType, cardUltimate.AccentColor);
                }
            };
            cards.Add(cardUltimate);
        }

        private void RefreshCardTimeouts()
        {
            timeoutsDirty = false;
            PowerStatus status = SystemInformation.PowerStatus;
            bool hasBattery = (status.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0;
            bool onBattery = hasBattery && (status.PowerLineStatus == PowerLineStatus.Offline);

            foreach (var card in cards)
            {
                if (card.PlanGuid == Guid.Empty)
                {
                    card.TimeoutSummary = (card.IconType == "Crown")
                        ? "Click to unlock and activate"
                        : "Not available on this PC";
                    continue;
                }

                uint acDisp, dcDisp, acSlp, dcSlp, err;
                if (PowerManager.GetPlanTimeouts(card.PlanGuid, out acDisp, out dcDisp, out acSlp, out dcSlp, out err))
                {
                    uint dispSec = onBattery ? dcDisp : acDisp;
                    uint slpSec = onBattery ? dcSlp : acSlp;
                    string suffix = onBattery ? " (Battery)" : string.Empty;

                    card.TimeoutSummary = string.Format(
                        "Display: {0}  \u00B7  Sleep: {1}{2}",
                        TimeoutOption.FormatCompactDuration(dispSec),
                        TimeoutOption.FormatCompactDuration(slpSec),
                        suffix);
                }
                else
                {
                    card.TimeoutSummary = "Not available on this PC";
                }
            }
        }

        private void ApplyWindowsPowerMode(WindowsPowerMode targetMode)
        {
            // Windows Power Mode overlays take effect on top of the Balanced power scheme
            Guid activeGuid = PowerManager.GetActiveScheme();
            if (activeGuid != PowerManager.BalancedGuid)
            {
                uint switchErr;
                PowerManager.SetActiveScheme(PowerManager.BalancedGuid, out switchErr);
            }

            uint err;
            if (!PowerManager.SetActivePowerMode(targetMode, out err))
            {
                ShowOwnedMessage(
                    "Could not change Windows Power Mode.\n\n" + PowerManager.FormatErrorMessage(err),
                    "Power Mode Error",
                    MessageBoxIcon.Warning);
            }

            SyncActivePlan(true);
            SyncTrayPowerModeMenu();
        }

        private void SyncTrayPowerModeMenu()
        {
            if (!supportsPowerMode || trayPowerModeRoot == null) return;

            WindowsPowerMode mode;
            if (!PowerManager.GetActivePowerMode(out mode)) return;

            Guid activeScheme = PowerManager.GetActiveScheme();
            bool overlaysEffective = (activeScheme == PowerManager.BalancedGuid);

            foreach (ToolStripItem ti in trayPowerModeRoot.DropDownItems)
            {
                ToolStripMenuItem mi = ti as ToolStripMenuItem;
                if (mi != null && mi.Tag is WindowsPowerMode)
                {
                    mi.Checked = overlaysEffective && ((WindowsPowerMode)mi.Tag == mode);
                }
            }
        }

        private void SetupKeepAwakePopupMenu()
        {
            bool lightMode = ThemeState.IsLightTheme;
            ThemePalette palette = ThemePalette.Current;

            keepAwakePopupMenu = new ContextMenuStrip
            {
                Renderer = TrayRenderers.Get(lightMode),
                ShowImageMargin = false
            };
            keepAwakePopupMenu.Font = AppFonts.Regular9;
            keepAwakePopupMenu.Opening += (s, e) => { isPopupMenuOpen = true; };
            keepAwakePopupMenu.Closed += (s, e) => { isPopupMenuOpen = false; };

            AddKeepAwakeMenuItem(keepAwakePopupMenu.Items, "30 minutes", KeepAwakeMode.Minutes30);
            AddKeepAwakeMenuItem(keepAwakePopupMenu.Items, "1 hour", KeepAwakeMode.Hours1);
            AddKeepAwakeMenuItem(keepAwakePopupMenu.Items, "2 hours", KeepAwakeMode.Hours2);
            AddKeepAwakeMenuItem(keepAwakePopupMenu.Items, "Indefinitely", KeepAwakeMode.Indefinite);
            keepAwakePopupMenu.Items.Add(new ToolStripSeparator());
            AddKeepAwakeMenuItem(keepAwakePopupMenu.Items, "Turn Off", KeepAwakeMode.Off);

            StyleContextMenu(keepAwakePopupMenu, lightMode, palette);
        }

        private void AddKeepAwakeMenuItem(ToolStripItemCollection target, string text, KeepAwakeMode mode)
        {
            var item = new ToolStripMenuItem(text)
            {
                Tag = mode,
                ForeColor = ThemePalette.Current.TrayText
            };
            item.Click += (s, e) => keepAwakeManager.SetMode(mode);
            target.Add(item);
        }

        private void ShowKeepAwakeMenu(object sender, EventArgs e)
        {
            if (keepAwakePopupMenu == null || keepAwakePill == null) return;
            UpdateKeepAwakeMenuChecks(keepAwakePopupMenu.Items);
            keepAwakePopupMenu.Show(keepAwakePill, new Point(0, keepAwakePill.Height + 4));
        }

        private void UpdateKeepAwakeMenuChecks(ToolStripItemCollection items)
        {
            if (items == null || keepAwakeManager == null) return;
            foreach (ToolStripItem ti in items)
            {
                ToolStripMenuItem mi = ti as ToolStripMenuItem;
                if (mi != null && mi.Tag is KeepAwakeMode)
                {
                    mi.Checked = ((KeepAwakeMode)mi.Tag == keepAwakeManager.Mode);
                }
            }
        }

        private void UpdateKeepAwakeUI()
        {
            if (keepAwakeManager == null) return;

            if (keepAwakePill != null)
            {
                keepAwakePill.IsActive = keepAwakeManager.IsActive;
                keepAwakePill.LabelText = keepAwakeManager.GetCompactLabel();
                keepAwakePill.SetTooltipText(keepAwakeManager.GetStatusDescription());
            }

            if (trayKeepAwakeRoot != null)
            {
                trayKeepAwakeRoot.Text = keepAwakeManager.IsActive
                    ? string.Format("Keep Awake ({0})", keepAwakeManager.GetCompactLabel())
                    : "Keep Awake";
                UpdateKeepAwakeMenuChecks(trayKeepAwakeRoot.DropDownItems);
            }

            UpdateKeepAwakeMenuChecks(keepAwakePopupMenu != null ? keepAwakePopupMenu.Items : null);
            UpdateTrayTooltip(lblActivePlan != null ? lblActivePlan.Text : string.Empty);
        }

        private PowerPlanCard GetUltimateCard()
        {
            foreach (var card in cards)
            {
                if (card.IconType == "Crown") return card;
            }
            return null;
        }

        private Guid ResolveOrEnsureUltimatePlan(PowerPlanCard cardUltimate)
        {
            if (cardUltimate != null && cardUltimate.PlanGuid != Guid.Empty)
            {
                var plans = PowerManager.GetPowerPlans();
                foreach (var p in plans)
                {
                    if (p.Guid == cardUltimate.PlanGuid) return cardUltimate.PlanGuid;
                }
                cardUltimate.PlanGuid = Guid.Empty;
            }

            uint errorCode;
            Guid ultGuid = PowerManager.EnsureUltimatePerformance(out errorCode);
            if (ultGuid == Guid.Empty)
            {
                ShowOwnedMessage(
                    "Could not unlock or locate the Ultimate Performance power plan.\n\n" + PowerManager.FormatErrorMessage(errorCode),
                    "Power Plan Unavailable",
                    MessageBoxIcon.Warning);
                return Guid.Empty;
            }

            if (cardUltimate != null)
            {
                cardUltimate.PlanGuid = ultGuid;
            }
            return ultGuid;
        }

        private void OpenPlanEditor(Guid planGuid, string planName, string iconType, Color accentColor)
        {
            if (planGuid == Guid.Empty) return;

            PlanSettings settings;
            uint errorCode;
            if (!PowerManager.GetPlanSettings(planGuid, out settings, out errorCode))
            {
                ShowOwnedMessage(
                    string.Format("Could not read settings for \"{0}\".\n\n{1}", planName, PowerManager.FormatErrorMessage(errorCode)),
                    "Cannot Edit Power Plan",
                    MessageBoxIcon.Warning);
                return;
            }

            isModalDialogOpen = true;
            try
            {
                using (EditPlanDialog dlg = new EditPlanDialog(planGuid, planName, iconType, accentColor, settings))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        timeoutsDirty = true;
                        SyncActivePlan(true);
                    }
                }
            }
            finally
            {
                isModalDialogOpen = false;
            }
        }

        private void SetActivePlan(Guid planGuid, string planName)
        {
            if (planGuid == Guid.Empty) return;

            uint errorCode;
            if (PowerManager.SetActiveScheme(planGuid, out errorCode))
            {
                SyncActivePlan(true);
            }
            else
            {
                ShowOwnedMessage(
                    string.Format("Could not switch to \"{0}\".\n\n{1}", planName, PowerManager.FormatErrorMessage(errorCode)),
                    "Power Plan Switch Failed",
                    MessageBoxIcon.Warning);
            }
        }

        private void ShowOwnedMessage(string text, string caption, MessageBoxIcon icon)
        {
            isModalDialogOpen = true;
            try
            {
                IWin32Window owner = this.Visible ? (IWin32Window)this : null;
                MessageBox.Show(owner, text, caption, MessageBoxButtons.OK, icon);
            }
            finally
            {
                isModalDialogOpen = false;
            }
        }

        private void SyncActivePlan(bool forceRedraw)
        {
            if (isSyncing) return;
            isSyncing = true;
            try
            {
                Guid activeGuid = PowerManager.GetActiveScheme();
                var plans = PowerManager.GetPowerPlans(activeGuid);
                Guid resolvedUltimate = PowerManager.FindUltimatePerformanceGuid(plans);

                string listSig = ComputeSchemeListSignature(plans, resolvedUltimate);
                bool listChanged = (listSig != lastSchemeListSignature);
                if (listChanged)
                {
                    lastSchemeListSignature = listSig;
                    RebuildDynamicPlanCards(plans, resolvedUltimate);
                }

                bool schemeStateChanged = listChanged || (activeGuid != lastActiveGuid) || (resolvedUltimate != lastResolvedUltimate);
                if (!forceRedraw && !schemeStateChanged)
                {
                    return;
                }

                lastActiveGuid = activeGuid;
                lastResolvedUltimate = resolvedUltimate;

                bool activeChanged = false;
                foreach (var card in cards)
                {
                    bool shouldBeActive;
                    if (card.IconType == "Crown")
                    {
                        card.PlanGuid = resolvedUltimate;
                        shouldBeActive = (activeGuid == resolvedUltimate && resolvedUltimate != Guid.Empty);
                    }
                    else
                    {
                        shouldBeActive = (card.PlanGuid != Guid.Empty && activeGuid == card.PlanGuid);
                    }

                    if (card.IsActive != shouldBeActive)
                    {
                        card.IsActive = shouldBeActive;
                        activeChanged = true;
                    }
                }

                if (activeChanged || schemeStateChanged || forceRedraw)
                {
                    string activeName = "Unknown Scheme";
                    Color accentColor = ThemePalette.AccentBlue;

                    foreach (var card in cards)
                    {
                        if (card.IsActive)
                        {
                            activeName = card.PlanName;
                            accentColor = card.AccentColor;
                            break;
                        }
                    }

                    if (activeName == "Unknown Scheme")
                    {
                        foreach (var p in plans)
                        {
                            if (p.Guid == activeGuid)
                            {
                                activeName = p.Name;
                                accentColor = ThemePalette.PlanCustom;
                                break;
                            }
                        }
                    }

                    lblActivePlan.Text = activeName;
                    lblActivePlan.ForeColor = ThemePalette.GetReadableBannerAccent(accentColor);

                    UpdateTrayTooltip(activeName);
                    UpdateTrayCheckmarks(activeGuid, resolvedUltimate);
                    UpdateApplicationIcons(activeGuid, resolvedUltimate, forceRedraw);

                    // Skip 16 Win32 timeout reads while hidden in tray; refresh lazily when window is shown
                    if (this.Visible)
                    {
                        RefreshCardTimeouts();
                    }
                    else
                    {
                        timeoutsDirty = true;
                    }

                    SyncTrayPowerModeMenu();
                }
            }
            finally
            {
                isSyncing = false;
            }
        }

        private void UpdateTrayTooltip(string activePlanName)
        {
            if (trayIcon == null) return;
            string awakeSuffix = (keepAwakeManager != null && keepAwakeManager.IsActive) ? " (Awake)" : string.Empty;
            string tooltip = "PowerPlan Switcher \u2014 " + (activePlanName ?? "Unknown") + awakeSuffix;
            if (tooltip.Length > 63)
            {
                int maxNameLen = Math.Max(4, 63 - "PowerPlan Switcher \u2014 ...".Length - awakeSuffix.Length);
                string trimmedName = (activePlanName ?? "Unknown");
                if (trimmedName.Length > maxNameLen) trimmedName = trimmedName.Substring(0, maxNameLen) + "...";
                tooltip = "PowerPlan Switcher \u2014 " + trimmedName + awakeSuffix;
            }
            if (trayIcon.Text != tooltip)
            {
                trayIcon.Text = tooltip;
            }
        }

        private void SetupSystemTray()
        {
            bool lightMode = ThemeState.IsLightTheme;
            ThemePalette palette = ThemePalette.Current;

            trayMenu = new ContextMenuStrip
            {
                Renderer = TrayRenderers.Get(lightMode),
                ShowImageMargin = true
            };
            trayMenu.Font = AppFonts.Regular9;
            trayMenu.ForeColor = palette.TrayText;

            trayIcon = new NotifyIcon
            {
                Icon = this.Icon,
                ContextMenuStrip = trayMenu,
                Text = "PowerPlan Switcher",
                Visible = true
            };

            trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (isFlyoutMode)
                    {
                        // Avoid immediately re-opening a flyout that just auto-dismissed from this very tray click
                        if (this.Visible)
                        {
                            HideToTray();
                            return;
                        }
                        if ((DateTime.UtcNow - lastFlyoutDeactivateUtc).TotalMilliseconds < 350)
                        {
                            return;
                        }
                    }
                    ShowForm();
                }
            };
            trayIcon.DoubleClick += (s, e) =>
            {
                if (!isFlyoutMode) ShowForm();
            };
        }

        private void RebuildTrayMenuItems(Guid resolvedUltimate)
        {
            if (trayMenu == null) return;

            bool lightMode = ThemeState.IsLightTheme;
            ThemePalette palette = ThemePalette.Current;

            trayMenu.SuspendLayout();
            try
            {
                // Explicitly dispose old menu items and submenus before clearing
                if (trayMenu.Items.Count > 0)
                {
                    var oldItems = new List<ToolStripItem>();
                    foreach (ToolStripItem oldItem in trayMenu.Items) oldItems.Add(oldItem);
                    trayMenu.Items.Clear();
                    foreach (ToolStripItem oldItem in oldItems) oldItem.Dispose();
                }

                // 1. Dynamic Power Plan Items (matching current cards, including Custom/OEM)
                foreach (var card in cards)
                {
                    PowerPlanCard capturedCard = card;
                    var item = new ToolStripMenuItem(capturedCard.PlanName)
                    {
                        ForeColor = palette.TrayText,
                        Tag = (capturedCard.IconType == "Crown") ? (object)"ULTIMATE" : (object)capturedCard.PlanGuid,
                        Image = IconCache.GetMenuIcon(
                            capturedCard.IconType == "Crown" ? resolvedUltimate : capturedCard.PlanGuid,
                            capturedCard.IsActive,
                            resolvedUltimate,
                            capturedCard.AccentColor)
                    };
                    item.Click += (s, e) =>
                    {
                        if (capturedCard.IconType == "Crown")
                        {
                            Guid ult = ResolveOrEnsureUltimatePlan(capturedCard);
                            if (ult != Guid.Empty) SetActivePlan(ult, capturedCard.PlanName);
                        }
                        else
                        {
                            SetActivePlan(capturedCard.PlanGuid, capturedCard.PlanName);
                        }
                    };
                    trayMenu.Items.Add(item);
                }

                trayMenu.Items.Add(new ToolStripSeparator());

                // 2. Windows Power Mode Submenu
                trayPowerModeRoot = null;
                if (supportsPowerMode)
                {
                    trayPowerModeRoot = new ToolStripMenuItem("Windows Power Mode")
                    {
                        ForeColor = palette.TrayText
                    };
                    AddPowerModeSubItem(trayPowerModeRoot, "Best Power Efficiency", WindowsPowerMode.Efficiency);
                    AddPowerModeSubItem(trayPowerModeRoot, "Balanced", WindowsPowerMode.Balanced);
                    AddPowerModeSubItem(trayPowerModeRoot, "Best Performance", WindowsPowerMode.Performance);
                    trayMenu.Items.Add(trayPowerModeRoot);
                }

                // 3. Keep Awake Submenu
                trayKeepAwakeRoot = new ToolStripMenuItem("Keep Awake")
                {
                    ForeColor = palette.TrayText
                };
                AddKeepAwakeMenuItem(trayKeepAwakeRoot.DropDownItems, "Off", KeepAwakeMode.Off);
                AddKeepAwakeMenuItem(trayKeepAwakeRoot.DropDownItems, "30 minutes", KeepAwakeMode.Minutes30);
                AddKeepAwakeMenuItem(trayKeepAwakeRoot.DropDownItems, "1 hour", KeepAwakeMode.Hours1);
                AddKeepAwakeMenuItem(trayKeepAwakeRoot.DropDownItems, "2 hours", KeepAwakeMode.Hours2);
                AddKeepAwakeMenuItem(trayKeepAwakeRoot.DropDownItems, "Indefinitely", KeepAwakeMode.Indefinite);
                trayMenu.Items.Add(trayKeepAwakeRoot);

                trayMenu.Items.Add(new ToolStripSeparator());

                // 4. Flyout Mode & Portable Config Toggles
                trayFlyoutItem = new ToolStripMenuItem("Tray Flyout Mode")
                {
                    ForeColor = palette.TrayText,
                    Checked = isFlyoutMode
                };
                trayFlyoutItem.Click += (s, e) =>
                {
                    chkFlyoutMode.Checked = !isFlyoutMode;
                    SetFlyoutMode(chkFlyoutMode.Checked);
                };
                trayMenu.Items.Add(trayFlyoutItem);

                trayPortableConfigItem = new ToolStripMenuItem("Portable Config (JSON)")
                {
                    ForeColor = palette.TrayText,
                    Checked = AppConfig.IsPortableMode
                };
                trayPortableConfigItem.Click += (s, e) => TogglePortableConfigMode();
                trayMenu.Items.Add(trayPortableConfigItem);

                trayMenu.Items.Add(new ToolStripSeparator());

                // 5. Open & Exit
                var itemOpen = new ToolStripMenuItem("Open Switcher")
                {
                    ForeColor = palette.TrayText,
                    Font = AppFonts.Bold9
                };
                itemOpen.Click += (s, e) => ShowForm();
                trayMenu.Items.Add(itemOpen);

                var itemExit = new ToolStripMenuItem("Exit")
                {
                    ForeColor = ThemePalette.DangerRed
                };
                itemExit.Click += (s, e) => ExitApplication();
                trayMenu.Items.Add(itemExit);

                StyleContextMenu(trayMenu, lightMode, palette);
            }
            finally
            {
                trayMenu.ResumeLayout(true);
            }

            UpdateKeepAwakeUI();
            SyncTrayPowerModeMenu();
        }

        private void AddPowerModeSubItem(ToolStripMenuItem parent, string text, WindowsPowerMode mode)
        {
            var item = new ToolStripMenuItem(text)
            {
                Tag = mode,
                ForeColor = ThemePalette.Current.TrayText
            };
            item.Click += (s, e) => ApplyWindowsPowerMode(mode);
            parent.DropDownItems.Add(item);
        }

        private void UpdateTrayCheckmarks(Guid activeGuid, Guid resolvedUltimate)
        {
            if (trayMenu == null) return;

            foreach (ToolStripItem toolItem in trayMenu.Items)
            {
                ToolStripMenuItem item = toolItem as ToolStripMenuItem;
                if (item == null) continue;

                if (item.Tag is Guid)
                {
                    Guid itemGuid = (Guid)item.Tag;
                    bool isActive = (itemGuid == activeGuid);
                    item.Image = IconCache.GetMenuIcon(itemGuid, isActive, resolvedUltimate, ThemePalette.GetPlanAccent(itemGuid, resolvedUltimate));
                }
                else if (item.Tag is string && (string)item.Tag == "ULTIMATE")
                {
                    bool isActive = (resolvedUltimate != Guid.Empty && activeGuid == resolvedUltimate);
                    item.Image = IconCache.GetMenuIcon(resolvedUltimate, isActive, resolvedUltimate, ThemePalette.PlanUltimatePerformance);
                }
            }
        }

        private void SetFlyoutMode(bool enabled)
        {
            isFlyoutMode = enabled;
            AppConfig.SetBool("FlyoutMode", enabled);

            if (trayFlyoutItem != null)
            {
                trayFlyoutItem.Checked = enabled;
            }

            this.TopMost = enabled;
            this.ShowInTaskbar = !enabled;

            if (this.Visible)
            {
                if (enabled)
                {
                    PositionAsFlyout();
                }
                else
                {
                    CenterToScreen();
                }
            }
        }

        private void PositionAsFlyout()
        {
            Screen screen = Screen.FromPoint(Cursor.Position);
            if (screen == null) screen = Screen.PrimaryScreen;

            Rectangle work = screen.WorkingArea;
            Rectangle bounds = screen.Bounds;
            int margin = DpiHelper.Scale(12, currentDpiScale);

            int x;
            int y;

            // Detect taskbar edge (Bottom, Top, Left, Right) from WorkingArea vs Bounds
            if (work.Top > bounds.Top)
            {
                // Taskbar at Top
                x = work.Right - this.Width - margin;
                y = work.Top + margin;
            }
            else if (work.Left > bounds.Left)
            {
                // Taskbar at Left
                x = work.Left + margin;
                y = work.Bottom - this.Height - margin;
            }
            else if (work.Right < bounds.Right)
            {
                // Taskbar at Right
                x = work.Right - this.Width - margin;
                y = work.Bottom - this.Height - margin;
            }
            else
            {
                // Taskbar at Bottom (standard Windows layout)
                x = work.Right - this.Width - margin;
                y = work.Bottom - this.Height - margin;
            }

            // Clamp safely inside WorkingArea
            x = Math.Max(work.Left + margin, Math.Min(x, work.Right - this.Width - margin));
            y = Math.Max(work.Top + margin, Math.Min(y, work.Bottom - this.Height - margin));

            this.StartPosition = FormStartPosition.Manual;
            this.Location = new Point(x, y);
        }

        private void TogglePortableConfigMode()
        {
            try
            {
                if (AppConfig.IsPortableMode)
                {
                    AppConfig.DisablePortableMode();
                }
                else
                {
                    AppConfig.EnablePortableMode();
                }

                UpdateConfigModeLabel();
                if (trayPortableConfigItem != null)
                {
                    trayPortableConfigItem.Checked = AppConfig.IsPortableMode;
                }
            }
            catch (Exception ex)
            {
                ShowOwnedMessage(
                    "Could not switch configuration storage mode:\n\n" + ex.Message,
                    "Configuration Error",
                    MessageBoxIcon.Error);
            }
        }

        private void UpdateConfigModeLabel()
        {
            if (lnkConfigMode == null) return;
            lnkConfigMode.Text = AppConfig.IsPortableMode
                ? "Config: Portable JSON (click to switch to Registry)"
                : "Config: Windows Registry (click for Portable JSON)";
        }

        public void ShowForm()
        {
            this.ShowInTaskbar = !isFlyoutMode;
            this.TopMost = isFlyoutMode;

            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }

            if (isFlyoutMode)
            {
                PositionAsFlyout();
            }

            if (!this.Visible)
            {
                this.Show();
            }
            this.BringToFront();
            this.Activate();
            if (this.IsHandleCreated)
            {
                SetForegroundWindow(this.Handle);
            }
            if (timeoutsDirty)
            {
                RefreshCardTimeouts();
            }
            SyncActivePlan(false);
        }

        private bool pendingWorkingSetTrim = false;

        // Reclaims cold CLR/WinForms startup pages when sitting quietly in the system tray
        public static void TrimBackgroundWorkingSet()
        {
            try
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false);
                SetProcessWorkingSetSize(GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1));
            }
            catch { }
        }

        private void HideToTray()
        {
            this.Hide();
            if (!pendingWorkingSetTrim)
            {
                pendingWorkingSetTrim = true;
                Application.Idle += OnIdleTrimWorkingSet;
            }
        }

        private void OnIdleTrimWorkingSet(object sender, EventArgs e)
        {
            Application.Idle -= OnIdleTrimWorkingSet;
            pendingWorkingSetTrim = false;
            if (!this.Visible && !isExiting)
            {
                TrimBackgroundWorkingSet();
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (isFlyoutMode && this.Visible && !isModalDialogOpen && !isPopupMenuOpen)
            {
                lastFlyoutDeactivateUtc = DateTime.UtcNow;
                HideToTray();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && isFlyoutMode && this.Visible)
            {
                e.Handled = true;
                HideToTray();
                return;
            }
            base.OnKeyDown(e);
        }

        private void UnregisterPowerNotification()
        {
            if (powerNotifyHandle != IntPtr.Zero)
            {
                try { UnregisterPowerSettingNotification(powerNotifyHandle); } catch { }
                powerNotifyHandle = IntPtr.Zero;
            }
        }

        private void CleanupResources()
        {
            if (pendingWorkingSetTrim)
            {
                Application.Idle -= OnIdleTrimWorkingSet;
                pendingWorkingSetTrim = false;
            }
            if (eventWatcher != null)
            {
                eventWatcher.Dispose();
                eventWatcher = null;
            }
            if (keepAwakeManager != null)
            {
                keepAwakeManager.Dispose();
                keepAwakeManager = null;
            }
            UnregisterPowerNotification();
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
                trayIcon = null;
            }
            if (trayMenu != null)
            {
                trayMenu.Dispose();
                trayMenu = null;
            }
            if (keepAwakePopupMenu != null)
            {
                keepAwakePopupMenu.Dispose();
                keepAwakePopupMenu = null;
            }
            if (sharedTooltip != null)
            {
                sharedTooltip.Dispose();
                sharedTooltip = null;
            }
        }

        private void ExitApplication()
        {
            if (isExiting) return;
            isExiting = true;

            CleanupResources();
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CleanupResources();
            }
            base.Dispose(disposing);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && (chkMinimizeToTray.Checked || isFlyoutMode))
            {
                e.Cancel = true;
                HideToTray();
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            ExitApplication();
        }

        private void UpdateApplicationIcons(Guid activeGuid, Guid resolvedUltimate, bool forceSendMessage)
        {
            try
            {
                string pngPath = IconCache.GetIconPathForGuid(activeGuid, resolvedUltimate);
                int traySize = Math.Max(16, SystemInformation.SmallIconSize.Width);

                if (pngPath != null)
                {
                    // Always keep the small system tray icon synced (even when started --minimized)
                    Icon trayPlanIcon = IconCache.GetPlanIcon(pngPath, traySize);
                    if (trayIcon != null && trayPlanIcon != null && !object.ReferenceEquals(trayIcon.Icon, trayPlanIcon))
                    {
                        trayIcon.Icon = trayPlanIcon;
                    }

                    // Defer taskbar icon allocation until window handle actually exists (saves RAM in --minimized tray mode)
                    if (this.IsHandleCreated)
                    {
                        int taskbarSize = Math.Max(48, SystemInformation.IconSize.Width);
                        Icon taskbarIcon = IconCache.GetPlanIcon(pngPath, taskbarSize);
                        if (taskbarIcon != null)
                        {
                            bool iconChanged = !object.ReferenceEquals(this.Icon, taskbarIcon);
                            if (iconChanged)
                            {
                                this.Icon = taskbarIcon;
                            }
                            if (iconChanged || forceSendMessage)
                            {
                                SendMessage(this.Handle, WM_SETICON, (IntPtr)ICON_BIG, taskbarIcon.Handle);
                            }
                        }
                    }
                }
                else
                {
                    Icon defaultIcon = IconCache.GetDefaultAppIcon();
                    if (trayIcon != null && !object.ReferenceEquals(trayIcon.Icon, defaultIcon))
                    {
                        trayIcon.Icon = defaultIcon;
                    }
                    if (this.IsHandleCreated && defaultIcon != null)
                    {
                        bool iconChanged = !object.ReferenceEquals(this.Icon, defaultIcon);
                        if (iconChanged) this.Icon = defaultIcon;
                        if (iconChanged || forceSendMessage)
                        {
                            SendMessage(this.Handle, WM_SETICON, (IntPtr)ICON_BIG, defaultIcon.Handle);
                        }
                    }
                }
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            float handleScale = DpiHelper.GetScaleFactor(this);
            if (Math.Abs(handleScale - currentDpiScale) > 0.01f)
            {
                ApplyDpiLayout(handleScale);
            }

            GraphicsHelpers.ApplyWindowRoundedCorners(this.Handle);
            GraphicsHelpers.ApplyControlTheme(cardContainer.Handle, ThemeState.IsLightTheme);

            try
            {
                UnregisterPowerNotification();
                Guid personalityGuid = GUID_POWERSCHEME_PERSONALITY;
                powerNotifyHandle = RegisterPowerSettingNotification(this.Handle, ref personalityGuid, DEVICE_NOTIFY_WINDOW_HANDLE);
            }
            catch { }

            SetTitleBarTheme(ThemeState.IsLightTheme);

            // Apply deferred taskbar icon and send WM_SETICON once handle exists (no redundant full rescan)
            UpdateApplicationIcons(lastActiveGuid, lastResolvedUltimate, true);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            UnregisterPowerNotification();
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_POWERBROADCAST)
            {
                int wparam = m.WParam.ToInt32();
                if (wparam == PBT_POWERSETTINGCHANGE)
                {
                    HandleExternalPowerChange();
                }
                else if (wparam == PBT_APMPOWERSTATUSCHANGE)
                {
                    if (this.Visible) RefreshCardTimeouts();
                    else timeoutsDirty = true;
                }
            }
            else if (m.Msg == WM_SETTINGCHANGE && m.LParam != IntPtr.Zero)
            {
                string setting = Marshal.PtrToStringUni(m.LParam);
                if (string.Equals(setting, "ImmersiveColorSet", StringComparison.OrdinalIgnoreCase))
                {
                    HandleExternalThemeChange();
                }
            }
            else if (m.Msg == WM_DPICHANGED)
            {
                int newDpi = (int)(m.WParam.ToInt64() & 0xFFFF);
                if (newDpi >= 96)
                {
                    float newScale = newDpi / 96f;
                    if (Math.Abs(newScale - currentDpiScale) > 0.01f)
                    {
                        ApplyDpiLayout(newScale);
                    }
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (isFlyoutMode)
            {
                PositionAsFlyout();
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (this.Visible)
            {
                SetTitleBarTheme(ThemeState.IsLightTheme);
                if (timeoutsDirty) RefreshCardTimeouts();
            }
        }

        private void ToggleStartup(object sender, EventArgs e)
        {
            if (isUpdatingStartupToggle) return;

            bool desiredState = chkStartWithWindows.Checked;
            try
            {
                StartupManager.SetEnabled(desiredState);
            }
            catch (Exception ex)
            {
                isUpdatingStartupToggle = true;
                chkStartWithWindows.Checked = !desiredState;
                isUpdatingStartupToggle = false;

                ShowOwnedMessage("Could not toggle Startup state: " + ex.Message, "Error", MessageBoxIcon.Error);
            }
        }
    }
}
