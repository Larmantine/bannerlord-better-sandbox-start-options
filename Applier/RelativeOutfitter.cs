using System;
using System.Collections.Generic;
using System.Linq;
using Helpers;
using SandboxStartCustomization.Core;
using SandboxStartCustomization.Logging;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace SandboxStartCustomization.Applier
{
    /// <summary>A relative the outfitter dressed, with the Body items it put into the battle and the civilian set. R3 compares them with the hero.</summary>
    internal sealed class DressedRelative
    {
        public DressedRelative(Hero hero, ItemObject battleBody, ItemObject civilianBody)
        {
            Hero = hero;
            BattleBody = battleBody;
            CivilianBody = civilianBody;
        }

        public Hero Hero { get; }

        public ItemObject BattleBody { get; }

        public ItemObject CivilianBody { get; }
    }

    /// <summary>
    /// Dresses a relative the way vanilla dresses the player in this start (D-013, docs/notes/api-facts-1.5.7.md section 16).
    /// It writes only into the hero's own three sets, which the <c>Hero</c> constructor always creates; roster and template
    /// sets are copied, never written. When no outfit is found, the hero keeps the gear the game gave it.
    /// </summary>
    internal sealed class RelativeOutfitter
    {
        /// <summary>The slots a child or teen outfit fills: clothes only, no weapon and no horse.</summary>
        private static readonly EquipmentIndex[] ClothesSlots =
        {
            EquipmentIndex.Head, EquipmentIndex.Body, EquipmentIndex.Leg, EquipmentIndex.Gloves, EquipmentIndex.Cape,
        };

        private readonly StartGear _gear;
        private readonly CultureObject _culture;
        private readonly SeededRandom _random;
        private readonly OutfitTally _tally;
        private readonly List<DressedRelative> _dressed;
        private readonly Dictionary<string, List<MBEquipmentRoster>> _rosters = new Dictionary<string, List<MBEquipmentRoster>>(StringComparer.Ordinal);

        public RelativeOutfitter(StartGear gear, CultureObject culture, SeededRandom random, OutfitTally tally, List<DressedRelative> dressed)
        {
            _dressed = dressed;
            _gear = gear;
            _culture = culture;
            _random = random;
            _tally = tally;
        }

        /// <summary>Dresses <paramref name="hero"/> for its planned <paramref name="age"/>, which also chose how it was created.</summary>
        public void Dress(Hero hero, int age)
        {
            AgeModel ages = Campaign.Current.Models.AgeModel;
            Outfit outfit = Outfits.For(_gear, age, ages.HeroComesOfAge, ages.BecomeTeenagerAge);
            string result;
            switch (outfit)
            {
                case Outfit.Keep:
                    result = OutfitTally.Keep;
                    break;
                case Outfit.BeggarAdult:
                case Outfit.BeggarChild:
                    result = DressAsBeggar(hero, outfit == Outfit.BeggarAdult);
                    break;
                case Outfit.NotableAdult:
                    result = DressAsNotable(hero);
                    break;
                case Outfit.CreationAdult:
                    result = DressFromCreation(hero);
                    break;
                case Outfit.ChildClothes:
                case Outfit.TeenClothes:
                    result = DressInClothes(hero, outfit == Outfit.TeenClothes);
                    break;
                default:
                    throw new InvalidOperationException("No dressing for outfit " + outfit);
            }

            _tally.Add(result);
            BugReportLog.Write("Dressed " + hero.Name + " (" + hero.StringId + ") as " + result + ": "
                + (hero.BattleEquipment[EquipmentIndex.Body].Item?.StringId ?? "no body item"));
        }

        /// <summary>Vanilla <c>StartGameAsBeggar</c> for one hero; children get the robe only, without the sword and the stone.</summary>
        private string DressAsBeggar(Hero hero, bool isAdult)
        {
            ItemObject robe = Item("aso_beggar_robe");
            ItemObject sword = Item("aso_beggar_sword");
            ItemObject stone = Item("stealth_throwing_stone");
            if (robe == null || (isAdult && (sword == null || stone == null)))
            {
                return OutfitTally.Missing;
            }

            Equipment[] sets = { hero.BattleEquipment, hero.CivilianEquipment, hero.StealthEquipment };
            foreach (Equipment set in sets)
            {
                Clear(set);
                set[EquipmentIndex.Body] = new EquipmentElement(robe);
            }

            if (isAdult)
            {
                hero.BattleEquipment[EquipmentIndex.WeaponItemBeginSlot] = new EquipmentElement(sword);
                hero.StealthEquipment[EquipmentIndex.Weapon2] = new EquipmentElement(stone);
            }

            _dressed.Add(new DressedRelative(hero, robe, robe));
            return isAdult ? OutfitTally.BeggarAdult : OutfitTally.BeggarChild;
        }

        /// <summary>
        /// Like vanilla <c>StartGameAsTrader</c>: a battle and a civilian set of a notable of the hero's sex. Vanilla takes the notable
        /// from the culture of the trade town's kingdom; relatives take it from the player's culture (D-013).
        /// </summary>
        private string DressAsNotable(Hero hero)
        {
            List<CharacterObject> notables = _culture.NotableTemplates
                .Where(notable => notable.IsFemale == hero.IsFemale
                    && notable.BattleEquipments.Any(set => !set.IsEmpty())
                    && notable.CivilianEquipments.Any(set => !set.IsEmpty()))
                .ToList();
            if (notables.Count == 0)
            {
                _tally.Add(OutfitTally.NotableNone);
                return DressFromCreation(hero);
            }

            CharacterObject chosen = Pick(notables);
            Assign(hero, Pick(chosen.BattleEquipments.Where(set => !set.IsEmpty()).ToList()), Pick(chosen.CivilianEquipments.Where(set => !set.IsEmpty()).ToList()));
            return OutfitTally.NotableAdult;
        }

        /// <summary>A character-creation background of the player's culture and the hero's sex, else vanilla's fallback roster.</summary>
        private string DressFromCreation(Hero hero)
        {
            List<MBEquipmentRoster> rosters = Rosters("adult", hero.IsFemale, id => CreationOutfitIds.IsAdult(id, _culture.StringId, hero.IsFemale), HasBattleAndCivilian);
            string result = OutfitTally.CreationAdult;
            MBEquipmentRoster roster = rosters.Count > 0 ? Pick(rosters) : null;
            if (roster == null)
            {
                result = OutfitTally.CreationDefault;
                roster = MBObjectManager.Instance.GetObject<MBEquipmentRoster>(CreationOutfitIds.Fallback);
                if (roster == null || !HasBattleAndCivilian(roster))
                {
                    return OutfitTally.Missing;
                }
            }

            Assign(hero, Pick(roster.AllEquipments.Where(set => set.IsBattle && !set.IsEmpty()).ToList()), Pick(roster.AllEquipments.Where(set => set.IsCivilian && !set.IsEmpty()).ToList()));
            return result;
        }

        /// <summary>
        /// Childhood or education clothes of the player's culture: the armor slots of the roster's first set that is not empty,
        /// put into the battle and the civilian set.
        /// </summary>
        private string DressInClothes(Hero hero, bool isTeen)
        {
            List<MBEquipmentRoster> rosters = isTeen
                ? Rosters("teen", hero.IsFemale, id => CreationOutfitIds.IsTeen(id, _culture.StringId, hero.IsFemale), HasAnySet)
                : Rosters("child", hero.IsFemale, id => CreationOutfitIds.IsChild(id, _culture.StringId, hero.IsFemale), HasAnySet);
            if (rosters.Count == 0)
            {
                return OutfitTally.Missing;
            }

            Equipment clothes = Pick(rosters).AllEquipments.First(set => !set.IsEmpty());
            foreach (Equipment set in new[] { hero.BattleEquipment, hero.CivilianEquipment })
            {
                Clear(set);
                foreach (EquipmentIndex slot in ClothesSlots)
                {
                    set[slot] = new EquipmentElement(clothes[slot].Item, clothes[slot].ItemModifier);
                }
            }

            _dressed.Add(new DressedRelative(hero, clothes[EquipmentIndex.Body].Item, clothes[EquipmentIndex.Body].Item));

            return isTeen ? OutfitTally.TeenClothes : OutfitTally.ChildClothes;
        }

        /// <summary>The usable rosters of one kind and sex, read once per start.</summary>
        private List<MBEquipmentRoster> Rosters(string kind, bool isFemale, Func<string, bool> idMatches, Func<MBEquipmentRoster, bool> usable)
        {
            string key = kind + (isFemale ? "_f" : "_m");
            if (!_rosters.TryGetValue(key, out List<MBEquipmentRoster> rosters))
            {
                rosters = MBObjectManager.Instance.GetObjectTypeList<MBEquipmentRoster>()
                    .Where(roster => idMatches(roster.StringId) && usable(roster))
                    .OrderBy(roster => roster.StringId, StringComparer.Ordinal)
                    .ToList();
                _rosters[key] = rosters;
            }

            return rosters;
        }

        private static bool HasBattleAndCivilian(MBEquipmentRoster roster)
        {
            return roster.AllEquipments.Any(set => set.IsBattle && !set.IsEmpty()) && roster.AllEquipments.Any(set => set.IsCivilian && !set.IsEmpty());
        }

        private static bool HasAnySet(MBEquipmentRoster roster)
        {
            return roster.AllEquipments.Any(set => !set.IsEmpty());
        }

        /// <summary>Copies a battle and a civilian set into the hero's sets of the same type, as vanilla does with a clone.</summary>
        private void Assign(Hero hero, Equipment battle, Equipment civilian)
        {
            EquipmentHelper.AssignHeroEquipmentFromEquipment(hero, battle.Clone());
            EquipmentHelper.AssignHeroEquipmentFromEquipment(hero, civilian.Clone());
            _dressed.Add(new DressedRelative(hero, battle[EquipmentIndex.Body].Item, civilian[EquipmentIndex.Body].Item));
        }

        private static void Clear(Equipment set)
        {
            for (int slot = 0; slot < (int)EquipmentIndex.NumEquipmentSetSlots; slot++)
            {
                set[slot] = EquipmentElement.Invalid;
            }
        }

        private static ItemObject Item(string id)
        {
            return MBObjectManager.Instance.GetObject<ItemObject>(id);
        }

        private T Pick<T>(IReadOnlyList<T> items)
        {
            return items[_random.Next(0, items.Count - 1)];
        }
    }
}
