using System.Collections.Generic;
using System.Linq;
using SandboxStartCustomization.Core;
using SandboxStartCustomization.Logging;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace SandboxStartCustomization.Applier
{
    /// <summary>
    /// Applies a <see cref="StartPlan"/> with the game's own actions and vanilla's start helpers (facts sections 8 to 10).
    /// Order: clan tier, gold, fiefs, home, companions, family, then the refresh vanilla does after a start.
    /// </summary>
    internal sealed class PlanExecutor
    {
        private readonly WorldIndex _index;
        private readonly StartReport _report;
        private readonly uint _seed;
        private readonly SeededRandom _random;
        private int _familySkipped;
        private RelativeOutfitter _outfitter;

        public PlanExecutor(WorldIndex index, StartReport report, uint seed)
        {
            _index = index;
            _report = report;
            _seed = seed;
            _random = new SeededRandom(seed ^ 0xA5A5A5A5u);
        }

        /// <summary>How the created relatives were dressed (D-013). Read by R3 through the applier; not saved.</summary>
        public OutfitTally Outfits { get; } = new OutfitTally();

        /// <summary>The relatives the outfitter dressed, with the Body items it gave them. Read by R3; not saved.</summary>
        public List<DressedRelative> Dressed { get; } = new List<DressedRelative>();

        public void Execute(StartPlan plan)
        {
            ApplyMeans(plan.Means);
            ApplyHoldings(plan.Holdings);
            ApplyCompanions(plan.Companions);
            ApplyFamily(plan.Family);
            if (_familySkipped > 0)
            {
                _report.Add(TextIds.ReportFamilySkipped, TextArg.Of("COUNT", _familySkipped));
            }

            int gearKept = Outfits.Count(OutfitTally.Missing);
            if (gearKept > 0)
            {
                _report.Add(TextIds.ReportGearKept, TextArg.Of("COUNT", gearKept));
            }

            // What vanilla does after it applies a start type (facts section 9).
            if (GameStateManager.Current.ActiveState is MapState mapState && mapState.Handler != null)
            {
                mapState.Handler.ResetCamera(resetDistance: true, teleportToMainParty: true);
                mapState.Handler.TeleportCameraToMainParty();
            }

            MobileParty.MainParty.MemberRoster.UpdateVersion();
        }

        private static void ApplyMeans(MeansPlan means)
        {
            if (means.RaiseClanTierTo != null)
            {
                CampaignAdvancedStartingPlayerOptionsCampaignBehavior.EnsureMinimumClanTier(means.RaiseClanTierTo.Value);
                BugReportLog.Write("Clan tier raised to at least " + means.RaiseClanTierTo.Value);
            }

            if (means.Gold != null)
            {
                Hero.MainHero.Gold = means.Gold.Value;
                BugReportLog.Write("Gold set to " + means.Gold.Value);
            }
        }

        private void ApplyHoldings(HoldingsPlan holdings)
        {
            foreach (FiefInfo fief in holdings.Returns)
            {
                Transfer(_index.Fiefs[fief.Id], _index.Clans[fief.ReturnToClanId]);
                BugReportLog.Write("Returned " + fief.Id + " to clan " + fief.ReturnToClanId);
            }

            foreach (FiefInfo fief in holdings.Grants)
            {
                Transfer(_index.Fiefs[fief.Id], Clan.PlayerClan);
                BugReportLog.Write("Granted " + fief.Id + " to the player clan");
            }

            if (holdings.NewHomeId != null)
            {
                Settlement home = _index.Fiefs[holdings.NewHomeId].Settlement;
                CampaignAdvancedStartingPlayerOptionsCampaignBehavior.UpdateMainHeroHomeSettlement(home);
                MobileParty.MainParty.Position = home.GatePosition;
                BugReportLog.Write("Home set to " + holdings.NewHomeId);
            }
        }

        /// <summary>
        /// The steps of vanilla's private <c>GiveSettlementToMainHero</c>, for any new owner: the owner setter (which keeps
        /// clan and kingdom fief lists, facts section 9), no governor, map visuals, and parties that chase its villagers stop.
        /// </summary>
        private static void Transfer(Town town, Clan newOwner)
        {
            Settlement settlement = town.Settlement;
            town.OwnerClan = newOwner;
            Hero governor = town.Governor;
            if (governor != null)
            {
                town.Governor = null;
                governor.GovernorOf = null;
            }

            settlement.Party.SetVisualAsDirty();
            foreach (Village village in settlement.BoundVillages)
            {
                village.Settlement.Party.SetVisualAsDirty();
                if (village.VillagerPartyComponent == null)
                {
                    continue;
                }

                foreach (MobileParty party in MobileParty.All)
                {
                    if (party.MapEvent == null &&
                        party != MobileParty.MainParty &&
                        party.ShortTermTargetParty == village.VillagerPartyComponent.MobileParty &&
                        !party.MapFaction.IsAtWarWith(newOwner.MapFaction))
                    {
                        party.SetMoveModeHold();
                    }
                }
            }
        }

        private void ApplyCompanions(CompanionPlan plan)
        {
            foreach (CompanionInfo companion in plan.Release)
            {
                Hero released = _index.Companions[companion.Id];
                RemoveCompanionAction.ApplyByFire(Clan.PlayerClan, released);
                BugReportLog.Write("Released companion " + released.Name + " (" + companion.Id + ")");
            }

            if (plan.Add == 0)
            {
                return;
            }

            var before = new HashSet<Hero>(Clan.PlayerClan.Companions);
            CampaignAdvancedStartingPlayerOptionsCampaignBehavior.GiveStartingCompanions(plan.Add, new MBFastRandom(_seed));
            List<Hero> joined = Clan.PlayerClan.Companions.Where(hero => !before.Contains(hero)).ToList();
            foreach (Hero hero in joined)
            {
                _report.Add(TextIds.ReportCompanionJoined, TextArg.Literal("NAME", hero.Name.ToString()));
                BugReportLog.Write("Companion joined: " + hero.Name + " (" + hero.StringId + ")");
            }

            if (joined.Count < plan.Add)
            {
                _report.Add(TextIds.ReportCompanionsShort, TextArg.Of("COUNT", plan.Add - joined.Count));
                BugReportLog.Write("Companions short: " + (plan.Add - joined.Count) + " of " + plan.Add + " did not join");
            }
        }

        private void ApplyFamily(FamilyPlan plan)
        {
            if (plan.IsEmpty)
            {
                return;
            }

            Hero player = Hero.MainHero;
            Settlement home = Clan.PlayerClan.HomeSettlement ?? player.HomeSettlement;
            _outfitter = new RelativeOutfitter(plan.Gear, player.Culture, _random, Outfits, Dressed);

            Hero father = player.Father;
            Hero mother = player.Mother;
            if (plan.Parents.Count == 2)
            {
                father = CreateLateParent(plan.Parents[0]);
                mother = CreateLateParent(plan.Parents[1]);

                // Each created parent is linked on its own: when the other one could not be created, the
                // siblings below still share this parent with the player (Hero.Siblings goes through the father,
                // else the mother). The parents line names both, so it needs both.
                if (father != null)
                {
                    player.Father = father;
                }

                if (mother != null)
                {
                    player.Mother = mother;
                }

                if (father != null && mother != null)
                {
                    _report.Add(
                        TextIds.ReportParents,
                        TextArg.Literal("FATHER", father.Name.ToString()),
                        TextArg.Literal("MOTHER", mother.Name.ToString()));
                }
            }

            if (plan.Siblings.Count > 0 && father == null && mother == null)
            {
                // A sibling is the player's sibling only through a shared parent: without one, none is created.
                BugReportLog.Write("No parent to share: " + plan.Siblings.Count + " siblings skipped");
                _familySkipped += plan.Siblings.Count;
            }
            else
            {
                foreach (PlannedHero sibling in plan.Siblings)
                {
                    Hero hero = CreateRelative(sibling, mother, father, home);
                    if (hero != null)
                    {
                        _report.Add(TextIds.ReportSibling, TextArg.Literal("NAME", hero.Name.ToString()), TextArg.Of("AGE", sibling.Age));
                    }
                }
            }

            if (plan.Spouse == null)
            {
                return;
            }

            CharacterObject spouseTemplate = Template(plan.Spouse.IsFemale, out bool copiedFromLord);
            if (spouseTemplate == null)
            {
                LogSkipped("spouse", plan.Spouse.IsFemale);
                _familySkipped += 1 + plan.Children.Count;
                return;
            }

            // A refused marriage is reported by CreateSpouse; its line says that no children were added.
            Hero spouse = CreateSpouse(plan.Spouse, spouseTemplate, copiedFromLord, home);
            if (spouse == null)
            {
                return;
            }

            Hero childMother = player.IsFemale ? player : spouse;
            Hero childFather = player.IsFemale ? spouse : player;
            foreach (PlannedHero child in plan.Children)
            {
                Hero hero = CreateRelative(child, childMother, childFather, home);
                if (hero != null)
                {
                    _report.Add(TextIds.ReportChild, TextArg.Literal("NAME", hero.Name.ToString()), TextArg.Of("AGE", child.Age));
                }
            }
        }

        /// <summary>
        /// A dead parent, the StoryMode way (facts section 10): a copy of a template, created dead by
        /// <c>CreateBasicHero(isAlive: false)</c>, so no kill action, event or obituary runs.
        /// </summary>
        private Hero CreateLateParent(PlannedParent plan)
        {
            CharacterObject template = Template(plan.IsFemale, out bool copiedFromLord);
            if (template == null)
            {
                LogSkipped("late parent", plan.IsFemale);
                _familySkipped++;
                return null;
            }

            CharacterObject character = CharacterObject.CreateFrom(template);
            if (!HeroCreator.CreateBasicHero(character.StringId, character, out Hero parent, false))
            {
                LogSkipped("late parent", plan.IsFemale);
                _familySkipped++;
                return null;
            }

            parent.Clan = Clan.PlayerClan;
            (TextObject firstName, TextObject fullName) = Campaign.Current.Models.HeroCreationModel.GenerateFirstAndFullName(parent);
            parent.SetName(fullName, firstName);
            parent.SetBirthDay(CampaignTime.YearsFromNow(-plan.BornYearsAgo));
            parent.SetDeathDay(CampaignTime.YearsFromNow(-plan.DiedYearsAgo));
            GiveFreshFace(parent, copiedFromLord);
            LogCreated("late parent", parent, template);
            _outfitter.Dress(parent, plan.BornYearsAgo - plan.DiedYearsAgo);
            return parent;
        }

        /// <summary>
        /// A sibling or child, from the same-gender parent like a natural birth (<c>GetCharacterTemplateForOffspring</c>).
        /// Adults are created like lords, minors like children. Placement follows the plan: main party or home settlement.
        /// </summary>
        private Hero CreateRelative(PlannedHero plan, Hero mother, Hero father, Settlement home)
        {
            bool copiedFromLord = false;
            CharacterObject template = mother != null && father != null
                ? Campaign.Current.Models.HeroCreationModel.GetCharacterTemplateForOffspring(mother, father, plan.IsFemale)
                : Template(plan.IsFemale, out copiedFromLord);
            if (template == null)
            {
                LogSkipped("relative", plan.IsFemale);
                _familySkipped++;
                return null;
            }

            Hero hero = plan.Age >= Campaign.Current.Models.AgeModel.HeroComesOfAge
                ? HeroCreator.CreateSpecialHero(template, home, Clan.PlayerClan, null, plan.Age)
                : HeroCreator.CreateChild(template, home, Clan.PlayerClan, plan.Age);
            hero.Mother = mother;
            hero.Father = father;
            GiveFreshFace(hero, copiedFromLord);
            LogCreated("relative", hero, template);
            _outfitter.Dress(hero, plan.Age);
            Place(hero, plan.JoinsParty ? null : home);
            hero.SetHasMet();
            return hero;
        }

        /// <summary>
        /// A spouse of the other sex. Marriage needs an active hero (facts section 10), so the hero is activated and
        /// checked first; a couple the game refuses is reported and the new hero is removed again.
        /// </summary>
        private Hero CreateSpouse(PlannedHero plan, CharacterObject template, bool copiedFromLord, Settlement home)
        {
            Hero spouse = HeroCreator.CreateSpecialHero(template, home, Clan.PlayerClan, null, plan.Age);
            GiveFreshFace(spouse, copiedFromLord);
            LogCreated("spouse", spouse, template);
            spouse.ChangeState(Hero.CharacterStates.Active);
            if (!Campaign.Current.Models.MarriageModel.IsCoupleSuitableForMarriage(Hero.MainHero, spouse))
            {
                _report.Add(TextIds.ReportMarriageRefused, TextArg.Literal("NAME", spouse.Name.ToString()));
                BugReportLog.Write("Marriage refused (couple not suitable): " + spouse.Name + " removed");
                KillCharacterAction.ApplyByRemove(spouse, showNotification: false, isForced: true);
                return null;
            }

            _outfitter.Dress(spouse, plan.Age);
            Place(spouse, null);
            spouse.SetHasMet();
            MarriageAction.Apply(Hero.MainHero, spouse, showNotification: false);
            if (Hero.MainHero.Spouse != spouse)
            {
                BugReportLog.Write("Marriage did not take: " + spouse.Name + " removed");
                KillCharacterAction.ApplyByRemove(spouse, showNotification: false, isForced: true);
                _report.Add(TextIds.ReportMarriageRefused, TextArg.Literal("NAME", spouse.Name.ToString()));
                return null;
            }

            _report.Add(TextIds.ReportSpouse, TextArg.Literal("NAME", spouse.Name.ToString()));
            return spouse;
        }

        /// <summary>
        /// Puts a new hero into a settlement, or into the main party when there is none. The settlement route activates a
        /// <c>NotSpawned</c> hero; the party route activates only a traveling one (facts section 10), so activate first.
        /// </summary>
        private static void Place(Hero hero, Settlement settlement)
        {
            if (settlement != null)
            {
                TeleportHeroAction.ApplyImmediateTeleportToSettlement(hero, settlement);
                return;
            }

            if (!hero.IsActive)
            {
                hero.ChangeState(Hero.CharacterStates.Active);
            }

            TeleportHeroAction.ApplyImmediateTeleportToParty(hero, MobileParty.MainParty);
        }

        /// <summary>
        /// A template of the wanted sex (D-007): a culture lord template, the player's culture first, then any main
        /// culture. Vanilla has male ones only, so otherwise the character of a living adult lord of that sex is copied,
        /// as vanilla <c>InitialChildGenerationCampaignBehavior</c> does. Such a copy has that lord's fixed face.
        /// </summary>
        private CharacterObject Template(bool isFemale, out bool copiedFromLord)
        {
            List<CharacterObject> templates = Hero.MainHero.Culture.LordTemplates.Where(template => template.IsFemale == isFemale).ToList();
            if (templates.Count == 0)
            {
                templates = MBObjectManager.Instance.GetObjectTypeList<CultureObject>()
                    .Where(culture => culture.IsMainCulture)
                    .SelectMany(culture => culture.LordTemplates)
                    .Where(template => template.IsFemale == isFemale)
                    .ToList();
            }

            copiedFromLord = templates.Count == 0;
            if (!copiedFromLord)
            {
                return templates[_random.Next(0, templates.Count - 1)];
            }

            List<Hero> lords = LivingLords(isFemale);
            return lords.Count == 0 ? null : lords[_random.Next(0, lords.Count - 1)].CharacterObject;
        }

        /// <summary>Living adult lords of a sex outside the player's clan: of the player's culture when there are any.</summary>
        private static List<Hero> LivingLords(bool isFemale)
        {
            List<Hero> lords = Clan.NonBanditFactions
                .Where(clan => clan != Clan.PlayerClan)
                .SelectMany(clan => clan.AliveLords)
                .Where(lord => lord.IsFemale == isFemale && lord.Age >= Campaign.Current.Models.AgeModel.HeroComesOfAge)
                .ToList();
            List<Hero> sameCulture = lords.Where(lord => lord.Culture == Hero.MainHero.Culture).ToList();
            return sameCulture.Count > 0 ? sameCulture : lords;
        }

        /// <summary>
        /// A fresh face for a new relative (D-007). With both parents: vanilla's birth face from them. Copied from a lord:
        /// a mix of two living lords of its sex, with the call vanilla's birth face makes, so it is no look-alike.
        /// A culture lord template keeps the face vanilla rolled in its face range.
        /// </summary>
        private void GiveFreshFace(Hero hero, bool copiedFromLord)
        {
            if (hero.Mother != null && hero.Father != null)
            {
                hero.StaticBodyProperties = Campaign.Current.Models.HeroCreationModel.GetStaticBodyProperties(hero, isOffspring: true);
                return;
            }

            if (!copiedFromLord)
            {
                return;
            }

            List<Hero> lords = LivingLords(hero.IsFemale);
            if (lords.Count == 0)
            {
                return;
            }

            BodyProperties first = lords[_random.Next(0, lords.Count - 1)].BodyProperties;
            BodyProperties second = lords[_random.Next(0, lords.Count - 1)].BodyProperties;
            var range = hero.CharacterObject.BodyPropertyRange;
            hero.StaticBodyProperties = BodyProperties.GetRandomBodyProperties(
                hero.CharacterObject.Race,
                hero.IsFemale,
                first,
                second,
                1,
                _random.Next(0, int.MaxValue - 1),
                range.HairTags,
                range.BeardTags,
                range.TattooTags,
                0.2f).StaticProperties;
        }

        private static void LogCreated(string role, Hero hero, CharacterObject template)
        {
            BugReportLog.Write($"Created {role} {hero.Name} ({(hero.IsFemale ? "female" : "male")}, {(int)hero.Age}) from {template.StringId}");
        }

        private static void LogSkipped(string role, bool isFemale)
        {
            BugReportLog.Write($"No {(isFemale ? "female" : "male")} template: {role} skipped");
        }
    }
}
