using System.Linq;
using SandboxStartCustomization.Core;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    public class OptionCatalogTests
    {
        [Fact]
        public void Option_ids_are_unique_and_prefixed()
        {
            var ids = OptionCatalog.All.Select(option => option.Id).ToList();

            Assert.Equal(ids.Count, ids.Distinct().Count());
            Assert.All(ids, id => Assert.StartsWith("SSC_", id));
        }

        [Fact]
        public void Item_ids_are_globally_unique_and_prefixed()
        {
            var itemIds = OptionCatalog.All.SelectMany(option => option.Items).Select(item => item.Id).ToList();

            Assert.Equal(itemIds.Count, itemIds.Distinct().Count());
            Assert.All(itemIds, id => Assert.StartsWith("ssc_", id));
        }

        [Fact]
        public void Own_categories_are_prefixed()
        {
            var own = OptionCatalog.All.Select(option => option.CategoryId).Where(id => id != CategoryIds.Scenarios).Distinct();

            Assert.All(own, id => Assert.StartsWith("SSC_", id));
        }

        [Theory]
        [InlineData(OptionIds.Companions)]
        [InlineData(OptionIds.Towns)]
        [InlineData(OptionIds.Castles)]
        [InlineData(OptionIds.Gold)]
        [InlineData(OptionIds.ClanTier)]
        public void Options_with_a_vanilla_meaning_start_with_the_vanilla_item(string optionId)
        {
            OptionDefinition option = OptionCatalog.Get(optionId);

            Assert.True(option.DefaultItem.IsVanilla);
            Assert.Single(option.Items, item => item.IsVanilla);
        }

        [Theory]
        [InlineData(OptionIds.Children)]
        [InlineData(OptionIds.Siblings)]
        public void Family_counts_default_to_zero_and_have_no_vanilla_item(string optionId)
        {
            OptionDefinition option = OptionCatalog.Get(optionId);

            Assert.Equal(0, option.DefaultItem.Value);
            Assert.DoesNotContain(option.Items, item => item.IsVanilla);
        }

        [Fact]
        public void Bool_options_have_no_items_and_list_options_have_some()
        {
            Assert.All(OptionCatalog.All, option =>
                Assert.Equal(option.Kind == OptionKind.Bool, option.Items.Count == 0));
        }

        [Fact]
        public void Item_ranges_match_the_design()
        {
            Assert.Equal(Enumerable.Range(0, 9), Values(OptionIds.Companions));
            Assert.Equal(Enumerable.Range(0, 5), Values(OptionIds.Children));
            Assert.Equal(Enumerable.Range(0, 5), Values(OptionIds.Siblings));
            Assert.Equal(Enumerable.Range(0, 5), Values(OptionIds.Towns));
            Assert.Equal(Enumerable.Range(0, 5), Values(OptionIds.Castles));
            Assert.Equal(new[] { 0, 1000, 5000, 10000, 25000, 50000, 100000, 250000 }, Values(OptionIds.Gold));
            Assert.Equal(Enumerable.Range(0, 7), Values(OptionIds.ClanTier));
        }

        [Theory]
        [InlineData(StartTypes.King, true)]
        [InlineData(StartTypes.Vassal, true)]
        [InlineData(StartTypes.Default, false)]
        [InlineData(StartTypes.Mercenary, false)]
        [InlineData(StartTypes.Trader, false)]
        [InlineData(StartTypes.Outlaw, false)]
        [InlineData(StartTypes.Beggar, false)]
        [InlineData(StartTypes.FleetAdmiral, false)]
        [InlineData(StartTypes.MerchantVenturer, false)]
        [InlineData("some_other_mod_start", false)]
        public void Holdings_items_other_than_vanilla_need_king_or_vassal(string startType, bool allowed)
        {
            var state = new ScreenState(startType, null, false);

            foreach (string optionId in new[] { OptionIds.Towns, OptionIds.Castles })
            {
                OptionDefinition option = OptionCatalog.Get(optionId);
                Assert.Null(OptionCatalog.BlockReason(optionId, option.DefaultItem, state));
                foreach (OptionItem item in option.Items.Where(item => !item.IsVanilla))
                {
                    TextLine reason = OptionCatalog.BlockReason(optionId, item, state);
                    Assert.Equal(allowed, reason == null);
                    if (reason != null)
                    {
                        Assert.Equal(TextIds.ReasonHoldings, reason.Id);
                    }
                }
            }
        }

        [Theory]
        [InlineData(StartTypes.Default, 0)]
        [InlineData("", 0)]
        [InlineData(null, 0)]
        [InlineData(StartTypes.King, 5)]
        [InlineData(StartTypes.Vassal, 2)]
        [InlineData(StartTypes.FleetAdmiral, 2)]
        [InlineData(StartTypes.Mercenary, 1)]
        [InlineData(StartTypes.Trader, 1)]
        [InlineData(StartTypes.MerchantVenturer, 1)]
        [InlineData(StartTypes.Outlaw, 0)]
        [InlineData(StartTypes.Beggar, 0)]
        public void Tier_items_below_the_start_minimum_are_blocked(string startType, int minimum)
        {
            Assert.Equal(minimum, StartTypes.MinimumClanTier(startType));
            var state = new ScreenState(startType, null, false);

            foreach (OptionItem item in OptionCatalog.Get(OptionIds.ClanTier).Items.Where(item => !item.IsVanilla))
            {
                TextLine reason = OptionCatalog.BlockReason(OptionIds.ClanTier, item, state);
                Assert.Equal(item.Value < minimum, reason != null);
                if (reason != null)
                {
                    Assert.Equal(TextIds.ReasonClanTier, reason.Id);
                    Assert.Equal(minimum, reason.Arg("TIER").Number);
                }
            }
        }

        [Theory]
        [InlineData(StartTypes.Default, null, 0)]
        [InlineData(StartTypes.Default, 3, 3)]
        [InlineData(StartTypes.King, null, 5)]
        [InlineData(StartTypes.King, 6, 6)]
        [InlineData(StartTypes.King, 2, 5)]
        [InlineData(StartTypes.Trader, null, 1)]
        public void Staged_tier_is_the_chosen_tier_but_at_least_the_start_minimum(string startType, int? chosen, int staged)
        {
            Assert.Equal(staged, new ScreenState(startType, chosen, false).StagedClanTier);
        }

        [Theory]
        [InlineData(StartTypes.Default, null, 3)]
        [InlineData(StartTypes.Default, 2, 5)]
        [InlineData(StartTypes.Vassal, null, 5)]
        [InlineData(StartTypes.King, null, 8)]
        [InlineData(StartTypes.Default, 6, 9)]
        public void Companion_items_above_the_limit_are_blocked(string startType, int? chosenTier, int cap)
        {
            var state = new ScreenState(startType, chosenTier, false);
            OptionDefinition option = OptionCatalog.Get(OptionIds.Companions);

            Assert.Null(OptionCatalog.BlockReason(OptionIds.Companions, option.DefaultItem, state));
            foreach (OptionItem item in option.Items.Where(item => !item.IsVanilla))
            {
                TextLine reason = OptionCatalog.BlockReason(OptionIds.Companions, item, state);
                Assert.Equal(item.Value > cap, reason != null);
                if (reason != null)
                {
                    Assert.Equal(TextIds.ReasonCompanionCap, reason.Id);
                    Assert.Equal(state.StagedClanTier, reason.Arg("TIER").Number);
                    Assert.Equal(cap, reason.Arg("CAP").Number);
                }
            }
        }

        [Fact]
        public void Children_are_hidden_while_the_spouse_is_off()
        {
            Assert.True(OptionCatalog.IsHidden(OptionIds.Children, new ScreenState(StartTypes.Default, null, false)));
            Assert.False(OptionCatalog.IsHidden(OptionIds.Children, new ScreenState(StartTypes.Default, null, true)));
            Assert.All(
                OptionCatalog.All.Where(option => option.Id != OptionIds.Children),
                option => Assert.False(OptionCatalog.IsHidden(option.Id, new ScreenState(StartTypes.Default, null, false))));
        }

        [Fact]
        public void Unrestricted_options_never_block_an_item()
        {
            var state = new ScreenState(StartTypes.Beggar, null, false);

            foreach (string optionId in new[] { OptionIds.Children, OptionIds.Siblings, OptionIds.Gold })
            {
                Assert.All(OptionCatalog.Get(optionId).Items, item => Assert.Null(OptionCatalog.BlockReason(optionId, item, state)));
            }
        }

        private static int[] Values(string optionId)
        {
            return OptionCatalog.Get(optionId).Items.Where(item => !item.IsVanilla).Select(item => item.Value.Value).ToArray();
        }
    }
}
