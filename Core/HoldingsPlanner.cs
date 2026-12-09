using System;
using System.Collections.Generic;
using System.Linq;

namespace SandboxStartCustomization.Core
{
    public sealed class HoldingsPlan
    {
        public static readonly HoldingsPlan None = new HoldingsPlan(new FiefInfo[0], new FiefInfo[0], null);

        public HoldingsPlan(IReadOnlyList<FiefInfo> returns, IReadOnlyList<FiefInfo> grants, string newHomeId)
        {
            Returns = returns;
            Grants = grants;
            NewHomeId = newHomeId;
        }

        /// <summary>Owned fiefs to give back to <see cref="FiefInfo.ReturnToClanId"/>, newest first.</summary>
        public IReadOnlyList<FiefInfo> Returns { get; }

        /// <summary>Candidate fiefs to give to the player clan, closest first.</summary>
        public IReadOnlyList<FiefInfo> Grants { get; }

        /// <summary>The fief that becomes the clan's home, or null to keep the home.</summary>
        public string NewHomeId { get; }
    }

    /// <summary>
    /// Brings the clan's towns and castles to the requested counts.
    /// Fewer returns the newest fiefs the start gave; more takes the fiefs of the player's kingdom closest to the clan's fiefs.
    /// Work is bounded (invariant 4): each candidate is measured once.
    /// </summary>
    public static class HoldingsPlanner
    {
        public static HoldingsPlan Plan(int? towns, int? castles, HoldingsWorld world, StartReport report)
        {
            if (towns == null && castles == null)
            {
                return HoldingsPlan.None;
            }

            var kept = world.Owned.ToList();
            var returns = new List<FiefInfo>();
            int missingTowns = Shrink(towns, true, kept, returns, report);
            int missingCastles = Shrink(castles, false, kept, returns, report);

            List<FiefInfo> ranked = RankByDistance(world.Candidates, kept, world.AnchorX, world.AnchorY);
            List<FiefInfo> grants = Take(ranked, true, missingTowns, TextIds.ReportTownsShort, report);
            grants.AddRange(Take(ranked, false, missingCastles, TextIds.ReportCastlesShort, report));

            string newHomeId = null;
            if (returns.Count > 0 || grants.Count > 0)
            {
                List<FiefInfo> final = kept.Concat(grants).ToList();
                if (final.Count > 0 && final.All(fief => fief.Id != world.HomeSettlementId))
                {
                    newHomeId = final[0].Id;
                    report.Add(TextIds.ReportHomeMoved, TextArg.Literal("FIEF", final[0].Name));
                }
            }

            return new HoldingsPlan(returns, grants, newHomeId);
        }

        /// <summary>Returns the newest returnable fiefs of one kind above the target. Gives how many of that kind are missing.</summary>
        private static int Shrink(int? target, bool isTown, List<FiefInfo> kept, List<FiefInfo> returns, StartReport report)
        {
            if (target == null)
            {
                return 0;
            }

            List<FiefInfo> ofKind = kept.Where(fief => fief.IsTown == isTown).ToList();
            int surplus = ofKind.Count - target.Value;
            if (surplus <= 0)
            {
                return -surplus;
            }

            for (int i = ofKind.Count - 1; i >= 0 && surplus > 0; i--)
            {
                FiefInfo fief = ofKind[i];
                if (fief.ReturnToClanId == null)
                {
                    continue;
                }

                kept.Remove(fief);
                returns.Add(fief);
                surplus--;
                report.Add(
                    TextIds.ReportFiefReturned,
                    TextArg.Literal("FIEF", fief.Name),
                    TextArg.Literal("CLAN", fief.ReturnToClanName));
            }

            if (surplus > 0)
            {
                report.Add(isTown ? TextIds.ReportTownsKept : TextIds.ReportCastlesKept, TextArg.Of("COUNT", surplus));
            }

            return 0;
        }

        /// <summary>Orders candidates by squared distance to the nearest kept fief, or to the anchor when none is kept. Ties go by id.</summary>
        private static List<FiefInfo> RankByDistance(IReadOnlyList<FiefInfo> candidates, List<FiefInfo> kept, float anchorX, float anchorY)
        {
            return candidates
                .Select(fief => new { FiefInfo = fief, Distance = NearestDistance(fief, kept, anchorX, anchorY) })
                .OrderBy(entry => entry.Distance)
                .ThenBy(entry => entry.FiefInfo.Id, StringComparer.Ordinal)
                .Select(entry => entry.FiefInfo)
                .ToList();
        }

        private static double NearestDistance(FiefInfo fief, List<FiefInfo> kept, float anchorX, float anchorY)
        {
            if (kept.Count == 0)
            {
                return Squared(fief.X - anchorX) + Squared(fief.Y - anchorY);
            }

            return kept.Min(other => Squared(fief.X - other.X) + Squared(fief.Y - other.Y));
        }

        private static double Squared(double value)
        {
            return value * value;
        }

        private static List<FiefInfo> Take(List<FiefInfo> ranked, bool isTown, int count, string shortTextId, StartReport report)
        {
            List<FiefInfo> taken = ranked.Where(fief => fief.IsTown == isTown).Take(count).ToList();
            foreach (FiefInfo fief in taken)
            {
                report.Add(TextIds.ReportFiefGranted, TextArg.Literal("FIEF", fief.Name));
            }

            if (taken.Count < count)
            {
                report.Add(shortTextId, TextArg.Of("COUNT", count - taken.Count));
            }

            return taken;
        }
    }
}
