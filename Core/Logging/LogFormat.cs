using System;
using System.Collections.Generic;
using System.Globalization;

namespace SandboxStartCustomization.Core.Logging
{
    /// <summary>
    /// Turns one log entry into lines with no line break inside (release plan step 4): the first line starts with the
    /// time of day, the rest (a stack trace, say) are indented under it, and blank ones are dropped.
    /// </summary>
    public static class LogFormat
    {
        private static readonly string[] LineBreaks = { "\r\n", "\n", "\r", "\u0085", "\u2028", "\u2029" };

        public static IReadOnlyList<string> Lines(DateTime time, string text)
        {
            string stamp = time.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  ";
            string indent = new string(' ', stamp.Length);
            string[] parts = (text ?? string.Empty).Split(LineBreaks, StringSplitOptions.None);
            var lines = new List<string>(parts.Length);
            for (int index = 0; index < parts.Length; index++)
            {
                string part = parts[index].TrimEnd();
                if (index == 0)
                {
                    lines.Add(stamp + part);
                }
                else if (part.Length > 0)
                {
                    lines.Add(indent + part);
                }
            }

            return lines;
        }
    }
}
