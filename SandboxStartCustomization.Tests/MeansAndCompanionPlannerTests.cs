using System.Linq;
using SandboxStartCustomization.Core;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    public class MeansPlannerTests
    {
        [Fact]
        public void Gold_replaces_the_start_gold()
        {
            var report = new StartReport();

            MeansPlan plan = MeansPlanner.Plan(50000, null, 2, report);

            Assert.Equal(50000, plan.Gold);
            Assert.Null(plan.RaiseClanTierTo);
            Assert.Equal(50000, Assert.Single(report.Lines, line => line.Id == TextIds.ReportGold).Arg("GOLD").Number);
        }

        [Fact]
        public void Zero_gold_is_a_real_choice()
        {
            MeansPlan plan = MeansPlanner.Plan(0, null, 0, new StartReport());

            Assert.Equal(0, plan.Gold);
        }

        [Fact]
        public void A_higher_tier_is_reached_through_renown()
        {
            var report = new StartReport();

            MeansPlan plan = MeansPlanner.Plan(null, 6, 5, report);

            Assert.Equal(6, plan.RaiseClanTierTo);
            Assert.Equal(6, Assert.Single(report.Lines).Arg("TIER").Number);
        }

        [Fact]
        public void A_lower_tier_keeps_the_current_tier_with_a_line()
        {
            var report = new StartReport();

            MeansPlan plan = MeansPlanner.Plan(null, 1, 3, report);

            Assert.Same(MeansPlan.None, plan);
            TextLine line = Assert.Single(report.Lines);
            Assert.Equal(TextIds.ReportClanTierKept, line.Id);
            Assert.Equal(3, line.Arg("TIER").Number);
        }

        [Fact]
        public void The_same_tier_changes_nothing()
        {
            var report = new StartReport();

            Assert.Same(MeansPlan.None, MeansPlanner.Plan(null, 2, 2, report));
            Assert.True(report.IsEmpty);
        }
    }

    public class CompanionPlannerTests
    {
        private static readonly CompanionInfo Ana = new CompanionInfo("ana", "Ana", false);
        private static readonly CompanionInfo Bor = new CompanionInfo("bor", "Bor", false);
        private static readonly CompanionInfo Cid = new CompanionInfo("cid", "Cid", false);
        private static readonly CompanionInfo Dov = new CompanionInfo("dov", "Dov", false);
        private static readonly CompanionInfo CaravanLeader = new CompanionInfo("lea", "Lea", true);

        [Fact]
        public void Vanilla_keeps_the_companions()
        {
            Assert.Same(CompanionPlan.None, CompanionPlanner.Plan(null, new[] { Ana, Bor }, false, new StartReport()));
        }

        [Fact]
        public void The_requested_total_already_met_changes_nothing()
        {
            var report = new StartReport();

            Assert.Same(CompanionPlan.None, CompanionPlanner.Plan(2, new[] { Ana, Bor }, false, report));
            Assert.True(report.IsEmpty);
        }

        [Fact]
        public void More_companions_are_added()
        {
            var report = new StartReport();

            CompanionPlan plan = CompanionPlanner.Plan(5, new[] { Ana, Bor }, false, report);

            Assert.Equal(3, plan.Add);
            Assert.Empty(plan.Release);
            Assert.True(report.IsEmpty);
        }

        [Fact]
        public void Fewer_companions_release_the_newest_first()
        {
            var report = new StartReport();

            CompanionPlan plan = CompanionPlanner.Plan(1, new[] { Ana, Bor, Cid, Dov }, false, report);

            Assert.Equal(new[] { Dov, Cid, Bor }, plan.Release);
            Assert.Equal(0, plan.Add);
            Assert.Equal(new[] { "Dov", "Cid", "Bor" }, report.Lines.Select(line => line.Arg("NAME").Text));
        }

        [Fact]
        public void A_party_leader_is_never_released()
        {
            var report = new StartReport();

            CompanionPlan plan = CompanionPlanner.Plan(1, new[] { Ana, CaravanLeader }, false, report);

            Assert.Equal(new[] { Ana }, plan.Release);
            Assert.DoesNotContain(report.Lines, line => line.Id == TextIds.ReportCompanionsKept);
        }

        [Fact]
        public void Trader_with_zero_keeps_the_caravan_leader_and_says_so()
        {
            var report = new StartReport();

            CompanionPlan plan = CompanionPlanner.Plan(0, new[] { CaravanLeader, Ana }, false, report);

            Assert.Equal(new[] { Ana }, plan.Release);
            TextLine kept = Assert.Single(report.Lines, line => line.Id == TextIds.ReportCompanionsKept);
            Assert.Equal(1, kept.Arg("COUNT").Number);
        }

        [Fact]
        public void Nobody_is_released_inside_a_settlement()
        {
            var report = new StartReport();

            CompanionPlan plan = CompanionPlanner.Plan(1, new[] { Ana, Bor, Cid }, true, report);

            Assert.Same(CompanionPlan.None, plan);
            TextLine line = Assert.Single(report.Lines);
            Assert.Equal(TextIds.ReportCompanionsInSettlement, line.Id);
            Assert.Equal(2, line.Arg("COUNT").Number);
        }

        [Fact]
        public void Companions_are_still_added_inside_a_settlement()
        {
            Assert.Equal(2, CompanionPlanner.Plan(3, new[] { Ana }, true, new StartReport()).Add);
        }
    }
}
