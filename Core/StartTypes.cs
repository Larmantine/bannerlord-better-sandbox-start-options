namespace SandboxStartCustomization.Core
{
    /// <summary>
    /// Vanilla and War Sails start type ids (docs/notes/api-facts-1.5.7.md section 6) and the rules SSC derives from them.
    /// </summary>
    public static class StartTypes
    {
        public const string Default = "default";
        public const string King = "king";
        public const string Vassal = "vassal";
        public const string Mercenary = "mercenary";
        public const string Trader = "trader";
        public const string Outlaw = "outlaw";
        public const string Beggar = "beggar";
        public const string FleetAdmiral = "fleetadmiral";
        public const string MerchantVenturer = "merchantventurer";

        /// <summary>An absent or empty start type is a Default start: <c>GetStartType</c> returns "" then (facts section 3).</summary>
        public static string Normalize(string startType)
        {
            return string.IsNullOrEmpty(startType) ? Default : startType;
        }

        /// <summary>
        /// The clan tier the start type guarantees through <c>EnsureMinimumClanTier</c> (facts section 6).
        /// A start type this mod does not know gets 0, so no tier item is disabled for it.
        /// </summary>
        public static int MinimumClanTier(string startType)
        {
            switch (Normalize(startType))
            {
                case King:
                    return 5;
                case Vassal:
                case FleetAdmiral:
                    return 2;
                case Mercenary:
                case Trader:
                case MerchantVenturer:
                    return 1;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Start types that vanilla or War Sails lock until a finished playthrough (facts section 6).
        /// "Unlock all start types" lifts only these locks; other conditions stay.
        /// </summary>
        public static bool IsPlaythroughLocked(string startType)
        {
            return startType == King || startType == Vassal || startType == Mercenary || startType == FleetAdmiral;
        }

        /// <summary>
        /// The gear vanilla gives the player in this start (facts section 16), which relatives follow (D-013).
        /// Vanilla's start switch has no case for an unknown id, so such a player keeps the creation gear.
        /// </summary>
        public static StartGear Gear(string startType)
        {
            switch (Normalize(startType))
            {
                case Beggar:
                    return StartGear.Beggar;
                case Trader:
                case MerchantVenturer:
                    return StartGear.Notable;
                case Vassal:
                case King:
                case FleetAdmiral:
                    return StartGear.Lord;
                default:
                    return StartGear.Creation;
            }
        }

        /// <summary>Start types whose towns and castles SSC may change (D-003).</summary>
        public static bool AllowsHoldings(string startType)
        {
            string normalized = Normalize(startType);
            return normalized == King || normalized == Vassal;
        }
    }
}
