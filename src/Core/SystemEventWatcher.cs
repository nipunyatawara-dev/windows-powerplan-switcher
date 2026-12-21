using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace PowerPlanSwitcher.Core
{
    // Event-driven kernel registry watcher for instant power scheme and OS theme changes (0% idle CPU, no polling)
    public sealed class SystemEventWatcher : IDisposable
    {
        private static readonly IntPtr HKEY_CURRENT_USER = new IntPtr(unchecked((int)0x80000001));
        private static readonly IntPtr HKEY_LOCAL_MACHINE = new IntPtr(unchecked((int)0x80000002));
        private const int KEY_QUERY_VALUE = 0x0001;
        private const int KEY_NOTIFY = 0x0010;
        private const uint REG_NOTIFY_CHANGE_NAME = 0x00000001;
        private const uint REG_NOTIFY_CHANGE_LAST_SET = 0x00000004;

        private const string PowerSchemesSubKey = @"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes";
        private const string PersonalizeSubKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegOpenKeyEx(IntPtr hKey, string lpSubKey, int ulOptions, int samDesired, out IntPtr phkResult);

        [DllImport("advapi32.dll")]
        private static extern int RegNotifyChangeKeyValue(IntPtr hKey, bool bWatchSubtree, uint dwNotifyFilter, IntPtr hEvent, bool fAsynchronous);

        [DllImport("advapi32.dll")]
        private static extern int RegCloseKey(IntPtr hKey);

        private readonly ManualResetEvent stopEvent = new ManualResetEvent(false);
        private readonly SynchronizationContext uiContext;
        private readonly Action onPowerSchemeChanged;
        private readonly Action onThemeChanged;
        private readonly Thread workerThread;
        private volatile bool disposed = false;
        private int powerDispatchPending = 0;
        private int themeDispatchPending = 0;

        public bool IsWatchingPower { get; private set; }
        public bool IsWatchingTheme { get; private set; }

        public SystemEventWatcher(SynchronizationContext uiContext, Action onPowerSchemeChanged, Action onThemeChanged)
        {
            this.uiContext = uiContext;
            this.onPowerSchemeChanged = onPowerSchemeChanged;
            this.onThemeChanged = onThemeChanged;

            using (var readyEvent = new ManualResetEvent(false))
            {
                workerThread = new Thread(delegate() { WatchLoop(readyEvent); });
                workerThread.IsBackground = true;
                workerThread.Name = "PowerPlanSystemEventWatcher";
                workerThread.Start();
                readyEvent.WaitOne(2000);
            }
        }

        private void WatchLoop(ManualResetEvent readyEvent)
        {
            IntPtr hPowerKey = IntPtr.Zero;
            IntPtr hThemeKey = IntPtr.Zero;

            using (var powerEvent = new AutoResetEvent(false))
            using (var themeEvent = new AutoResetEvent(false))
            {
                try
                {
                    if (RegOpenKeyEx(HKEY_LOCAL_MACHINE, PowerSchemesSubKey, 0, KEY_NOTIFY | KEY_QUERY_VALUE, out hPowerKey) == 0 && hPowerKey != IntPtr.Zero)
                    {
                        if (RegNotifyChangeKeyValue(hPowerKey, false, REG_NOTIFY_CHANGE_LAST_SET | REG_NOTIFY_CHANGE_NAME, powerEvent.SafeWaitHandle.DangerousGetHandle(), true) == 0)
                        {
                            IsWatchingPower = true;
                        }
                    }

                    if (RegOpenKeyEx(HKEY_CURRENT_USER, PersonalizeSubKey, 0, KEY_NOTIFY | KEY_QUERY_VALUE, out hThemeKey) == 0 && hThemeKey != IntPtr.Zero)
                    {
                        if (RegNotifyChangeKeyValue(hThemeKey, false, REG_NOTIFY_CHANGE_LAST_SET, themeEvent.SafeWaitHandle.DangerousGetHandle(), true) == 0)
                        {
                            IsWatchingTheme = true;
                        }
                    }

                    try { readyEvent.Set(); } catch (ObjectDisposedException) { }

                    if (!IsWatchingPower && !IsWatchingTheme)
                    {
                        return;
                    }

                    var handleList = new List<WaitHandle>();
                    handleList.Add(stopEvent);
                    int powerIdx = -1;
                    int themeIdx = -1;
                    if (IsWatchingPower)
                    {
                        powerIdx = handleList.Count;
                        handleList.Add(powerEvent);
                    }
                    if (IsWatchingTheme)
                    {
                        themeIdx = handleList.Count;
                        handleList.Add(themeEvent);
                    }

                    WaitHandle[] handles = handleList.ToArray();

                    while (!disposed)
                    {
                        int signaled = WaitHandle.WaitAny(handles);
                        if (signaled == 0 || disposed)
                        {
                            break;
                        }

                        if (signaled == powerIdx)
                        {
                            if (RegNotifyChangeKeyValue(hPowerKey, false, REG_NOTIFY_CHANGE_LAST_SET | REG_NOTIFY_CHANGE_NAME, powerEvent.SafeWaitHandle.DangerousGetHandle(), true) != 0)
                            {
                                IsWatchingPower = false;
                                break;
                            }
                            DispatchCoalesced(ref powerDispatchPending, onPowerSchemeChanged);
                        }
                        else if (signaled == themeIdx)
                        {
                            if (RegNotifyChangeKeyValue(hThemeKey, false, REG_NOTIFY_CHANGE_LAST_SET, themeEvent.SafeWaitHandle.DangerousGetHandle(), true) != 0)
                            {
                                IsWatchingTheme = false;
                                break;
                            }
                            DispatchCoalesced(ref themeDispatchPending, onThemeChanged);
                        }
                    }
                }
                catch { }
                finally
                {
                    try { readyEvent.Set(); } catch (ObjectDisposedException) { }
                    if (hPowerKey != IntPtr.Zero) RegCloseKey(hPowerKey);
                    if (hThemeKey != IntPtr.Zero) RegCloseKey(hThemeKey);
                }
            }
        }

        private void DispatchCoalesced(ref int pendingFlag, Action callback)
        {
            if (callback == null || uiContext == null || disposed) return;
            if (Interlocked.Exchange(ref pendingFlag, 1) != 0) return;

            bool isPower = (callback == onPowerSchemeChanged);
            try
            {
                uiContext.Post(delegate
                {
                    if (isPower)
                    {
                        Interlocked.Exchange(ref powerDispatchPending, 0);
                    }
                    else
                    {
                        Interlocked.Exchange(ref themeDispatchPending, 0);
                    }

                    if (!disposed)
                    {
                        callback();
                    }
                }, null);
            }
            catch
            {
                if (isPower)
                {
                    Interlocked.Exchange(ref powerDispatchPending, 0);
                }
                else
                {
                    Interlocked.Exchange(ref themeDispatchPending, 0);
                }
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;

            try { stopEvent.Set(); } catch { }
            if (workerThread != null && workerThread.IsAlive && Thread.CurrentThread != workerThread)
            {
                workerThread.Join(1000);
            }
            stopEvent.Dispose();
        }
    }
}
