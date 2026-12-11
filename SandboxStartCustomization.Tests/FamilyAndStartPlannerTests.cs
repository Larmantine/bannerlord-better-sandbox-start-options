using System.Collections.Generic;
using System.Linq;
using SandboxStartCustomization.Core;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    public class FamilyPlannerTests
    {
        private const int ComingOfAge = 18;

        public static IEnumerable<object[]> Seeds => Enumerable.Range(0, 25).Select(seed => new object[] { (uint)(seed * 7919) });

        [Fact]
        public void Nothing_requested_gives_no_family()
        {
            Assert.Same(FamilyPlan.None, Plan(false, 0, 0, Player(30)));
        }

        [Theory]
        [MemberData(nameof(Seeds))]
        public void The_spouse_is_of_the_other_sex_and_close_in_age(uint seed)
        {
            foreach (bool playerIsFemale in new[] { false, true })
            {
                FamilyPlan plan = Plan(true, 0, 0, Player(30, playerIsFemale), seed: seed);

                Assert.Equal(!playerIsFemale, plan.Spouse.IsFemale);
                Assert.InRange(plan.Spouse.Age, 30, 30 + FamilyPlanner.MaxSpouseAgeGap);
                Assert.True(plan.Spouse.JoinsParty);
            }
        }

        [Fact]
        public void An_existing_spouse_blocks_spouse_and_children()
        {
            var report = new StartReport();

            FamilyPlan plan = FamilyPlanner.Plan(StartGear.Creation, true, 3, 0, new PlayerInfo(30, false, true, false, ComingOfAge), new SeededRandom(1), report);

            Assert.Null(plan.Spouse);
            Assert.Empty(plan.Children);
            Assert.Equal(TextIds.ReportSpouseExists, Assert.Single(report.Lines).Id);
        }

        [Fact]
        public void Children_need_a_spouse()
        {
            FamilyPlan plan = Plan(false, 4, 0, Player(40));

            Assert.Empty(plan.Children);
        }

        [Theory]
        [MemberData(nameof(Seeds))]
        public void Children_are_1_to_younger_parent_minus_coming_of_age_and_live_at_home(uint seed)
        {
            FamilyPlan plan = Plan(true, 4, 0, Player(25), seed: seed);

            Assert.Equal(4, plan.Children.Count);
            int maxAge = System.Math.Min(25, plan.Spouse.Age) - ComingOfAge;
            Assert.All(plan.Children, child =>
            {
                Assert.InRange(child.Age, 1, maxAge);
                Assert.False(child.JoinsParty);
            });
            Assert.Equal(plan.Children.OrderByDescending(child => child.Age).Select(child => child.Age), plan.Children.Select(child => child.Age));
        }

        [Fact]
        public void A_player_under_19_gets_no_child_and_a_line()
        {
            var report = new StartReport();

            FamilyPlan plan = FamilyPlanner.Plan(StartGear.Creation, true, 2, 0, Player(18), new SeededRandom(3), report);

            Assert.NotNull(plan.Spouse);
            Assert.Empty(plan.Children);
            TextLine line = Assert.Single(report.Lines);
            Assert.Equal(TextIds.ReportChildrenTooYoung, line.Id);
            Assert.Equal(19, line.Arg("AGE").Number);
        }

        [Fact]
        public void A_player_aged_19_can_have_a_one_year_old()
        {
            FamilyPlan plan = Plan(true, 1, 0, Player(19), seed: 5);

            Assert.Equal(1, Assert.Single(plan.Children).Age);
        }

        [Theory]
        [MemberData(nameof(Seeds))]
        public void Siblings_are_within_ten_years_and_adults_join_the_party(uint seed)
        {
            FamilyPlan plan = Plan(false, 0, 4, Player(22), seed: seed);

            Assert.Equal(4, plan.Siblings.Count);
            Assert.All(plan.Siblings, sibling =>
            {
                Assert.InRange(sibling.Age, 22 - FamilyPlanner.MaxSiblingAgeGap, 22 + FamilyPlanner.MaxSiblingAgeGap);
                Assert.Equal(sibling.Age >= ComingOfAge, sibling.JoinsParty);
            });
        }

        [Theory]
        [MemberData(nameof(Seeds))]
        public void Siblings_come_with_two_late_parents_old_enough_for_every_child(uint seed)
        {
            FamilyPlan plan = Plan(false, 0, 3, Player(20), seed: seed);

            Assert.Equal(2, plan.Parents.Count);
            Assert.False(plan.Parents[0].IsFemale);
            Assert.True(plan.Parents[1].IsFemale);
            int youngest = plan.Siblings.Select(sibling => sibling.Age).Append(20).Min();
            int oldest = plan.Siblings.Select(sibling => sibling.Age).Append(20).Max();
            Assert.All(plan.Parents, parent =>
            {
                Assert.InRange(parent.DiedYearsAgo, 1, youngest);
                Assert.True(parent.BornYearsAgo - oldest >= ComingOfAge, "A parent was too young at the oldest child's birth.");
                Assert.True(parent.BornYearsAgo > parent.DiedYearsAgo);
            });
        }

        [Fact]
        public void No_siblings_means_no_parents()
        {
            FamilyPlan plan = Plan(true, 2, 0, Player(35));

            Assert.Empty(plan.Parents);
        }

        [Fact]
        public void A_player_with_parents_gets_no_new_parents()
        {
            FamilyPlan plan = FamilyPlanner.Plan(StartGear.Creation, false, 0, 2, new PlayerInfo(30, false, false, true, ComingOfAge), new SeededRandom(9), new StartReport());

            Assert.Equal(2, plan.Siblings.Count);
            Assert.Empty(plan.Parents);
        }

        [Fact]
        public void The_same_seed_gives_the_same_family()
        {
            FamilyPlan first = Plan(true, 4, 4, Player(40), seed: 1234);
            FamilyPlan second = Plan(true, 4, 4, Player(40), seed: 1234);

            Assert.Equal(Describe(first), Describe(second));
        }

        private static FamilyPlan Plan(bool spouse, int children, int siblings, PlayerInfo player, uint seed = 42)
        {
            return FamilyPlanner.Plan(StartGear.Creation, spouse, children, siblings, player, new SeededRandom(seed), new StartReport());
        }

        private static PlayerInfo Player(int age, bool isFemale = false)
        {
            return new PlayerInfo(age, isFemale, false, false, ComingOfAge);
        }

        private static string Describe(FamilyPlan plan)
        {
            IEnumerable<string> heroes = new[] { plan.Spouse }.Concat(plan.Children).Concat(plan.Siblings)
                .Select(hero => hero == null ? "-" : hero.IsFemale + "/" + hero.Age + "/" + hero.JoinsParty);
            IEnumerable<string> parents = plan.Parents.Select(parent => parent.IsFemale + "/" + parent.BornYearsAgo + "/" + parent.DiedYearsAgo);
            return string.Join(";", heroes.Concat(parents));
        }
    }

    public class StartPlannerTests
    {
        [Fact]
        public void A_vanilla_request_gives_the_empty_plan_and_no_line()
        {
            var report = new StartReport();
            StartRequest request = StartRequest.Parse(new Dictionary<string, object>(), "king", report);

            StartPlan plan = StartPlanner.Create(request, SomeWorld(), 7, report);

            Assert.Same(StartPlan.Empty, plan);
            Assert.True(report.IsEmpty);
        }

        [Fact]
        public void Only_requested_parts_are_planned()
        {
            var report = new StartReport();
            StartRequest request = StartRequest.Parse(new Dictionary<string, object> { [OptionIds.Gold] = "ssc_gold_5000" }, "trader", report);

            StartPlan plan = StartPlanner.Create(request, SomeWorld(), 7, report);

            Assert.Equal(5000, plan.Means.Gold);
            Assert.Same(HoldingsPlan.None, plan.Holdings);
            Assert.Same(CompanionPlan.None, plan.Companions);
            Assert.Same(FamilyPlan.None, plan.Family);
            Assert.Equal(TextIds.ReportGold, Assert.Single(report.Lines).Id);
        }

        [Fact]
        public void Seeded_random_stays_in_range_and_repeats()
        {
            var first = new SeededRandom(99);
            var second = new SeededRandom(99);
            for (int i = 0; i < 1000; i++)
            {
                int value = first.Next(-3, 4);
                Assert.InRange(value, -3, 4);
                Assert.Equal(value, second.Next(-3, 4));
            }

            Assert.Equal(5, new SeededRandom(1).Next(5, 5));
        }

        private static WorldSnapshot SomeWorld()
        {
            return new WorldSnapshot(
                1,
                new[] { new CompanionInfo("a", "A", true), new CompanionInfo("b", "B", false) },
                false,
                new HoldingsWorld(new FiefInfo[0], new FiefInfo[0], "town_1", 0, 0),
                new PlayerInfo(30, false, false, false, 18));
        }
    }
}
