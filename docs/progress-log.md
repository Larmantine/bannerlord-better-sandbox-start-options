# Progress log (append only)

Add at most 10 lines per step. Never rewrite old lines. Never read this file in full.

## P0-foundation-01 - 2026-12-09
- Changed: harness kit copied and filled (D-001); csproj, `SubModule.xml`, `SubModule.cs`, empty tests project, `scripts/r1.ps1`, solution; L4 check "Core is deterministic".
- Research: ASO system, provider order, event indices, start types, family APIs verified from decompiled 1.5.7 (`docs/notes/api-facts-1.5.7.md`).
- Design and phases: `docs/design.md`. Phase 1 plan: `docs/plans/phase-1-household-holdings.md`. Sketch: `artifacts/ui-sketches/phase-1-aso.html`.
- R1: build 0 warnings 0 errors; tests none yet (no Core code); L4 OK. Hooks run once by hand: OK.
- Gatekeeper (P1 pre-step): HARNESS YES, GRILL-ME YES (owner approval; platform facts settled as S1, S2).
- Plan-check (fresh Sonnet): round 1 NOT READY (1 High, 3 Medium, 4 Low), round 2 NOT READY (1 Medium), round 3 READY; settled S4-S13.
- Gatekeeper: P0 pre-step not run separately (scaffold copied from the sibling's proven setup); post-step AFTER MATCHED, next steps 1-2 HARNESS NO.
- Open: owner decisions D-003 (catalogue and sketch), D-004 (companion cap), D-005 (family rules). Phase 1 coding waits on them.

## P1-household-holdings-01 - 2026-12-09 (plan steps 0-6)
- Owner: D-002 to D-005 Accepted ("Yes, approve"; companion cap on screen; late parents + spouse).
- Facts closed (F§6, 7, 9, 10): War Sails gifts, late parents via `CreateBasicHero(isAlive: false)`, first map tick, fief caches and AI governors, Default tier 0, crash path in SandBox `CompanionDismissCampaignBehavior` (no Fire inside a settlement).
- Core: catalogue + rules, request parsing, planners (means, holdings, companions, family), report lines, seeded random. Strings: 142 texts, coverage test.
- Shell: provider (`Options\`), applier (`Applier\`: index 7 snapshot, index 9 apply, popup on first tick), `SubModule.OnGameStart`.
- T1: spouse 0-5 years older; parents born 18-30 years before the oldest child, died after the youngest; home moves to a kept fief when returned; fiefs ranked once by distance; unlock lifts only the 4 playthrough locks; one popup line per change; apply errors caught and shown; `Applier\` and `FiefInfo` names avoid game type clashes.
- R1: build 0 warnings 0 errors; 209 tests passed; L4 OK. Iterations 2 (build error: `Fief` name clash).
- Self-Joker: fixed a misleading "family skipped" line after a refused marriage. Gatekeeper post-step: AFTER MATCHED; next HARNESS YES, GRILL-ME NO.
- Open: step 8 review (running), then owner R4 (step 7).

## P1-household-holdings-02 - 2026-12-09 (plan step 8)
- Review round 1 (fresh Sonnet 5.5): FAIL, 1 Medium + 2 Low. Catwoman: S14 confirmed (adult siblings joined the party `NotSpawned`; the party route of `TeleportHeroAction` activates only traveling heroes), S15 and S16 rejected (guards kept: they report, and other mods can reach them).
- Fix: `PlanExecutor.Place` activates a hero before the party route; F§10 corrected; R4 line D5a added.
- Review round 2: PASS, no finding. R1: build 0 warnings 0 errors; 209 tests passed; L4 OK.
- Docs: plan header and `docs/design.md` labels now say D-003 and D-005 are Accepted; War Sails scope line updated.
- Open: step 7, the owner's R4 walk of `docs/r4-checklist.md` (deploy only on the owner's word).

## P1-household-holdings-03 - 2026-12-09 (deploy for R4)
- Deployed on the owner's word with `scripts\r1.ps1 -Deploy` after the owner closed the BLSE launcher (the guard refuses any `Bannerlord*` process). R1 green; the game DLL, `SubModule.xml` and strings match the repo; only our 4 files were copied.
- Open: the owner's R4 walk of `docs/r4-checklist.md`.

## P1-household-holdings-04 - 2026-12-09 (owner R4 defect: spouse and relatives)
- Owner R4: "companions apply but not spouses. relatives apply sometimes."
- Cause (owner's `rgl_log_54968.txt`, game data, code): every vanilla `lord_templates` list is male only. `LordTemplate(isFemale)` found no female template, so a male player's spouse and children, the late mother and every sister were skipped (`_familySkipped`). Only male relatives were created.
- Pre-step gatekeeper: fix HARNESS NO, GRILL-ME YES (facts settled; owner T2 answered: D-007 "Fresh faces"). R3 runner HARNESS YES (D-006, from the owner's words).
- Fix in `PlanExecutor`: `Template` falls back to an alive adult lord of the needed sex, the player's culture first (vanilla `InitialChildGenerationCampaignBehavior`). `GiveFreshFace`: vanilla birth face for relatives with both parents, a mix of two lords for copies. One log line per created or skipped relative. F§10 updated. R1 green, 209 tests.
- R3 plan `docs/plans/r3-autotest.md` and F§14 written; plan-check running. In-game check of the fix waits on R3.

## P1-household-holdings-05 - 2026-12-09 (R3 runner, in progress)
- Plan-check: round 1 NOT READY (2 High, 3 Medium, 3 Low; all confirmed by Catwoman, fixed as S1-S8), round 2 READY (S9, S10 Low, fixed).
- Built plan steps 2-4: `Core\AutoTest\` (gate, scenario parser, checks; 26 new tests), `AutoTest\AutoTestRunner.cs` and `WorldProbe.cs`, gated `SubModule` hooks, `SscStartApplierBehavior.LastReport`, `scripts\r3.ps1`, five scenarios. R1 green, 235 tests.
- First game run `vanilla-default` started with `r3.ps1 -Deploy` (D-006). Results pending.
- Run 1 `vanilla-default`: CRASH during module loading, before the runner started. Cause (game log lines 611-667): War Sails requires StoryMode, which the module list left out. `r3.ps1` now adds StoryMode (S11, F§14). Rerun waits for the owner's BLSE launcher (opened 13:26) to close.
- Owner tested the deployed build with the full mod list (owner's `rgl_log_29552.txt`): female spouse, female late mothers, sisters and children created, each from a lady template. Owner: "seems to be good".
- New owner request: "lets add silent logging for bug reports and prepare to ship." Paused at the usage limit before its gatekeeper; the next steps are in `docs/STATE.md`.
- Run 2 `vanilla-default` (old build): PASS. Proof run on the pre-D-007 executor (`household-male`): FAIL with 12 checks as intended. It also showed a one-parent linking defect (R3 S12): Robin (not this step's change; cause shown; class fix also skips siblings with no parent), fix in `ApplyFamily`, proof run 2 confirmed. Executor restored by hash both times.

## P1-release-01 - 2026-12-09 (release 0.9.0 prep, in progress)
- Pre-step gatekeeper: HARNESS YES, GRILL-ME YES. Owner: name "Better Sandbox Start Options" and id `BetterSandboxStartOptions` (D-008, T3), Documents log (D-009), v0.9.0 beta with pdb (D-010). F§15 from decompiled `PlatformFileHelperPC`.
- Plan `docs/plans/release-0.9.0.md`: plan-check round 1 NOT READY (S1-S8, 3 High), round 2 READY (S9-S13); all confirmed by Catwoman and fixed in the plan; S10 adjusted (name hits in binaries only warn).
- Built: `Core\Logging\` (42 tests), `Logging\BugReportLog.cs`, applier and executor log lines, rename and version, PathMap, guarded old-folder removal in `r1.ps1`, `r3.ps1` log check, `package.ps1`, `private-values.ps1`, README, CHANGELOG, R4 section 0, CLAUDE.md lines.
- Hiccups: a `U+2028` escape reached `LogFormat.cs` as the raw character (build error, fixed); one script edit aborted before writing (assert), redone.
- R1 green (277 tests). Package built and scanned clean; helper self-test caught a planted leak. Full R3 with deploy and the independent review were running at the end of this entry.
- Post-step gatekeeper (on the built part): AFTER MATCHED. Its doubt "no owner yes for the deploy run" not confirmed (Catwoman): D-006 covers deploying for R3 in this session; D-008 item 3 covers removing the old folder. Next step mode: HARNESS NO, GRILL-ME YES; publishing, uploading and tagging are T3 for the owner.
- Full R3 run 1 (renamed build, deploy, old folder removed: 4 files): 4 PASS with log check ok; `king-holdings` ERROR (vanilla `StartGameAsRuler` NRE). Review round 1: FAIL on the same cause (F1 Medium) plus 7 Low.
- Robin: the runner skipped the screen's list-row write (`SelectorVM.Refresh` fires the change callback), so `KingdomId` stayed ""; players unaffected (F§14). Class fix in the runner (`SelectLikeTheScreen`); R3 plan S13. Review F2-F8 confirmed and fixed (release plan S14-S21); review round 2 PASS. R1 green (285 tests); package rebuilt and scanned clean (odd-byte UTF-16 too).
- Full R3 rerun with deploy: all 5 PASS, log check ok (`king-holdings`: towns 3, castles 3, gold 100000, tier 6, companions 5). Packaged DLL is byte-identical to the tested one. R3 plan steps 5-7 and release plan steps 1-6 and 8 done; owner R4 (release step 7) is next. Stats logged; retro `.claude/retros/2026-12-09-release-0.9.0.md`.

## P1-publish-01 - 2026-12-09
- Gatekeeper before: HARNESS YES, GRILL-ME YES. Owner: GitHub noreply address, repository `bannerlord-better-sandbox-start-options`, MIT, the owner's own GitHub CLI; Nexus Mods through ChatGPT's agent (D-011, D-012).
- `LICENSE` (MIT) added; README, CHANGELOG and the package carry it. `scripts\package.ps1`: R1 green (285), zip SHA256 183B7735...AAB; the DLL is still identical to the tested one.
- `.gitignore` gained `.claude/settings.local.json`; the branch is now `main`.
- Commit scans: 122 files; no ignored path, secret, decompiler banner or long code block. The only `C:\Users\` paths are the scrubber tests' made-up ones.
- Misreads: the owner's ChatGPT prompt was meant for Nexus Mods, not GitHub; the GitHub CLI sits outside this session's PATH. D-011 item 2 corrected.
- The commit was re-authored before the push with the owner's GitHub login and noreply address (repository-local), as D-011 item 3 says.
- Gatekeeper after: MATCHED. Its one check, the commit author, is what the re-author settles (D-011 item 3). Next step: HARNESS NO, GRILL-ME NO.
- Push: one commit to the new public repository (D-011).

## P1-gear-01 - 2026-12-11
- Owner: "spouses and siblings should not get endgame gear. gear level should be tied to start. if beggars - u wont have lamellar armor but rags and so on, current gear should only apply for vassal and above starts".
- Gatekeeper before: HARNESS YES, GRILL-ME YES. Open for the owner: gear of the starts between beggar and vassal; scope (spouse, siblings, children, late parents); version. To check in the game: anything that re-equips these heroes later.
- Research workflow `gear-tier-research` (4 readers, 4 adversarial checkers): vanilla player gear per start type, gear sources by social level, hero equipment mechanics, this repository.
- Research: 161 facts, 155 confirmed, 5 refuted and corrected, 1 unclear (a file-history note). Facts section 16 written. Cause: the spouse is a lord template or a copied lady, and siblings and children copy their same-sex parent's template, so all carry T5-T6 gear.
- Owner (D-013): "Like your own start (Recommended)", "Children too", "0.9.1 (Recommended)". Plan `docs/plans/gear-tiers.md`; plan-check workflow `gear-plan-check` (fact checker, process checker, Catwoman per checker).
- Plan-check round 2 NOT READY (one Medium, rated Low by Catwoman; S11-S15 fixed: exact R3 counts from the seeded planner, a teen in trader, texts, rerun rule). Round 3 READY (S16 Low). Owner D-014: deploy 0.9.1 for R3.
- Code: Core/Outfits.cs (StartGear, Outfits.For, CreationOutfitIds, OutfitTally), StartTypes.Gear, FamilyPlan.Gear; Applier/RelativeOutfitter.cs; executor calls; probe keys; scenarios beggar-family, vassal-family, trader family. Version 0.9.1. R1 green, 360 tests.
- R3 waits: the owner's BLSE launcher is open and r3.ps1 refuses while any Bannerlord process runs. Review workflow `gear-code-review` running.
- Review `gear-code-review` (Batman, Joker, Catwoman): 1 Medium (R3 trusted the tally; now outfit_checked/outfit_mismatch read the heroes) and 5 Low fixed as S17-S22, 1 rejected. R1 green, 360 tests.
- R3 -Deploy (D-014): 7 of 7 PASS, log check ok. Package v0.9.1, SHA256 25BD5F38...93BC, zip DLL = deployed DLL. Nexus prompt 0.9.1 written. Gatekeeper after: MATCHED. Retro 2026-12-11-gear-tiers.md.
