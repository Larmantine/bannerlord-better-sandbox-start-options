# Decision ledger (append only)

Add one entry per T2 or T3 decision. Never read the whole file. Find entries with `.claude/decisions/INDEX.md`.
Heading format must stay `## D-<nnn> - <title>` (the index script reads it).

## D-001 - Adopt agent-harness-v2 in this repository

T2 - Accepted - owner, 2026-12-09 ("follow agent-harness-v2 principles and do proper work")

### Choice
1. Copy the kit from `C:\Projects\agent-harness-v2` (skills, hooks, templates, rules, principles). Profile: game mod.
2. Roles as in `docs/RULES.md`: Claude Opus 5.5 plans and codes in the main session; fresh Sonnet 5.5 subagents gatekeep, plan-check and review.
3. Work happens on branch `task/phase-0-foundation`. No commit before the owner asks.

### Reason
The owner asked for it. The kit is proven on Calradia Scorched & Bound.

## D-002 - Phase plan and the Phase 1 integration approach

T2 - Accepted - owner, 2026-12-09 ("Yes, approve", answering: approve the Phase 1 sketch and option list as drawn, with the custom Gauntlet screen left for Phase 2; the sketch states "No new prefab, no Harmony")

### Choice
1. Phases P0 to P4 as in `docs/design.md#phases`: vanilla panel first, own Gauntlet start builder second, point-buy creation third.
2. P1 extends the vanilla ASO panel through a `[StartOptionsProvider]` method and applies options at character-creation-over index 9. No Harmony, no new dependency.
3. P2 replaces the panel's Gauntlet view through `[OverrideView(typeof(CampaignAdvancedStartingOptionsView))]` and reuses the vanilla view model.

### Reason
The game exposes both extension points (F§2, F§11). Zero patching keeps War Sails and other mods working, and P1 proves the gameplay path before UI work.

## D-003 - Phase 1 option catalogue and screen

T2 - Accepted - owner, 2026-12-09 ("Yes, approve": sketch `artifacts/ui-sketches/phase-1-aso.html` and the catalogue as drawn)

### Choice
1. The catalogue in `docs/design.md#p1-option-catalogue-proposed-needs-owner-approval`: unlock-all-starts toggle, companions, spouse, children, siblings, towns, castles, gold, clan tier.
2. List options default to a "Vanilla" item. Children and siblings default to 0.
3. Screen as drawn in `artifacts/ui-sketches/phase-1-aso.html`: categories Household, Holdings, Means between Scenarios and Global Modifiers.

### Reason
List items show in the vanilla summary panel and keep a "Vanilla" state, so untouched options give the vanilla start (F§3, F§5).

## D-004 - Companion count above the clan limit

T2 - Accepted - owner, 2026-12-09 ("On screen (Recommended)": option (a); options were revised after plan-check finding S10, before the owner saw them)

### Choice
1. Recommended (a): on screen. Companion items above the clan limit (tier + 3) for the chosen tier are disabled, with the reason as a hint.
2. (b): at start. Cap after the tier is applied, and report the cap.
3. (c): no cap, like vanilla. Allow up to 8.

### Reason
Vanilla `GiveStartingCompanions` ignores the limit (F§8). (a) shows the rule where it acts, before the game starts, and needs no runtime cap.

## D-005 - Family realism rules

T2 - Accepted - owner, 2026-12-09 ("Late parents + spouse (Recommended)": both choices below)

### Choice
1. Recommended: siblings come with two created late parents, so `Hero.Siblings` and the family tree link them (StoryMode precedent, F§10).
2. Recommended: children need a spouse. The Children row hides while Spouse is off.

### Reason
Without shared parents the game does not see siblings as siblings. A child without a second parent has no precedent in vanilla starts.

## D-006 - R3: unattended in-game test run

