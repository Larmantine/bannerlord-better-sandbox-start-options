using System;
using System.Collections.Generic;
using System.Globalization;

namespace SandboxStartCustomization.Core.AutoTest
{
    public enum Comparison
    {
        Equal,
        AtLeast,
        AtMost,
    }

    /// <summary>One expected number: <c>expect.&lt;key&gt; = N</c>, <c>&gt;= N</c> or <c>&lt;= N</c>.</summary>
    public sealed class Expectation
    {
        public Expectation(string key, Comparison comparison, long value)
        {
            Key = key;
            Comparison = comparison;
            Value = value;
        }

        public string Key { get; }

        public Comparison Comparison { get; }

        public long Value { get; }

        public bool IsMetBy(long actual)
        {
            switch (Comparison)
            {
                case Comparison.AtLeast:
                    return actual >= Value;
                case Comparison.AtMost:
                    return actual <= Value;
                default:
                    return actual == Value;
            }
        }

        public override string ToString()
        {
            string symbol = Comparison == Comparison.AtLeast ? ">=" : Comparison == Comparison.AtMost ? "<=" : "=";
            return symbol + " " + Value.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>A scenario that cannot run. The message names the line or the option.</summary>
    public sealed class ScenarioException : Exception
    {
        public ScenarioException(string message)
            : base(message)
        {
        }
    }

    /// <summary>
    /// An R3 scenario (plan r3-autotest step 2): the player to create, the start options to set, and the numbers to
    /// expect. Lines are <c>key = value</c>; <c>#</c> starts a comment. Every scenario sets <c>option.Seed</c>, so a
    /// run is repeatable (without it the campaign seed is the clock, facts section 3).
    /// </summary>
    public sealed class Scenario
    {
        public const string SeedOption = "Seed";

        private const string SetupPrefix = "setup.";
        private const string OptionPrefix = "option.";
        private const string ExpectPrefix = "expect.";

        private Scenario(
            string name,
            string culture,
            bool isFemale,
            int age,
            IReadOnlyList<KeyValuePair<string, string>> options,
            IReadOnlyList<Expectation> expectations)
        {
            Name = name;
            Culture = culture;
            IsFemale = isFemale;
            Age = age;
            Options = options;
            Expectations = expectations;
        }

        public string Name { get; }

        /// <summary>Culture id of the player. Default "empire".</summary>
        public string Culture { get; }

        public bool IsFemale { get; }

        /// <summary>Age of the player. Default 20, the age vanilla character creation starts with (facts section 14).</summary>
        public int Age { get; }

        /// <summary>Start option ids and raw values, in file order.</summary>
        public IReadOnlyList<KeyValuePair<string, string>> Options { get; }

        public IReadOnlyList<Expectation> Expectations { get; }

        public static Scenario Parse(string name, IEnumerable<string> lines)
        {
            string culture = "empire";
            bool isFemale = false;
            int age = 20;
            var options = new List<KeyValuePair<string, string>>();
            var optionIds = new HashSet<string>(StringComparer.Ordinal);
            var expectations = new List<Expectation>();
            int number = 0;
            foreach (string raw in lines)
            {
                number++;
                int hash = raw.IndexOf('#');
                string line = (hash >= 0 ? raw.Substring(0, hash) : raw).Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                int equals = line.IndexOf('=');
                if (equals <= 0)
                {
                    throw LineError(number, "expected 'key = value'");
                }

                string key = line.Substring(0, equals).Trim();
                string value = line.Substring(equals + 1).Trim();
                Comparison comparison = Comparison.Equal;
                if (key.EndsWith(">", StringComparison.Ordinal) || key.EndsWith("<", StringComparison.Ordinal))
                {
                    comparison = key.EndsWith(">", StringComparison.Ordinal) ? Comparison.AtLeast : Comparison.AtMost;
                    key = key.Substring(0, key.Length - 1).TrimEnd();
                    if (!key.StartsWith(ExpectPrefix, StringComparison.Ordinal))
                    {
                        throw LineError(number, "only expect. lines take >= or <=");
                    }
                }

                if (value.Length == 0)
                {
                    throw LineError(number, "missing value");
                }

                if (key == SetupPrefix + "culture")
                {
                    culture = value;
                }
                else if (key == SetupPrefix + "female")
                {
                    isFemale = ParseBool(value, number);
                }
                else if (key == SetupPrefix + "age")
                {
                    age = (int)ParseNumber(value, number);
                }
                else if (key.StartsWith(OptionPrefix, StringComparison.Ordinal) && key.Length > OptionPrefix.Length)
                {
                    string id = key.Substring(OptionPrefix.Length);
                    if (!optionIds.Add(id))
                    {
                        throw LineError(number, "option '" + id + "' is set twice");
                    }

                    options.Add(new KeyValuePair<string, string>(id, value));
                }
                else if (key.StartsWith(ExpectPrefix, StringComparison.Ordinal) && key.Length > ExpectPrefix.Length)
                {
                    expectations.Add(new Expectation(key.Substring(ExpectPrefix.Length), comparison, ParseNumber(value, number)));
                }
                else
                {
                    throw LineError(number, "unknown key '" + key + "'");
                }
            }

            if (!optionIds.Contains(SeedOption))
            {
                throw new ScenarioException("Scenario '" + name + "' must set option." + SeedOption + ", so the run is repeatable.");
            }

            if (expectations.Count == 0)
            {
                throw new ScenarioException("Scenario '" + name + "' has no expect. line.");
            }

            return new Scenario(name, culture, isFemale, age, options, expectations);
        }

        private static bool ParseBool(string value, int number)
        {
            if (bool.TryParse(value, out bool result))
            {
                return result;
            }

            throw LineError(number, "expected true or false, got '" + value + "'");
        }

        private static long ParseNumber(string value, int number)
        {
            if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long result))
            {
                return result;
            }

            throw LineError(number, "expected a whole number, got '" + value + "'");
        }

        private static ScenarioException LineError(int number, string message)
        {
            return new ScenarioException("line " + number.ToString(CultureInfo.InvariantCulture) + ": " + message);
        }
    }
}
