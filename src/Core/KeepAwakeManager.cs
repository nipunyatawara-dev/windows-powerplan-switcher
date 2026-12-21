using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PowerPlanSwitcher.Core
{
    public enum KeepAwakeMode
    {
        Off = 0,
        Minutes30 = 30,
        Hours1 = 60,
        Hours2 = 120,
        Indefinite = -1
    }

    // Lightweight Caffeine / Keep-Awake manager using Win32 SetThreadExecutionState (0 idle CPU unless timed)
    public sealed class KeepAwakeManager : IDisposable
    {
        private const uint ES_SYSTEM_REQUIRED = 0x00000001;
        private const uint ES_DISPLAY_REQUIRED = 0x00000002;
        private const uint ES_CONTINUOUS = 0x80000000;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint SetThreadExecutionState(uint esFlags);

        private KeepAwakeMode currentMode = KeepAwakeMode.Off;
        private DateTime? expiresUtc = null;
        private Timer countdownTimer;
        private int lastReportedMinute = -1;
        private bool disposed = false;

        public event EventHandler StateChanged;

        public KeepAwakeMode Mode
        {
            get { return currentMode; }
        }

        public bool IsActive
        {
            get { return currentMode != KeepAwakeMode.Off; }
        }

        public TimeSpan? Remaining
        {
            get
            {
                if (!expiresUtc.HasValue) return null;
                TimeSpan rem = expiresUtc.Value - DateTime.UtcNow;
                return rem > TimeSpan.Zero ? rem : TimeSpan.Zero;
            }
        }

        public void SetMode(KeepAwakeMode mode)
        {
            if (disposed) return;

            currentMode = mode;
            lastReportedMinute = -1;

            if (mode == KeepAwakeMode.Off)
            {
                expiresUtc = null;
                StopTimer();
                SetThreadExecutionState(ES_CONTINUOUS);
            }
            else
            {
                SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);

                if (mode == KeepAwakeMode.Indefinite)
                {
                    expiresUtc = null;
                    StopTimer();
                }
                else
                {
                    int minutes = (int)mode;
                    expiresUtc = DateTime.UtcNow.AddMinutes(minutes);
                    StartTimer();
                }
            }

            RaiseStateChanged();
        }

        public void Toggle()
        {
            if (IsActive)
            {
                SetMode(KeepAwakeMode.Off);
            }
            else
            {
                SetMode(KeepAwakeMode.Indefinite);
            }
        }

        public string GetCompactLabel()
        {
            if (currentMode == KeepAwakeMode.Off)
            {
                return "Keep Awake";
            }
            if (currentMode == KeepAwakeMode.Indefinite)
            {
                return "Awake";
            }

            TimeSpan? rem = Remaining;
            if (!rem.HasValue || rem.Value <= TimeSpan.Zero)
            {
                return "Awake";
            }

            int totalMins = (int)Math.Ceiling(rem.Value.TotalMinutes);
            if (totalMins >= 60)
            {
                int hrs = totalMins / 60;
                int mins = totalMins % 60;
                return mins > 0
                    ? string.Format("{0}h {1}m", hrs, mins)
                    : string.Format("{0}h", hrs);
            }
            return string.Format("{0}m", Math.Max(1, totalMins));
        }

        public string GetStatusDescription()
        {
            if (currentMode == KeepAwakeMode.Off)
            {
                return "Keep Awake: Off (click to prevent display & sleep; right-click for timer)";
            }
            if (currentMode == KeepAwakeMode.Indefinite)
            {
                return "Keep Awake: Active indefinitely (display & sleep prevented)";
            }

            TimeSpan? rem = Remaining;
            int totalMins = rem.HasValue ? Math.Max(1, (int)Math.Ceiling(rem.Value.TotalMinutes)) : 0;
            return string.Format("Keep Awake: Active ({0} remaining)", TimeoutOption.FormatDuration((uint)(totalMins * 60)));
        }

        private void StartTimer()
        {
            if (countdownTimer == null)
            {
                countdownTimer = new Timer();
                countdownTimer.Tick += OnCountdownTick;
            }
            ScheduleNextMinuteBoundary();
        }

        private void ScheduleNextMinuteBoundary()
        {
            if (countdownTimer == null || !expiresUtc.HasValue) return;

            double remainingMs = (expiresUtc.Value - DateTime.UtcNow).TotalMilliseconds;
            if (remainingMs <= 0)
            {
                SetMode(KeepAwakeMode.Off);
                return;
            }

            // Sleep until the exact next minute boundary (or exact expiry), cutting timer wakeups by ~98%
            double modMs = remainingMs % 60000.0;
            double nextIntervalMs = (modMs > 200.0) ? (modMs + 50.0) : Math.Min(remainingMs, 60050.0);
            int interval = (int)Math.Ceiling(Math.Max(250.0, Math.Min(nextIntervalMs, 60050.0)));

            countdownTimer.Stop();
            countdownTimer.Interval = interval;
            countdownTimer.Start();
        }

        private void StopTimer()
        {
            if (countdownTimer != null && countdownTimer.Enabled)
            {
                countdownTimer.Stop();
            }
        }

        private void OnCountdownTick(object sender, EventArgs e)
        {
            if (!expiresUtc.HasValue)
            {
                StopTimer();
                return;
            }

            TimeSpan rem = expiresUtc.Value - DateTime.UtcNow;
            if (rem <= TimeSpan.Zero)
            {
                SetMode(KeepAwakeMode.Off);
                return;
            }

            // Re-assert execution state once per minute and update displayed countdown
            int displayMin = (int)Math.Ceiling(rem.TotalMinutes);
            if (displayMin != lastReportedMinute)
            {
                lastReportedMinute = displayMin;
                SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);
                RaiseStateChanged();
            }

            ScheduleNextMinuteBoundary();
        }

        private void RaiseStateChanged()
        {
            var handler = StateChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;

            StopTimer();
            if (countdownTimer != null)
            {
                countdownTimer.Dispose();
                countdownTimer = null;
            }

            if (currentMode != KeepAwakeMode.Off)
            {
                currentMode = KeepAwakeMode.Off;
                expiresUtc = null;
                try { SetThreadExecutionState(ES_CONTINUOUS); } catch { }
            }
        }
    }
}
