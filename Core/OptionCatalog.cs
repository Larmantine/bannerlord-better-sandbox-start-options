using System;
using System.Collections.Generic;
using System.Linq;

namespace SandboxStartCustomization.Core
{
    public enum OptionKind
    {
        /// <summary>A checkbox. Saved as a bool.</summary>
        Bool,

        /// <summary>A dropdown. Saved as the selected item id.</summary>
        List,
    }

    /// <summary>Option ids. Every SSC option id starts with "SSC_".</summary>
    public static class OptionIds
    {
        public const string UnlockAllStarts = "SSC_UnlockAllStarts";
        public const string Companions = "SSC_Companions";
        public const string Spouse = "SSC_Spouse";
        public const string Children = "SSC_Children";
        public const string Siblings = "SSC_Siblings";
        public const string Towns = "SSC_Towns";
        public const string Castles = "SSC_Castles";
        public const string Gold = "SSC_Gold";
        public const string ClanTier = "SSC_ClanTier";

        /// <summary>Vanilla's start type option (facts section 1). SSC reads it and never adds it.</summary>
        public const string VanillaStartType = "StartType";
    }

    /// <summary>Category ids. The SSC categories sit between vanilla "scenarios" and "globalmodifiers".</summary>
    public static class CategoryIds
    {
        /// <summary>Vanilla category of StartType and KingdomId.</summary>
        public const string Scenarios = "scenarios";

        /// <summary>Vanilla category that must stay after the SSC categories.</summary>
        public const string GlobalModifiers = "globalmodifiers";

        public const string Household = "SSC_Household";
        public const string Holdings = "SSC_Holdings";
        public const string Means = "SSC_Means";
    }

    /// <summary>One dropdown item. <see cref="Value"/> is null for the Vanilla item, which keeps what the start type gives.</summary>
    public sealed class OptionItem
    {
        public OptionItem(string id, int? value)
        {
            Id = id;
            Value = value;
        }

        public string Id { get; }

        public int? Value { get; }

        public bool IsVanilla => Value == null;
    }

    public sealed class OptionDefinition
    {
        public OptionDefinition(string id, string categoryId, OptionKind kind, IReadOnlyList<OptionItem> items)
        {
            Id = id;
            CategoryId = categoryId;
            Kind = kind;
            Items = items;
        }

        public string Id { get; }

        public string CategoryId { get; }

        public OptionKind Kind { get; }

        /// <summary>Dropdown items, default first. Empty for a Bool option.</summary>
        public IReadOnlyList<OptionItem> Items { get; }

        /// <summary>The default item (the first one), or null for a Bool option.</summary>
        public OptionItem DefaultItem => Items.Count > 0 ? Items[0] : null;

        /// <summary>The item with this id, or null.</summary>
        public OptionItem FindItem(string itemId)
        {
            return Items.FirstOrDefault(item => string.Equals(item.Id, itemId, StringComparison.Ordinal));
        }
    }

    /// <summary>What the catalogue rules depend on: the selected start type, the clan tier item and the spouse box.</summary>
    public sealed class ScreenState
    {
        public ScreenState(string startType, int? clanTier, bool spouse)
        {
            StartType = StartTypes.Normalize(startType);
            ClanTier = clanTier;
            Spouse = spouse;
        }

        public string StartType { get; }

        /// <summary>The chosen clan tier, or null for Vanilla.</summary>
        public int? ClanTier { get; }

        public bool Spouse { get; }

        /// <summary>The tier the clan has once the start is applied: the chosen tier, and at least the start type's minimum.</summary>
        public int StagedClanTier => Math.Max(ClanTier ?? 0, StartTypes.MinimumClanTier(StartType));
    }

    /// <summary>
    /// The single source of truth for SSC options (invariant 3): ids, kinds, items, defaults and the item rules.
    /// The provider builds the screen from it; the applier checks saved values against the same rules.
    /// </summary>
    public static class OptionCatalog
    {
        public const int MaxCompanions = 8;
        public const int MaxChildren = 4;
        public const int MaxSiblings = 4;
        public const int MaxFiefsPerKind = 4;

        /// <summary><c>DefaultClanTierModel.MaxClanTier</c>.</summary>
        public const int MaxClanTier = 6;

