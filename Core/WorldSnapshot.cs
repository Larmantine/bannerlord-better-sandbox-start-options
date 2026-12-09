using System.Collections.Generic;

namespace SandboxStartCustomization.Core
{
    /// <summary>The game state the planners need, read once at character-creation-over index 9, after every start type ran.</summary>
    public sealed class WorldSnapshot
    {
        public WorldSnapshot(int clanTier, IReadOnlyList<CompanionInfo> companions, bool mainPartyInSettlement, HoldingsWorld holdings, PlayerInfo player)
        {
            ClanTier = clanTier;
            Companions = companions;
            MainPartyInSettlement = mainPartyInSettlement;
            Holdings = holdings;
            Player = player;
        }

        public int ClanTier { get; }

        /// <summary>True when the main hero is inside a settlement. Vanilla starts never put it there.</summary>
        public bool MainPartyInSettlement { get; }

        /// <summary>The player clan's companions, oldest first.</summary>
        public IReadOnlyList<CompanionInfo> Companions { get; }

        public HoldingsWorld Holdings { get; }

        public PlayerInfo Player { get; }
    }

    public sealed class CompanionInfo
    {
        public CompanionInfo(string id, string name, bool leadsParty)
        {
            Id = id;
            Name = name;
            LeadsParty = leadsParty;
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>True when the companion leads a party, such as the Trader's caravan. Such a companion is never released.</summary>
        public bool LeadsParty { get; }
    }

    public sealed class PlayerInfo
    {
        public PlayerInfo(int age, bool isFemale, bool hasSpouse, bool hasParents, int comingOfAge)
        {
            Age = age;
            IsFemale = isFemale;
            HasSpouse = hasSpouse;
            HasParents = hasParents;
            ComingOfAge = comingOfAge;
        }

        /// <summary>Age in whole years.</summary>
        public int Age { get; }

        public bool IsFemale { get; }

        public bool HasSpouse { get; }

        /// <summary>True when the player already has a father or a mother (not in a vanilla sandbox start).</summary>
        public bool HasParents { get; }

        /// <summary><c>AgeModel.HeroComesOfAge</c> (18 in vanilla).</summary>
        public int ComingOfAge { get; }
    }

    public sealed class HoldingsWorld
    {
        public HoldingsWorld(IReadOnlyList<FiefInfo> owned, IReadOnlyList<FiefInfo> candidates, string homeSettlementId, float anchorX, float anchorY)
        {
            Owned = owned;
            Candidates = candidates;
            HomeSettlementId = homeSettlementId;
            AnchorX = anchorX;
            AnchorY = anchorY;
        }

        /// <summary>The player clan's towns and castles, in the clan's order (oldest first).</summary>
        public IReadOnlyList<FiefInfo> Owned { get; }

        /// <summary>Towns and castles of the player's kingdom that other clans own. Empty without a kingdom.</summary>
        public IReadOnlyList<FiefInfo> Candidates { get; }

        public string HomeSettlementId { get; }

        /// <summary>Where new fiefs cluster when the clan owns none: the main party's position.</summary>
        public float AnchorX { get; }

        public float AnchorY { get; }
    }

    public sealed class FiefInfo
    {
        public FiefInfo(string id, string name, bool isTown, float x, float y, string returnToClanId = null, string returnToClanName = null)
        {
            Id = id;
            Name = name;
            IsTown = isTown;
            X = x;
            Y = y;
            ReturnToClanId = returnToClanId;
            ReturnToClanName = returnToClanName;
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>True for a town, false for a castle.</summary>
        public bool IsTown { get; }

        public float X { get; }

        public float Y { get; }

        /// <summary>
        /// For an owned fief: the clan that owned it before the start type ran (index 7 snapshot), if that clan still exists.
        /// Null when the fief cannot be returned.
        /// </summary>
        public string ReturnToClanId { get; }

        public string ReturnToClanName { get; }
    }
}
