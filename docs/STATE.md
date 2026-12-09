# Current state (read this first, keep it under 40 lines)

Updated: 2026-12-09 (P1-publish-01 done: public GitHub repository; owner R4 and the Nexus Mods upload are next).

**Branch:** `main`, pushed to the owner's public GitHub repository `bannerlord-better-sandbox-start-options` (D-011, MIT). One commit, authored with the owner's GitHub login and noreply address (repository-local git config). Further commits and pushes only on the owner's word.
**Release:** "Better Sandbox Start Options" v0.9.0 beta, module id `BetterSandboxStartOptions` (D-008 to D-010). Zip `artifacts\release\BetterSandboxStartOptions-v0.9.0.zip`, SHA256 183B7735...AAB, with `LICENSE`. Its DLL is byte-identical to the tested, deployed one. Not on Nexus Mods yet (D-012).
**Deployed (`r3.ps1 -Deploy`, D-006):** `Modules\BetterSandboxStartOptions` holds the release build. The old `Modules\SandboxStartCustomization` was removed. The owner must tick the new module in the launcher.
**Decisions:** D-001 to D-012 Accepted (INDEX: `.claude/decisions/INDEX.md`).

**Verified:**
- R1 green, 285 tests (last run by `scripts\package.ps1`, after `LICENSE` was added).
- R3: all 5 scenarios PASS with log check ok (`artifacts\r3\`).
- Review round 2 PASS; post-step gatekeepers MATCHED.
- The public commit: 122 files, with no ignored path, secret, personal path or name, or decompiled game code.

**Built:** the Phase 1 options and applier; the bug-report log (`Core\Logging\`, `Logging\BugReportLog.cs`); the R3 runner; `scripts\package.ps1`; README, CHANGELOG, LICENSE.

**Retros:** `.claude/retros/2026-12-09-release-0.9.0.md` and `.claude/retros/2026-12-09-publish.md`. Their owner proposals wait for an Alfred check.

## Next brief
1. Owner R4 with `docs\r4-checklist.md` (HARNESS NO, GRILL-ME NO). Section 0 first: the launcher shows "Better Sandbox Start Options" v0.9.0 once; a session log appears in Documents after a start.
2. Owner: Nexus Mods upload through ChatGPT's agent (D-012). The prompt is in `artifacts\release\nexus-chatgpt-prompt.md` (local only); attach the zip above. Best after R4 section 0.
3. A defect the owner finds: Robin first, then the fix, R1, the affected R3 scenarios, a new version number and `scripts\package.ps1`.
4. A GitHub release or tag is a T3 for the owner.

## Review brief
Done for v0.9.0 (round 2 PASS). For later changes: `docs/templates/review-brief.md` with Batman and Joker; settled findings are in `docs/plans/release-0.9.0.md` and `docs/plans/r3-autotest.md`.
