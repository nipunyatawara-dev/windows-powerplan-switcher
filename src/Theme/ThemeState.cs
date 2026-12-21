using System;
using Microsoft.Win32;

namespace PowerPlanSwitcher.Theme
{
    // Central Theme State Holder
    public static class ThemeState
    {
        public static bool IsLightTheme { get; set; }

        // Checks Windows Registry per-user hive for dark/light mode setting
        public static bool CheckWindowsLightTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val != null)
                        {
                            return Convert.ToInt32(val) == 1;
                        }
                    }
                }
            }
            catch { }
            return false; // Default to dark mode on error/older Windows versions
        }
    }
}
