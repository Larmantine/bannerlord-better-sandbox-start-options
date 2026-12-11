namespace SandboxStartCustomization.Core
{
    /// <summary>Everything to change at index 9, in the order the executor applies it.</summary>
    public sealed class StartPlan
    {
        public static readonly StartPlan Empty = new StartPlan(MeansPlan.None, HoldingsPlan.None, CompanionPlan.None, FamilyPlan.None);

        public StartPlan(MeansPlan means, HoldingsPlan holdings, CompanionPlan companions, FamilyPlan family)
        {
            Means = means;
            Holdings = holdings;
            Companions = companions;
            Family = family;
        }

        public MeansPlan Means { get; }

        public HoldingsPlan Holdings { get; }

        public CompanionPlan Companions { get; }

        public FamilyPlan Family { get; }
    }

    public static class StartPlanner
    {
        /// <summary>Plans the whole start. A vanilla request gives <see cref="StartPlan.Empty"/> and no report line (invariant 1).</summary>
        public static StartPlan Create(StartRequest request, WorldSnapshot world, uint seed, StartReport report)
        {
            if (request.IsVanilla)
            {
                return StartPlan.Empty;
            }

            return new StartPlan(
                MeansPlanner.Plan(request.Gold, request.ClanTier, world.ClanTier, report),
                HoldingsPlanner.Plan(request.Towns, request.Castles, world.Holdings, report),
                CompanionPlanner.Plan(request.Companions, world.Companions, world.MainPartyInSettlement, report),
                FamilyPlanner.Plan(StartTypes.Gear(request.StartType), request.Spouse, request.Children, request.Siblings, world.Player, new SeededRandom(seed), report));
        }
    }
}
