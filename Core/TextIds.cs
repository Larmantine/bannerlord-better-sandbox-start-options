namespace SandboxStartCustomization.Core
{
    /// <summary>
    /// Every SSC text id outside the vanilla option naming scheme (facts section 4).
    /// Each public constant must exist in ModuleData/global_strings.xml; an R1 test checks this by reflection.
    /// The comment of each constant is its English text.
    /// </summary>
    public static class TextIds
    {
        // Hints of disabled list items. The applier drops a saved value that breaks the same rule.

        /// <summary>Only King and Vassal starts receive fiefs.</summary>
        public const string ReasonHoldings = "str_ssc_reason_holdings";

        /// <summary>This start type begins at clan tier {TIER} or higher.</summary>
        public const string ReasonClanTier = "str_ssc_reason_clan_tier";

        /// <summary>At clan tier {TIER} your clan can have at most {CAP} companions.</summary>
        public const string ReasonCompanionCap = "str_ssc_reason_companion_cap";

        // The "Your start" popup.

        /// <summary>Your start</summary>
        public const string ReportTitle = "str_ssc_report_title";

        /// <summary>Continue</summary>
        public const string ReportClose = "str_ssc_report_close";

        /// <summary>{OPTION} was ignored: the saved value does not fit this start.</summary>
        public const string ReportIgnored = "str_ssc_report_ignored";

        /// <summary>Gold: {GOLD}.</summary>
        public const string ReportGold = "str_ssc_report_gold";

        /// <summary>Clan tier: {TIER}.</summary>
        public const string ReportClanTier = "str_ssc_report_clan_tier";

        /// <summary>Clan tier stays {TIER}: your start already gave more than you chose.</summary>
        public const string ReportClanTierKept = "str_ssc_report_clan_tier_kept";

        /// <summary>{FIEF} is now yours.</summary>
        public const string ReportFiefGranted = "str_ssc_report_fief_granted";

        /// <summary>{FIEF} went back to {CLAN}.</summary>
        public const string ReportFiefReturned = "str_ssc_report_fief_returned";

        /// <summary>Towns kept: {COUNT}. They had no previous owner to go back to.</summary>
        public const string ReportTownsKept = "str_ssc_report_towns_kept";

        /// <summary>Castles kept: {COUNT}. They had no previous owner to go back to.</summary>
        public const string ReportCastlesKept = "str_ssc_report_castles_kept";

        /// <summary>Towns short: {COUNT}. Your kingdom had no more towns to give.</summary>
        public const string ReportTownsShort = "str_ssc_report_towns_short";

        /// <summary>Castles short: {COUNT}. Your kingdom had no more castles to give.</summary>
        public const string ReportCastlesShort = "str_ssc_report_castles_short";

        /// <summary>Your clan's home is now {FIEF}.</summary>
        public const string ReportHomeMoved = "str_ssc_report_home_moved";

        /// <summary>{NAME} left your clan.</summary>
        public const string ReportCompanionReleased = "str_ssc_report_companion_released";

        /// <summary>Companions kept: {COUNT}. They lead parties, such as a caravan.</summary>
        public const string ReportCompanionsKept = "str_ssc_report_companions_kept";

        /// <summary>Companions kept: {COUNT}. They cannot leave while you are inside a settlement.</summary>
        public const string ReportCompanionsInSettlement = "str_ssc_report_companions_in_settlement";

        /// <summary>{NAME} joined your party.</summary>
        public const string ReportCompanionJoined = "str_ssc_report_companion_joined";

        /// <summary>Companions short: {COUNT}. No more free wanderers were found.</summary>
        public const string ReportCompanionsShort = "str_ssc_report_companions_short";

        /// <summary>You are married to {NAME}.</summary>
        public const string ReportSpouse = "str_ssc_report_spouse";

        /// <summary>You already have a spouse, so no spouse or children were added.</summary>
        public const string ReportSpouseExists = "str_ssc_report_spouse_exists";

        /// <summary>The game's marriage rules refused {NAME}, so no children were added.</summary>
        public const string ReportMarriageRefused = "str_ssc_report_marriage_refused";

        /// <summary>Your child {NAME}, aged {AGE}, lives at your home.</summary>
        public const string ReportChild = "str_ssc_report_child";

        /// <summary>No children: you and your spouse must be at least {AGE}.</summary>
        public const string ReportChildrenTooYoung = "str_ssc_report_children_too_young";

        /// <summary>Your sibling {NAME}, aged {AGE}.</summary>
        public const string ReportSibling = "str_ssc_report_sibling";

        /// <summary>Your late parents, {FATHER} and {MOTHER}, are in the family tree.</summary>
        public const string ReportParents = "str_ssc_report_parents";

        /// <summary>Family members not created: {COUNT}. No lord template fits your culture.</summary>
        public const string ReportFamilySkipped = "str_ssc_report_family_skipped";

        /// <summary>Relatives who kept their own gear: {COUNT}. No fitting outfit was found.</summary>
        public const string ReportGearKept = "str_ssc_report_gear_kept";

        /// <summary>The start was not fully applied because of an error: {ERROR}</summary>
        public const string ReportError = "str_ssc_report_error";
    }
}
