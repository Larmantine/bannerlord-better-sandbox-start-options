# Plan: Release 0.9.0 - Better Sandbox Start Options

Decisions: D-008 (name and id), D-009 (bug-report log), D-010 (version and pdb); D-006 (R3). Facts: `docs/notes/api-facts-1.5.7.md` sections 14 and 15. Plan-check: round 1 NOT READY (S1-S8); round 2 READY (S9-S13, Medium and Low, fixed below). Depends on `docs/plans/r3-autotest.md` (its steps 5-7 run inside step 6 below).

## Goal
Ship Phase 1 as "Better Sandbox Start Options" v0.9.0 (beta): a zip a player unpacks into `Modules`, a README, and a silent log file the player can attach to a bug report.

## Not in scope
- Uploading or publishing (the owner does it) and git commits (only on the owner's word).
- A setting to switch the log off (always on, D-009).
- Renaming C# namespaces, project files, `SSC_` option ids, `ssc_` item ids, `str_ssc_` string ids, `SSC_AUTOTEST` (D-008 item 2).
- Scrubbing the game's own `rgl_log` (vanilla lines are not ours; the README says so).
- Phase 2 and 3 features.

## Steps
1. **Facts.** F§15. **Done when** each call is cited (done 2026-12-09).
2. **Rename and version (D-008, D-010).**
   - `SubModule.xml`: name, id, SubModule name, `DLLName` `BetterSandboxStartOptions.dll`, version `v0.9.0`.
   - Project: `AssemblyName` and `ModuleId` `BetterSandboxStartOptions`, `Version` `0.9.0`, a `PathMap` that maps the project folder to a neutral root.
   - `scripts/r1.ps1`: the deployed DLL path and name (lines 31-32). `scripts/r3.ps1`: the deployed DLL path (lines 28-29) and the `$modules` entry.
   - Log prefixes in `PlanExecutor`, `SscStartApplierBehavior` and `AutoTestRunner`. `CLAUDE.md` title line.
   - `r1.ps1 -Deploy` then removes the old copy (D-008 item 3). It runs only when the target is exactly `<game>\Modules\SandboxStartCustomization`, its `SubModule.xml` id is `SandboxStartCustomization`, and it is not a reparse point. It prints what it removed (S5).
   **Done when** R1 passes and `grep -rn SandboxStartCustomization` finds only allowed hits (S8):
   - C# namespaces and `using` lines;
   - the project file names (`SandboxStartCustomization.csproj`, `.Tests`, `.sln`) and the script lines that name them;
   - `SubModuleClassType`;
   - the removal guard in `r1.ps1`;
   - history: ledger, progress log, retros, plans, dev-stats.
3. **Core log rules (S3, S6).**
   - `Core/Logging/LogScrubber.cs` takes two kinds of private value:
     - Paths: the profile folder and its 8.3 short form, the Documents folder, the game folder. They are replaced as substrings, in both `\` and `/` forms.
     - Names: the user name, the PC name, and the profile folder's last segment. A name of 4 or more characters is replaced as a substring. A 2- or 3-character name is replaced only when no letter touches it; digits and `_` count as boundaries. A shorter name is ignored.
     - Text and values are normalized to NFC; matching is `OrdinalIgnoreCase`.
     - An empty, whitespace-only or duplicate value is dropped before use, and so is a path shorter than 4 characters (S11).
     - One left-to-right pass: at each position the longest matching value wins and its token is written. Written tokens are never scanned again (S12). Tokens: `<profile>`, `<documents>`, `<game>`, `<user>`, `<pc>`.
   - `Core/Logging/LogRetention.cs` takes existing file names (null means none) and returns the ones to delete so that at most N files remain, counting the new one. Names follow `session-yyyyMMdd-HHmmss-p<pid>.log` and sort by time; other names are never touched.
   **Done when** R1 passes tests for:
   - scrubbing: each value kind, case, the `/` form, the 8.3 form, `Name_old`, `NamePC`, a non-ASCII name in NFD text, longest-first overlap, a 2-character name that leaves ordinary words alone, a 1-character name ignored, an 8.3 form equal to the long form or empty, an empty Documents value, and a name that equals part of a token;
   - retention: null, fewer than N, exactly N, more than N, foreign names, the pid suffix.
4. **Shell log.** `Logging/BugReportLog.cs`:
   - Folder: the game's user folder `Logs\BetterSandboxStartOptions`, resolved with `FileHelper.GetFileFullPath` on `PlatformFileType.User` (D-009, F§15). Only when `SSC_AUTOTEST=1` is the folder given by `SSC_AUTOTEST_LOGDIR` instead, so R3 never touches the owner's logs (S1).
   - Writing uses `System.IO` (append a line), so the mod controls errors and the byte count.
   - One file per game session, `session-yyyyMMdd-HHmmss-p<pid>.log` (two games at once never share a file, S6). It is created on the first entry, after retention keeps the newest 5. A listing error deletes nothing; a file that cannot be deleted is skipped.
   - Header: mod version and every active module id and version, with no paths.
   - Each line is scrubbed, time-stamped and kept to one line. Writing stops at 1 MB, counted in UTF-8 bytes including the line break, after a final "log full" line.
   - The same scrubbed text goes to the game log through `Debug.Print` (S7).
   - Any exception inside the log is swallowed; the first one is printed to the game log. Nothing reaches the game.
   - Entries:
     - the start: start type, the SSC values read, vanilla or not;
     - the plan's counts;
     - each executor action: created or skipped relative (with the generated hero name), fief granted or returned, companion released or joined, marriage refused;
     - each report line;
     - any error with its stack trace.
   - The vanilla invariant holds because the log only reads: a vanilla request writes one line and changes nothing (R3 `vanilla-default`).
   **Done when** R1 passes; the runtime proof is step 6.
5. **Package and docs (S4, S7).** `scripts/package.ps1`:
   - runs `r1.ps1` and stops on a failure;
   - checks that the project `Version`, the `SubModule.xml` version and the zip name agree;
   - copies `SubModule.xml`, `bin\Win64_Shipping_Client\BetterSandboxStartOptions.dll` and `.pdb`, `ModuleData\`, `README.md`, `CHANGELOG.md` and `LICENSE` (MIT, D-011) into `artifacts\release\BetterSandboxStartOptions\`, and refuses any other DLL;
   - scans the DLL and the pdb as UTF-8, UTF-16LE and ASCII bytes, ignoring case. It refuses any hit of the profile folder, the Documents folder or the project's local folder, in both slash forms. A user name or PC name that no letter touches is printed as a warning, with its offset and a short context, and does not refuse: metadata stores short type names between NUL bytes (S10);
   - writes `artifacts\release\BetterSandboxStartOptions-v0.9.0.zip` (the module folder at the zip root) and prints its file list and SHA256.
   `README.md` for players covers:
   - what it does, requirements (1.5.7; War Sails optional), install and load order, compatibility, that it saves nothing (safe to remove), and known limits;
   - bug reports: the log folder, and what the log holds (versions, mod ids, the options chosen, what the start did with generated hero names, errors). It never holds the user name, the PC name or folders. The game's own `rgl_log` is not scrubbed, and a failure of the log itself shows only in `rgl_log`.
   Also `CHANGELOG.md`.
   **Done when** the script prints the zip, its file list and hash with no error.
6. **Deploy and R3 (S2, S5).**
   - Deploying is covered by D-006 in the session that accepted it (this one). A later session asks the owner once before this step and records the answer in the ledger (S13).
   - `r3.ps1 -Deploy` deploys the renamed module; `r1.ps1 -Deploy` removes the old copy (step 2).
   - Then the R3 plan's step 5: the proof run and all scenarios.
   - Each scenario gets an empty `artifacts\r3\logs\<scenario>\` through `SSC_AUTOTEST_LOGDIR`. After the run `r3.ps1` requires exactly one new session log with a start entry. It removes the scrubber's tokens, then searches the rest case-insensitively (S9):
     - the profile folder, its 8.3 form, the Documents folder and the game folder, as plain text in both slash forms;
     - user name, PC name and profile segment of 4 or more characters, as plain text;
     - names of 2 or 3 characters only where no letter touches them (the scrubber's own rule).
   - A missing log or any hit fails the scenario. A `LogCheck` column and the exit code show it.
   **Done when** every scenario passes, including the log check.
7. **Docs and owner.**
   - `docs/r4-checklist.md`: the launcher shows "Better Sandbox Start Options" v0.9.0; a session log appears in Documents after a start.
   - The R3 line in `CLAUDE.md`; `docs/STATE.md`.
   **Done when** L4 passes and the owner signs R4.
8. **Review.** A fresh Sonnet subagent reviews the relatives fix, the R3 runner, the log and the package with `docs/templates/review-brief.md`. **Done when** the verdict is PASS with no open high or medium finding.

## Risks and limits
- Work limits:
  - A log file holds at most 1 MB (bytes), and at most 5 files are kept.
  - Scrubbing a line costs its length times about 8 values.
  - Retention lists one folder once per session.
  - The package copies a fixed file list and scans two files.
- Thread: every log call is on the main thread; a lock guards the file anyway.
- Save impact: none; the option ids stay (D-008 item 2).
- Privacy:
  - Only scrubbed text reaches the file and the mod's game-log lines.
  - Other mods appear as ids and versions only.
  - Hero names in the log are generated by the game; the README lists them.
- R3 writes its logs under `artifacts\r3\logs`, never into the owner's Documents (S1).
- Owner's game: the deploy removes only our own old folder, after the path, id and reparse checks.

## Verify
- R1: `scripts\r1.ps1` (scrubber and retention tests). R2: none. R3: `scripts\r3.ps1` (all scenarios and the log check). Package: `scripts\package.ps1`. R4: owner.

## Open questions for the owner
- None. D-008 to D-010 are accepted.

## Settled findings
Plan-check and review findings after the Catwoman check (`.claude/skills/catwoman/SKILL.md`). A settled finding comes back only with new evidence.
- S1 - High: R3 launches would rotate the owner's real logs out of Documents (retention keeps 5) - fixed - `SSC_AUTOTEST_LOGDIR`, read only behind the gate; `r3.ps1` points each scenario at `artifacts\r3\logs\<scenario>\`.
- S2 - High: the privacy check could pass on a stale file and reused the scrubber's own rule - fixed - an empty folder per scenario and exactly one new log required; the check is a plain case-insensitive substring search over the private values, including the `/` and 8.3 forms; a `LogCheck` column and the exit code.
- S3 - High: whole-word names miss `Name_old` and `NamePC`; the profile folder segment, 8.3 short paths and `/` forms were not covered; case and Unicode rules were unstated - fixed - path values as substrings in both slash forms; names of 4+ characters as substrings; boundaries include digits and `_`; profile segment and 8.3 form added; NFC and `OrdinalIgnoreCase`; tests for each.
- S4 - Medium: the package scanned only the project folder path in the pdb - fixed - scan DLL and pdb for user name, PC name, profile folder and project path in UTF-8, UTF-16LE and ASCII, case-insensitive; the version must agree in three places.
- S5 - Medium: deploy and the old-folder removal were not tied to the owner's word and the removal was unscripted - fixed - deploy covered by D-006 for this session only; the removal is a guarded step in `r1.ps1 -Deploy` (exact path, id check, no reparse point, prints what it removed); the script lines to rename are listed.
- S6 - Medium: `GetFiles` null, failing deletes, same-second session names, cap counted in characters - fixed - the log writes with `System.IO`; a listing error deletes nothing; a failed delete is skipped; the pid is in the file name; the cap counts UTF-8 bytes and the line break; a null-list retention test.
- S7 - Medium: hero names reach the log, `Debug.Print` copies were unscrubbed, a log failure is visible only in `rgl_log` - fixed - the mod's game-log lines are scrubbed too; the README states the hero names, that `rgl_log` is not scrubbed, and where a log failure shows.
- S8 - Low: the old-id search had no allowed list; R3 showed no log-check result - fixed - allowed hits listed in step 2; `LogCheck` column.
- S9 - Medium: the R3 leak check searched 2-3 character names as plain text, unlike the scrubber, so ordinary words would fail every run - fixed - the check uses the scrubber's length rule and removes the tokens first (a user named "user" would otherwise match `<user>`).
- S10 - Medium: a plain name scan of the DLL and pdb refuses forever for names like "Hero" - fixed, adjusted - the proposed letter-boundary rule still matches type names stored between NUL bytes in metadata, so name hits are warnings with offset and context; path hits refuse.
- S11 - Medium: empty values (8.3 names off, empty `GetFolderPath`) - fixed - `string.Replace` throws on an empty value; empty, whitespace, duplicate and too-short path values are dropped; tests.
- S12 - Low: sequential replacement re-matches inside earlier tokens - fixed - one left-to-right pass, longest match first; test with a name that equals part of a token.
- S13 - Low: the deploy permission wording - fixed - D-006 covers the session that accepted it; a later session asks once and records the answer.
- S14 - Medium (review F1): `king-holdings` did not pass R3 - fixed - see R3 plan S13; the runner now does the screen's list-row write for every list the scenario leaves alone.
- S15 - Low (F2): the start and plan descriptions were built inside the applier's `try`, so a failure there could skip the start - fixed - `BugReportLog.Write(Func<string>)` builds them inside the log's own guard.
- S16 - Low (F3): when the marriage did not take, the created spouse stayed in the party and clan - fixed - removed like a refused spouse (`KillCharacterAction.ApplyByRemove`, whose `MakeDead` takes a party member out of the roster).
- S17 - Low (F4): the UTF-16 scan read only even offsets - fixed - `package.ps1` also reads from the odd byte.
- S18 - Low (F5): the Default start logged as an empty type - fixed - `StartTypes.Normalize`.
- S19 - Low (F6): the README said the log never holds "your folders" - fixed - it names the scrubbed folders and says other paths can appear.
- S20 - Low (F7): rules proven only by code - fixed in part - `LogFolder.Choose` moved to Core with tests (the gate), a test that every scenario report id is a real string; the case-insensitive `Distinct` in retention is cut (on a case-sensitive folder two such names are two files); the one-parent rule stays proven by R3 proof run 2 only (shell code, unreachable in scenarios).
- S21 - Low (F8): R3 runner lines skipped the scrubber - fixed - they go through `BugReportLog.Write`.
