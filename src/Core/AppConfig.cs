using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace PowerPlanSwitcher.Core
{
    // Application configuration with in-memory caching for both Portable JSON (beside EXE) and HKCU Registry modes
    public static class AppConfig
    {
        private const string RegistryPath = @"Software\PowerPlanSwitcher";
        private const string LegacyRegistryPath = @"Software\PowerModeSwitcher";
        private const string PortableFileName = "PowerPlanSwitcher.config.json";

        private static readonly object syncLock = new object();
        private static readonly Dictionary<string, string> valueCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static string cachedPortablePath = null;
        private static bool initialized = false;
        private static bool isPortableMode = false;

        public static string PortableConfigPath
        {
            get
            {
                if (cachedPortablePath == null)
                {
                    string dir = null;
                    try
                    {
                        string asmPath = Assembly.GetExecutingAssembly().Location;
                        if (!string.IsNullOrEmpty(asmPath))
                        {
                            dir = Path.GetDirectoryName(asmPath);
                        }
                    }
                    catch { }
                    if (string.IsNullOrEmpty(dir))
                    {
                        dir = AppDomain.CurrentDomain.BaseDirectory;
                    }
                    cachedPortablePath = Path.Combine(dir, PortableFileName);
                }
                return cachedPortablePath;
            }
        }

        public static bool IsPortableMode
        {
            get
            {
                EnsureInitialized();
                return isPortableMode;
            }
        }

        private static void EnsureInitialized()
        {
            if (initialized) return;
            lock (syncLock)
            {
                if (initialized) return;
                valueCache.Clear();
                if (File.Exists(PortableConfigPath))
                {
                    isPortableMode = true;
                    LoadPortableJsonInto(PortableConfigPath, valueCache);
                }
                else
                {
                    isPortableMode = false;
                }
                initialized = true;
            }
        }

        // Exports current settings to a local JSON file beside the EXE and switches storage to Portable Mode
        public static void EnablePortableMode()
        {
            lock (syncLock)
            {
                EnsureInitialized();
                var data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                data["MinimizeToTray"] = GetBoolInternal("MinimizeToTray", true) ? "true" : "false";
                data["FlyoutMode"] = GetBoolInternal("FlyoutMode", false) ? "true" : "false";

                string ultGuid = GetStringInternal("UltimatePerformanceGuid");
                if (!string.IsNullOrEmpty(ultGuid))
                {
                    data["UltimatePerformanceGuid"] = ultGuid;
                }

                SavePortableJson(PortableConfigPath, data);
                valueCache.Clear();
                foreach (var kv in data) valueCache[kv.Key] = kv.Value;
                isPortableMode = true;
            }
        }

        // Migrates portable JSON settings back to HKCU Registry and removes the local JSON file
        public static void DisablePortableMode()
        {
            lock (syncLock)
            {
                EnsureInitialized();
                if (isPortableMode)
                {
                    foreach (var kv in valueCache)
                    {
                        if (string.Equals(kv.Value, "true", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(kv.Value, "false", StringComparison.OrdinalIgnoreCase))
                        {
                            WriteRegistryBool(kv.Key, string.Equals(kv.Value, "true", StringComparison.OrdinalIgnoreCase));
                        }
                        else if (!string.IsNullOrEmpty(kv.Value))
                        {
                            WriteRegistryString(kv.Key, kv.Value);
                        }
                    }
                }

                if (File.Exists(PortableConfigPath))
                {
                    File.Delete(PortableConfigPath);
                }

                isPortableMode = false;
            }
        }

        public static bool GetBool(string keyName, bool defaultVal)
        {
            lock (syncLock)
            {
                EnsureInitialized();
                return GetBoolInternal(keyName, defaultVal);
            }
        }

        private static bool GetBoolInternal(string keyName, bool defaultVal)
        {
            string cached;
            if (valueCache.TryGetValue(keyName, out cached))
            {
                if (string.Equals(cached, "true", StringComparison.OrdinalIgnoreCase) || cached == "1") return true;
                if (string.Equals(cached, "false", StringComparison.OrdinalIgnoreCase) || cached == "0") return false;
                return defaultVal;
            }

            if (isPortableMode)
            {
                return defaultVal;
            }

            bool found = false;
            bool result = defaultVal;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(keyName);
                        if (val != null)
                        {
                            result = Convert.ToInt32(val) == 1;
                            found = true;
                        }
                    }
                }

                if (!found)
                {
                    using (RegistryKey legacyKey = Registry.CurrentUser.OpenSubKey(LegacyRegistryPath, false))
                    {
                        if (legacyKey != null)
                        {
                            object val = legacyKey.GetValue(keyName);
                            if (val != null)
                            {
                                result = Convert.ToInt32(val) == 1;
                                found = true;
                                WriteRegistryBool(keyName, result);
                            }
                        }
                    }
                }
            }
            catch { }

            valueCache[keyName] = found ? (result ? "true" : "false") : string.Empty;
            return result;
        }

        public static void SetBool(string keyName, bool val)
        {
            lock (syncLock)
            {
                EnsureInitialized();
                valueCache[keyName] = val ? "true" : "false";

                if (isPortableMode)
                {
                    try { SavePortableJson(PortableConfigPath, valueCache); } catch { }
                    return;
                }

                WriteRegistryBool(keyName, val);
            }
        }

        public static string GetString(string keyName)
        {
            lock (syncLock)
            {
                EnsureInitialized();
                return GetStringInternal(keyName);
            }
        }

        private static string GetStringInternal(string keyName)
        {
            string cached;
            if (valueCache.TryGetValue(keyName, out cached))
            {
                return string.IsNullOrEmpty(cached) ? null : cached;
            }

            if (isPortableMode)
            {
                return null;
            }

            string result = null;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath, false))
                {
                    if (key != null)
                    {
                        string val = key.GetValue(keyName) as string;
                        if (!string.IsNullOrEmpty(val))
                        {
                            result = val;
                        }
                    }
                }

                if (result == null)
                {
                    using (RegistryKey legacyKey = Registry.CurrentUser.OpenSubKey(LegacyRegistryPath, false))
                    {
                        if (legacyKey != null)
                        {
                            string val = legacyKey.GetValue(keyName) as string;
                            if (!string.IsNullOrEmpty(val))
                            {
                                result = val;
                                WriteRegistryString(keyName, val);
                            }
                        }
                    }
                }
            }
            catch { }

            valueCache[keyName] = result ?? string.Empty;
            return result;
        }

        public static void SetString(string keyName, string val)
        {
            lock (syncLock)
            {
                EnsureInitialized();
                string normalized = val ?? string.Empty;
                valueCache[keyName] = normalized;

                if (isPortableMode)
                {
                    try { SavePortableJson(PortableConfigPath, valueCache); } catch { }
                    return;
                }

                WriteRegistryString(keyName, normalized);
            }
        }

        private static void WriteRegistryBool(string keyName, bool val)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
                {
                    if (key != null)
                    {
                        key.SetValue(keyName, val ? 1 : 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        private static void WriteRegistryString(string keyName, string val)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
                {
                    if (key != null)
                    {
                        key.SetValue(keyName, val ?? string.Empty, RegistryValueKind.String);
                    }
                }
            }
            catch { }
        }

        private static void LoadPortableJsonInto(string path, Dictionary<string, string> dict)
        {
            try
            {
                string content = File.ReadAllText(path, Encoding.UTF8);
                int pos = 0;
                int len = content.Length;

                while (pos < len)
                {
                    int keyStart = content.IndexOf('"', pos);
                    if (keyStart < 0) break;
                    string key = ReadJsonString(content, ref keyStart);
                    pos = keyStart;

                    while (pos < len && char.IsWhiteSpace(content[pos])) pos++;
                    if (pos >= len || content[pos] != ':') continue;
                    pos++;
                    while (pos < len && char.IsWhiteSpace(content[pos])) pos++;
                    if (pos >= len) break;

                    string value;
                    if (content[pos] == '"')
                    {
                        value = ReadJsonString(content, ref pos);
                    }
                    else
                    {
                        int valStart = pos;
                        while (pos < len && content[pos] != ',' && content[pos] != '}' && !char.IsWhiteSpace(content[pos]))
                        {
                            pos++;
                        }
                        value = content.Substring(valStart, pos - valStart).Trim();
                    }

                    if (!string.IsNullOrEmpty(key))
                    {
                        dict[key] = value;
                    }
                }
            }
            catch { }
        }

        private static string ReadJsonString(string s, ref int index)
        {
            var sb = new StringBuilder();
            index++;
            while (index < s.Length)
            {
                char c = s[index++];
                if (c == '"') break;
                if (c == '\\' && index < s.Length)
                {
                    char esc = s[index++];
                    if (esc == '"' || esc == '\\' || esc == '/') sb.Append(esc);
                    else if (esc == 'n') sb.Append('\n');
                    else if (esc == 'r') sb.Append('\r');
                    else if (esc == 't') sb.Append('\t');
                    else if (esc == 'u' && index + 4 <= s.Length)
                    {
                        int code;
                        if (int.TryParse(s.Substring(index, 4), System.Globalization.NumberStyles.HexNumber, null, out code))
                        {
                            sb.Append((char)code);
                        }
                        index += 4;
                    }
                    else sb.Append(esc);
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static void SavePortableJson(string path, Dictionary<string, string> data)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");

            var keys = new List<string>();
            foreach (var kv in data)
            {
                if (!string.IsNullOrEmpty(kv.Value)) keys.Add(kv.Key);
            }
            keys.Sort(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                string val = data[key];
                string comma = (i < keys.Count - 1) ? "," : string.Empty;

                if (string.Equals(val, "true", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(val, "false", StringComparison.OrdinalIgnoreCase))
                {
                    sb.AppendFormat("  \"{0}\": {1}{2}\r\n", EscapeJson(key), val.ToLowerInvariant(), comma);
                }
                else
                {
                    sb.AppendFormat("  \"{0}\": \"{1}\"{2}\r\n", EscapeJson(key), EscapeJson(val), comma);
                }
            }

            sb.AppendLine("}");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static string EscapeJson(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            var sb = new StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\t') sb.Append("\\t");
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
