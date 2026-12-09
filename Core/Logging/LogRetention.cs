using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace SandboxStartCustomization.Core.Logging
{
    /// <summary>
    /// Session log names, and which old logs to delete (D-009: the newest 5 are kept, the new one included).
    /// A name holds the start time and the process id, so two games at once never share a file (release plan S6).
    /// </summary>
    public static class LogRetention
    {
        public const int KeepFiles = 5;

        public const string SearchPattern = "session-*.log";

        private static readonly Regex SessionName = new Regex(
            "^session-([0-9]{8})-([0-9]{6})-p([0-9]{1,10})\\.log$",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static string FileName(DateTime start, int processId)
        {
            return string.Format(CultureInfo.InvariantCulture, "session-{0:yyyyMMdd-HHmmss}-p{1}.log", start, processId);
        }

        public static bool IsSessionLog(string name)
        {
            return name != null && SessionName.IsMatch(name);
        }

        /// <summary>
        /// The session logs to delete before a new one is created, so that at most <paramref name="keep"/> remain with it.
        /// Null (the folder could not be listed) deletes nothing. Names that are not session logs are never touched.
        /// </summary>
        public static IReadOnlyList<string> ToDelete(IEnumerable<string> existingNames, int keep = KeepFiles)
        {
            if (keep < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(keep), "keep must be at least 1.");
            }

            if (existingNames == null)
            {
                return Array.Empty<string>();
            }

            return existingNames
                .Where(IsSessionLog)
                .OrderByDescending(SortKey, StringComparer.Ordinal)
                .Skip(keep - 1)
                .ToList();
        }

        /// <summary>Date, time, then the process id padded, so the key sorts by time and then by id.</summary>
        private static string SortKey(string name)
        {
            Match match = SessionName.Match(name);
            return match.Groups[1].Value + match.Groups[2].Value + match.Groups[3].Value.PadLeft(10, '0');
        }
    }
}
