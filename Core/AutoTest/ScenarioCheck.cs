using System.Collections.Generic;
using System.Globalization;

namespace SandboxStartCustomization.Core.AutoTest
{
    /// <summary>The checks of one run: one line per expectation, and whether all passed.</summary>
    public sealed class CheckResult
    {
        public CheckResult(IReadOnlyList<string> lines, bool passed)
        {
            Lines = lines;
            Passed = passed;
        }

        public IReadOnlyList<string> Lines { get; }

        public bool Passed { get; }
    }

    public static class ScenarioCheck
    {
        /// <summary>
        /// Compares each expectation with the actual numbers. A missing actual fails, except keys with a dot
        /// (<c>report.&lt;text id&gt;</c>, <c>start_type.&lt;id&gt;</c>): those are counts, and missing means 0.
        /// </summary>
        public static CheckResult Evaluate(IEnumerable<Expectation> expectations, IReadOnlyDictionary<string, long> actual)
        {
            var lines = new List<string>();
            bool passed = true;
            foreach (Expectation expectation in expectations)
            {
                bool found = actual.TryGetValue(expectation.Key, out long value);
                if (!found && expectation.Key.IndexOf('.') >= 0)
                {
                    value = 0;
                    found = true;
                }

                bool ok = found && expectation.IsMetBy(value);
                passed &= ok;
                string shown = found ? value.ToString(CultureInfo.InvariantCulture) : "missing";
                lines.Add("check." + expectation.Key + " = " + (ok ? "PASS" : "FAIL") + " (expected " + expectation + ", actual " + shown + ")");
            }

            return new CheckResult(lines, passed);
        }
    }
}
