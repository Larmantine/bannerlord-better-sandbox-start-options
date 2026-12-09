using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using SandboxStartCustomization.Core;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    public class HoldingsPlannerTests
    {
        [Fact]
        public void Vanilla_keeps_the_fiefs()
        {
            var world = World(new[] { Town("t1", 0, 0, "old") }, new[] { Town("c1", 1, 0) });

            Assert.Same(HoldingsPlan.None, HoldingsPlanner.Plan(null, null, world, new StartReport()));
        }

        [Fact]
        public void Fewer_towns_return_the_newest_grants_to_their_previous_owners()
        {
            var report = new StartReport();
            var world = World(new[] { Town("t1", 0, 0, "clan_a"), Town("t2", 1, 0, "clan_b") }, new FiefInfo[0], home: "t1");

            HoldingsPlan plan = HoldingsPlanner.Plan(1, null, world, report);

            FiefInfo returned = Assert.Single(plan.Returns);
            Assert.Equal("t2", returned.Id);
            Assert.Equal("clan_b", returned.ReturnToClanId);
            Assert.Empty(plan.Grants);
            Assert.Null(plan.NewHomeId);
            TextLine line = Assert.Single(report.Lines);
            Assert.Equal(TextIds.ReportFiefReturned, line.Id);
            Assert.Equal("Town t2", line.Arg("FIEF").Text);
            Assert.Equal("Clan clan_b", line.Arg("CLAN").Text);
        }

        [Fact]
        public void A_fief_without_a_previous_owner_stays_and_says_so()
        {
            var report = new StartReport();
            var world = World(new[] { Castle("c1", 0, 0, "clan_a"), Castle("c2", 1, 0, null) }, new FiefInfo[0], home: "c1");

            HoldingsPlan plan = HoldingsPlanner.Plan(null, 0, world, report);

            Assert.Equal("c1", Assert.Single(plan.Returns).Id);
            TextLine kept = Assert.Single(report.Lines, line => line.Id == TextIds.ReportCastlesKept);
            Assert.Equal(1, kept.Arg("COUNT").Number);
        }

        [Fact]
        public void More_towns_come_from_the_closest_candidates()
        {
            var report = new StartReport();
            var world = World(
                new[] { Town("t1", 0, 0, "clan_a") },
                new[] { Town("far", 50, 0), Town("near", 2, 0), Town("mid", 10, 0), Castle("castle_near", 1, 0) },
                home: "t1");

            HoldingsPlan plan = HoldingsPlanner.Plan(3, null, world, report);

            Assert.Equal(new[] { "near", "mid" }, plan.Grants.Select(fief => fief.Id));
            Assert.Empty(plan.Returns);
            Assert.Null(plan.NewHomeId);
            Assert.Equal(2, report.Lines.Count(line => line.Id == TextIds.ReportFiefGranted));
        }

        [Fact]
        public void Equal_distances_are_broken_by_id()
        {
            var world = World(new[] { Town("t1", 0, 0, "clan_a") }, new[] { Town("b", 0, 1), Town("a", 1, 0) }, home: "t1");

            HoldingsPlan plan = HoldingsPlanner.Plan(2, null, world, new StartReport());

            Assert.Equal("a", Assert.Single(plan.Grants).Id);
        }

        [Fact]
        public void Too_few_candidates_give_a_shortfall_line()
        {
            var report = new StartReport();
            var world = World(new[] { Castle("c1", 0, 0, "clan_a") }, new[] { Castle("c2", 3, 3) }, home: "c1");

            HoldingsPlan plan = HoldingsPlanner.Plan(null, 4, world, report);

            Assert.Equal("c2", Assert.Single(plan.Grants).Id);
            TextLine shortLine = Assert.Single(report.Lines, line => line.Id == TextIds.ReportCastlesShort);
            Assert.Equal(2, shortLine.Arg("COUNT").Number);
        }

        [Fact]
        public void Without_fiefs_new_ones_cluster_around_the_party()
        {
            var world = World(new FiefInfo[0], new[] { Castle("west", -20, 0), Castle("east", 5, 0) }, home: "culture_town", anchorX: 4, anchorY: 0);

            HoldingsPlan plan = HoldingsPlanner.Plan(null, 1, world, new StartReport());

            Assert.Equal("east", Assert.Single(plan.Grants).Id);
        }

        [Fact]
        public void The_home_moves_to_a_remaining_fief_when_it_was_returned()
        {
            var report = new StartReport();
            var world = World(
                new[] { Town("t1", 0, 0, "clan_a"), Town("t2", 1, 0, "clan_b"), Castle("c1", 2, 0, "clan_c") },
                new FiefInfo[0],
                home: "t2");

            HoldingsPlan plan = HoldingsPlanner.Plan(1, null, world, report);

            Assert.Equal("t2", Assert.Single(plan.Returns).Id);
            Assert.Equal("t1", plan.NewHomeId);
            Assert.Equal("Town t1", Assert.Single(report.Lines, line => line.Id == TextIds.ReportHomeMoved).Arg("FIEF").Text);
        }

        [Fact]
        public void The_home_moves_to_the_first_grant_when_the_clan_had_no_fief()
        {
            var world = World(new FiefInfo[0], new[] { Castle("c9", 1, 1) }, home: "culture_town");

            HoldingsPlan plan = HoldingsPlanner.Plan(null, 1, world, new StartReport());

            Assert.Equal("c9", plan.NewHomeId);
        }

        [Fact]
        public void Returning_every_fief_keeps_the_home()
        {
            var world = World(new[] { Town("t1", 0, 0, "clan_a"), Town("t2", 1, 0, "clan_b") }, new FiefInfo[0], home: "t1");

            HoldingsPlan plan = HoldingsPlanner.Plan(0, null, world, new StartReport());

            Assert.Equal(new[] { "t2", "t1" }, plan.Returns.Select(fief => fief.Id));
            Assert.Null(plan.NewHomeId);
        }

        [Fact]
        public void Towns_and_castles_are_planned_separately()
        {
            var world = World(
                new[] { Town("t1", 0, 0, "clan_a"), Castle("c1", 1, 0, "clan_b") },
                new[] { Town("t2", 2, 0), Castle("c2", 3, 0) },
                home: "t1");

            HoldingsPlan plan = HoldingsPlanner.Plan(2, 0, world, new StartReport());

            Assert.Equal("c1", Assert.Single(plan.Returns).Id);
            Assert.Equal("t2", Assert.Single(plan.Grants).Id);
        }

        [Fact]
        public void A_ring_of_200_fiefs_plans_within_one_second()
        {
            var candidates = Enumerable.Range(0, 200)
                .Select(i => new FiefInfo("f" + i, "FiefInfo " + i, i % 2 == 0, (float)Math.Cos(i * 0.0314) * 100, (float)Math.Sin(i * 0.0314) * 100))
                .ToList();
            var world = World(new[] { Town("home", 100, 0, "clan_a") }, candidates, home: "home");

            var watch = Stopwatch.StartNew();
            HoldingsPlan plan = HoldingsPlanner.Plan(OptionCatalog.MaxFiefsPerKind, OptionCatalog.MaxFiefsPerKind, world, new StartReport());
            watch.Stop();

            Assert.Equal(7, plan.Grants.Count);
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1), "Planning took " + watch.Elapsed);
        }

        private static HoldingsWorld World(IReadOnlyList<FiefInfo> owned, IReadOnlyList<FiefInfo> candidates, string home = "home", float anchorX = 0, float anchorY = 0)
        {
            return new HoldingsWorld(owned, candidates, home, anchorX, anchorY);
        }

        private static FiefInfo Town(string id, float x, float y, string returnTo = null)
        {
            return new FiefInfo(id, "Town " + id, true, x, y, returnTo, returnTo == null ? null : "Clan " + returnTo);
        }

        private static FiefInfo Castle(string id, float x, float y, string returnTo = null)
        {
            return new FiefInfo(id, "Castle " + id, false, x, y, returnTo, returnTo == null ? null : "Clan " + returnTo);
        }
    }
}
