using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using PowerPlanSwitcher.Theme;
using PowerPlanSwitcher.UI;

namespace PowerPlanSwitcher
{
    // Application Entry Point & Single-Instance Coordinator
    public static class Program
    {
        // Preserved mutex name for single-instance compatibility across v1.x releases
        private const string SingleInstanceMutexName = @"Local\PowerModeSwitcherSingleInstance";
        private const string ActivateInstanceEventName = @"Local\PowerPlanSwitcherActivateEvent";
        private const int ASFW_ANY = -1;

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int dwProcessId);

        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool startMinimized = false;
            foreach (string arg in args)
            {
                if (arg != null)
                {
                    string cleaned = arg.Trim().ToLower().Replace("\"", "");
                    if (cleaned == "--minimized" || cleaned == "-m")
                    {
                        startMinimized = true;
                        break;
                    }
                }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    if (!startMinimized)
                    {
                        try
                        {
                            AllowSetForegroundWindow(ASFW_ANY);
                            using (var existingEvent = EventWaitHandle.OpenExisting(ActivateInstanceEventName))
                            {
                                existingEvent.Set();
                                return;
                            }
                        }
                        catch
                        {
                            MessageBox.Show(
                                "PowerPlan Switcher is already running in your system tray!",
                                "PowerPlan Switcher",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                    }
                    return;
                }

                using (var activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateInstanceEventName))
                using (var exitEvent = new ManualResetEvent(false))
                {
                    MainWindow mainWin = new MainWindow();

                    SynchronizationContext uiContext = SynchronizationContext.Current;
                    if (uiContext == null)
                    {
                        uiContext = new WindowsFormsSynchronizationContext();
                        SynchronizationContext.SetSynchronizationContext(uiContext);
                    }

                    var activationThread = new Thread(delegate()
                    {
                        WaitHandle[] handles = new WaitHandle[] { exitEvent, activateEvent };
                        while (true)
                        {
                            int signaled = WaitHandle.WaitAny(handles);
                            if (signaled == 0)
                            {
                                break;
                            }
                            if (signaled == 1)
                            {
                                uiContext.Post(delegate
                                {
                                    if (!mainWin.IsDisposed)
                                    {
                                        mainWin.ShowForm();
                                    }
                                }, null);
                            }
                        }
                    });
                    activationThread.IsBackground = true;
                    activationThread.Start();

                    try
                    {
                        if (startMinimized)
                        {
                            mainWin.WindowState = FormWindowState.Minimized;
                            mainWin.ShowInTaskbar = false;
                            MainWindow.TrimBackgroundWorkingSet();
                            Application.Run();
                        }
                        else
                        {
                            Application.Run(mainWin);
                        }
                    }
                    finally
                    {
                        exitEvent.Set();
                        if (!mainWin.IsDisposed)
                        {
                            mainWin.Dispose();
                        }
                        IconCache.DisposeAll();
                        AppFonts.DisposeAll();
                    }
                }
            }
        }
    }
}
