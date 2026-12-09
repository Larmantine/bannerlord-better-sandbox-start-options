using System;
using System.Collections.Generic;
using System.Text;

namespace SandboxStartCustomization.Core.Logging
{
    /// <summary>
    /// One private text the bug-report log must never hold, and the token written in its place (D-009, release plan step 3).
    /// Folders match anywhere, in both slash forms. Names of 4 or more characters match anywhere, so "NamePC" and
    /// "Name_old" are covered. Names of 2 or 3 characters match only where no letter touches them (digits and "_" count
    /// as boundaries). Shorter names, blank values and folders under 4 characters are dropped (S3, S11).
    /// </summary>
    public sealed class PrivateValue
    {
        /// <summary>A shorter folder ("C:", "C:\") would match nearly every path.</summary>
        public const int MinFolderLength = 4;

        public const int MinNameLength = 2;

        /// <summary>From this length on, a name matches anywhere.</summary>
        public const int AnywhereNameLength = 4;

        private PrivateValue(string text, string token, bool needsBoundary)
        {
            Text = text;
            Token = token;
            NeedsBoundary = needsBoundary;
        }

        /// <summary>The value, trimmed and in Unicode form C.</summary>
        public string Text { get; }

        public string Token { get; }

        /// <summary>True when the value matches only where no letter touches it.</summary>
        public bool NeedsBoundary { get; }

        /// <summary>A folder in its backslash and slash forms; nothing when blank or too short.</summary>
        public static IEnumerable<PrivateValue> Folder(string path, string token)
        {
            string text = Clean(path)?.TrimEnd('\\', '/');
            if (text == null || text.Length < MinFolderLength)
            {
                return Array.Empty<PrivateValue>();
            }

            return new[]
            {
                new PrivateValue(text.Replace('/', '\\'), token, false),
                new PrivateValue(text.Replace('\\', '/'), token, false),
            };
        }

        /// <summary>A user or PC name; nothing when blank or shorter than <see cref="MinNameLength"/>.</summary>
        public static IEnumerable<PrivateValue> Name(string name, string token)
        {
            string text = Clean(name);
            if (text == null || text.Length < MinNameLength)
            {
                return Array.Empty<PrivateValue>();
            }

            return new[] { new PrivateValue(text, token, text.Length < AnywhereNameLength) };
        }

        /// <summary>Text in Unicode form C. Text that cannot be normalized (a lone surrogate) stays as it is.</summary>
        internal static string ToNfc(string text)
        {
            try
            {
                return text.IsNormalized(NormalizationForm.FormC) ? text : text.Normalize(NormalizationForm.FormC);
            }
            catch (ArgumentException)
            {
                return text;
            }
        }

        private static string Clean(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : ToNfc(value.Trim());
        }
    }
}
