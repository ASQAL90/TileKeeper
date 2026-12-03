using System;
using System.Collections.Generic;

namespace TileKeeper.Class
{
    /// <summary>
    /// Parses and writes the comma-separated enabled flags stored next to a program list.
    /// A missing or short list defaults to enabled, so configs written by older versions
    /// keep working without a migration step.
    /// </summary>
    internal static class ProgramEnableFlags
    {
        /// <summary>Returns one flag per row; missing entries and non-zero values are enabled.</summary>
        public static bool[] Parse(string csv, int count) => Parse(csv, count, out _);

        /// <summary>
        /// Returns one flag per row and reports rows whose value is not a recognised on/off
        /// token. Unknown values stay enabled (a typo must not silently disable a watchdog row)
        /// and are listed by zero-based row index so the caller can log them.
        /// </summary>
        public static bool[] Parse(string csv, int count, out List<int> unknownRows)
        {
            unknownRows = new List<int>();
            var result = new bool[Math.Max(0, count)];
            if (string.IsNullOrWhiteSpace(csv))
            {
                for (int i = 0; i < result.Length; i++)
                    result[i] = true;
                return result;
            }

            string[] parts = csv.Split(',');
            for (int i = 0; i < result.Length; i++)
            {
                if (i >= parts.Length)
                {
                    result[i] = true;
                    continue;
                }

                string value = (parts[i] ?? "").Trim();
                if (value.Length == 0
                    || value == "1"
                    || value.Equals("true", StringComparison.OrdinalIgnoreCase)
                    || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
                    || value.Equals("on", StringComparison.OrdinalIgnoreCase))
                {
                    result[i] = true;
                }
                else if (value == "0"
                         || value.Equals("false", StringComparison.OrdinalIgnoreCase)
                         || value.Equals("no", StringComparison.OrdinalIgnoreCase)
                         || value.Equals("off", StringComparison.OrdinalIgnoreCase))
                {
                    result[i] = false;
                }
                else
                {
                    // Unknown token: keep the row enabled and let the caller report it.
                    result[i] = true;
                    unknownRows.Add(i);
                }
            }

            return result;
        }

        /// <summary>Serializes flags as "1"/"0" so the config stays human-readable.</summary>
        public static string Serialize(IEnumerable<bool> flags)
        {
            var parts = new List<string>();
            if (flags != null)
                foreach (bool enabled in flags)
                    parts.Add(enabled ? "1" : "0");
            return string.Join(",", parts);
        }
    }
}
