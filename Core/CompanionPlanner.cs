using System.Collections.Generic;

namespace SandboxStartCustomization.Core
{
    public sealed class CompanionPlan
    {
        public static readonly CompanionPlan None = new CompanionPlan(new CompanionInfo[0], 0);

        public CompanionPlan(IReadOnlyList<CompanionInfo> release, int add)
        {
            Release = release;
            Add = add;
        }

        /// <summary>Companions to release, newest first.</summary>
        public IReadOnlyList<CompanionInfo> Release { get; }

        /// <summary>How many free wanderers to add, through the vanilla helper.</summary>
        public int Add { get; }
    }

    /// <summary>
    /// Brings the clan's companions to the requested total. A surplus is released newest first,
    /// and a companion who leads a party (the Trader's caravan leader) is never released (finding S4).
    /// Nobody is released while the main party is inside a settlement: the game's dismissal code
    /// expects a conversation there (facts section 10).
    /// </summary>
    public static class CompanionPlanner
    {
        public static CompanionPlan Plan(int? target, IReadOnlyList<CompanionInfo> current, bool inSettlement, StartReport report)
        {
            if (target == null || target.Value == current.Count)
            {
                return CompanionPlan.None;
            }

            int surplus = current.Count - target.Value;
            if (surplus < 0)
            {
                return new CompanionPlan(new CompanionInfo[0], -surplus);
            }

            if (inSettlement)
            {
                report.Add(TextIds.ReportCompanionsInSettlement, TextArg.Of("COUNT", surplus));
                return CompanionPlan.None;
            }

            var release = new List<CompanionInfo>();
            for (int i = current.Count - 1; i >= 0 && release.Count < surplus; i--)
            {
                if (!current[i].LeadsParty)
                {
                    release.Add(current[i]);
                    report.Add(TextIds.ReportCompanionReleased, TextArg.Literal("NAME", current[i].Name));
                }
            }

            if (release.Count < surplus)
            {
                report.Add(TextIds.ReportCompanionsKept, TextArg.Of("COUNT", surplus - release.Count));
            }

            return new CompanionPlan(release, 0);
        }
    }
}
