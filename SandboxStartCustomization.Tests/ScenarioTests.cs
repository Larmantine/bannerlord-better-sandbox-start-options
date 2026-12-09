using System.Collections.Generic;
using System.Linq;
using SandboxStartCustomization.Core.AutoTest;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    public class ScenarioTests
    {
        private static Scenario Parse(params string[] lines)
        {
            return Scenario.Parse("test", lines);
        }

        [Fact]
        public void Parse_reads_every_key_kind_and_skips_comments_and_blank_lines()
        {
            Scenario scenario = Parse(
                "# a comment line",
                "",
                "setup.culture = vlandia",
                "setup.female = true",
                "setup.age = 35   # trailing comment",
                "option.Seed = 1002",
                "option.SSC_Children = ssc_children_2",
                "expect.children = 2",
                "expect.clan_tier >= 5",
                "expect.gold <= 1000");

            Assert.Equal("vlandia", scenario.Culture);
            Assert.True(scenario.IsFemale);
            Assert.Equal(35, scenario.Age);
            Assert.Equal(new[] { "Seed", "SSC_Children" }, scenario.Options.Select(pair => pair.Key));
            Assert.Equal("ssc_children_2", scenario.Options[1].Value);
            Assert.Equal(
                new[] { ("children", Comparison.Equal, 2L), ("clan_tier", Comparison.AtLeast, 5L), ("gold", Comparison.AtMost, 1000L) },
                scenario.Expectations.Select(e => (e.Key, e.Comparison, e.Value)));
        }

        [Fact]
        public void Parse_uses_vanilla_defaults_without_setup_lines()
        {
            Scenario scenario = Parse("option.Seed = 1", "expect.gold = 1000");

            Assert.Equal("empire", scenario.Culture);
            Assert.False(scenario.IsFemale);
            Assert.Equal(20, scenario.Age);
        }

        [Theory]
        [InlineData("not a key value line", "line 2")]
        [InlineData("setup.height = 3", "unknown key")]
        [InlineData("option.SSC_Towns >= 3", "only expect. lines")]
        [InlineData("expect.gold = lots", "whole number")]
        [InlineData("setup.female = yes", "true or false")]
        [InlineData("expect.gold =", "missing value")]
        [InlineData("option.Seed = 2", "set twice")]
        public void Parse_rejects_a_bad_line_with_its_reason(string badLine, string reason)
        {
            var exception = Assert.Throws<ScenarioException>(() => Parse("option.Seed = 1", badLine, "expect.gold = 1"));

            Assert.Contains(reason, exception.Message);
        }

        [Fact]
        public void Parse_requires_a_seed()
        {
            var exception = Assert.Throws<ScenarioException>(() => Parse("expect.gold = 1000"));

            Assert.Contains("option.Seed", exception.Message);
        }

        [Fact]
        public void Parse_requires_an_expectation()
        {
            var exception = Assert.Throws<ScenarioException>(() => Parse("option.Seed = 1"));

            Assert.Contains("no expect.", exception.Message);
        }

        [Theory]
        [InlineData(Comparison.Equal, 2, 2, true)]
        [InlineData(Comparison.Equal, 2, 3, false)]
        [InlineData(Comparison.AtLeast, 5, 6, true)]
        [InlineData(Comparison.AtLeast, 5, 4, false)]
        [InlineData(Comparison.AtMost, 5, 5, true)]
        [InlineData(Comparison.AtMost, 5, 6, false)]
        public void Evaluate_applies_each_operator(Comparison comparison, long expected, long actual, bool passes)
        {
            CheckResult result = ScenarioCheck.Evaluate(
                new[] { new Expectation("gold", comparison, expected) },
                new Dictionary<string, long> { ["gold"] = actual });

            Assert.Equal(passes, result.Passed);
            Assert.StartsWith("check.gold = " + (passes ? "PASS" : "FAIL"), result.Lines.Single());
        }

        [Fact]
        public void Evaluate_fails_a_missing_actual()
        {
            CheckResult result = ScenarioCheck.Evaluate(
                new[] { new Expectation("spouse", Comparison.Equal, 0) },
                new Dictionary<string, long>());

            Assert.False(result.Passed);
            Assert.Equal("check.spouse = FAIL (expected = 0, actual missing)", result.Lines.Single());
        }

        [Fact]
        public void Evaluate_counts_a_missing_dotted_key_as_zero()
        {
            var actual = new Dictionary<string, long>();

            Assert.True(ScenarioCheck.Evaluate(new[] { new Expectation("report.str_ssc_report_error", Comparison.Equal, 0) }, actual).Passed);
            Assert.False(ScenarioCheck.Evaluate(new[] { new Expectation("start_type.king", Comparison.Equal, 1) }, actual).Passed);
        }

        [Fact]
        public void Evaluate_passes_only_when_every_check_passes()
        {
            var expectations = new[] { new Expectation("gold", Comparison.Equal, 1000), new Expectation("spouse", Comparison.Equal, 1) };
            var actual = new Dictionary<string, long> { ["gold"] = 1000, ["spouse"] = 0 };

            CheckResult result = ScenarioCheck.Evaluate(expectations, actual);

            Assert.False(result.Passed);
            Assert.Equal(2, result.Lines.Count);
        }

        [Theory]
        [InlineData(null, false)]
        [InlineData("", false)]
        [InlineData("0", false)]
        [InlineData("true", false)]
        [InlineData(" 1", false)]
        [InlineData("1", true)]
        public void Gate_is_on_only_for_exactly_one(string value, bool enabled)
        {
            Assert.Equal(enabled, AutoTestGate.IsEnabled(value));
        }
    }
}
