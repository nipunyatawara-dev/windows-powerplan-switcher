using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PowerPlanSwitcher.Core
{
    // High-performance native Win32 Power APIs (powrprof.dll) including Power Mode Overlays & Advanced Settings
    public static class PowerManager
    {
        private const uint ERROR_SUCCESS = 0;
        private const uint ERROR_FILE_NOT_FOUND = 2;
        private const uint ERROR_ACCESS_DENIED = 5;
        private const uint ERROR_INVALID_PARAMETER = 87;
        private const uint ERROR_MORE_DATA = 234;
        private const uint ERROR_NO_MORE_ITEMS = 259;
        private const uint ACCESS_SCHEME = 16;

        private const string UltimateGuidConfigKey = "UltimatePerformanceGuid";
        private const string PowerSchemesRegistryPath = @"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes";

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, ref Guid ActivePolicyGuid);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerEnumerate(IntPtr RootPowerKey, IntPtr SchemeGuid, IntPtr SubGroupOfPowerSettingsGuid, uint AccessFlags, uint Index, IntPtr Buffer, ref uint BufferSize);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerReadFriendlyName(IntPtr RootPowerKey, ref Guid SchemeGuid, IntPtr SubGroupOfPowerSettingsGuid, IntPtr PowerSettingGuid, IntPtr Buffer, ref uint BufferSize);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerReadDescription(IntPtr RootPowerKey, ref Guid SchemeGuid, IntPtr SubGroupOfPowerSettingsGuid, IntPtr PowerSettingGuid, IntPtr Buffer, ref uint BufferSize);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerDuplicateScheme(IntPtr RootPowerKey, ref Guid SourceSchemeGuid, ref IntPtr DestinationSchemeGuid);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerReadACValueIndex(IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid, ref Guid PowerSettingGuid, out uint AcValueIndex);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerReadDCValueIndex(IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid, ref Guid PowerSettingGuid, out uint DcValueIndex);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerReadACDefaultIndex(IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid, ref Guid PowerSettingGuid, out uint AcDefaultIndex);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerReadDCDefaultIndex(IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid, ref Guid PowerSettingGuid, out uint DcDefaultIndex);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerWriteACValueIndex(IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid, ref Guid PowerSettingGuid, uint AcValueIndex);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        private static extern uint PowerWriteDCValueIndex(IntPtr RootPowerKey, ref Guid SchemeGuid, ref Guid SubGroupOfPowerSettingsGuid, ref Guid PowerSettingGuid, uint DcValueIndex);

        // Windows 10 1709+ / Windows 11 Power Mode (Overlay Scheme) APIs
        [DllImport("powrprof.dll")]
        private static extern uint PowerGetEffectiveOverlayScheme(out Guid EffectiveOverlayGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetActualOverlayScheme(out Guid ActualOverlayGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerSetActiveOverlayScheme(Guid OverlaySchemeGuid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr LocalFree(IntPtr hMem);

        // Standard Power Plan GUIDs (defined by Windows)
        public static readonly Guid PowerSaverGuid = new Guid("a1841308-3541-4fab-bc81-f71556f20b4a");
        public static readonly Guid BalancedGuid = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
        public static readonly Guid HighPerformanceGuid = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
        public static readonly Guid UltimatePerformanceGuid = new Guid("e9a42b02-d5df-448d-aa00-03f14749eb61");

        // Windows 10/11 Power Mode Overlay GUIDs
        public static readonly Guid OverlayEfficiencyGuid = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");
        public static readonly Guid OverlayBalancedGuid = Guid.Empty;
        public static readonly Guid OverlayBetterPerformanceGuid = new Guid("3af9b8d9-7c97-431d-ad78-34a8bfea439f");
        public static readonly Guid OverlayBestPerformanceGuid = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");

        // Power Setting Subgroups & Setting GUIDs
        public static readonly Guid VideoSubgroupGuid = new Guid("7516b95f-f776-4464-8c53-06167f40cc99");
        public static readonly Guid VideoIdleGuid = new Guid("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e");

        public static readonly Guid SleepSubgroupGuid = new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20");
        public static readonly Guid StandbyIdleGuid = new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da");
        public static readonly Guid HibernateIdleGuid = new Guid("9d7815a6-7ee4-497e-8888-515a05f02364");

        public static readonly Guid ProcessorSubgroupGuid = new Guid("54533251-82be-4824-96c1-47b60b740d00");
        public static readonly Guid MinProcessorStateGuid = new Guid("893dee8e-2bef-41e0-89c6-b55d0929964c");
        public static readonly Guid MaxProcessorStateGuid = new Guid("bc5038f7-23e0-4960-96da-33abaf5935ec");

        public static readonly Guid PowerButtonsSubgroupGuid = new Guid("4f971e89-eebd-4455-a8de-9e59040e7347");
        public static readonly Guid LidCloseActionGuid = new Guid("5ca83367-6e45-459f-a27b-476b1d01c936");

        private static bool? powerModeSupportedCache;

        // Formats a Win32 power API error code into a clear, actionable message
        public static string FormatErrorMessage(uint errorCode)
        {
            if (errorCode == ERROR_FILE_NOT_FOUND || errorCode == ERROR_INVALID_PARAMETER)
            {
                return "This power plan is not available on this PC (for example, Windows Modern Standby systems may hide legacy power plans).";
            }
            if (errorCode == ERROR_ACCESS_DENIED)
            {
                return "Access was denied by Windows. Your system administrator or Group Policy may restrict power plan changes.";
            }

            try
            {
                string win32Msg = new Win32Exception((int)errorCode).Message;
                return string.Format("{0} (Error 0x{1:X8})", win32Msg, errorCode);
            }
            catch
            {
                return string.Format("Windows returned error code 0x{0:X8}.", errorCode);
            }
        }

        // Returns true if Windows 10/11 Power Mode Overlay APIs are available on this OS build
        public static bool IsPowerModeSupported()
        {
            if (powerModeSupportedCache.HasValue)
            {
                return powerModeSupportedCache.Value;
            }

            try
            {
                Guid guid;
                uint res = PowerGetEffectiveOverlayScheme(out guid);
                powerModeSupportedCache = (res == ERROR_SUCCESS);
            }
            catch
            {
                powerModeSupportedCache = false;
            }

            return powerModeSupportedCache.Value;
        }

        public static bool GetActivePowerMode(out WindowsPowerMode mode)
        {
            mode = WindowsPowerMode.Balanced;
            if (!IsPowerModeSupported()) return false;

            try
            {
                Guid overlayGuid;
                uint res = PowerGetActualOverlayScheme(out overlayGuid);
                if (res != ERROR_SUCCESS)
                {
                    res = PowerGetEffectiveOverlayScheme(out overlayGuid);
                }
                if (res != ERROR_SUCCESS) return false;

                if (overlayGuid == OverlayEfficiencyGuid)
                {
                    mode = WindowsPowerMode.Efficiency;
                }
                else if (overlayGuid == OverlayBestPerformanceGuid || overlayGuid == OverlayBetterPerformanceGuid)
                {
                    mode = WindowsPowerMode.Performance;
                }
                else
                {
                    mode = WindowsPowerMode.Balanced;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool SetActivePowerMode(WindowsPowerMode mode, out uint errorCode)
        {
            if (!IsPowerModeSupported())
            {
                errorCode = ERROR_INVALID_PARAMETER;
                return false;
            }

            Guid targetGuid = OverlayBalancedGuid;
            if (mode == WindowsPowerMode.Efficiency) targetGuid = OverlayEfficiencyGuid;
            else if (mode == WindowsPowerMode.Performance) targetGuid = OverlayBestPerformanceGuid;

            try
            {
                errorCode = PowerSetActiveOverlayScheme(targetGuid);
                return errorCode == ERROR_SUCCESS;
            }
            catch
            {
                errorCode = ERROR_INVALID_PARAMETER;
                return false;
            }
        }

        // Returns the Guid of the currently active Windows Power Scheme
        public static Guid GetActiveScheme()
        {
            IntPtr activeGuidPtr;
            uint result = PowerGetActiveScheme(IntPtr.Zero, out activeGuidPtr);
            if (result == ERROR_SUCCESS && activeGuidPtr != IntPtr.Zero)
            {
                Guid activeGuid = (Guid)Marshal.PtrToStructure(activeGuidPtr, typeof(Guid));
                LocalFree(activeGuidPtr);
                return activeGuid;
            }
            return Guid.Empty;
        }

        // Sets the active Windows Power Scheme and reports any Win32 error code
        public static bool SetActiveScheme(Guid schemeGuid, out uint errorCode)
        {
            if (schemeGuid == Guid.Empty)
            {
                errorCode = ERROR_FILE_NOT_FOUND;
                return false;
            }

            errorCode = PowerSetActiveScheme(IntPtr.Zero, ref schemeGuid);
            return errorCode == ERROR_SUCCESS;
        }

        // Reads display and sleep timeouts (in seconds) for a given power scheme
        public static bool GetPlanTimeouts(Guid schemeGuid, out uint acDisplay, out uint dcDisplay, out uint acSleep, out uint dcSleep, out uint errorCode)
        {
            acDisplay = 0;
            dcDisplay = 0;
            acSleep = 0;
            dcSleep = 0;

            if (schemeGuid == Guid.Empty)
            {
                errorCode = ERROR_FILE_NOT_FOUND;
                return false;
            }

            Guid subVideo = VideoSubgroupGuid;
            Guid setVideo = VideoIdleGuid;
            Guid subSleep = SleepSubgroupGuid;
            Guid setSleep = StandbyIdleGuid;

            uint res = PowerReadACValueIndex(IntPtr.Zero, ref schemeGuid, ref subVideo, ref setVideo, out acDisplay);
            if (res != ERROR_SUCCESS) { errorCode = res; return false; }

            res = PowerReadDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subVideo, ref setVideo, out dcDisplay);
            if (res != ERROR_SUCCESS) { errorCode = res; return false; }

            res = PowerReadACValueIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setSleep, out acSleep);
            if (res != ERROR_SUCCESS) { errorCode = res; return false; }

            res = PowerReadDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setSleep, out dcSleep);
            if (res != ERROR_SUCCESS) { errorCode = res; return false; }

            errorCode = ERROR_SUCCESS;
            return true;
        }

        // Reads comprehensive editable plan settings (Display, Sleep, Hibernate, CPU Min/Max, Lid Action)
        public static bool GetPlanSettings(Guid schemeGuid, out PlanSettings settings, out uint errorCode)
        {
            settings = new PlanSettings();
            uint acDisp, dcDisp, acSlp, dcSlp;
            if (!GetPlanTimeouts(schemeGuid, out acDisp, out dcDisp, out acSlp, out dcSlp, out errorCode))
            {
                return false;
            }

            settings.AcDisplaySeconds = acDisp;
            settings.DcDisplaySeconds = dcDisp;
            settings.AcSleepSeconds = acSlp;
            settings.DcSleepSeconds = dcSlp;

            // Optional: Hibernate timeout
            Guid subSleep = SleepSubgroupGuid;
            Guid setHib = HibernateIdleGuid;
            uint acHib, dcHib;
            if (PowerReadACValueIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setHib, out acHib) == ERROR_SUCCESS &&
                PowerReadDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setHib, out dcHib) == ERROR_SUCCESS)
            {
                settings.HasHibernate = true;
                settings.AcHibernateSeconds = acHib;
                settings.DcHibernateSeconds = dcHib;
            }

            // Optional: CPU Min / Max Processor State (0..100%)
            Guid subProc = ProcessorSubgroupGuid;
            Guid setMinCpu = MinProcessorStateGuid;
            Guid setMaxCpu = MaxProcessorStateGuid;
            uint acMin, dcMin, acMax, dcMax;
            if (PowerReadACValueIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMinCpu, out acMin) == ERROR_SUCCESS &&
                PowerReadDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMinCpu, out dcMin) == ERROR_SUCCESS &&
                PowerReadACValueIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMaxCpu, out acMax) == ERROR_SUCCESS &&
                PowerReadDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMaxCpu, out dcMax) == ERROR_SUCCESS)
            {
                settings.HasProcessorState = true;
                settings.AcMinCpuPercent = Math.Min(100u, acMin);
                settings.DcMinCpuPercent = Math.Min(100u, dcMin);
                settings.AcMaxCpuPercent = Math.Min(100u, acMax);
                settings.DcMaxCpuPercent = Math.Min(100u, dcMax);
            }

            // Optional: Lid close action
            Guid subBtn = PowerButtonsSubgroupGuid;
            Guid setLid = LidCloseActionGuid;
            uint acLid, dcLid;
            if (PowerReadACValueIndex(IntPtr.Zero, ref schemeGuid, ref subBtn, ref setLid, out acLid) == ERROR_SUCCESS &&
                PowerReadDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subBtn, ref setLid, out dcLid) == ERROR_SUCCESS)
            {
                settings.HasLidAction = true;
                settings.AcLidAction = acLid;
                settings.DcLidAction = dcLid;
            }

            errorCode = ERROR_SUCCESS;
            return true;
        }

        // Reads Windows factory default indices for a scheme using PowerReadACDefaultIndex / PowerReadDCDefaultIndex
        public static bool GetDefaultPlanSettings(Guid schemeGuid, out PlanSettings defaults)
        {
            defaults = new PlanSettings();
            if (schemeGuid == Guid.Empty) return false;

            Guid subVideo = VideoSubgroupGuid;
            Guid setVideo = VideoIdleGuid;
            Guid subSleep = SleepSubgroupGuid;
            Guid setSleep = StandbyIdleGuid;
            Guid setHib = HibernateIdleGuid;
            Guid subProc = ProcessorSubgroupGuid;
            Guid setMinCpu = MinProcessorStateGuid;
            Guid setMaxCpu = MaxProcessorStateGuid;
            Guid subBtn = PowerButtonsSubgroupGuid;
            Guid setLid = LidCloseActionGuid;

            uint v1, v2, v3, v4;
            if (PowerReadACDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subVideo, ref setVideo, out v1) != ERROR_SUCCESS ||
                PowerReadDCDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subVideo, ref setVideo, out v2) != ERROR_SUCCESS ||
                PowerReadACDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setSleep, out v3) != ERROR_SUCCESS ||
                PowerReadDCDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setSleep, out v4) != ERROR_SUCCESS)
            {
                return false;
            }

            defaults.AcDisplaySeconds = v1;
            defaults.DcDisplaySeconds = v2;
            defaults.AcSleepSeconds = v3;
            defaults.DcSleepSeconds = v4;

            if (PowerReadACDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setHib, out v1) == ERROR_SUCCESS &&
                PowerReadDCDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setHib, out v2) == ERROR_SUCCESS)
            {
                defaults.HasHibernate = true;
                defaults.AcHibernateSeconds = v1;
                defaults.DcHibernateSeconds = v2;
            }

            if (PowerReadACDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMinCpu, out v1) == ERROR_SUCCESS &&
                PowerReadDCDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMinCpu, out v2) == ERROR_SUCCESS &&
                PowerReadACDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMaxCpu, out v3) == ERROR_SUCCESS &&
                PowerReadDCDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMaxCpu, out v4) == ERROR_SUCCESS)
            {
                defaults.HasProcessorState = true;
                defaults.AcMinCpuPercent = Math.Min(100u, v1);
                defaults.DcMinCpuPercent = Math.Min(100u, v2);
                defaults.AcMaxCpuPercent = Math.Min(100u, v3);
                defaults.DcMaxCpuPercent = Math.Min(100u, v4);
            }

            if (PowerReadACDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subBtn, ref setLid, out v1) == ERROR_SUCCESS &&
                PowerReadDCDefaultIndex(IntPtr.Zero, ref schemeGuid, ref subBtn, ref setLid, out v2) == ERROR_SUCCESS)
            {
                defaults.HasLidAction = true;
                defaults.AcLidAction = v1;
                defaults.DcLidAction = v2;
            }

            return true;
        }

        // Writes display, sleep, and optional advanced settings to a power scheme and re-applies if active
        public static bool SetPlanSettings(Guid schemeGuid, PlanSettings settings, out uint errorCode)
        {
            if (schemeGuid == Guid.Empty || settings == null)
            {
                errorCode = ERROR_FILE_NOT_FOUND;
                return false;
            }

            Guid subVideo = VideoSubgroupGuid;
            Guid setVideo = VideoIdleGuid;
            Guid subSleep = SleepSubgroupGuid;
            Guid setSleep = StandbyIdleGuid;

            uint res = PowerWriteACValueIndex(IntPtr.Zero, ref schemeGuid, ref subVideo, ref setVideo, settings.AcDisplaySeconds);
            if (res != ERROR_SUCCESS) { errorCode = res; return false; }

            res = PowerWriteDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subVideo, ref setVideo, settings.DcDisplaySeconds);
            if (res != ERROR_SUCCESS) { errorCode = res; return false; }

            res = PowerWriteACValueIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setSleep, settings.AcSleepSeconds);
            if (res != ERROR_SUCCESS) { errorCode = res; return false; }

            res = PowerWriteDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setSleep, settings.DcSleepSeconds);
            if (res != ERROR_SUCCESS) { errorCode = res; return false; }

            if (settings.HasHibernate)
            {
                Guid setHib = HibernateIdleGuid;
                res = PowerWriteACValueIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setHib, settings.AcHibernateSeconds);
                if (res != ERROR_SUCCESS) { errorCode = res; return false; }
                res = PowerWriteDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subSleep, ref setHib, settings.DcHibernateSeconds);
                if (res != ERROR_SUCCESS) { errorCode = res; return false; }
            }

            if (settings.HasProcessorState)
            {
                Guid subProc = ProcessorSubgroupGuid;
                Guid setMinCpu = MinProcessorStateGuid;
                Guid setMaxCpu = MaxProcessorStateGuid;

                uint acMax = Math.Min(100u, settings.AcMaxCpuPercent);
                uint acMin = Math.Min(acMax, settings.AcMinCpuPercent);
                uint dcMax = Math.Min(100u, settings.DcMaxCpuPercent);
                uint dcMin = Math.Min(dcMax, settings.DcMinCpuPercent);

                res = PowerWriteACValueIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMinCpu, acMin);
                if (res != ERROR_SUCCESS) { errorCode = res; return false; }
                res = PowerWriteDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMinCpu, dcMin);
                if (res != ERROR_SUCCESS) { errorCode = res; return false; }
                res = PowerWriteACValueIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMaxCpu, acMax);
                if (res != ERROR_SUCCESS) { errorCode = res; return false; }
                res = PowerWriteDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subProc, ref setMaxCpu, dcMax);
                if (res != ERROR_SUCCESS) { errorCode = res; return false; }
            }

            if (settings.HasLidAction)
            {
                Guid subBtn = PowerButtonsSubgroupGuid;
                Guid setLid = LidCloseActionGuid;
                res = PowerWriteACValueIndex(IntPtr.Zero, ref schemeGuid, ref subBtn, ref setLid, settings.AcLidAction);
                if (res != ERROR_SUCCESS) { errorCode = res; return false; }
                res = PowerWriteDCValueIndex(IntPtr.Zero, ref schemeGuid, ref subBtn, ref setLid, settings.DcLidAction);
                if (res != ERROR_SUCCESS) { errorCode = res; return false; }
            }

            // If modifying the currently active scheme, re-apply it so Windows immediately activates changes
            Guid activeGuid = GetActiveScheme();
            if (activeGuid == schemeGuid)
            {
                res = PowerSetActiveScheme(IntPtr.Zero, ref schemeGuid);
                if (res != ERROR_SUCCESS) { errorCode = res; return false; }
            }

            errorCode = ERROR_SUCCESS;
            return true;
        }

        // Reads the OS-localized friendly name of a power scheme via powrprof.dll
        public static string ReadFriendlyName(Guid schemeGuid)
        {
            if (schemeGuid == Guid.Empty) return null;

            uint bufferSize = 0;
            uint res = PowerReadFriendlyName(IntPtr.Zero, ref schemeGuid, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, ref bufferSize);
            if ((res != ERROR_SUCCESS && res != ERROR_MORE_DATA) || bufferSize == 0)
            {
                return null;
            }

            IntPtr buffer = Marshal.AllocHGlobal((int)bufferSize);
            try
            {
                res = PowerReadFriendlyName(IntPtr.Zero, ref schemeGuid, IntPtr.Zero, IntPtr.Zero, buffer, ref bufferSize);
                if (res == ERROR_SUCCESS)
                {
                    return Marshal.PtrToStringUni(buffer);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }

            return null;
        }

        // Reads the OS-localized description of a power scheme via powrprof.dll
        public static string ReadDescription(Guid schemeGuid)
        {
            if (schemeGuid == Guid.Empty) return null;

            uint bufferSize = 0;
            uint res = PowerReadDescription(IntPtr.Zero, ref schemeGuid, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, ref bufferSize);
            if ((res != ERROR_SUCCESS && res != ERROR_MORE_DATA) || bufferSize == 0)
            {
                return null;
            }

            IntPtr buffer = Marshal.AllocHGlobal((int)bufferSize);
            try
            {
                res = PowerReadDescription(IntPtr.Zero, ref schemeGuid, IntPtr.Zero, IntPtr.Zero, buffer, ref bufferSize);
                if (res == ERROR_SUCCESS)
                {
                    return Marshal.PtrToStringUni(buffer);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }

            return null;
        }

        // Enumerates all available power schemes directly via native powrprof.dll (no subprocesses, lazy description reads)
        public static List<PowerPlan> GetPowerPlans()
        {
            return GetPowerPlans(GetActiveScheme());
        }

        public static List<PowerPlan> GetPowerPlans(Guid activeGuid)
        {
            var plans = new List<PowerPlan>();

            uint index = 0;
            int guidSize = Marshal.SizeOf(typeof(Guid));
            IntPtr buffer = Marshal.AllocHGlobal(guidSize);
            try
            {
                while (true)
                {
                    uint bufferSize = (uint)guidSize;
                    uint res = PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, ACCESS_SCHEME, index, buffer, ref bufferSize);
                    if (res == ERROR_NO_MORE_ITEMS || res != ERROR_SUCCESS)
                    {
                        break;
                    }

                    Guid guid = (Guid)Marshal.PtrToStructure(buffer, typeof(Guid));
                    string name = ReadFriendlyName(guid);
                    if (string.IsNullOrEmpty(name))
                    {
                        name = "Unknown Plan";
                    }

                    plans.Add(new PowerPlan
                    {
                        Guid = guid,
                        Name = name,
                        Description = null, // Loaded lazily only for custom/OEM cards
                        IsActive = (guid == activeGuid)
                    });
                    index++;
                }
            }
            catch { }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }

            return plans;
        }

        private static Guid LoadSavedUltimateGuid()
        {
            string val = AppConfig.GetString(UltimateGuidConfigKey);
            Guid parsed;
            if (!string.IsNullOrEmpty(val) && Guid.TryParse(val, out parsed))
            {
                return parsed;
            }
            return Guid.Empty;
        }

        private static void SaveUltimateGuid(Guid guid)
        {
            if (guid == Guid.Empty) return;
            AppConfig.SetString(UltimateGuidConfigKey, guid.ToString("D"));
        }

        private static bool IsUltimateSchemeByRegistryResource(Guid schemeGuid)
        {
            try
            {
                string subKeyPath = PowerSchemesRegistryPath + "\\" + schemeGuid.ToString("D");
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(subKeyPath, false))
                {
                    if (key != null)
                    {
                        string rawFriendly = key.GetValue("FriendlyName") as string;
                        if (!string.IsNullOrEmpty(rawFriendly) &&
                            rawFriendly.IndexOf("powrprof.dll,-19", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }

                        string rawDesc = key.GetValue("Description") as string;
                        if (!string.IsNullOrEmpty(rawDesc) &&
                            rawDesc.IndexOf("powrprof.dll,-18", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        // Locale-independent Ultimate Performance scheme lookup
        public static Guid FindUltimatePerformanceGuid(List<PowerPlan> plans)
        {
            if (plans == null || plans.Count == 0) return Guid.Empty;

            Guid savedGuid = LoadSavedUltimateGuid();
            if (savedGuid != Guid.Empty)
            {
                foreach (var p in plans)
                {
                    if (p.Guid == savedGuid) return p.Guid;
                }
            }

            foreach (var p in plans)
            {
                if (p.Guid == UltimatePerformanceGuid)
                {
                    SaveUltimateGuid(p.Guid);
                    return p.Guid;
                }
            }

            foreach (var p in plans)
            {
                if (IsUltimateSchemeByRegistryResource(p.Guid))
                {
                    SaveUltimateGuid(p.Guid);
                    return p.Guid;
                }
            }

            string localizedTemplateName = ReadFriendlyName(UltimatePerformanceGuid);
            if (!string.IsNullOrEmpty(localizedTemplateName))
            {
                foreach (var p in plans)
                {
                    if (string.Equals(p.Name, localizedTemplateName, StringComparison.OrdinalIgnoreCase))
                    {
                        SaveUltimateGuid(p.Guid);
                        return p.Guid;
                    }
                }
            }

            foreach (var p in plans)
            {
                if (!string.IsNullOrEmpty(p.Name) &&
                    p.Name.IndexOf("ultimate", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    SaveUltimateGuid(p.Guid);
                    return p.Guid;
                }
            }

            return Guid.Empty;
        }

        // Self-heals the Ultimate Performance plan by duplicating it via native PowerDuplicateScheme if missing
        public static Guid EnsureUltimatePerformance(out uint errorCode)
        {
            var plans = GetPowerPlans();
            Guid existing = FindUltimatePerformanceGuid(plans);
            if (existing != Guid.Empty)
            {
                errorCode = ERROR_SUCCESS;
                return existing;
            }

            Guid sourceGuid = UltimatePerformanceGuid;
            IntPtr destGuidPtr = IntPtr.Zero;
            uint res = PowerDuplicateScheme(IntPtr.Zero, ref sourceGuid, ref destGuidPtr);
            if (res == ERROR_SUCCESS && destGuidPtr != IntPtr.Zero)
            {
                Guid newGuid = (Guid)Marshal.PtrToStructure(destGuidPtr, typeof(Guid));
                LocalFree(destGuidPtr);
                SaveUltimateGuid(newGuid);
                errorCode = ERROR_SUCCESS;
                return newGuid;
            }

            if (destGuidPtr != IntPtr.Zero)
            {
                LocalFree(destGuidPtr);
            }

            errorCode = (res != ERROR_SUCCESS) ? res : ERROR_FILE_NOT_FOUND;
            return Guid.Empty;
        }
    }
}
