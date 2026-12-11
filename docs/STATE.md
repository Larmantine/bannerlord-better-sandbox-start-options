# Current state (read this first, keep it under 40 lines)

Updated: 2026-12-11 (P1-gear-01 done: relatives' gear follows the start type, v0.9.1 packaged; owner R4 and the Nexus upload are next).

**Branch:** `main`, pushed to the owner's public GitHub repository `bannerlord-better-sandbox-start-options` (D-011, MIT) at `e5da162` (v0.9.0). The 0.9.1 work is uncommitted. Commits and pushes only on the owner's word; a tag or GitHub release is a T3.
**Release:** v0.9.1 beta, zip `artifacts\release\BetterSandboxStartOptions-v0.9.1.zip`, SHA256 25BD5F38...93BC. Its DLL is byte-identical to the deployed one that R3 tested. The v0.9.0 zip stays as it is. Neither is on Nexus Mods yet (D-012); D-013 item 4: upload 0.9.1 instead if 0.9.0 is not up.
**Deployed (`r3.ps1 -Deploy`, D-014):** `Modules\BetterSandboxStartOptions` holds 0.9.1.
**Decisions:** D-001 to D-014 Accepted (INDEX: `.claude/decisions/INDEX.md`).

**Verified:**
- R1 green: 0 warnings, 360 tests, L4 OK (last run by `scripts\package.ps1`).
- R3: all 7 scenarios PASS with log check ok (`artifacts\r3\`), including `beggar-family` and `vassal-family`, and `outfit_mismatch = 0` everywhere.
- Plan-check round 3 READY; review settled (S17-S22); post-step gatekeeper MATCHED.

**Built in this step:** facts section 16; `Core/Outfits.cs`, `StartTypes.Gear`, `FamilyPlan.Gear`; `Applier/RelativeOutfitter.cs`; probe keys `family_*`, `outfit.*`, `outfit_checked`, `outfit_mismatch`; the three family tooltips and `str_ssc_report_gear_kept`; README, CHANGELOG, r4-checklist D11; `artifacts\release\nexus-chatgpt-prompt-0.9.1.md` (local only).

**Retros:** `.claude/retros/2026-12-11-gear-tiers.md` (one owner proposal for the plan-check brief, waiting for an Alfred check), plus the two from 2026-12-09.

## Next brief
1. Owner R4 on 0.9.1 with `docs\r4-checklist.md` (HARNESS NO, GRILL-ME NO): section 0 first, then D11 (gear).
2. Owner: Nexus Mods upload through ChatGPT's agent with `artifacts\release\nexus-chatgpt-prompt-0.9.1.md` and the 0.9.1 zip. The prompt handles a new page (case A) and an update of an existing one (case B).
3. A defect the owner finds: Robin first, then the fix, R1, R3 and `scripts\package.ps1` again (S15), with a new version number.
4. Committing and pushing 0.9.1 to GitHub only on the owner's word.

## Review brief
Done for v0.9.1. For later changes: `docs/templates/review-brief.md` with Batman and Joker; settled findings in `docs/plans/gear-tiers.md`, `docs/plans/release-0.9.0.md` and `docs/plans/r3-autotest.md`.
