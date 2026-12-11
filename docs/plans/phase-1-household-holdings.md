# Plan: Phase 1 - Household and Holdings

Decisions: D-002, D-003, D-004, D-005 (all Accepted by the owner, 2026-12-09). Facts: `docs/notes/api-facts-1.5.7.md` (F§n). Design: `docs/design.md`.
Gatekeeper (2026-12-09): HARNESS YES, GRILL-ME YES. Plan-check (fresh Sonnet 5.5): round 1 NOT READY (1 High, 3 Medium, 4 Low), round 2 NOT READY (1 Medium), round 3 READY. Findings: `## Settled findings` S4-S16.
Progress (2026-12-09): steps 0-6 done at R1; step 8 review round 1 FAIL (1 Medium, fixed as S14), round 2 PASS; step 7 (owner R4) open.

## Goal

The player sets companions, family, fiefs, gold and clan tier in the vanilla Advanced Starting Options panel.
The game applies them at the end of character creation. Untouched options keep the exact vanilla start.

## Not in scope

- Custom Gauntlet prefabs or views (P2). P1 uses only the vanilla panel's own widgets.
- Picking exact fiefs or exact family members (P2). Point-buy creation (P3). Presets (P4).
- Troop composition, equipment, ships. (Since v0.9.1, the gear of created relatives follows the start type: D-013, `docs/plans/gear-tiers.md`.) War Sails start types get Household and Means only, until step 1 checks them.
- Harmony or any new dependency.

## Steps

0. **Owner gate.** The owner approves the catalogue and sketch (D-003) and answers D-004 and D-005. **Done when** the three ledger entries say Accepted. Nothing below starts before this.
1. **Close the open facts (F§13).** Read, cite and record in the facts file:
   - `KillCharacterAction.ApplyByRemove` effects on a new hero (event, clan, notifications), to create late parents from a copied template;
   - what `fleetadmiral` and `merchantventurer` give (companions, fiefs, tier), from `NavalAdvancedStartingPlayerOptionsCampaignBehavior`;
   - the earliest safe moment to show an inquiry after creation (first map tick or a campaign event);
   - fief return: kingdom-level caches touched by an owner change, and whether the AI owner appoints a new governor (vanilla clears it on grant);
   - companion release: listeners of `OnCompanionRemoved` at game start (notifications, relation changes) for `RemoveCompanionAction.ApplyByFire`;
   - created clan members: where they live (party or settlement), `SetHasMet`, assigning `Hero.MainHero.Father` and `Mother`, and what the index-1 listeners did that new heroes miss (`HeroKnownInformationCampaignBehavior`, `CharacterDevelopmentCampaignBehavior`);
   - the player clan's tier after a Default start (needed for the on-screen companion cap, D-004).
   **Done when** each item has a cited member in the facts file, or the plan changes to avoid it.
