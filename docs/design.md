# Design: Sandbox Start Customization

Working title. The module id and option prefix can still change for free: nothing is released yet.
Facts behind every claim: `docs/notes/api-facts-1.5.7.md` (cited as F§n).

## Goal

Bannerlord 1.5.7 added Advanced Starting Options (ASO): seven start types with fixed gifts (F§6).
The player cannot choose how many companions, which family, which fiefs, how much gold.
This mod gives that control, then grows into a full start builder and a point-buy character creation.

## Phases

One phase at a time. A phase closes when R1 passes, an independent review passes, and the owner passes its R4 checklist.

| Phase | What the player gets | UI | Engine hooks |
|---|---|---|---|
| P0 Foundation | Nothing visible. Build, tests, harness, facts. | none | none |
| P1 Household and Holdings | New option rows in the vanilla ASO panel: companions, spouse, children, siblings, towns, castles, gold, clan tier, unlock all start types. | Vanilla ASO widgets only (F§1) | `[StartOptionsProvider]` (F§2), applier at character-creation-over index 9 (F§7). No Harmony. |
| P2 Start Builder | Exact choices: pick each family member (sex, age), pick fiefs on the map after creation, live summary with numbers. | Own Gauntlet view and prefabs over the vanilla panel (`[OverrideView]`, F§11) | P1 hooks + a post-creation map picker |
| P3 Origins (point-buy) | A points budget set by the start type (beggar few, king many). Spend on attributes, focus, skills, traits, age, gear tier. | Own character creation stage view | Character creation content handler (F§13, research first) |
| P4 Presets and polish | Save, load and share start presets. Localization. | Buttons in the builder | File input (security check) |

## Architecture

Functional core, imperative shell (`docs/architecture.md`, lesson 1).

- **Core\ (engine-free, deterministic).** Option catalogue (ids, kinds, items, defaults, rules), request parsing, planners (holdings, companions, family, means), start report lines. Randomness comes from a seed passed in. No clock.
- **Main-menu shell.** A provider adds the catalogue's options to the vanilla screen and wraps vanilla item conditions (unlock). Strings live in `ModuleData/global_strings.xml` (F§4).
- **Campaign shell.** One behavior, `SscStartApplierBehavior`:
  - index 7: snapshot the owner of every fortification (vanilla does not record it, F§9);
  - index 9: read our values from `Campaign.Current.AdvancedStartData`, read the world into plain data, call the planners, execute, refresh caches (F§9), and queue the start report.
- **Report.** One "Your start" popup on the first map tick lists what was applied and every shortfall.
- **Save data.** Our option values ride in vanilla's saved `AdvancedStartData` (registered types, F§1). After the start they are inert. Created heroes and moved fiefs are ordinary game state. The mod adds no saveable type and no `SyncData` in P1.
- **Threads.** Everything runs on the main thread inside the character-creation-over event (F§7). No game model is touched in P1.

## Invariants

1. Default Start, or ASO with every SSC option left at its default, gives exactly the vanilla start. Our applier does nothing when no SSC key is present (F§3: unchanged options are absent).
2. Every SSC list option's default item is "Vanilla" (keep what the start type gives), unless the option has no vanilla meaning (children, siblings: default 0).
3. One source of truth: `Core\OptionCatalog.cs` defines every id, item and default. The provider and the applier read it. A test checks that every id and item has its strings.
4. Planner work is bounded: fief search visits each fortification of the player's kingdom at most once; companion and family loops are bounded by the requested count (max 8 and 4).
5. A shortfall is never silent: it becomes a report line.

## P1 option catalogue (D-003)

Shown in the sketch `artifacts/ui-sketches/phase-1-aso.html`. Values are list items unless marked Bool.

| Category | Option id | Values (default first) | Hidden when | Rule shown in tooltip and summary |
|---|---|---|---|---|
| Scenarios (vanilla) | `SSC_UnlockAllStarts` (Bool) | off, on | never | King, Vassal, Mercenary and Fleet Admiral are selectable without a finished playthrough. |
| Household | `SSC_Companions` | Vanilla, 0 to 8 | never | The total of wanderer companions in your clan at the start. Fewer than your start gives releases the newest ones, never a caravan leader. Items above your clan's companion limit (tier + 3) are disabled with the reason (D-004). |
| Household | `SSC_Spouse` (Bool) | off, on | never | A spouse of the other sex from your culture joins your clan and your party. |
| Household | `SSC_Children` | 0 to 4 | spouse off | Your children with your spouse, at your home settlement. Ages from 1 up to the younger parent's age minus 18, so you must be at least 19. |
| Household | `SSC_Siblings` | 0 to 4 | never | Brothers and sisters in your clan, ages within 10 years of yours. Adults join your party. They share your late parents. |
| Holdings | `SSC_Towns` | Vanilla, 0 to 4 | never (items other than Vanilla are disabled unless King or Vassal) | Towns of your kingdom, next to your other fiefs. Fewer than your start gives returns the rest to their previous owners. |
| Holdings | `SSC_Castles` | Vanilla, 0 to 4 | never (same as Towns) | Castles of your kingdom, next to your other fiefs. Fewer than your start gives returns the rest to their previous owners. |
| Means | `SSC_Gold` | Vanilla, 0, 1k, 5k, 10k, 25k, 50k, 100k, 250k | never | Replaces the start type's gold. |
| Means | `SSC_ClanTier` | Vanilla, 0 to 6 | never | Sets your clan tier through renown. Tiers below the start type's minimum are disabled, with the reason. |

- Categories Household, Holdings and Means sit between vanilla "Scenarios" and "Global Modifiers". The provider moves the global modifier options after ours (`RemoveOption` + `Add`, F§1).
- The right panel lists every changed SSC option, because list items carry an item description (F§5).

## Rules the player must see (principle "Show every rule")

| Rule | Where the player sees it |
|---|---|
| Untouched options keep the vanilla start | "Vanilla" item name; no summary line |
| Companion cap (tier + 3) | Items above the cap disabled with the reason (D-004); tooltip |
| Fewer companions than the start gives releases the newest | `SSC_Companions` tooltip; report line naming each released companion |
| Children need a spouse | Children row hidden while spouse is off; tooltip on spouse |
| Relatives' gear follows the start type, minors wear simple clothes (D-013, v0.9.1) | Start married, Children and Siblings tooltips; report line when a relative keeps its gear |
| Children need a player aged 19 or more | Children tooltip; report line when no child fits |
| Fiefs only for King and Vassal starts | Holdings items other than Vanilla disabled with the reason for other start types |
| Fiefs come only from your kingdom; fewer may exist | Tooltip; report line with the shortfall |
| Fewer fiefs than the start gives returns the rest | Towns and Castles tooltips; report line naming each returned fief and its owner |
| Tier minimum per start type | Disabled items with a hint (F§1 item condition) |
| Unlock bypasses the playthrough requirement | Option tooltip; summary line "Unlock all start types" |

## Verification rungs

- R1: build, engine-free tests, L4 (`scripts/r1.ps1`).
- R2: none yet. String coverage is an R1 test.
- R3: not built. Proposal: `SSC_AUTOTEST=1` starts a sandbox from a preset, dumps the clan state and quits. Owner decides after P1.
- R4: `docs/r4-checklist.md` (written in P1): each start type with untouched options (vanilla parity), then the catalogue's edge values.

## Not built yet

- P2 to P4. War Sails start types get Household and Means in P1 (tier minimums: Fleet Admiral 2, Merchant Venturer 1, F§6). Fleet Admiral's castle is not adjustable yet: Holdings stay King and Vassal only (D-003).
