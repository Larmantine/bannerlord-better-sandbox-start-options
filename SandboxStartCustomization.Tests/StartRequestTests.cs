using System.Collections.Generic;
using SandboxStartCustomization.Core;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    public class StartRequestTests
    {
        [Fact]
        public void Null_data_gives_a_vanilla_request_without_lines()
        {
            var report = new StartReport();

            StartRequest request = StartRequest.Parse(null, null, report);

            Assert.True(request.IsVanilla);
            Assert.Equal(StartTypes.Default, request.StartType);
            Assert.True(report.IsEmpty);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Default_start_reads_as_default(string startType)
        {
            StartRequest request = StartRequest.Parse(new Dictionary<string, object>(), startType, new StartReport());

            Assert.Equal(StartTypes.Default, request.StartType);
            Assert.True(request.IsVanilla);
        }

        [Fact]
        public void Unlock_alone_changes_nothing()
        {
            var report = new StartReport();

            StartRequest request = StartRequest.Parse(Values((OptionIds.UnlockAllStarts, true)), StartTypes.King, report);

            Assert.True(request.IsVanilla);
            Assert.True(report.IsEmpty);
        }

        [Fact]
        public void Valid_values_round_trip()
        {
            var report = new StartReport();
            var values = Values(
                (OptionIds.Companions, "ssc_companions_6"),
                (OptionIds.Spouse, true),
                (OptionIds.Children, "ssc_children_3"),
                (OptionIds.Siblings, "ssc_siblings_2"),
                (OptionIds.Towns, "ssc_towns_0"),
                (OptionIds.Castles, "ssc_castles_4"),
                (OptionIds.Gold, "ssc_gold_250000"),
                (OptionIds.ClanTier, "ssc_clantier_6"));

            StartRequest request = StartRequest.Parse(values, StartTypes.King, report);

            Assert.True(report.IsEmpty, string.Join("; ", report.Lines));
            Assert.Equal(6, request.Companions);
            Assert.True(request.Spouse);
            Assert.Equal(3, request.Children);
            Assert.Equal(2, request.Siblings);
            Assert.Equal(0, request.Towns);
            Assert.Equal(4, request.Castles);
            Assert.Equal(250000, request.Gold);
            Assert.Equal(6, request.ClanTier);
            Assert.False(request.IsVanilla);
        }

        [Fact]
        public void Every_item_round_trips_where_its_rules_allow_it()
        {
            foreach (OptionDefinition option in OptionCatalog.All)
            {
                foreach (OptionItem item in option.Items)
                {
                    var values = Values((option.Id, item.Id), (OptionIds.Spouse, true), (OptionIds.ClanTier, "ssc_clantier_6"));
                    if (option.Id == OptionIds.ClanTier)
                    {
                        values = Values((option.Id, item.Id));
                    }

                    var report = new StartReport();
                    StartRequest request = StartRequest.Parse(values, option.Id == OptionIds.ClanTier ? StartTypes.Default : StartTypes.King, report);

                    Assert.True(report.IsEmpty, option.Id + "/" + item.Id + ": " + string.Join("; ", report.Lines));
                    Assert.Equal(item.Value, ValueOf(request, option.Id));
                }
            }
        }

        [Theory]
        [InlineData(OptionIds.Gold, 1000)]
        [InlineData(OptionIds.Gold, "ssc_gold_7")]
        [InlineData(OptionIds.Gold, "ssc_towns_1")]
        [InlineData(OptionIds.Companions, null)]
        [InlineData(OptionIds.Spouse, "true")]
        [InlineData(OptionIds.Spouse, 1)]
        public void Foreign_or_malformed_values_fall_back_with_a_line(string optionId, object raw)
        {
            var report = new StartReport();

            StartRequest request = StartRequest.Parse(Values((optionId, raw)), StartTypes.King, report);

            Assert.True(request.IsVanilla);
            TextLine line = Assert.Single(report.Lines);
            Assert.Equal(TextIds.ReportIgnored, line.Id);
            Assert.Equal(TextArgKind.OptionName, line.Arg("OPTION").Kind);
            Assert.Equal(optionId, line.Arg("OPTION").Text);
        }

        [Theory]
        [InlineData(StartTypes.Trader, OptionIds.Towns, "ssc_towns_2")]
        [InlineData(StartTypes.Default, OptionIds.Castles, "ssc_castles_0")]
        [InlineData(StartTypes.King, OptionIds.ClanTier, "ssc_clantier_4")]
        [InlineData(StartTypes.Default, OptionIds.Companions, "ssc_companions_4")]
        [InlineData(StartTypes.Vassal, OptionIds.Companions, "ssc_companions_6")]
        [InlineData(StartTypes.Default, OptionIds.Children, "ssc_children_2")]
        public void Values_that_break_a_rule_fall_back_with_a_line(string startType, string optionId, string itemId)
        {
            var report = new StartReport();

            StartRequest request = StartRequest.Parse(Values((optionId, itemId)), startType, report);

            Assert.True(request.IsVanilla);
            TextLine line = Assert.Single(report.Lines);
            Assert.Equal(TextIds.ReportIgnored, line.Id);
            Assert.Equal(optionId, line.Arg("OPTION").Text);
        }

        [Fact]
        public void The_companion_cap_follows_the_chosen_tier()
        {
            var report = new StartReport();

            StartRequest request = StartRequest.Parse(
                Values((OptionIds.ClanTier, "ssc_clantier_3"), (OptionIds.Companions, "ssc_companions_6")),
                StartTypes.Default,
                report);

            Assert.True(report.IsEmpty);
            Assert.Equal(6, request.Companions);
            Assert.Equal(3, request.ClanTier);
        }

        [Fact]
        public void A_tier_below_the_minimum_falls_back_and_the_cap_uses_the_minimum()
        {
            var report = new StartReport();

            StartRequest request = StartRequest.Parse(
                Values((OptionIds.ClanTier, "ssc_clantier_1"), (OptionIds.Companions, "ssc_companions_5")),
                StartTypes.Vassal,
                report);

            Assert.Null(request.ClanTier);
            Assert.Equal(5, request.Companions);
            TextLine line = Assert.Single(report.Lines);
            Assert.Equal(OptionIds.ClanTier, line.Arg("OPTION").Text);
        }

        [Fact]
        public void Vanilla_items_are_vanilla()
        {
            var report = new StartReport();
            var values = Values(
                (OptionIds.Companions, "ssc_companions_vanilla"),
                (OptionIds.Towns, "ssc_towns_vanilla"),
                (OptionIds.Castles, "ssc_castles_vanilla"),
                (OptionIds.Gold, "ssc_gold_vanilla"),
                (OptionIds.ClanTier, "ssc_clantier_vanilla"),
                (OptionIds.Spouse, false),
                (OptionIds.Siblings, "ssc_siblings_0"));

            StartRequest request = StartRequest.Parse(values, StartTypes.Beggar, report);

            Assert.True(request.IsVanilla);
            Assert.True(report.IsEmpty);
        }

        private static Dictionary<string, object> Values(params (string Id, object Value)[] pairs)
        {
            var values = new Dictionary<string, object>();
            foreach ((string id, object value) in pairs)
            {
                values[id] = value;
            }

            return values;
        }

        private static int? ValueOf(StartRequest request, string optionId)
        {
            switch (optionId)
            {
                case OptionIds.Companions: return request.Companions;
                case OptionIds.Children: return request.Children;
                case OptionIds.Siblings: return request.Siblings;
                case OptionIds.Towns: return request.Towns;
                case OptionIds.Castles: return request.Castles;
                case OptionIds.Gold: return request.Gold;
                case OptionIds.ClanTier: return request.ClanTier;
                default: return null;
            }
        }
    }
}