2. **Core catalogue and request.** `Core\OptionCatalog.cs` (ids, kinds, items, defaults, categories, item rules as data, tier minimum per start type), `Core\StartRequest.cs` (plain dictionary of present values to a request). Also write the skeleton of `docs/r4-checklist.md` from the catalogue. **Done when** R1 passes tests for: unique `SSC_` ids; globally unique `ssc_` item identifiers; the Vanilla item first in every list that has one; parse round trip; absent key, null data or empty start type (Default Start) gives "vanilla"; foreign or malformed value gives "vanilla" plus a report line; a value that breaks an item rule (Holdings outside King and Vassal, tier below the start minimum, companions above the cap) gives "vanilla" plus a report line. The provider's item conditions and this check call the same catalogue rule functions.
3. **Core planners.** `HoldingsPlanner`, `CompanionPlanner`, `FamilyPlanner`, `MeansPlanner`, `StartReport`. Inputs are plain data and a seed. Rules come from `docs/design.md#p1-option-catalogue-d-003`. **Done when** every rule in that table has a passing test, including: companions below the current count release the newest non-leader first and never a party leader (Trader's caravan leader); fiefs below the current count return the newest grants to their snapshot owners; a player under 19 gets no child and a report line; an empty request gives an empty plan (invariant 1); the work-limit test (a 200-fief ring) ends within 1 second.
4. **Strings.** `ModuleData/global_strings.xml`: category names, option names and tooltips, item names, item descriptions (summary lines), disabled-item reasons. **Done when** an R1 test loads the file and finds every text the catalogue needs, with no duplicate ids.
5. **Provider.** `Options\SscStartOptionsProvider.cs` builds options from the catalogue, adds Household, Holdings and Means, moves the global modifier options after them, sets item conditions (tier minimum, companion cap, Holdings only for King and Vassal), and wraps each `StartType` item condition for the unlock toggle (keeps War Sails conditions). **Done when** R1 passes.
6. **Applier.** `Campaign\SscStartApplierBehavior.cs` (index 7 snapshot of fief owners, index 9 apply), `Campaign\WorldReader.cs` (engine to plain data), `Campaign\PlanExecutor.cs` (plan to engine calls). Order at index 9: clan tier, gold, holdings, companions, family, home settlement and party position, cache refresh (F§9), report queued. Placement (T1): spouse and adult siblings join the main party; children stay at the home settlement; parents are created dead. Register in `SubModule.OnGameStart` for campaign games only. **Done when** R1 passes.
7. **R4 checklist sign-off.** The owner walks `docs/r4-checklist.md`: the screen matches the sketch; every start type with untouched options gives the vanilla start; edge values (0 and max of each option, King with 0 fiefs, Trader with 0 companions, tier and companion items disabled with hints); the clan screen and encyclopedia list the created family and link siblings; unlock toggled off while King is selected (the selector moves on, the summary shows the new type). **Done when** the owner signs it.
8. **Review.** A fresh Sonnet subagent reviews `git diff` with `docs/templates/review-brief.md` (Batman, Joker, simplify). Findings go through Catwoman. **Done when** the verdict is PASS with no open high or medium finding.

## Risks and limits

- Work limits: the fief search visits each fortification of the player's kingdom at most once (vanilla Calradia has under 60 per kingdom); companion and family loops are bounded by the requested counts (8, 4, 4, plus 1 spouse and 2 parents).
- Thread and order: all work runs on the main thread inside the character-creation-over event (F§7). The listener acts only on index 7 and index 9. Index 7 always runs before vanilla's index 8.
- Save impact: none new. Values use vanilla-registered `AdvancedStartData<T>` types (F§1). Created heroes and moved fiefs are ordinary game state, so removing the mod keeps saves loadable.
- Hidden failures: `MarriageAction.Apply` returns silently for an unsuitable couple (F§10). The executor checks `IsCoupleSuitableForMarriage` first and reports a refusal.
- Missing data: `CampaignOptions` has a parameterless constructor, so `Campaign.Current.AdvancedStartData` can be null (for example StoryMode). Null data means no SSC keys. `GetStartType` returns an empty string after a Default Start; the catalogue treats it as `default`.
- Removal side effects: releasing a companion uses `RemoveCompanionAction.ApplyByFire` (clears `CompanionOf`, leaves the party, makes the hero a fugitive, raises `OnCompanionRemoved`). A party leader is never released, because firing a leader disbands the party.
- Compatibility: the applier acts only on SSC keys. Another mod that edits the start at index 9 may run before or after ours.

## Verify

- R1: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts\r1.ps1`.
- R2: none (string coverage runs in R1).
- R3: not built (proposal in `docs/design.md#verification-rungs`).
- R4: `docs/r4-checklist.md` (skeleton in step 2), signed by the owner in step 7, after `scripts\r1.ps1 -Deploy` with the game closed.

## Open questions for the owner

1. **D-003 (scope and sketch):** approve the P1 catalogue and screen as drawn in `artifacts/ui-sketches/phase-1-aso.html`, with the custom Gauntlet view left for P2? Recommended: yes.
2. **D-004 (companion cap):** (a) on screen: items above the clan limit (tier + 3) for the chosen tier are disabled with the reason; (b) at start: cap after the tier is applied and report it; (c) no cap, like vanilla. Recommended: (a).
3. **D-005 (family realism):** siblings come with created late parents so the family tree links, and children need a spouse? Recommended: yes to both.

## Settled findings

Plan-check and review findings after the Catwoman check (`.claude/skills/catwoman/SKILL.md`). A settled finding comes back only with new evidence.
- S1 - Gatekeeper Q2: are F§1, F§2, F§3 and F§7 true for 1.5.7 - fixed - each fact cites the decompiled member: `AdvancedStartOptionsManager.Initialize`, `AdvancedStartOptions.GetChangedOptions`, `CampaignOptions._advancedStartOptionsData` (field 26), `CampaignEvents.OnCharacterCreationIsOver` (loop 0 to 9).
- S2 - Gatekeeper Q3: fief return and snapshot timing - partly fixed - the `Town.OwnerClan` setter keeps clan fief lists (F§9); index 7 runs before index 8 (F§7). The rest is step 1.
- S3 - Gatekeeper Q1: owner approval of catalogue and sketch - open - step 0, asked on 2026-12-09.
- S4 - Plan-check 1, High: companions below the vanilla count were undefined, and Trader's caravan leader is a companion - fixed - value means the total; surplus released newest first by `RemoveCompanionAction.ApplyByFire`, never a party leader; tests in step 3; listeners in step 1. Evidence: `StartGameAsTrader` picks `Clan.PlayerClan.Companions[...]` as `caravanLeader`.
- S5 - Plan-check 1, Medium: steps 5 and 6 closed on an R4 checklist written in step 7 - fixed - steps 5 and 6 close at R1; step 2 writes the checklist skeleton; step 7 is the owner's sign-off.
- S6 - Plan-check 1, Medium: placement, `SetHasMet` and main-hero parents of created heroes unspecified - fixed - T1 placement rule in step 6; facts in step 1; clan screen and encyclopedia check in step 7.
- S7 - Plan-check 1, Medium: Holdings rows hidden without a reason, and returned fiefs not stated - fixed - rows stay visible for every start type, non-Vanilla items disabled with the reason; tooltip says fewer fiefs return the rest; report lines name each returned fief (`docs/design.md`).
- S8 - Plan-check 1, Low: no valid child age for a player under 19 - fixed - test and report line in step 3; tooltip states the minimum age.
- S9 - Plan-check 1, Low: governor of a returned fief not in step 1 - fixed - added to step 1. Accepted behavior: a returned fief has no governor until its owner appoints one.
- S10 - Plan-check 1, Low (Batman): the companion cap acts only at index 9, unseen on screen - owner - D-004 now offers the on-screen cap (items above the staged tier's limit disabled with a hint) as the recommendation.
- S11 - Plan-check 1, Low: turning unlock off moves a locked selection to the next item silently - fixed - R4 edge in step 7; the summary panel shows the new start type; Vanilla stays the first item of every SSC list (step 2 test).
- S12 - Planner check: `CampaignOptions()` leaves start data null - fixed - risk line and step 2 test. Evidence: `CampaignOptions.cs`, parameterless constructor.
- S13 - Plan-check 2, Medium: a value disabled after a start type change could reach index 9 - fixed - fact: `SelectorVM.ExecuteSelectNextItem` wraps to the next selectable item (F§1), so the screen keeps a valid value; guard: step 2 re-checks item rules with the same catalogue functions, with a test.
- S14 - Review 1, Medium: adult siblings joined the main party still `NotSpawned` - fixed - evidence: `TeleportHeroAction.ApplyInternal`, `ImmediateTeleportToParty` activates only `IsTraveling` heroes; `PlanExecutor.Place` now activates first; F§10 corrected; R4 line D5a.
- S15 - Review 1, Low (Joker b): guards for cases vanilla never reaches (no lord template, `CreateBasicHero` false, refused marriage) - rejected - installed mods can veto marriage (`CanHeroMarry` event) or add cultures; every guard reports a line, none hides a failure; removing the refused spouse avoids an active hero with no party or settlement.
- S16 - Review 1, Low (Joker b): `inSettlement` guard in `CompanionPlanner` - rejected - it prevents the crash in SandBox `CompanionDismissCampaignBehavior` (F§10) for starts from other mods; the reviewer also says keep it.
