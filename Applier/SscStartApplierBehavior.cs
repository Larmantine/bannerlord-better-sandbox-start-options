using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SandboxStartCustomization.Core;
using SandboxStartCustomization.Logging;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AdvancedStartOptions;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace SandboxStartCustomization.Applier
{
    /// <summary>
    /// Applies the SSC options when character creation ends (facts section 7): index 7 records who owns each fief,
    /// vanilla applies the start type at index 8, and index 9 applies SSC. The "Your start" popup shows on the first map tick.
    /// It saves nothing: the options ride in vanilla's start data, and the result is ordinary game state.
    /// </summary>
    internal sealed class SscStartApplierBehavior : CampaignBehaviorBase
    {
        private const uint SeedSalt = 0x55C0A001u;

        private Dictionary<Town, Clan> _ownersBeforeStart;
        private StartReport _pendingReport;

        /// <summary>The report of this campaign's start, kept after the popup clears <c>_pendingReport</c>. Read by R3 (D-006); not saved.</summary>
        internal StartReport LastReport { get; private set; }

        /// <summary>How this campaign's start dressed the created relatives (D-013). Read by R3; not saved.</summary>
        internal OutfitTally LastOutfits { get; private set; }

        /// <summary>The relatives this start dressed, with the Body items they got. Read by R3; not saved.</summary>
        internal IReadOnlyList<DressedRelative> LastDressed { get; private set; }

        public override void RegisterEvents()
        {
            CampaignEvents.OnCharacterCreationIsOverEvent.AddNonSerializedListener(this, OnCharacterCreationIsOver);
            CampaignEvents.TickEvent.AddNonSerializedListener(this, OnTick);
        }

        public override void SyncData(IDataStore dataStore)
        {
        }

        private void OnCharacterCreationIsOver(int index)
        {
            if (index == 7)
            {
                _ownersBeforeStart = WorldReader.SnapshotFortificationOwners();
            }
            else if (index == 9)
            {
                Apply();
                _ownersBeforeStart = null;
            }
        }

        private void Apply()
        {
            var report = new StartReport();
            var outfits = new OutfitTally();
            var dressed = new List<DressedRelative>();
            try
            {
                AdvancedStartOptionsData data = Campaign.Current.AdvancedStartData;
                Dictionary<string, object> values = WorldReader.ReadValues(data);
                string startType = data?.GetStartType();
                StartRequest request = StartRequest.Parse(values, startType, report);
                BugReportLog.Write(() => DescribeStart(startType, values, request.IsVanilla));
                if (!request.IsVanilla)
                {
                    var index = new WorldIndex();
                    WorldSnapshot world = WorldReader.Read(_ownersBeforeStart, index);
                    uint seed = Campaign.Current.Options.Seed ^ SeedSalt;
                    StartPlan plan = StartPlanner.Create(request, world, seed, report);
                    BugReportLog.Write(() => DescribePlan(plan));
                    var executor = new PlanExecutor(index, report, seed);
                    outfits = executor.Outfits;
                    dressed = executor.Dressed;
                    executor.Execute(plan);
                }
            }
            catch (Exception exception)
            {
                // A failure must not stop the new game, and must not be silent (invariant 5).
                BugReportLog.Error("Start not fully applied", exception);
                report.Add(TextIds.ReportError, TextArg.Literal("ERROR", exception.Message));
            }

            LastReport = report;
            LastOutfits = outfits;
            LastDressed = dressed;
            _pendingReport = report.IsEmpty ? null : report;
        }

        /// <summary>The start type and the SSC values read, for the bug-report log (values only, no private data).</summary>
        private static string DescribeStart(string startType, Dictionary<string, object> values, bool isVanilla)
        {
            string options = values.Count == 0
                ? "none"
                : string.Join(", ", values
                    .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .Select(pair => pair.Key + "=" + Convert.ToString(pair.Value, CultureInfo.InvariantCulture)));
            return "Start " + StartTypes.Normalize(startType) + "; options " + options + (isVanilla ? "; untouched, nothing applied" : string.Empty);
        }

        private static string DescribePlan(StartPlan plan)
        {
            FamilyPlan family = plan.Family;
            return "Plan: clan tier " + (plan.Means.RaiseClanTierTo?.ToString(CultureInfo.InvariantCulture) ?? "kept")
                + ", gold " + (plan.Means.Gold?.ToString(CultureInfo.InvariantCulture) ?? "kept")
                + ", fiefs granted " + plan.Holdings.Grants.Count + ", returned " + plan.Holdings.Returns.Count
                + ", home " + (plan.Holdings.NewHomeId ?? "kept")
                + ", companions released " + plan.Companions.Release.Count + ", added " + plan.Companions.Add
                + ", spouse " + (family.Spouse != null ? 1 : 0) + ", children " + family.Children.Count
                + ", siblings " + family.Siblings.Count + ", late parents " + family.Parents.Count + ", gear " + family.Gear;
        }

        /// <summary>The first campaign ticks run even while paused, inside the map state (facts section 7).</summary>
        private void OnTick(float dt)
        {
            if (_pendingReport == null)
            {
                return;
            }

            StartReport report = _pendingReport;
            _pendingReport = null;

            // Render each line to a string at once: texts with the same id share variables until rendered.
            List<string> lines = report.Lines.Select(line => TextRenderer.Render(line).ToString()).ToList();
            foreach (string line in lines)
            {
                BugReportLog.Write("Report: " + line);
            }

            string text = string.Join("\n", lines);
            InformationManager.ShowInquiry(
                new InquiryData(
                    TextRenderer.Find(TextIds.ReportTitle).ToString(),
                    text,
                    true,
                    false,
                    TextRenderer.Find(TextIds.ReportClose).ToString(),
                    null,
                    null,
                    null),
                true);
        }
    }
}
