using System.Collections.Generic;
using System.Linq;
using SandboxStartCustomization.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AdvancedStartOptions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace SandboxStartCustomization.Applier
{
    /// <summary>Engine objects behind the ids of a <see cref="WorldSnapshot"/>, for the executor.</summary>
    internal sealed class WorldIndex
    {
        public Dictionary<string, Town> Fiefs { get; } = new Dictionary<string, Town>();

        public Dictionary<string, Clan> Clans { get; } = new Dictionary<string, Clan>();

        public Dictionary<string, Hero> Companions { get; } = new Dictionary<string, Hero>();
    }

    /// <summary>Reads the game into plain data for the Core planners. It changes nothing.</summary>
    internal static class WorldReader
    {
        /// <summary>The saved SSC values by option id (facts section 3). Null data gives no values.</summary>
        public static Dictionary<string, object> ReadValues(AdvancedStartOptionsData data)
        {
            var values = new Dictionary<string, object>();
            if (data == null)
            {
                return values;
            }

            foreach (OptionDefinition option in OptionCatalog.All)
            {
                AdvancedStartData saved = data.GetOption(option.Id);
                if (saved != null)
                {
                    values[option.Id] = saved.GetData();
                }
            }

            return values;
        }

        /// <summary>The owner of every town and castle before the start types run (index 7). Vanilla does not record it (facts section 9).</summary>
        public static Dictionary<Town, Clan> SnapshotFortificationOwners()
        {
            var owners = new Dictionary<Town, Clan>();
            foreach (Town town in Town.AllFiefs)
            {
                owners[town] = town.OwnerClan;
            }

            return owners;
        }

        public static WorldSnapshot Read(Dictionary<Town, Clan> ownersBeforeStart, WorldIndex index)
        {
            Clan clan = Clan.PlayerClan;
            Hero player = Hero.MainHero;

            var companions = new List<CompanionInfo>();
            foreach (Hero companion in clan.Companions)
            {
                index.Companions[companion.StringId] = companion;
                bool leadsParty = companion.PartyBelongedTo != null && companion.PartyBelongedTo.LeaderHero == companion;
                companions.Add(new CompanionInfo(companion.StringId, companion.Name.ToString(), leadsParty));
            }

            List<FiefInfo> owned = clan.Fiefs.Select(town => ToFief(town, ReturnTo(town, ownersBeforeStart), index)).ToList();

            // Vanilla's King and Vassal starts take fiefs whose owner clan's map faction is the player's kingdom;
            // for a clan in a kingdom that map faction is the kingdom itself.
            Kingdom kingdom = clan.Kingdom;
            List<FiefInfo> candidates = kingdom == null
                ? new List<FiefInfo>()
                : Town.AllFiefs
                    .Where(town => town.OwnerClan != null && town.OwnerClan != clan && town.OwnerClan.Kingdom == kingdom)
                    .Select(town => ToFief(town, null, index))
                    .ToList();

            var holdings = new HoldingsWorld(
                owned,
                candidates,
                clan.HomeSettlement?.StringId,
                MobileParty.MainParty.Position.X,
                MobileParty.MainParty.Position.Y);

            var playerInfo = new PlayerInfo(
                (int)player.Age,
                player.IsFemale,
                player.Spouse != null,
                player.Father != null || player.Mother != null,
                Campaign.Current.Models.AgeModel.HeroComesOfAge);

            return new WorldSnapshot(clan.Tier, companions, player.CurrentSettlement != null, holdings, playerInfo);
        }

        /// <summary>The clan that owned the fief before the start, if it is not the player's and still exists.</summary>
        private static Clan ReturnTo(Town town, Dictionary<Town, Clan> ownersBeforeStart)
        {
            if (ownersBeforeStart == null || !ownersBeforeStart.TryGetValue(town, out Clan before))
            {
                return null;
            }

            return before == null || before == Clan.PlayerClan || before.IsEliminated ? null : before;
        }

        private static FiefInfo ToFief(Town town, Clan returnTo, WorldIndex index)
        {
            Settlement settlement = town.Settlement;
            index.Fiefs[settlement.StringId] = town;
            if (returnTo != null)
            {
                index.Clans[returnTo.StringId] = returnTo;
            }

            return new FiefInfo(
                settlement.StringId,
                settlement.Name.ToString(),
                settlement.IsTown,
                settlement.Position.X,
                settlement.Position.Y,
                returnTo?.StringId,
                returnTo?.Name.ToString());
        }
    }
}
