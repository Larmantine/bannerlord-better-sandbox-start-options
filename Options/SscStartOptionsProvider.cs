using System.Collections.Generic;
using System.Linq;
using SandBox.AdvancedStartOptions;
using SandboxStartCustomization.Core;
using TaleWorlds.Localization;

namespace SandboxStartCustomization.Options
{
    /// <summary>
    /// Adds the SSC options to the vanilla Advanced Starting Options screen. The game finds this provider through
    /// <see cref="StartOptionsProviderAttribute"/> and calls it after the Sandbox and War Sails providers (facts section 2).
    /// Every option, item and rule comes from <see cref="OptionCatalog"/> (invariant 3).
    /// </summary>
    internal static class SscStartOptionsProvider
    {
        [StartOptionsProvider]
        private static void AddOptions(AdvancedStartOptions options)
        {
            // A category shows where its first option was added (facts section 5): take the global modifiers out,
            // add ours, and put the global modifiers back, so Household, Holdings and Means sit before them.
            List<AdvancedStartOption> globalModifiers = options.GetAllOptions()
                .Where(option => option.CategoryId == CategoryIds.GlobalModifiers)
                .ToList();
            foreach (AdvancedStartOption option in globalModifiers)
            {
                options.RemoveOption(option.StringId);
            }

            foreach (OptionDefinition definition in OptionCatalog.All)
            {
                options.Add(Create(definition));
            }

            foreach (AdvancedStartOption option in globalModifiers)
            {
                options.Add(option);
            }

            WrapPlaythroughLocks(options);
        }

        private static AdvancedStartOption Create(OptionDefinition definition)
        {
            string optionId = definition.Id;
            AdvancedStartOption.AdvancedStartOptionCondition isHidden = options => OptionCatalog.IsHidden(optionId, ReadState(options));
            if (definition.Kind == OptionKind.Bool)
            {
                return new BooleanAdvancedStartOption(optionId, definition.CategoryId, isHidden, false);
            }

            List<(string Identifier, ListAdvancedStartOption.ListItemCondition Condition)> items = definition.Items
                .Select(item => (item.Id, ItemCondition(optionId, item)))
                .ToList();
            return new ListAdvancedStartOption(optionId, definition.CategoryId, items, isHidden, definition.DefaultItem.Id);
        }

        /// <summary>Disables an item that breaks a catalogue rule and shows the reason as its hint (true disables).</summary>
        private static ListAdvancedStartOption.ListItemCondition ItemCondition(string optionId, OptionItem item)
        {
            return (AdvancedStartOptions options, out TextObject disabledText) =>
            {
                TextLine reason = OptionCatalog.BlockReason(optionId, item, ReadState(options));
                disabledText = reason == null ? null : TextRenderer.Render(reason);
                return reason != null;
            };
        }

        /// <summary>While "Unlock all start types" is on, the playthrough-locked start types are enabled. Other items keep their conditions.</summary>
        private static void WrapPlaythroughLocks(AdvancedStartOptions options)
        {
            if (!(options.GetOption(OptionIds.VanillaStartType) is ListAdvancedStartOption startType))
            {
                return;
            }

            foreach ((string identifier, ListAdvancedStartOption.ListItemCondition condition) in startType.GetItems().ToList())
            {
                if (StartTypes.IsPlaythroughLocked(identifier))
                {
                    startType.AddItem((identifier, Unlockable(condition)));
                }
            }
        }

        private static ListAdvancedStartOption.ListItemCondition Unlockable(ListAdvancedStartOption.ListItemCondition vanillaCondition)
        {
            return (AdvancedStartOptions options, out TextObject disabledText) =>
            {
                disabledText = null;
                if (options.GetOption(OptionIds.UnlockAllStarts)?.GetValue<bool>() == true)
                {
                    return false;
                }

                return vanillaCondition != null && vanillaCondition(options, out disabledText);
            };
        }

        private static ScreenState ReadState(AdvancedStartOptions options)
        {
            string startType = options.GetOption(OptionIds.VanillaStartType)?.GetValue<string>();
            string tierItemId = options.GetOption(OptionIds.ClanTier)?.GetValue<string>();
            bool spouse = options.GetOption(OptionIds.Spouse)?.GetValue<bool>() == true;
            return new ScreenState(startType, OptionCatalog.Get(OptionIds.ClanTier).FindItem(tierItemId)?.Value, spouse);
        }
    }
}
