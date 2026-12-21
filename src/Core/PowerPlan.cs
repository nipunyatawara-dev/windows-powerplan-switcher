using System;
using System.Collections.Generic;

namespace PowerPlanSwitcher.Core
{
    // Windows 10/11 Power Mode (Overlay Scheme)
    public enum WindowsPowerMode
    {
        Efficiency = 0,
        Balanced = 1,
        Performance = 2
    }

    // Model class for Windows Power Schemes
    public class PowerPlan
    {
        public Guid Guid { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
    }

    // Comprehensive editable settings for a Windows Power Scheme
    public class PlanSettings
    {
        public uint AcDisplaySeconds { get; set; }
        public uint DcDisplaySeconds { get; set; }

        public uint AcSleepSeconds { get; set; }
        public uint DcSleepSeconds { get; set; }

        public bool HasHibernate { get; set; }
        public uint AcHibernateSeconds { get; set; }
        public uint DcHibernateSeconds { get; set; }

        public bool HasProcessorState { get; set; }
        public uint AcMinCpuPercent { get; set; }
        public uint DcMinCpuPercent { get; set; }
        public uint AcMaxCpuPercent { get; set; }
        public uint DcMaxCpuPercent { get; set; }

        public bool HasLidAction { get; set; }
        public uint AcLidAction { get; set; }
        public uint DcLidAction { get; set; }
    }

    // Helper model for lid close action dropdown
    public class LidActionOption
    {
        public string DisplayText { get; set; }
        public uint Value { get; set; }

        public LidActionOption(string text, uint value)
        {
            DisplayText = text;
            Value = value;
        }

        public override string ToString()
        {
            return DisplayText;
        }

        public static List<LidActionOption> GetStandardOptions()
        {
            return new List<LidActionOption>
            {
                new LidActionOption("Do nothing", 0),
                new LidActionOption("Sleep", 1),
                new LidActionOption("Hibernate", 2),
                new LidActionOption("Shut down", 3)
            };
        }
    }

    // Helper model for timeout dropdown selection
    public class TimeoutOption
    {
        public const uint CustomPromptSentinel = uint.MaxValue;

        public string DisplayText { get; set; }
        public uint Seconds { get; set; }

        public bool IsCustomPrompt
        {
            get { return Seconds == CustomPromptSentinel; }
        }

        public TimeoutOption(string text, uint seconds)
        {
            DisplayText = text;
            Seconds = seconds;
        }

        public override string ToString()
        {
            return DisplayText;
        }

        public static List<TimeoutOption> GetStandardOptions(uint currentSeconds)
        {
            return GetStandardOptions(currentSeconds, false);
        }

        public static List<TimeoutOption> GetStandardOptions(uint currentSeconds, bool includeCustomPrompt)
        {
            var list = new List<TimeoutOption>
            {
                new TimeoutOption("1 minute", 60),
                new TimeoutOption("2 minutes", 120),
                new TimeoutOption("3 minutes", 180),
                new TimeoutOption("5 minutes", 300),
                new TimeoutOption("10 minutes", 600),
                new TimeoutOption("15 minutes", 900),
                new TimeoutOption("20 minutes", 1200),
                new TimeoutOption("25 minutes", 1500),
                new TimeoutOption("30 minutes", 1800),
                new TimeoutOption("45 minutes", 2700),
                new TimeoutOption("1 hour", 3600),
                new TimeoutOption("2 hours", 7200),
                new TimeoutOption("3 hours", 10800),
                new TimeoutOption("4 hours", 14400),
                new TimeoutOption("5 hours", 18000),
                new TimeoutOption("Never", 0)
            };

            bool found = false;
            foreach (var opt in list)
            {
                if (opt.Seconds == currentSeconds)
                {
                    found = true;
                    break;
                }
            }

            if (!found && currentSeconds != CustomPromptSentinel)
            {
                string customText = FormatDuration(currentSeconds);
                var customOpt = new TimeoutOption(customText, currentSeconds);

                int insertIndex = list.Count - 1; // Before "Never"
                for (int i = 0; i < list.Count - 1; i++)
                {
                    if (list[i].Seconds > currentSeconds)
                    {
                        insertIndex = i;
                        break;
                    }
                }
                list.Insert(insertIndex, customOpt);
            }

            if (includeCustomPrompt)
            {
                list.Add(new TimeoutOption("Custom...", CustomPromptSentinel));
            }

            return list;
        }

        public static string FormatDuration(uint totalSeconds)
        {
            if (totalSeconds == 0) return "Never";

            uint hours = totalSeconds / 3600;
            uint minutes = (totalSeconds % 3600) / 60;
            uint seconds = totalSeconds % 60;

            var parts = new List<string>();
            if (hours > 0)
            {
                parts.Add(hours == 1 ? "1 hour" : string.Format("{0} hours", hours));
            }
            if (minutes > 0)
            {
                parts.Add(minutes == 1 ? "1 minute" : string.Format("{0} minutes", minutes));
            }
            if (seconds > 0)
            {
                parts.Add(seconds == 1 ? "1 second" : string.Format("{0} seconds", seconds));
            }

            return string.Join(" ", parts.ToArray());
        }

        public static string FormatCompactDuration(uint totalSeconds)
        {
            if (totalSeconds == 0) return "Never";

            uint hours = totalSeconds / 3600;
            uint minutes = (totalSeconds % 3600) / 60;
            uint seconds = totalSeconds % 60;

            var parts = new List<string>();
            if (hours > 0) parts.Add(string.Format("{0}h", hours));
            if (minutes > 0) parts.Add(string.Format("{0}m", minutes));
            if (seconds > 0 && hours == 0) parts.Add(string.Format("{0}s", seconds));

            return parts.Count > 0 ? string.Join(" ", parts.ToArray()) : "Never";
        }
    }
}
