namespace SandboxStartCustomization.Core
{
    public sealed class MeansPlan
    {
        public static readonly MeansPlan None = new MeansPlan(null, null);

        public MeansPlan(int? gold, int? raiseClanTierTo)
        {
            Gold = gold;
            RaiseClanTierTo = raiseClanTierTo;
        }

        /// <summary>The player's new gold, or null to keep it.</summary>
        public int? Gold { get; }

        /// <summary>The clan tier to reach through renown, or null to keep it. Clan tiers only rise (facts section 7).</summary>
        public int? RaiseClanTierTo { get; }
    }

    /// <summary>Gold and clan tier.</summary>
    public static class MeansPlanner
    {
        public static MeansPlan Plan(int? gold, int? clanTier, int currentClanTier, StartReport report)
        {
            int? raiseTo = null;
            if (clanTier > currentClanTier)
            {
                raiseTo = clanTier;
                report.Add(TextIds.ReportClanTier, TextArg.Of("TIER", clanTier.Value));
            }
            else if (clanTier < currentClanTier)
            {
                report.Add(TextIds.ReportClanTierKept, TextArg.Of("TIER", currentClanTier));
            }

            if (gold != null)
            {
                report.Add(TextIds.ReportGold, TextArg.Of("GOLD", gold.Value));
            }

            return gold == null && raiseTo == null ? MeansPlan.None : new MeansPlan(gold, raiseTo);
        }
    }
}
