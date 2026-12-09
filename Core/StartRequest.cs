using System.Collections.Generic;

namespace SandboxStartCustomization.Core
{
    /// <summary>
    /// The SSC choices saved with a new campaign, checked against the catalogue rules.
    /// A null number means Vanilla: keep what the start type gives.
    /// </summary>
    public sealed class StartRequest
    {
        private static readonly IReadOnlyDictionary<string, object> NoValues = new Dictionary<string, object>();

        private StartRequest(
            string startType,
            int? companions,
            bool spouse,
            int children,
            int siblings,
            int? towns,
            int? castles,
            int? gold,
            int? clanTier)
        {
            StartType = startType;
            Companions = companions;
            Spouse = spouse;
            Children = children;
            Siblings = siblings;
            Towns = towns;
            Castles = castles;
            Gold = gold;
            ClanTier = clanTier;
        }

        /// <summary>The start type id; "default" after a Default start.</summary>
        public string StartType { get; }

        /// <summary>The total of companions in the clan at the start.</summary>
        public int? Companions { get; }

        public bool Spouse { get; }

        public int Children { get; }

        public int Siblings { get; }

        public int? Towns { get; }

        public int? Castles { get; }

        public int? Gold { get; }

        public int? ClanTier { get; }

        /// <summary>True when the request changes nothing, so the start stays exactly vanilla (invariant 1).</summary>
        public bool IsVanilla =>
            Companions == null && !Spouse && Children == 0 && Siblings == 0 &&
            Towns == null && Castles == null && Gold == null && ClanTier == null;

        /// <summary>
        /// Reads the saved option values. Null data and absent keys mean the default (facts section 3, finding S12).
        /// A value of the wrong type, an unknown item, a hidden option or a value that breaks a catalogue rule
        /// falls back to the default and adds a report line.
        /// </summary>
        /// <param name="values">Saved values by option id: a bool for Bool options, an item id for List options.</param>
        /// <param name="startType">Vanilla's start type id; null or empty for a Default start.</param>
        public static StartRequest Parse(IReadOnlyDictionary<string, object> values, string startType, StartReport report)
        {
            var reader = new Reader(values ?? NoValues, report);
            string normalizedStartType = StartTypes.Normalize(startType);

            bool spouse = reader.Bool(OptionIds.Spouse);
            int? clanTier = reader.Item(OptionIds.ClanTier, new ScreenState(normalizedStartType, null, spouse));
            var state = new ScreenState(normalizedStartType, clanTier, spouse);

            return new StartRequest(
                normalizedStartType,
                reader.Item(OptionIds.Companions, state),
                spouse,
                reader.Item(OptionIds.Children, state) ?? 0,
                reader.Item(OptionIds.Siblings, state) ?? 0,
                reader.Item(OptionIds.Towns, state),
                reader.Item(OptionIds.Castles, state),
                reader.Item(OptionIds.Gold, state),
                clanTier);
        }

        private sealed class Reader
        {
            private readonly IReadOnlyDictionary<string, object> _values;
            private readonly StartReport _report;

            public Reader(IReadOnlyDictionary<string, object> values, StartReport report)
            {
                _values = values;
                _report = report;
            }

            public bool Bool(string optionId)
            {
                if (!_values.TryGetValue(optionId, out object raw))
                {
                    return false;
                }

                if (raw is bool value)
                {
                    return value;
                }

                Ignore(optionId);
                return false;
            }

            /// <summary>The selected item's value; the default item's value when absent or not valid.</summary>
            public int? Item(string optionId, ScreenState state)
            {
                OptionDefinition definition = OptionCatalog.Get(optionId);
                if (!_values.TryGetValue(optionId, out object raw))
                {
                    return definition.DefaultItem.Value;
                }

                OptionItem item = raw is string itemId ? definition.FindItem(itemId) : null;
                if (item == null || OptionCatalog.IsHidden(optionId, state) || OptionCatalog.BlockReason(optionId, item, state) != null)
                {
                    Ignore(optionId);
                    return definition.DefaultItem.Value;
                }

                return item.Value;
            }

            private void Ignore(string optionId)
            {
                _report.Add(TextIds.ReportIgnored, TextArg.OptionName("OPTION", optionId));
            }
        }
    }
}