T3 - Accepted - owner, 2026-12-09 ("create a testing scenario and launch the game urself", after the owner's R4 found no spouse and missing relatives)

### Choice
1. An autotest runner inside the module. It does nothing unless the environment variable `SSC_AUTOTEST=1` is set. It starts a sandbox game with the start options of one scenario file (the screen's own path: `CreateCampaignStartOptions`, `SetValue`, `GetChangedOptions`), skips the intro video and character creation, lets the start apply, compares the world with the scenario's expectations, writes a results file and quits. One scenario per game launch.
2. `scripts/r3.ps1` launches `Bannerlord.exe` with a minimal module list. With `-Deploy` it first deploys with `r1.ps1 -Deploy`; deploying still needs the owner's word (CLAUDE.md), which this request gives for this session. Without `-Deploy` it refuses a stale game DLL. It refuses to run while any Bannerlord process runs, and after a timeout it stops only the process it started. (Wording aligned with plan-check finding S6.)
3. Scenarios are plain `key = value` text in `scripts/r3-scenarios/`. Results and the run's game log go to `artifacts\r3\`.

### Reason
Unit tests cannot see engine state. Two defects so far were engine-side (S14, female relatives). The owner asked for an in-game check run by Claude.

## D-007 - Templates and faces for created relatives

T2 - Accepted - owner, 2026-12-09 ("Fresh faces (Recommended)")

### Choice
1. Template: a culture `LordTemplates` entry of the needed sex. When none exists (every vanilla list is male only), the `CharacterObject` of an alive lord of that sex, the player's culture first: the pattern of vanilla `InitialChildGenerationCampaignBehavior`.
2. Recommended (fresh faces): siblings and children get vanilla's birth face from their parents (`HeroCreationModel.GetStaticBodyProperties(hero, isOffspring: true)`). A relative without parents (spouse, late parents) copied from a lord gets a new face mixed from two lords of its sex and culture.
3. (vanilla copy): keep the copied lord's face.

### Reason
Vanilla `lord_templates` lists are male only, so the spouse of a male player, the late mother and female siblings were never created. Vanilla lords have fixed faces (`lords.xml` gives no face range), so a copy is a look-alike.

## D-008 - Release name and module id

T3 - Accepted - owner, 2026-12-09 ("change it to Better Sandbox Start Options", then "BetterSandboxStartOptions (Recommended)")

### Choice
1. Display name "Better Sandbox Start Options"; module id, folder and DLL `BetterSandboxStartOptions`. Fixed from the first public release on.
2. Internal names stay: C# namespaces `SandboxStartCustomization.*`, project files, option ids `SSC_*`, item ids `ssc_*`, string ids `str_ssc_*`, the `SSC_AUTOTEST` gate. Players do not see them (the option ids live in campaign start data, so keeping them is also save-safe).
3. On the next deploy, the old deployed copy `Modules\SandboxStartCustomization` is removed from the owner's game (owner's answer to the id question), so the launcher does not list two copies.

### Reason
The working title becomes the release name before anything ships; after release the id is a one-way door (launcher load orders, dependent mods).

## D-009 - Silent bug-report log

T2 - Accepted - owner, 2026-12-09 ("Documents (Recommended)")

### Choice
1. Recommended: `Documents\Mount and Blade II Bannerlord\Logs\BetterSandboxStartOptions\`, through the game's own `FileHelper` and `PlatformFileType.User` (F§15). Always on, no in-game message. One file per game session; the newest 5 kept; each capped at 1 MB.
2. Content: mod, game and module versions (ids and versions only), the start options chosen, what the start did, the report lines, errors with stack traces. The user name, PC name and user folders are replaced before writing.
3. (Mod folder): `Modules\BetterSandboxStartOptions\Logs\`.

### Reason
Players attach one small file to a bug report. The Documents folder survives mod updates and is writable on every install.

## D-010 - First release version and package

T2 - Accepted - owner, 2026-12-09 ("v0.9.0 beta", "Include it (Recommended)")

### Choice
1. Version `v0.9.0` (beta) in `SubModule.xml` and the assembly.
2. The zip includes `BetterSandboxStartOptions.pdb`. The build maps local folders to a neutral path (`PathMap`), so the pdb and stack traces carry no local path.

### Reason
A beta number invites player feedback before 1.0. Line numbers in logged stack traces make bug reports usable.

## D-011 - Public GitHub repository

T3 - Accepted - owner, 2026-12-09 ("commit it as public github repo"; card answers "GitHub private address (Recommended)" and "bannerlord-better-sandbox-start-options (Recommended)"; then "MIT")

### Choice
1. The project as it is goes into one first commit on `main`: code, tests, scripts, docs and the agent harness files. `artifacts/`, `bin/`, `obj/` and local settings stay out (`.gitignore`), so no decompiled game code, game log or zip is committed.
2. Public repository `bannerlord-better-sandbox-start-options` on the owner's GitHub account. This session creates it and pushes with the owner's GitHub CLI (owner: "for github u already havy my github cli"). ChatGPT only gets a prompt for Nexus Mods (D-012).
3. Commits use the owner's GitHub login as the author name and the GitHub noreply address as the e-mail, both set for this repository only. The owner's global git identity stays out of the history.
4. License MIT, holder line "Better Sandbox Start Options contributors". The release zip carries `LICENSE`.
5. No GitHub release, tag or zip upload (not asked).

### Reason
The owner asked to publish the project. A public history cannot be taken back, so every file and the commit identity were checked first: no user name, e-mail or profile path in any committed file.

## D-012 - Nexus Mods release through ChatGPT

T3 - Accepted - owner, 2026-12-09 ("i want the prompt for chat to publish on nexusmods")

### Choice
1. The owner publishes v0.9.0 on Nexus Mods with ChatGPT's agent, from a prompt this session writes. This session uploads nothing to Nexus Mods.
2. The page text comes from `README.md` and `CHANGELOG.md`. The file is the zip from `scripts\package.ps1`; the owner attaches it in ChatGPT.
3. The agent hands control to the owner for sign-in, captcha and two-factor prompts, and stops before the final Publish. The owner publishes.
4. Nexus permissions follow the MIT license (D-011). Donation-point and premium settings stay as the owner's account has them.

### Reason
The owner asked for it. Nexus Mods is where Bannerlord players look for mods. The agent works in the owner's account, so the owner keeps the last click.

## D-013 - Relatives' gear follows the start type

T2 - Accepted - owner, 2026-12-11 ("spouses and siblings should not get endgame gear. gear level should be tied to start. if beggars - u wont have lamellar armor but rags and so on, current gear should only apply for vassal and above starts"; card answers "Like your own start (Recommended)", "Children too", "0.9.1 (Recommended)")

### Choice
1. Every relative the mod creates (spouse, siblings, children, late parents) is dressed the way vanilla dresses the player in that start type:
   - `beggar`: vanilla's beggar outfit, `aso_beggar_robe`, with `aso_beggar_sword` for grown relatives.
   - `default`, `mercenary`, `outlaw`, and start types the mod does not know (vanilla gives those players their creation gear too): a character-creation outfit of the player's culture and the relative's sex.
   - `trader`, `merchantventurer`: the outfit of a same-sex town notable of the player's culture.
   - `vassal`, `king`, `fleetadmiral`: today's lord gear (D-007), unchanged.
2. Children under 18 in the starts below vassal wear plain clothes in both sets, with no weapon and no horse: vanilla's character-creation child clothes of the player's culture (`player_char_creation_childhood_age_*` under 14, `player_char_creation_education_age_*` from 14; refined while planning, since every culture has both sexes of these). Beggar children wear the beggar robe. Vanilla still gives every hero who turns 14 noble teen clothes (civilian set); the mod does not undo that (owner accepted).
3. The templates stay lord characters (D-007; marriage needs `IsLord`). The gear is replaced right after each hero is created.
4. Version 0.9.1. If 0.9.0 is not on Nexus Mods yet, the owner uploads 0.9.1 instead (D-012).
5. Phase 1 listed equipment as out of scope (`docs/plans/phase-1-household-holdings.md`). The owner's request settles that T3; the plan and the design doc are updated.

### Reason
The lord templates and copied ladies carry T5-T6 armor and warhorses, so a beggar's family wore lamellar. Mirroring vanilla's own per-start gear gives one rule a player can predict, with no new data. Facts: `docs/notes/api-facts-1.5.7.md` section 16 (research workflow `gear-tier-research`, 155 of 161 facts confirmed, corrections applied).

## D-014 - Deploy 0.9.1 for the R3 runs

T3 - Accepted - owner, 2026-12-11 (card answer "Yes, deploy 0.9.1 (Recommended)")

### Choice
1. The R3 runs of the gear step (`docs/plans/gear-tiers.md`) may deploy 0.9.1 over the deployed 0.9.0 with `scripts\r3.ps1 -Deploy`, the game closed. D-006's word covered the 2026-12-09 work only (release plan S13).
2. The owner's R4 walks the whole checklist on 0.9.1, the version to upload (D-013 item 4), instead of on 0.9.0.

### Reason
R3 refuses a game DLL that differs from the build, so testing 0.9.1 in game needs a deploy. 0.9.0 is not uploaded yet, so checking 0.9.0 by hand would be spent on a version that will not ship.
