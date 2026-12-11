# R4 checklist: Phase 1 (owner, in game)

Skeleton written in plan step 2 from `Core\OptionCatalog.cs`; steps 5 and 6 add details; the owner signs it in step 7.

**Setup.** Close the game. Run `powershell -NoProfile -ExecutionPolicy Bypass -File scripts\r1.ps1 -Deploy`. In the launcher enable *Better Sandbox Start Options* after Sandbox (and War Sails, if owned). Each check starts a new game: Sandbox, then **Advanced**.
Mark each line `ok` or `FAIL: what you saw`.

## 0. Release 0.9.1 (D-008 to D-010, D-013, D-014)

- [ ] R1. The launcher lists "Better Sandbox Start Options" v0.9.1 once, and no "Sandbox Start Customization". Tick it.
- [ ] R2. After one sandbox start, `Documents\Mount and Blade II Bannerlord\Logs\BetterSandboxStartOptions\` holds a `session-...log`. It names the start type and your options, and shows `<user>` or `<profile>` where your name or folders would be.
- [ ] R3. Not covered by the unattended R3 run: section A (screen), B (screen rules), D10 (popup on screen) and E (save and load).

## A. Screen (compare with `artifacts/ui-sketches/phase-1-aso.html`)

- [ ] A1. Household, Holdings and Means appear between Scenarios and Global Modifiers, in that order.
- [ ] A2. "Unlock all start types" sits in Scenarios, with a tooltip.
- [ ] A3. Every SSC row and item shows real text (no `{=...}`, no ids), and every row has a tooltip.
- [ ] A4. The Children row is hidden while "Start married" is off and appears when it is on.
- [ ] A5. The right panel lists each changed SSC option. Untouched SSC options add nothing.

## B. Rules on the screen

- [ ] B1. Towns and Castles: items other than Vanilla are disabled, with a hint, for every start type except King and Vassal.
- [ ] B2. Clan tier: items below the start minimum are disabled, with a hint (King 5, Vassal 2, Fleet Admiral 2, Mercenary 1, Trader 1, Merchant Venturer 1).
- [ ] B3. Companions: items above clan tier + 3 are disabled, with a hint. A higher Clan tier item enables more.
- [ ] B4. Changing the start type moves a selection that became disabled to the next allowed item, and the right panel shows the new item.
- [ ] B5. Unlock on: King, Vassal, Mercenary and Fleet Admiral are selectable without a finished playthrough. Unlock off while King is selected: the selector moves on and the right panel shows the new start type.

## C. Vanilla parity (every SSC option untouched)

For each start type, compare with `docs/notes/api-facts-1.5.7.md` section 6: companions, fiefs, gold range, clan tier. No "Your start" popup appears.

- [ ] C1. default
- [ ] C2. king
- [ ] C3. vassal
- [ ] C4. mercenary
- [ ] C5. trader
- [ ] C6. outlaw
- [ ] C7. beggar
- [ ] C8. fleetadmiral (War Sails)
- [ ] C9. merchantventurer (War Sails)

## D. Choices applied (edge values)

- [ ] D1. Companions 0 with Trader: the caravan leader stays; the popup says one companion stays because they lead a party.
- [ ] D2. Companions 1 with King: three companions leave; the popup names them. Companions 3 with Default: three companions join.
- [ ] D3. Start married: a spouse of the other sex is in your clan and party; the encyclopedia shows the marriage.
- [ ] D4. Children 4, character aged 30 or more: four children at your home settlement, linked to you and your spouse. Character aged 20: children aged 1 to 2.
- [ ] D5. Siblings 4: siblings in your clan; adults in your party; the encyclopedia family tree links them to you through two late parents.
- [ ] D5a. An adult sibling and the spouse in your party are active: after a fight they heal over time, and the clan screen lets you give them a party role.
- [ ] D6. King with Towns 0: both towns go back to their previous owners; the popup names each town and owner.
- [ ] D7. King with Towns 4: two more towns of your kingdom, close to your other fiefs. Vassal with Castles 0: the castle goes back.
- [ ] D8. Gold: each amount replaces the start type's gold.
- [ ] D9. Clan tier 6 with King: tier 6. Clan tier 3 with Default: tier 3, and Companions up to 6 can be chosen.
- [ ] D10. The "Your start" popup appears once on the campaign map and lists what was applied and every shortfall.
- [ ] D11. Gear (D-013), Start married and Siblings 2 each time; open each relative in the encyclopedia and the party screen:
  - [ ] D11a. Beggar: every relative wears the beggar robe; adults carry only the beggar's sword.
  - [ ] D11b. Default: adults wear simple character-creation gear of your culture (no plate, no lamellar).
  - [ ] D11c. Trader: adults wear a town notable's outfit of your culture.
  - [ ] D11d. Vassal: relatives wear lord gear, as before 0.9.1.
  - [ ] D11e. Default, Children 4, character aged 35 or more: a child under 14 wears simple child clothes, no weapon.
  - [ ] D11f. Same start: a child or sibling aged 14 to 17 wears simple teen clothes, no weapon (siblings: character aged 20 to 27).

## E. Save and load

- [ ] E1. Save right after the start and load it: no error; the family, companions and fiefs are unchanged.
- [ ] E2. Disable the mod and load the same save: it loads and plays.

Signed: ______ (owner), date ______
