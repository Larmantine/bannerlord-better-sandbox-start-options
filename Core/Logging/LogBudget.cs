using System;
using System.Collections.Generic;
using System.Text;

namespace SandboxStartCustomization.Core.Logging
{
    /// <summary>
    /// The size cap of one session log (D-009: 1 MB), counted in UTF-8 bytes plus the line break of each line (S6).
    /// A line is admitted only while room remains for the final line after it. The first line that does not fit is
    /// replaced by the final line, and nothing is admitted after that.
    /// </summary>
    public sealed class LogBudget
    {
        public const long DefaultMaxBytes = 1024 * 1024;

        private readonly string _finalLine;
        private readonly long _finalBytes;
        private readonly long _maxBytes;

        public LogBudget(string finalLine, long maxBytes = DefaultMaxBytes)
        {
            _finalLine = finalLine ?? string.Empty;
            _finalBytes = Bytes(_finalLine);
            if (maxBytes < _finalBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBytes), "maxBytes must hold the final line.");
            }

            _maxBytes = maxBytes;
        }

        public long UsedBytes { get; private set; }

        public bool IsFull { get; private set; }

        /// <summary>What to write for <paramref name="line"/>: the line itself, the final line once, or nothing.</summary>
        public IReadOnlyList<string> Admit(string line)
        {
            if (IsFull)
            {
                return Array.Empty<string>();
            }

            long bytes = Bytes(line);
            if (UsedBytes + bytes + _finalBytes <= _maxBytes)
            {
                UsedBytes += bytes;
                return new[] { line ?? string.Empty };
            }

            IsFull = true;
            UsedBytes += _finalBytes;
            return new[] { _finalLine };
        }

        /// <summary>UTF-8 bytes of the line plus its line break.</summary>
        public static long Bytes(string line)
        {
            return Encoding.UTF8.GetByteCount(line ?? string.Empty) + 1;
        }
    }
}
