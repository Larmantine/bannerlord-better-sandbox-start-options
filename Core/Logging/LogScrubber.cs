using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SandboxStartCustomization.Core.Logging
{
    /// <summary>
    /// Replaces private values in log text before it is written (D-009, release plan step 3, S3, S11, S12).
    /// One left-to-right pass over text in Unicode form C: at each position the longest matching value wins and its
    /// token is written; a written token is never scanned again. Matching ignores case (ordinal). Of values that are
    /// equal when case is ignored, the first is kept.
    /// </summary>
    public sealed class LogScrubber
    {
        private readonly PrivateValue[] _values;

        public LogScrubber(IEnumerable<PrivateValue> values)
        {
            var kept = new List<PrivateValue>();
            foreach (PrivateValue value in values ?? Enumerable.Empty<PrivateValue>())
            {
                if (value != null && !kept.Any(other => string.Equals(other.Text, value.Text, StringComparison.OrdinalIgnoreCase)))
                {
                    kept.Add(value);
                }
            }

            // Longest first. OrderBy is stable, so values of equal length keep the given order.
            _values = kept.OrderByDescending(value => value.Text.Length).ToArray();
        }

        /// <summary>The values in matching order, longest first.</summary>
        public IReadOnlyList<PrivateValue> Values => _values;

        public string Scrub(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string source = PrivateValue.ToNfc(text);
            var result = new StringBuilder(source.Length);
            int position = 0;
            while (position < source.Length)
            {
                PrivateValue match = MatchAt(source, position);
                if (match == null)
                {
                    result.Append(source[position]);
                    position++;
                }
                else
                {
                    result.Append(match.Token);
                    position += match.Text.Length;
                }
            }

            return result.ToString();
        }

        private PrivateValue MatchAt(string source, int position)
        {
            foreach (PrivateValue value in _values)
            {
                if (Matches(source, position, value))
                {
                    return value;
                }
            }

            return null;
        }

        private static bool Matches(string source, int position, PrivateValue value)
        {
            int length = value.Text.Length;
            if (position + length > source.Length
                || string.Compare(source, position, value.Text, 0, length, StringComparison.OrdinalIgnoreCase) != 0)
            {
                return false;
            }

            if (!value.NeedsBoundary)
            {
                return true;
            }

            bool letterBefore = position > 0 && char.IsLetter(source[position - 1]);
            bool letterAfter = position + length < source.Length && char.IsLetter(source[position + length]);
            return !letterBefore && !letterAfter;
        }
    }
}
