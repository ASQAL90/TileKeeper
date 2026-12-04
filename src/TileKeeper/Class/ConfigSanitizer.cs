using System;
using System.Collections.Generic;

namespace TileKeeper.Class
{
    /// <summary>
    /// Validates and normalises values read from app.config. Every helper is pure and has no
    /// WinForms dependency so the malformed-config cases can be covered by unit tests.
    ///
    /// The goal is to keep a bad value from crashing a background thread or corrupting the
    /// grid: out-of-range numbers are clamped or ignored, and CSV splitting never drops an
    /// empty slot because the lists are positional.
    /// </summary>
    internal static class ConfigSanitizer
    {
        public const int MinCycleSeconds = 1;
        public const int MaxCycleSeconds = 3600;

        /// <summary>Highest valid zero-based grid cell (3×3 grid).</summary>
        public const int MaxCell = 8;

        public static bool IsValidCell(int cell) => cell >= 0 && cell <= MaxCell;

        /// <summary>
        /// True when <paramref name="raw"/> is a whole number inside 1..3600 seconds.
        /// Empty, non-numeric, negative, zero, and overflowing values are all invalid.
        /// </summary>
        public static bool TryParseCycleSeconds(string raw, out int seconds)
        {
            seconds = 0;
            if (!int.TryParse((raw ?? "").Trim(), out int value))
                return false;
            if (value < MinCycleSeconds || value > MaxCycleSeconds)
                return false;
            seconds = value;
            return true;
        }

        /// <summary>
        /// Returns a usable cycle length. In-range numbers pass through; numeric values outside
        /// the range are clamped to 1/3600; anything else falls back to
        /// <paramref name="fallback"/>. <paramref name="corrected"/> reports that the raw value
        /// could not be used as written so the caller can log it.
        /// </summary>
        public static int NormalizeCycleSeconds(string raw, int fallback, out bool corrected)
        {
            fallback = Math.Max(MinCycleSeconds, Math.Min(MaxCycleSeconds, fallback));
            string text = (raw ?? "").Trim();

            if (int.TryParse(text, out int value))
            {
                if (value < MinCycleSeconds)
                {
                    corrected = true;
                    return MinCycleSeconds;
                }

                if (value > MaxCycleSeconds)
                {
                    corrected = true;
                    return MaxCycleSeconds;
                }

                corrected = false;
                return value;
            }

            // A number too large for int is still a number: clamp it instead of falling back
            // to the default. long covers any realistic hand-edited value.
            if (long.TryParse(text, out long wide))
            {
                corrected = true;
                return wide < MinCycleSeconds ? MinCycleSeconds : MaxCycleSeconds;
            }

            corrected = true;
            return fallback;
        }

        /// <summary>
        /// Splits a comma-separated config list and keeps empty entries, because ProgramId,
        /// ProgramPath and the slot arrays are positional. A missing id in the middle must stay
        /// missing (and get a fresh id) instead of shifting every later id onto another row.
        /// </summary>
        public static string[] SplitPreserveEmpty(string csv)
        {
            if (string.IsNullOrEmpty(csv))
                return new string[0];

            string[] parts = csv.Split(',');
            for (int i = 0; i < parts.Length; i++)
                parts[i] = (parts[i] ?? "").Trim();
            return parts;
        }

        /// <summary>
        /// Parses the per-screen slot list. Each entry is a zero-based cell 0..8, or -1 for
        /// auto-fill; anything else is treated as auto-fill.
        /// </summary>
        public static int[] ParseSlots(string csv, int count)
        {
            var slots = new int[Math.Max(0, count)];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = -1;

            string[] parts = SplitPreserveEmpty(csv);
            for (int i = 0; i < slots.Length && i < parts.Length; i++)
                if (int.TryParse(parts[i], out int cell) && IsValidCell(cell))
                    slots[i] = cell;

            return slots;
        }

        /// <summary>
        /// Parses the <c>id=cell</c> pin map. Invalid tokens and duplicate ids are counted in
        /// <paramref name="rejected"/>; the last value for a duplicated id wins, matching the
        /// old dictionary assignment order.
        /// </summary>
        public static Dictionary<string, int> ParseSlotPins(string csv, out int rejected)
        {
            rejected = 0;
            var pins = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (string token in SplitPreserveEmpty(csv))
            {
                if (token.Length == 0)
                    continue;

                int eq = token.IndexOf('=');
                if (eq <= 0 || eq == token.Length - 1)
                {
                    rejected++;
                    continue;
                }

                string id = token.Substring(0, eq).Trim();
                string cellText = token.Substring(eq + 1).Trim();
                if (id.Length == 0 || !int.TryParse(cellText, out int cell) || !IsValidCell(cell))
                {
                    rejected++;
                    continue;
                }

                if (pins.ContainsKey(id))
                    rejected++;
                pins[id] = cell;
            }

            return pins;
        }

        /// <summary>Parses cleared-cell indexes, ignoring anything outside 0..8.</summary>
        public static HashSet<int> ParseReservedCells(string csv, out int rejected)
        {
            rejected = 0;
            var cells = new HashSet<int>();

            foreach (string token in SplitPreserveEmpty(csv))
            {
                if (token.Length == 0)
                    continue;

                if (int.TryParse(token, out int cell) && IsValidCell(cell))
                    cells.Add(cell);
                else
                    rejected++;
            }

            return cells;
        }
    }
}
