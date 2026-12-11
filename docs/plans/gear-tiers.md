# Plan: Relatives' gear follows the start type (v0.9.1)

Decisions: D-013 (gear per start type, children too, version 0.9.1), D-014 (deploy 0.9.1 for R3; the owner's R4 on 0.9.1); D-007 (templates stay), D-005 (late parents). Facts: `docs/notes/api-facts-1.5.7.md` section 16 (from the `gear-tier-research` workflow: 4 readers, 4 adversarial checkers, 155 of 161 facts confirmed, corrections applied). Plan-check: round 1 NOT READY (S1-S10, 4 Medium); round 2 NOT READY on one Medium that Catwoman rated Low (S11-S15, all fixed below); round 3 READY (S16 Low, fixed).

## Goal
Relatives the mod creates stop wearing lord gear in every start. They are dressed the way vanilla dresses the player in that start:
- a beggar's family wears the beggar robe;
- most starts wear simple character-creation gear;
- Trader and Merchant Venturer families wear a town notable's outfit;
- Vassal, King and Fleet Admiral families wear today's lord gear.

Outside Vassal, King and Fleet Admiral starts, relatives under 18 wear simple clothes, or a beggar's robe in a Beggar start.

## Not in scope
- The player's own gear and the companions' gear (vanilla).
- The stealth set of relatives outside the beggar start. A new hero gets the culture's plain default stealth set, and a party relative wears it in hideout ambushes (facts 16, S9).
- Vanilla's later re-dress:
  - every hero who turns 14 gets noble teen clothes in the civilian set (D-013 item 2);
  - a relative who turns 18 keeps their clothes, because vanilla re-dresses only heroes that are not active.
- New options or UI elements. Only existing option descriptions change (show every rule).
- Templates and faces (D-007). Commits, pushes, tags and uploads. The owner gets a ChatGPT prompt for the Nexus Mods update.

## Design
- **Core** (engine-free, tested):
  - `StartGear` and `StartTypes.Gear(startType)`:
    - `beggar` gives `Beggar`;
    - `trader` and `merchantventurer` give `Notable`;
    - `vassal`, `king` and `fleetadmiral` give `Lord`;
    - everything else gives `Creation`: `default`, `mercenary`, `outlaw`, an unknown id, null and empty. Vanilla's start switch has no case for an unknown id either, so that player keeps the creation gear (facts 16).
  - `Outfit` and `Outfits.For(StartGear gear, int age, int comesOfAge, int teenAge)`:
    - `Lord` gives `Keep` at any age;
    - `Beggar` gives `BeggarAdult` from `comesOfAge`, else `BeggarChild`;
    - `Creation` gives `CreationAdult`, and `Notable` gives `NotableAdult`;
    - minors of `Creation` and `Notable` get `ChildClothes` below `teenAge`, else `TeenClothes`.
  - `CreationOutfitIds`: predicates on roster ids for a culture id and a sex.
    - Adult: `player_char_creation_<culture>_<background>_<m|f>`, except the unreachable backgrounds `6` and `shipmaster` (S5).
    - Child: `player_char_creation_childhood_age_<culture>_<background>_<m|f>`.
    - Teen: `player_char_creation_education_age_<culture>_<background>_<m|f>`.
    - `<background>` is one token without `_`.
    - Never a match: `player_char_creation_show_<culture>`, `player_char_creation_<culture>`, `player_char_creation_default`.
    - Constant `Fallback = "player_char_creation_default"`.
  - `OutfitTally`: a count per outcome key. `OutfitTally.Keys` lists every key once; the probe and an R1 scenario-file test use it (S11).
    - `keep`, `beggar_adult`, `beggar_child`;
    - `creation_adult`, `creation_default` (the fallback roster), `notable_adult`;
    - `notable_none` (no notable of that sex, so the creation path ran);
    - `child_clothes`, `teen_clothes`;
    - `missing` (no outfit found, gear kept).
  - `FamilyPlan.Gear`: `StartPlanner.Create` passes `StartTypes.Gear(request.StartType)`. `FamilyPlan.None` carries `Lord`, because there is no one to dress.
- **Shell**: new `Applier/RelativeOutfitter.cs`, built per start with the executor's `SeededRandom` and `Hero.MainHero.Culture`. Its roster lists are built once per start, per kind, culture and sex.
  - `BeggarAdult` is vanilla `StartGameAsBeggar` for one hero:
    - clear the 12 slots of the battle, civilian and stealth sets (`EquipmentElement.Invalid`);
    - put `aso_beggar_robe` on Body in all three;
    - put `aso_beggar_sword` in battle Weapon0 and `stealth_throwing_stone` in stealth Weapon2 (S9).
  - `BeggarChild`: the same without the sword and the stone.
  - `CreationAdult`: a random roster of the adult shape that has a non-empty battle set and a non-empty civilian set. Assign a random battle set and a random civilian set, each cloned, through `EquipmentHelper.AssignHeroEquipmentFromEquipment`. No such roster: `player_char_creation_default` (`creation_default`).
  - `NotableAdult`: a random `CultureObject.NotableTemplates` character of the hero's sex, from the player's culture (D-013); vanilla takes the trade town's kingdom culture for the player (S21). Assign a random non-empty battle set and civilian set, each cloned, as vanilla `StartGameAsTrader` does. No character of that sex: `notable_none`, then `CreationAdult`.
  - `ChildClothes` and `TeenClothes`:
    - pick a random roster of the child or teen shape whose first non-empty set exists (S3);
    - clear the 12 slots of the battle and civilian sets, then copy the five armor slots (Head, Body, Leg, Gloves, Cape) of that set into both, so no weapon and no horse;
    - a roster with no non-empty set counts as missing.
  - Guards:
    - Never write into a roster's or a template's set: clone first.
    - The outfitter writes into the hero's own three sets through the getters. That is safe: the `Hero` constructor fills all three for every new hero, and only `OnDeath` clears them (facts 16). So no null-set guard is needed (S12).
    - A missing item or roster keeps the hero's gear and counts `missing`.
- **`PlanExecutor`**:
  - Calls the outfitter right after each `HeroCreator` call, before placing and before the marriage:
    - the spouse, as an adult;
    - siblings and children by age, using `AgeModel.HeroComesOfAge` (already used) and `AgeModel.BecomeTeenagerAge` (new; S10);
    - late parents, as adults.
  - Logs "Dressed {name} ({id}) as {outcome}: {body item}".
  - `missing` adds one report line, `str_ssc_report_gear_kept`: "Relatives who kept their own gear: {COUNT}. No fitting outfit was found."
  - The executor's `OutfitTally` becomes `SscStartApplierBehavior.LastOutfits`, next to `LastReport`.
- **Strings** (show every rule; S14):
  - All three descriptions (Start married, Children, Siblings) add the gear sentence. Start married says "Your spouse's gear", the other two say "Their gear": "... fits your start, as yours does: a beggar's robe for Beggar, a town notable's outfit for Trader and Merchant Venturer, a lord's gear for Vassal, King and Fleet Admiral, and simple gear in the other starts."
  - Children and Siblings also add: "Outside Vassal, King and Fleet Admiral starts, children (siblings) under 18 wear simple clothes, or a beggar's robe in a Beggar start."
  - The notable wording is not "simple", because khuzait and nord notables can wear up to 36 and 22 body armor, as vanilla's own Trader start does (S4).

## Steps
1. **Facts.** `docs/notes/api-facts-1.5.7.md` section 16, round-1 corrections included (S1, S3-S5, S9, S10). **Done when** every call, member, item and roster id in the design is cited there (done 2026-12-11).
2. **Core rule.** `Core/StartTypes.cs`, new `Core/Outfits.cs` (`StartGear`, `Outfit`, `Outfits`, `CreationOutfitIds`, `OutfitTally`), `Core/FamilyPlanner.cs` (`FamilyPlan.Gear`), `Core/StartPlanner.cs`. **Done when** R1 passes with tests for:
   - `StartTypes.Gear`: all 9 ids, an unknown id, `""`, `null` and `"King"` (ids are case-sensitive, like `Normalize`);
   - `Outfits.For`: every gear at ages 0, teenAge - 1, teenAge, comesOfAge - 1, comesOfAge and 80;
   - the id predicates: each shape for the right culture and sex; the other sex; another culture; `show`; the bare culture id; `default`; backgrounds `6` and `shipmaster`; a background with `_`; a prefix-only id;
   - `OutfitTally`: counting and keys;
   - `StartPlanner.Create`: the plan carries the gear; untouched options in a beggar start plan no relative (the invariant).
3. **Shell and strings.** `Applier/RelativeOutfitter.cs`, `Applier/PlanExecutor.cs`, `Applier/SscStartApplierBehavior.cs`, `Core/TextIds.cs` (the comment is the English text), `ModuleData/global_strings.xml`. **Done when** R1 passes, and `StringsTests` check the new id with its `{COUNT}`, and the rule words in the three descriptions: Beggar, Trader, Merchant Venturer, Vassal, King, Fleet Admiral, plus "under 18" in Children and Siblings (S14).
4. **Version 0.9.1, before R3 (S8).** `SandboxStartCustomization.csproj` and `SubModule.xml`. The csproj version is compiled into the DLL, so R3 must test the build that ships. **Done when** R1 passes and `package.ps1`'s version check would accept both.
5. **R3 coverage (S2, S7, S11, S13).**
   - `AutoTest/WorldProbe.cs`:
     - `family_max_body_armor`: the largest battle Body `ArmorComponent.BodyArmor` over the spouse, children, siblings, father and mother. It is left out when none exists, so the check fails as missing.
     - `family_max_civilian_body_armor`: the same over the civilian Body, which portraits and the encyclopedia show for noncombatants.
     - `family_minors_armed`: the relatives under `HeroComesOfAge` with an item in battle Weapon0 to Weapon3.
     - `outfit.<key>` from `LastOutfits`, one key per entry of `OutfitTally.Keys`. A missing dotted key counts as 0 (`Core/AutoTest/ScenarioCheck.cs:32-39`), so an R1 scenario-file test fails any `outfit.` key that is not in `OutfitTally.Keys`.
   - Counts are exact. The family is fixed by the ASO seed, the player's age and sex, and the options. The campaign seed is the ASO seed XOR `0x9E3779B1` (facts section 3, line 38), and the applier XORs `0x55C0A001`. The planner gives these families, and household-female's matches its last R3 log:
     - household-female, seed 1003, vlandian woman, 35: spouse 39 (m), children 13, 11 and 6, siblings 44, 40, 36 and 27, two late parents.
     - household-male, seed 1002, empire man, 30: spouse 35 (f), children 10 and 4, siblings 39, 36 and 23, two late parents.
     - trader-no-companions, seed 1005, aserai man, 20, with a spouse, 1 child and 2 siblings: spouse 25 (f), child 2, siblings 16 (f) and 10 (f), two late parents.
     - beggar-family, seed 1006, empire woman, 35, spouse, 2 children, 2 siblings: spouse 39 (m), children 14 and 10, siblings 29 and 27, two late parents.
     - vassal-family, seed 1007, vlandian man, 30, spouse, 2 siblings: spouse 33 (f), siblings 32 and 29, two late parents.
   - Every family scenario expects `report.str_ssc_report_gear_kept = 0`, `outfit.missing = 0`, `outfit.creation_default = 0`, `outfit.notable_none = 0`, `report.str_ssc_report_error = 0` and `look_alikes = 0`.
   - `household-female`: `outfit.creation_adult = 7`, `outfit.child_clothes = 3`, `outfit.teen_clothes = 0`, `outfit.keep = 0`, armor `<= 16`, minors armed 0.
   - `household-male`: `outfit.creation_adult = 6`, `outfit.child_clothes = 2`, `outfit.teen_clothes = 0`, `outfit.keep = 0`, armor `<= 16`, minors armed 0.
   - `trader-no-companions` adds the family above. It expects spouse 1, children 1, siblings 2, parents_dead 2, `report.str_ssc_report_family_skipped = 0`, `outfit.notable_adult = 3`, `outfit.teen_clothes = 1`, `outfit.child_clothes = 2`, armor `<= 14` and minors armed 0. The 16-year-old sister runs the teen path (S13).
   - `beggar-family` (new): spouse 1, children 2, siblings 2, parents_dead 2, `report.str_ssc_report_family_skipped = 0`, `outfit.beggar_adult = 5`, `outfit.beggar_child = 2`, armor `<= 1`, civilian armor `<= 1`, minors armed 0.
   - `vassal-family` (new): with the unlock. Spouse 1, siblings 2, parents_dead 2, `outfit.keep = 5`, `outfit.creation_adult = 0`, armor `>= 25`. The spouse and the late mother are copied vlandian ladies, 25-50. The male lord templates wear 18-22 (S1).
   **Done when** `scripts\r3.ps1 -Deploy` (D-014, game closed) gives PASS with log check ok for every scenario.
6. **Docs (S8).**
   - README: line 3 version, the Household rows, and known limits (teen clothes at 14, no re-dress at 18).
   - CHANGELOG 0.9.1.
   - `docs/r4-checklist.md`: the Setup line (line 5) and section 0 name "Better Sandbox Start Options" and 0.9.1. Gear rows: one each for a beggar, a creation (Default), a notable (Trader) and a lord (Vassal) start, one for a child under 14 and one for a teen aged 14 to 17 (S13, S15).
   - `docs/design.md` and `docs/plans/phase-1-household-holdings.md`: equipment is now in scope through D-013.
   **Done when** `scripts\package.ps1` writes `BetterSandboxStartOptions-v0.9.1.zip`, its DLL hash equals the deployed DLL's, `grep` finds no stale `0.9.0` in README line 3 or the checklist's Setup line and section 0, and the Setup line names Better Sandbox Start Options (S15).
7. **Review.** An independent review of the diff (Batman, Joker), with findings checked by Catwoman and settled here. Any change to code or `ModuleData` after step 5 reruns R1, `scripts\r3.ps1 -Deploy` (D-014) and `scripts\package.ps1` before step 8 (S15). **Done when** no high or medium finding is unresolved.
8. **Owner prompt.** A ChatGPT prompt for the Nexus Mods update in `artifacts\release\nexus-chatgpt-prompt-0.9.1.md`, with the new zip's SHA256 and the new option texts. It updates the existing mod page, or creates it with 0.9.1 if 0.9.0 was never uploaded (D-013 item 4). **Done when** its hash and texts match the final zip, the zip's DLL hash equals the deployed DLL's, and it names 0.9.0 only as the version it replaces (S15).

## Risks and limits
- Work limit: one pass over the roster list per kind, culture and sex; at most 11 relatives per start (1 spouse, 4 children, 4 siblings, 2 parents).
- Order: dress before placing and before the marriage. Nothing in vanilla rewrites these heroes' gear later that day (facts 16).
- Save or schema impact: none. The three equipment sets are saved hero data. No new type, no `SyncData`. `LastOutfits` is runtime state only, like `LastReport`.
- Vanilla's teen re-dress at 14 and the missing re-dress at 18 (D-013 item 2) are listed in the README's known limits.
- Another mod may remove rosters or items: the outfitter keeps the gear, logs it and reports the count.
- Determinism: the outfitter's picks use the executor's seeded random. In Lord starts the kept gear comes from vanilla's own random in the `Hero` constructor (facts 16), so only the outfitter's choices repeat on a rerun (S1).

## Verify
- R1: `scripts\r1.ps1`.
- R3: `scripts\r3.ps1 -Deploy`, all scenarios (D-014).
- R4: the owner walks the full checklist on 0.9.1, gear rows included (D-014 item 2).

## Open questions for the owner
- None. D-013 and D-014 settle them.

## Settled findings
Plan-check and review findings after the Catwoman check (`.claude/skills/catwoman/SKILL.md`). A settled finding comes back only with new evidence.
- S1 - Low - fixed - Lord gear is not always 25 or more: the male `lord_templates` wear 18-22 in vlandia and 5-33 in empire. `vassal-family` is vlandian, where the late mother (a copied lady, 25-50) guarantees 25 or more. The determinism line is limited to the outfitter's picks.
- S2 - Medium - fixed - Outside beggar, R3 could not tell whether the outfitter ran or which source it used. `OutfitTally` reaches the probe as `outfit.*` keys, the fallbacks are counted, and every family scenario expects no gear kept.
- S3 - Low - fixed - Childhood and education rosters have one battle set each, so "civilian first" never applied, and an empty roster returns the shared `EmptyEquipment`. The outfitter now takes the first non-empty set of any type; an empty roster counts as missing.
- S4 - Low - fixed - Notables are not always plain: khuzait reaches 36 and nord 22, as vanilla's own Trader start does. The rule stays (D-013). The wording is "a town notable's outfit", and facts 16 is corrected.
- S5 - Low (partly) - fixed - The adult backgrounds `6` and `shipmaster` are unreachable in vanilla creation and are excluded. Facts corrected: reachable rosters have 7-9 backgrounds, body armor 2-16, and some T3 weapons.
- S6 - Medium - fixed - D-006's deploy word covered 2026-12-09 only. The owner answered D-014: deploy 0.9.1, and run R4 on 0.9.1.
- S7 - Medium - fixed - `beggar-family` could pass with no relative created. It now expects the relative counts and no error, and `family_max_body_armor` is left out when no relative exists.
- S8 - Medium - fixed - The version bump comes before R3, so the tested DLL is the shipped one. README line 3, the checklist's section 0 (version and module name) and a new Nexus prompt are added to the docs step.
- S9 - Low - fixed - Relatives do use their stealth set in hideout ambushes. Not in scope is corrected; beggar relatives get vanilla's beggar stealth set.
- S10 - Low - fixed - Facts 16 cites `EquipmentElement.Invalid`, the two `AgeModel` members and `BodyArmor`. The "already uses" line is corrected, and the report line has its English text and `{COUNT}`.
- S11 - Low (checker: Medium) - fixed - R3 thresholds were looser than the seeded counts, and a misspelt `outfit.` key would pass every `= 0` check. Counts are now exact, `OutfitTally.Keys` is the single key list, and an R1 scenario-file test rejects unknown `outfit.` keys.
- S12 - Low (partly) - fixed - The null-set guard named only two of three shared fallbacks, but it can never trigger: the `Hero` constructor fills all three sets and only `OnDeath` clears them. The guard is dropped; facts 16 records the stealth getter's fallback and this platform fact.
- S13 - Low (partly) - fixed - No R3 scenario created a relative aged 14 to 17 below Vassal, so the teen path never ran in game. Trader's family now has a 16-year-old sister, the probe also reads the civilian Body, and the R4 rows add a teen.
- S14 - Low - fixed - The new texts misstated the rules: minor siblings in a Beggar start get the robe, and adult children get their start's adult outfit. All three descriptions now carry the same gear sentence, Children and Siblings the minors sentence, and R1 checks the rule words.
- S15 - Low (partly) - fixed - Step 6 grepped a prompt written in step 8, the checklist's Setup line still names the old module, and a review fix after packaging would leave R3 and the zip stale. The prompt check moved to step 8, the Setup line is in step 6, and a rerun rule follows step 5.
- S16 - Low - fixed - The seed fact was cited as facts section 1; it is in section 3 (line 38). The round-3 checker rebuilt the planner and confirmed all five families and their counts.
- S17 - Medium - fixed (review) - R3 checked only the outfitter's own tally, and vanilla's child clothes already pass the armor and weapon checks, so a child path that wrote nothing would pass. The outfitter now records the Body items it writes into the battle and civilian sets; the probe emits `outfit_checked` and `outfit_mismatch`, and every family scenario expects the dressed count and 0 mismatches.
- S18 - Low - fixed (review) - The spouse was dressed before the marriage check, so a refused spouse stayed in the tally. It is now dressed right after the check passes, still before placing and marrying.
- S19 - Low - fixed (review) - The gear-kept line blamed the culture, but missing beggar items are culture-neutral. The line now says "No fitting outfit was found."
- S20 - Low - fixed (review) - Show every rule: the Children and Siblings tooltips now say the game gives noble town clothes at 14; R1 checks the clause.
- S21 - Low (partly) - fixed (review) - The notable comment credited the player's culture to vanilla, which uses the trade town's kingdom. Behavior stays (D-013); the comment, this plan and facts 16 say so.
- S22 - Low (partly) - fixed (review) - The outfit switch sent any unlisted outfit to child clothes; it now lists every outfit and throws on an unknown one. README names the two silent fallbacks (default creation kit, creation gear without a notable). A finding on the invariant test was rejected: the four-row planner theory covers every gear value.
