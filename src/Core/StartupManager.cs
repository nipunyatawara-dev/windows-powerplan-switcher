using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PowerPlanSwitcher.Core
{
    // Startup Registry utilities (HKCU, no administrator privileges required)
    public static class StartupManager
    {
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "PowerPlanSwitcher";
        private const string LegacyValueName = "PowerModeSwitcher";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                {
                    if (key != null)
                    {
                        string exePath = Application.ExecutablePath;
                        string currentVal = key.GetValue(ValueName) as string;
                        if (currentVal != null && currentVal.IndexOf(exePath, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }

                        string legacyVal = key.GetValue(LegacyValueName) as string;
                        if (legacyVal != null && legacyVal.IndexOf(exePath, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }

            return false;
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("Unable to open the Windows startup registry key.");
                }

                if (enabled)
                {
                    // Launch minimized to system tray and clean up any legacy v1.x Run entry
                    key.SetValue(ValueName, "\"" + Application.ExecutablePath + "\" --minimized");
                    key.DeleteValue(LegacyValueName, false);
                }
                else
                {
                    key.DeleteValue(ValueName, false);
                    key.DeleteValue(LegacyValueName, false);
                }
            }
        }
    }
}
