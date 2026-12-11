using System;
using System.Collections.Generic;
using System.Linq;
using SandboxStartCustomization.Applier;
using SandboxStartCustomization.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace SandboxStartCustomization.AutoTest
{
    /// <summary>
    /// Reads what a start produced into the R3 probe keys (plan r3-autotest step 3). It walks the player's family, the
    /// player clan and, for <c>look_alikes</c>, every hero once per family member.
    /// </summary>
    internal static class WorldProbe
    {
        public static Dictionary<string, long> Read(StartReport report, OutfitTally outfits, IReadOnlyList<DressedRelative> dressed)
        {
            Hero player = Hero.MainHero;
            Clan clan = Clan.PlayerClan;
            var actual = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["gold"] = player.Gold,
                ["clan_tier"] = clan.Tier,
                ["companions"] = clan.Companions.Count,
                ["towns"] = clan.Fiefs.Count(fief => fief.IsTown),
                ["castles"] = clan.Fiefs.Count(fief => fief.IsCastle),
                ["report_lines"] = report?.Lines.Count ?? 0,
            };

            Hero spouse = player.Spouse;
            actual["spouse"] = Flag(spouse != null);
            if (spouse != null)
            {
                actual["spouse_female"] = Flag(spouse.IsFemale);
                actual["spouse_other_sex"] = Flag(spouse.IsFemale != player.IsFemale);
                actual["spouse_active"] = Flag(spouse.IsActive);
                actual["spouse_in_party"] = Flag(spouse.PartyBelongedTo == MobileParty.MainParty);
            }

            List<Hero> children = player.Children.Where(hero => hero.IsAlive).ToList();
            actual["children"] = children.Count;
            actual["children_with_both_parents"] = children.Count(hero => hero.Mother != null && hero.Father != null);
            actual["children_not_active"] = children.Count(hero => !hero.IsActive);

            List<Hero> siblings = player.Siblings.Where(hero => hero.IsAlive).ToList();
            actual["siblings"] = siblings.Count;
            actual["siblings_female"] = siblings.Count(hero => hero.IsFemale);
            actual["siblings_male"] = siblings.Count(hero => !hero.IsFemale);
            actual["siblings_with_both_parents"] = siblings.Count(hero => hero.Mother != null && hero.Father != null);
            actual["siblings_not_active"] = siblings.Count(hero => !hero.IsActive);

            actual["father"] = Flag(player.Father != null && !player.Father.IsFemale);
            actual["mother"] = Flag(player.Mother != null && player.Mother.IsFemale);
            actual["parents_dead"] = new[] { player.Father, player.Mother }.Count(hero => hero != null && hero.IsDead);

            // D-007: no created relative shares a face with another hero.
            List<Hero> family = new[] { spouse, player.Father, player.Mother }
                .Where(hero => hero != null)
                .Concat(children)
                .Concat(siblings)
                .ToList();
            List<Hero> everyone = Hero.AllAliveHeroes.Concat(Hero.DeadOrDisabledHeroes).ToList();
            actual["look_alikes"] = family.Count(member =>
                everyone.Any(other => other != member && other.StaticBodyProperties == member.StaticBodyProperties));

            // D-013: relatives are dressed for the start. The armor keys are left out without relatives, so a check fails as missing.
            if (family.Count > 0)
            {
                actual["family_max_body_armor"] = family.Max(hero => BodyArmor(hero.BattleEquipment));
                actual["family_max_civilian_body_armor"] = family.Max(hero => BodyArmor(hero.CivilianEquipment));
            }

            int comesOfAge = Campaign.Current.Models.AgeModel.HeroComesOfAge;
            actual["family_minors_armed"] = family.Count(hero => hero.Age < comesOfAge && HasWeapon(hero.BattleEquipment));
            // The outfitter's own counts prove nothing about the heroes, so compare what it wrote with what they wear now.
            IReadOnlyList<DressedRelative> written = dressed ?? Array.Empty<DressedRelative>();
            actual["outfit_checked"] = written.Count;
            actual["outfit_mismatch"] = written.Count(relative =>
                relative.Hero.BattleEquipment[EquipmentIndex.Body].Item != relative.BattleBody
                || relative.Hero.CivilianEquipment[EquipmentIndex.Body].Item != relative.CivilianBody);
            foreach (string key in OutfitTally.Keys)
            {
                actual["outfit." + key] = outfits?.Count(key) ?? 0;
            }

            actual["start_type." + StartTypes.Normalize(Campaign.Current.AdvancedStartData?.GetStartType())] = 1;
            foreach (TextLine line in report?.Lines ?? Array.Empty<TextLine>())
            {
                actual.TryGetValue("report." + line.Id, out long count);
                actual["report." + line.Id] = count + 1;
            }

            return actual;
        }

        private static long BodyArmor(Equipment set)
        {
            return set[EquipmentIndex.Body].Item?.ArmorComponent?.BodyArmor ?? 0;
        }

        private static bool HasWeapon(Equipment set)
        {
            for (int slot = (int)EquipmentIndex.Weapon0; slot <= (int)EquipmentIndex.Weapon3; slot++)
            {
                if (set[slot].Item != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static long Flag(bool value)
        {
            return value ? 1 : 0;
        }
    }
}