        /// <summary><c>DefaultClanTierModel.GetCompanionLimit</c> is clan tier + 3 (facts section 10).</summary>
        public const int CompanionLimitAtTierZero = 3;

        private static readonly int[] GoldAmounts = { 0, 1000, 5000, 10000, 25000, 50000, 100000, 250000 };

        public static IReadOnlyList<OptionDefinition> All { get; } = Build();

        public static OptionDefinition Get(string optionId)
        {
            OptionDefinition definition = All.FirstOrDefault(option => option.Id == optionId);
            if (definition == null)
            {
                throw new ArgumentException("Unknown SSC option id: " + optionId, nameof(optionId));
            }

            return definition;
        }

        public static int CompanionLimit(int clanTier)
        {
            return clanTier + CompanionLimitAtTierZero;
        }

        /// <summary>
        /// Why <paramref name="item"/> cannot be chosen in <paramref name="state"/>, or null when it can.
        /// The provider shows the reason as the item's hint. The Vanilla item is never blocked.
        /// </summary>
        public static TextLine BlockReason(string optionId, OptionItem item, ScreenState state)
        {
            if (item == null || item.IsVanilla)
            {
                return null;
            }

            int value = item.Value.Value;
            switch (optionId)
            {
                case OptionIds.Towns:
                case OptionIds.Castles:
                    return StartTypes.AllowsHoldings(state.StartType) ? null : new TextLine(TextIds.ReasonHoldings);

                case OptionIds.ClanTier:
                    int minimum = StartTypes.MinimumClanTier(state.StartType);
                    return value >= minimum ? null : new TextLine(TextIds.ReasonClanTier, TextArg.Of("TIER", minimum));

                case OptionIds.Companions:
                    int tier = state.StagedClanTier;
                    int cap = CompanionLimit(tier);
                    return value <= cap ? null : new TextLine(TextIds.ReasonCompanionCap, TextArg.Of("TIER", tier), TextArg.Of("CAP", cap));

                default:
                    return null;
            }
        }

        /// <summary>True when the option is hidden in this state. A hidden option is never saved (facts section 3).</summary>
        public static bool IsHidden(string optionId, ScreenState state)
        {
            return optionId == OptionIds.Children && !state.Spouse;
        }

        private static IReadOnlyList<OptionDefinition> Build()
        {
            return new[]
            {
                BoolOption(OptionIds.UnlockAllStarts, CategoryIds.Scenarios),
                ListOption(OptionIds.Companions, CategoryIds.Household, "ssc_companions", true, Range(0, MaxCompanions)),
                BoolOption(OptionIds.Spouse, CategoryIds.Household),
                ListOption(OptionIds.Children, CategoryIds.Household, "ssc_children", false, Range(0, MaxChildren)),
                ListOption(OptionIds.Siblings, CategoryIds.Household, "ssc_siblings", false, Range(0, MaxSiblings)),
                ListOption(OptionIds.Towns, CategoryIds.Holdings, "ssc_towns", true, Range(0, MaxFiefsPerKind)),
                ListOption(OptionIds.Castles, CategoryIds.Holdings, "ssc_castles", true, Range(0, MaxFiefsPerKind)),
                ListOption(OptionIds.Gold, CategoryIds.Means, "ssc_gold", true, GoldAmounts),
                ListOption(OptionIds.ClanTier, CategoryIds.Means, "ssc_clantier", true, Range(0, MaxClanTier)),
            };
        }

        private static OptionDefinition BoolOption(string id, string categoryId)
        {
            return new OptionDefinition(id, categoryId, OptionKind.Bool, new OptionItem[0]);
        }

        /// <summary>Item ids are "{prefix}_vanilla" and "{prefix}_{value}". Item ids are global across options (facts section 4).</summary>
        private static OptionDefinition ListOption(string id, string categoryId, string itemPrefix, bool withVanilla, IEnumerable<int> values)
        {
            var items = new List<OptionItem>();
            if (withVanilla)
            {
                items.Add(new OptionItem(itemPrefix + "_vanilla", null));
            }

            items.AddRange(values.Select(value => new OptionItem(itemPrefix + "_" + value, value)));
            return new OptionDefinition(id, categoryId, OptionKind.List, items);
        }

        private static IEnumerable<int> Range(int first, int last)
        {
            return Enumerable.Range(first, last - first + 1);
        }
    }
}
