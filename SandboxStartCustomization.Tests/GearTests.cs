using System;
using System.Collections.Generic;
using System.Linq;
using SandboxStartCustomization.Core;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    /// <summary>Relatives' gear follows the start type (D-013, docs/plans/gear-tiers.md).</summary>
    public class GearTests
    {
        private const int ComesOfAge = 18;
        private const int TeenAge = 14;

        [Theory]
        [InlineData(StartTypes.Beggar, StartGear.Beggar)]
        [InlineData(StartTypes.Trader, StartGear.Notable)]
        [InlineData(StartTypes.MerchantVenturer, StartGear.Notable)]
        [InlineData(StartTypes.Vassal, StartGear.Lord)]
        [InlineData(StartTypes.King, StartGear.Lord)]
        [InlineData(StartTypes.FleetAdmiral, StartGear.Lord)]
        [InlineData(StartTypes.Default, StartGear.Creation)]
        [InlineData(StartTypes.Mercenary, StartGear.Creation)]
        [InlineData(StartTypes.Outlaw, StartGear.Creation)]
        [InlineData("some_mod_start", StartGear.Creation)]
        [InlineData("", StartGear.Creation)]
        [InlineData(null, StartGear.Creation)]
        [InlineData("King", StartGear.Creation)]
        public void Each_start_type_has_the_gear_vanilla_gives_the_player(string startType, StartGear expected)
        {
            Assert.Equal(expected, StartTypes.Gear(startType));
        }

        [Theory]
        [InlineData(StartGear.Lord, 0, Outfit.Keep)]
        [InlineData(StartGear.Lord, 13, Outfit.Keep)]
        [InlineData(StartGear.Lord, 14, Outfit.Keep)]
        [InlineData(StartGear.Lord, 17, Outfit.Keep)]
        [InlineData(StartGear.Lord, 18, Outfit.Keep)]
        [InlineData(StartGear.Lord, 80, Outfit.Keep)]
        [InlineData(StartGear.Beggar, 0, Outfit.BeggarChild)]
        [InlineData(StartGear.Beggar, 13, Outfit.BeggarChild)]
        [InlineData(StartGear.Beggar, 14, Outfit.BeggarChild)]
        [InlineData(StartGear.Beggar, 17, Outfit.BeggarChild)]
        [InlineData(StartGear.Beggar, 18, Outfit.BeggarAdult)]
        [InlineData(StartGear.Beggar, 80, Outfit.BeggarAdult)]
        [InlineData(StartGear.Creation, 0, Outfit.ChildClothes)]
        [InlineData(StartGear.Creation, 13, Outfit.ChildClothes)]
        [InlineData(StartGear.Creation, 14, Outfit.TeenClothes)]
        [InlineData(StartGear.Creation, 17, Outfit.TeenClothes)]
        [InlineData(StartGear.Creation, 18, Outfit.CreationAdult)]
        [InlineData(StartGear.Creation, 80, Outfit.CreationAdult)]
        [InlineData(StartGear.Notable, 0, Outfit.ChildClothes)]
        [InlineData(StartGear.Notable, 13, Outfit.ChildClothes)]
        [InlineData(StartGear.Notable, 14, Outfit.TeenClothes)]
        [InlineData(StartGear.Notable, 17, Outfit.TeenClothes)]
        [InlineData(StartGear.Notable, 18, Outfit.NotableAdult)]
        [InlineData(StartGear.Notable, 80, Outfit.NotableAdult)]
        public void A_relative_is_dressed_by_start_gear_and_age(StartGear gear, int age, Outfit expected)
        {
            Assert.Equal(expected, Outfits.For(gear, age, ComesOfAge, TeenAge));
        }

        [Theory]
        [InlineData("player_char_creation_vlandia_guard_m", true)]
        [InlineData("player_char_creation_vlandia_hunter_m", true)]
        [InlineData("player_char_creation_vlandia_guard_f", false)]
        [InlineData("player_char_creation_empire_guard_m", false)]
        [InlineData("player_char_creation_vlandia_6_m", false)]
        [InlineData("player_char_creation_vlandia_shipmaster_m", false)]
        [InlineData("player_char_creation_vlandia_some_thing_m", false)]
        [InlineData("player_char_creation_vlandia__m", false)]
        [InlineData("player_char_creation_vlandia_m", false)]
        [InlineData("player_char_creation_vlandia_", false)]
        [InlineData("player_char_creation_vlandia", false)]
        [InlineData("player_char_creation_show_vlandia", false)]
        [InlineData("player_char_creation_default", false)]
        [InlineData("player_char_creation_childhood_age_vlandia_farmer_m", false)]
        [InlineData("player_char_creation_education_age_vlandia_farmer_m", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void Adult_outfits_are_reachable_creation_backgrounds_of_the_culture_and_sex(string id, bool expected)
        {
            Assert.Equal(expected, CreationOutfitIds.IsAdult(id, "vlandia", false));
        }

        [Fact]
        public void A_female_relative_takes_female_outfits()
        {
            Assert.True(CreationOutfitIds.IsAdult("player_char_creation_nord_seafarer_f", "nord", true));
            Assert.False(CreationOutfitIds.IsAdult("player_char_creation_nord_seafarer_m", "nord", true));
            Assert.False(CreationOutfitIds.IsAdult("player_char_creation_nord_shipmaster_f", "nord", true));
        }

        [Theory]
        [InlineData("player_char_creation_childhood_age_aserai_farmer_f", true, false)]
        [InlineData("player_char_creation_education_age_aserai_farmer_f", false, true)]
        [InlineData("player_char_creation_childhood_age_aserai_farmer_m", false, false)]
        [InlineData("player_char_creation_education_age_empire_farmer_f", false, false)]
        [InlineData("player_char_creation_childhood_age_aserai_two_parts_f", false, false)]
        [InlineData("player_char_creation_childhood_age_aserai_f", false, false)]
        [InlineData("player_char_creation_aserai_guard_f", false, false)]
        [InlineData("player_char_creation_default", false, false)]
        public void Child_and_teen_outfits_match_their_own_rosters_only(string id, bool child, bool teen)
        {
            Assert.Equal(child, CreationOutfitIds.IsChild(id, "aserai", true));
            Assert.Equal(teen, CreationOutfitIds.IsTeen(id, "aserai", true));
        }

        [Fact]
        public void The_tally_counts_each_known_key_and_refuses_others()
        {
            var tally = new OutfitTally();
            tally.Add(OutfitTally.CreationAdult);
            tally.Add(OutfitTally.CreationAdult);
            tally.Add(OutfitTally.Missing);

            Assert.Equal(2, tally.Count(OutfitTally.CreationAdult));
            Assert.Equal(1, tally.Count(OutfitTally.Missing));
            Assert.Equal(0, tally.Count(OutfitTally.Keep));
            Assert.Throws<ArgumentException>(() => tally.Add("creation"));
            Assert.Equal(OutfitTally.Keys.Count, OutfitTally.Keys.Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(10, OutfitTally.Keys.Count);
        }

        [Theory]
        [InlineData(StartTypes.Beggar, StartGear.Beggar)]
        [InlineData(StartTypes.Trader, StartGear.Notable)]
        [InlineData(StartTypes.Vassal, StartGear.Lord)]
        [InlineData(StartTypes.Default, StartGear.Creation)]
        public void The_family_plan_carries_the_gear_of_the_start(string startType, StartGear expected)
        {
            var report = new StartReport();
            StartRequest request = StartRequest.Parse(new Dictionary<string, object> { [OptionIds.Spouse] = true }, startType, report);

            StartPlan plan = StartPlanner.Create(request, World(), 7, report);

            Assert.NotNull(plan.Family.Spouse);
            Assert.Equal(expected, plan.Family.Gear);
        }

        /// <summary>Invariant 1: untouched SSC options give the vanilla start, also in a start whose gear rule would dress relatives.</summary>
        [Theory]
        [InlineData(StartTypes.Beggar)]
        [InlineData(StartTypes.Trader)]
        [InlineData(StartTypes.Default)]
        public void Untouched_options_create_and_dress_no_one(string startType)
        {
            var report = new StartReport();
            StartRequest request = StartRequest.Parse(new Dictionary<string, object>(), startType, report);

            StartPlan plan = StartPlanner.Create(request, World(), 7, report);

            Assert.Same(StartPlan.Empty, plan);
            Assert.True(plan.Family.IsEmpty);
            Assert.True(report.IsEmpty);
        }

        private static WorldSnapshot World()
        {
            return new WorldSnapshot(
                1,
                new CompanionInfo[0],
                false,
                new HoldingsWorld(new FiefInfo[0], new FiefInfo[0], "town_1", 0, 0),
                new PlayerInfo(30, false, false, false, ComesOfAge));
        }
    }
}
