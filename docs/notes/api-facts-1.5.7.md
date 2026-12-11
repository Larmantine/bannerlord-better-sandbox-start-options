# Bannerlord 1.5.7 API facts (verified)

Verified on 2026-12-09 by decompiling the installed game (`v1.5.7`, reference build `1.5.7.125802`, War Sails `v1.3.7`) with `ilspycmd` 8.2.
Facts carry the type and member they come from. Section 13 lists what is still unchecked.

## 0. How to regenerate the sources

- Decompiled copies live in `artifacts/decompiled/` (single types) and `artifacts/decompiled-full/` (whole assemblies). Both are git-ignored and never compile into the mod.
- One type: `ilspycmd -t <Full.Type.Name> "<game>\Modules\SandBox\bin\Win64_Shipping_Client\SandBox.dll"`.
- Whole assembly: `ilspycmd -p -o artifacts/decompiled-full/<Name> "<game>\bin\Win64_Shipping_Client\TaleWorlds.CampaignSystem.dll"`.
- Game folder: environment variable `BANNERLORD_GAME_DIR`.

## 1. Advanced Starting Options (ASO)

- Screen title "Advanced Starting Options". Two stages: start type selection (Default Start or Advanced) and the options panel (`CampaignStartingOptionsVM.IsASOShown`).
- Option model, `SandBox.dll`, namespace `SandBox.AdvancedStartOptions`:
  - `AdvancedStartOptions`: list of options. `Add` replaces an option with the same `StringId` (prints "Overriding start option id"). `RemoveOption`, `GetOption`, `GetOption<T>`, `GetAllOptions`, `GetChangedOptions`.
  - `AdvancedStartOption` (abstract): `StringId`, `CategoryId`, `Value`, `DefaultValue`, `SetValue<T>`, `GetValue<T>`, `GetIsHidden(options)`. The constructor takes an `AdvancedStartOptionCondition`; it returns **true to hide** the option.
  - Kinds: `BooleanAdvancedStartOption`, `IntAdvancedStartOption(min, max)`, `FloatAdvancedStartOption(min, max)`, `UIntAdvancedStartOption(min, max)`, `ListAdvancedStartOption(items)`.
  - `ListAdvancedStartOption` items are `(string Identifier, ListItemCondition Condition)`. The condition returns **true to disable** the item and gives a hint text. `AddItem` replaces an item with the same identifier. `RemoveItem` exists.
- When a selected list item becomes disabled, `StartingOptionVM.UpdateOptionState` calls `SelectorVM.ExecuteSelectNextItem()`. It walks forward with wrap-around (`(i + 1) % Count`) to the next item with `CanBeSelected`. That is the next valid item, not necessarily the first one. Every option change re-runs `UpdateOptionState` for all options.
- UI control per kind (`StartingOptionVM.OptionType`): 0 Bool = checkbox; 1 Float or Int = slider with value text; 2 List = dropdown with left and right arrows; 3 UInt = integer input box (+ optional randomize button, used by `Seed`).
- Values are `TaleWorlds.CampaignSystem.AdvancedStartOptions.AdvancedStartData<T>`. `SaveableCampaignTypeDefiner` registers `AdvancedStartData<bool|int|uint|float|string>` and `List<AdvancedStartData>`. Options with these five types are save-safe without our own type definer.

## 2. Provider discovery and order

- `AdvancedStartOptionsManager.CreateCampaignStartOptions()` builds a new `AdvancedStartOptions` and calls every provider each time the screen opens.
- A provider is any `static void M(AdvancedStartOptions)` method, any visibility, marked `[StartOptionsProvider]`. A wrong signature is skipped with a failed assert.
- Providers come from `ModuleHelper.GetActiveGameAssemblies()`: assemblies named in an active module's `SubModule.xml` (`DLLName` or `Assemblies`), plus the game assemblies they reference. The walk goes module by module, in load order, dependencies first.
- So a module that loads after `Sandbox` and `NavalDLC` sees their options and can change them. Vanilla provider: `SandBox.View.AdvancedStartOptions.SandBoxStartOptionsProvider`. War Sails: `NavalDLC.View.AdvancedStartOptions.NavalDLCStartOptionsProvider`.

## 3. From the screen to the campaign

- Confirm in the options panel: `GauntletCampaignStartingOptionsView.OnConfirm` starts `new SandBoxGameManager(() => new Campaign(CampaignGameMode.Campaign, options.GetChangedOptions()))`.
- "Default Start" confirms an **empty** `AdvancedStartOptions`.
- `GetChangedOptions()` keeps an option only when its value differs from its default **and** it is not hidden. An option left at its default is absent from the campaign.
- `CampaignOptions` saves the result (`[SaveableField(26)] _advancedStartOptionsData`). Read it with `Campaign.Current.AdvancedStartData` (`AdvancedStartOptionsData`: `HasValue`, `GetValue<T>`, `GetOptions`).
- `CampaignOptions.Seed` = ASO `Seed` value XOR `0x9E3779B1`, or `Environment.TickCount` when absent.
- Extension readers: `TaleWorlds.CampaignSystem.Extensions.AdvancedStartOptionsExtensions` (`GetStartType`, `GetKingdomId`, `GetScenario`, ...).

## 4. Text and strings

- Option name: GameText `str_campaign_starting_options_name.<StringId>`. Description (tooltip): `str_campaign_starting_options_description.<StringId>`.
- Category title: `str_campaign_starting_options_category_name.<CategoryId>`.
- List item name: `str_campaign_starting_options_item_name.<Identifier>`. Item description: `str_campaign_starting_options_item_description.<Identifier>` (optional, `TryGetText`).
- Item identifiers are **global** across options: two options cannot share an identifier with different texts.
- Locked item hint: `str_campaign_starting_options_locked_reason.<Identifier>` (vanilla helper only).
- `AdvancedStartOptions.SetTextVariables` sets `{<StringId>}` to each option's current value name in names and descriptions (example: king description "Start as the King of {KingdomId}.").
- `GameTextManager.LoadDefaultTexts` reads `ModuleData/global_strings.xml` of **every** module (`ModuleHelper.GetModules()`). Vanilla texts live in `Native/ModuleData/global_strings.xml`; War Sails adds its own file.

## 5. Right-hand summary panel

- `CampaignStartingOptionsVM.RefreshRelevantOptionTexts` shows, per category, its title and `DescriptionText` when not empty.
- `StartingOptionCategoryVM.GetDescription` (base): a Bool adds its name when on; a List adds the selected item's description. Sliders and inputs add nothing.
- `GlobalModifiersCategoryVM` (category `globalmodifiers`) also adds `Name: Value` for sliders. `GeneralCategoryVM` (`general`) adds nothing.
- The category class is chosen by a **private static** `CampaignStartingOptionsVM.CreateCategory(categoryId, name)`. A new category id gets the base class.
- Hidden or disabled options never reach the summary (`IsOptionRelevant`).
- Categories appear in the order their first option was added.

## 6. Start types and what vanilla gives

Applied by `CampaignAdvancedStartingPlayerOptionsCampaignBehavior.OnCharacterCreationIsOver` at **index 8**. Each start clears the party item roster first. Randomness: `MBFastRandom(Campaign.Current.Options.Seed ^ <per-type constant>)`.

| Start type id | Clan tier min | Gold | Companions | Fiefs | Other |
|---|---|---|---|---|---|
| `default` | - | 1,000 (creation) | 0 | 0 | vanilla start |
| `king` | 5 | 100k-150k | 4 | 2 towns of the kingdom, clustered (LastStand: 1 town or castle) | becomes `RulingClan`; ruler gear; elite and basic troop trees; influence 75-150; food 100-200 |
| `vassal` | 2 | 25k-75k | 2 | 1 castle of the kingdom (none in LastStand) | lord gear; troops; food 75-100 |
| `mercenary` | 1 | 10k-15k | 1 | 0 | mercenary service; war with a neighbour is declared if none; party placed at the front |
| `trader` | 1 | 5k-10k | 2 | 0 | random town; free workshop; caravan led by a companion; 3-5 mules; trade goods |
| `outlaw` | - | 2k-5k | 1 | 0 | 10-15 bandits; +45 crime with every kingdom and minor clan; trade goods |
| `beggar` | - | 0 | 0 | 0 | town of the hero's culture; all gear removed; `aso_beggar_robe` and `aso_beggar_sword` |
| `fleetadmiral` (War Sails) | 2 | 25k-75k | 2 | 1 castle of the kingdom, a port castle first | joins the kingdom (`ChangeKingdomAction.ApplyByJoinToKingdom`); 2 medium ships + 1 light ship; food 75-100 |
| `merchantventurer` (War Sails) | 1 | 5k-10k | 1 | 0 | random town; free workshop; **caravan led by the companion** (`CaravanPartyComponent.CreateCaravanParty(..., leader)`); 2 `eastern_trade_ship`; troops; food 30-50 |

War Sails rows: `NavalAdvancedStartingPlayerOptionsCampaignBehavior.StartGameAsFleetAdmiral` / `StartGameAsMerchantVenturer`, constants at the top of the class, index 8. Both use the vanilla helpers of section 8.

- Locks: `king`, `vassal`, `mercenary` items are disabled until `BannerlordConfig.CompletedKingPlaythrough`, `CompletedVassalPlaythrough`, `CompletedMercenaryPlaythrough`. `fleetadmiral` uses the vassal lock.
- `KingdomId` is hidden unless the start type is `king`, `vassal`, `mercenary` or `fleetadmiral`.
- Scenarios (`Scenario`): `none`, `unitedempire`, `LastStand`, `twofactionwar`, `InvasionId`, `alternativecalradia` (+ `nordinvasion` with War Sails). They change which kingdoms exist and own fiefs.

## 7. Character-creation-over event order

- `CharacterCreationState.FinalizeCharacterCreationState`: pushes `MapState`, sets `Hero.MainHero.Gold = 1000`, adds 1 grain, then `CampaignEventDispatcher.OnCharacterCreationIsOver()`.
- `CampaignEvents.OnCharacterCreationIsOver` invokes `OnCharacterCreationIsOverEvent` with `index = 0..9` in order.
- Users found: index 1 (`AgingCampaignBehavior`, `CharacterDevelopmentCampaignBehavior`, `HeroKnownInformationCampaignBehavior`), index 8 (vanilla and War Sails start types). **Index 9 is free**: it runs after every start type was applied.
- It runs on the main thread, once per new campaign. No parallel model loop is involved.
- World scenarios (`AdvancedStartWorldOptionsCampaignBehavior`) apply in `OnNewGameCreated`, during campaign loading. `SandBoxGameManager.OnLoadFinished` launches character creation only after loading. So a snapshot at index 7 already sees the scenario's fief owners.
- First moment to show a popup: `MapState.OnTick` calls `Campaign.RealTick` and `Campaign.Tick`; `Campaign.Tick` dispatches `CampaignEvents.TickEvent` when `_dt > 0f || CurrentTickCount < 3`. So the first `TickEvent` after creation fires inside the active `MapState`, even while paused.
- Player clan tier after a Default start: **0**. `spclans.xml` gives `player_faction` `tier="0"` (`Clan.Deserialize` reads it, default 1 only when absent), and `CharacterCreationManager.ApplyFinalEffects` sets `Clan.PlayerClan.Renown = 0`. `Clan.Tier` only rises (`AddRenown`, `EnsureMinimumClanTier`).

## 8. Reusable vanilla helpers

`public static` on `CampaignAdvancedStartingPlayerOptionsCampaignBehavior`:
- `GiveStartingCompanions(int count, MBFastRandom random)`: picks free wanderers (`IsWanderer`, `IsActive`, `CompanionOf == null`) spread over 11 skill types (Engineering ... Sailor), sets `CompanionOf`, adds them to the main party. It ignores the companion limit. It stops early when no wanderer is left.
- `GiveStartingFiefs(int count, MBFastRandom random, Func<Settlement,bool> condition)`: a random first fief, then neighbours by `Town.GetNeighborFortifications` (search depth 2). Returns the first fief.
- `EnsureMinimumClanTier(int)` (raises renown only), `ResolveKingdom(string)`, `AdjustStartingFood`, `GiveTradeGoods`, `GetSuitableEquipmentSet`, `AssignMainHeroEquipmentKeepingHorse`, `UpdateMainHeroHomeSettlement(Settlement)`, `FindFallbackStartingTown(MBFastRandom, bool preferPort)`.

## 9. Ownership and caches a start touches

- Vanilla gives a fief by setting `settlement.Town.OwnerClan = Clan.PlayerClan` directly (no action, no event). It clears the old governor, calls `Party.SetVisualAsDirty()` on the fief and its bound villages, and holds non-hostile parties that target those villagers.
- The previous owner is not recorded. Taking a fief back needs our own snapshot before index 8.
- The `Town.OwnerClan` setter calls `ChangeClanInternal`: `RemoveOwnerClan()` on the old clan, then `OnFortificationAdded(town)` on the new clan, and marks bound village visuals dirty. So the clan fief lists stay correct for a grant and for a return.
- `Clan.OnFortificationAdded` / `OnFortificationRemoved` also update the clan's settlement and village caches and call `_kingdom.OnFortificationAdded/Removed`. So kingdom caches stay correct through the setter as well.
- Governor after a return: vanilla already cleared the fief's governor on grant. AI clans pick governors in `ClanVariablesCampaignBehavior.UpdateGovernorsOfClan` (daily, every clan but the player's), so a returned fief gets one on the next day. Nothing to do on return.
- After roster edits vanilla calls `MobileParty.MainParty.MemberRoster.UpdateVersion()` and resets the map camera to the main party (`MapState.Handler.ResetCamera`, `TeleportCameraToMainParty`).
- Home: `UpdateMainHeroHomeSettlement` sets `BornSettlement`, `Clan.SetInitialHomeSettlement`, `Hero.UpdateHomeSettlement()`. Party position: `MobileParty.MainParty.Position = settlement.GatePosition`.

## 10. Heroes and family

- The sandbox player has no `Father` or `Mother` (no assignment in `CharacterCreationCampaignBehavior`).
- StoryMode precedent (`StoryMode.StoryModeObjects.StoryModeHeroes`): dead parents via `HeroCreator.CreateBasicHero(id, character, ref hero, isAlive: false)` and `HeroHelper.GetRandomDeathDayAndBirthDay`; siblings get `Mother` and `Father` set to those parents; `Hero.MainHero.Father/Mother` are set in the content handler's `InitializeData`.
- `HeroCreator.CreateSpecialHero(template, bornSettlement, clan, supporterOfClan, age)`, `CreateChild(template, bornSettlement, clan, age)` (level 1, no parents set), `DeliverOffSpring(mother, father, isFemale)` (newborn; joins the player clan when a parent is the player).
- Templates: `CultureObject.LordTemplates`, `NotableTemplates`; offspring: `HeroCreationModel.GetCharacterTemplateForOffspring(mother, father, isFemale)`.
- **Every vanilla `lord_templates` list is male only** (`SandBoxCore/ModuleData/spcultures.xml`, all six main cultures; vanilla uses them for new companion-clan lords). The female `*_bat_template_lady` and `*_noncom_template_*` characters are equipment holders that `lords.xml` names in `<EquipmentSet>`, not lord templates. (Found by the owner's R4: no spouse for a male player, no late mother, no sisters.)
- A hero of a chosen sex, vanilla way (`InitialChildGenerationCampaignBehavior`): an alive lord of that sex from the clan, else from another non-bandit clan of the same culture, and `HeroCreator.CreateChild(lord.CharacterObject, ...)`. Vanilla lords have **fixed faces** (`lords.xml` gives `BodyProperties` without a max), so a copy made this way has that lord's face (`GetStaticBodyProperties` non-offspring branch: random between the original's min and max).
- Faces: `Hero.StaticBodyProperties` has a public setter (saved). Vanilla's birth face is `HeroCreationModel.GetStaticBodyProperties(hero, isOffspring: true)`: `BodyProperties.GetRandomBodyProperties(race, isFemale, mother.BodyProperties, father.BodyProperties, 1, seed, hairTags, beardTags, tattooTags, 0.2f)`, then culture hair, beard and tattoo when the tags are empty. It needs `hero.Mother` and `hero.Father`.
- `MarriageAction.Apply(first, second, showNotification)` **silently does nothing** when `MarriageModel.IsCoupleSuitableForMarriage` is false. `DefaultMarriageModel` needs: both in a clan that is not bandit, rebel or eliminated; not both clan leaders; opposite sex; not related within 3 steps; no rival courtship; `CanMarry()` for both.
- Companion limit: `Clan.CompanionLimit` = `DefaultClanTierModel.GetCompanionLimit` = clan tier + 3, plus perks (We Pledge Our Swords, Camaraderie).
- **Late parents (D-005):** copy the StoryMode route, with a template copy. `CharacterObject.CreateFrom(template)` makes a new character (new id, same occupation, traits, equipment). `HeroCreator.CreateBasicHero(copy.StringId, copy, out hero, isAlive: false)` builds a hero on that character (`useCharacterAsTemplate: false`), with a past death day, so the `Hero` constructor sets `CharacterStates.Dead` directly. No kill action, no `HeroKilled` event, no obituary. Then set `Clan`, the name and `SetBirthDay`/`SetDeathDay` (`HeroHelper.GetRandomDeathDayAndBirthDay`). `CreateBasicHero` keeps the character's name: set one with `HeroCreationModel.GenerateFirstAndFullName` + `SetName`. `KillCharacterAction.ApplyByRemove` is **not** used: it fires `OnBeforeHeroKilled`, writes an obituary and moves gold to the clan leader.
- `Hero.Father` / `Mother` setters add the child to the parent's `_children` and never remove it from an old parent: set each once, on new heroes and on the parentless sandbox player.
- Placement (same calls as `HeroSpawnCampaignBehavior`): `TeleportHeroAction.ApplyImmediateTeleportToSettlement(hero, settlement)` activates a `NotSpawned` hero first (`if (!hero.IsActive) ChangeState(Active)`). `ApplyImmediateTeleportToParty(hero, party)` activates **only a traveling hero** (`if (hero.IsTraveling) ...`), then `AddHeroToPartyAction` only edits the roster. A new hero from `CreateSpecialHero` is `NotSpawned` (constructor), and vanilla activates adult clan heroes only at world creation (`HeroSpawnCampaignBehavior.OnNewGameCreatedPartialFollowUp`). So call `ChangeState(Active)` before the party route. `NotSpawned` heroes are skipped by healing (`PartyHealCampaignBehavior`) and by leader or commander picks (`Clan`). Vanilla's starting companions also get `SetHasMet()`. (Corrected after review finding S14.)
- Marriage needs, per hero (`DefaultMarriageModel.IsSuitableForMarriage`): `IsActive`, no spouse, `IsLord`, not a minor-faction hero, notable or template, not in a map event or army, not engaged, age at least the minimum. A lord-template copy is `IsLord`; it must be placed (active) **before** `MarriageAction.Apply`. Check `Hero.MainHero.Spouse` afterwards.
- New heroes after index 1: `AgingCampaignBehavior` and `HeroKnownInformationCampaignBehavior` listen to `HeroCreated`; `CharacterDevelopmentCampaignBehavior` develops clan members on `DailyTickHero`. Nothing is missed.
- **Companion release:** `RemoveCompanionAction.ApplyByFire(clan, hero)` clears `CompanionOf`, removes the hero from its party (a party it leads is held, then disbanded or destroyed), makes the hero a fugitive (`MakeHeroFugitiveAction`), resets a wanderer's equipment, removes a governor role, then fires `CompanionRemoved`. Listeners: no notification for `Fire` (`DefaultNotificationsCampaignBehavior` only reacts to `ByTurningToLord`); `HeroSpawnCampaignBehavior` respawns fugitives later. **Crash path:** `SandBox.CompanionDismissCampaignBehavior.OnCompanionRemoved` reads `ConversationMission.OneToOneConversationAgent` without a null check when the detail is `Fire` and `Hero.MainHero.CurrentSettlement != null`. Fire only while the main hero is outside settlements. Every sandbox start places the party at a position or a gate (`CharacterCreationManager` and the start types), never inside.

## 11. View override (for Phase 2)

- `GauntletCampaignStartingOptionsView` is `[OverrideView(typeof(CampaignAdvancedStartingOptionsView))]`, a `GlobalLayer`. Constructor: `(AdvancedStartOptions startOptions, Action<AdvancedStartOptions> onConfirm, Action onClose)`. It loads movie `CampaignStartingOptionsScreen` with a `CampaignStartingOptionsVM`.
- `ViewCreatorManager.CreateGlobalLayer<T>` picks the **last** registered override type whose assembly is active. A later module's override wins.
- Prefabs: `Modules/SandBox/GUI/Prefabs/CampaignStartingOptions/` (`CampaignStartingOptionsScreen`, `CampaignStartingOptionsStartTypeSelection`, `CampaignStartingOptionsAdvancedOptions`, `CampaignStartingOptionItem`). Brushes: `Modules/SandBox/GUI/Brushes/CampaignStartingOptions.xml`.

## 12. Prefab layout (for sketches)

- Popup 1300 x 800, centred, sprite `StdAssets\Popup\order_popup_canvas` + `canvas_gradient`, `frame_9` border. Title at the top (`CampaignStartingOptions.Title`).
- Inner panel: margins 75 top and bottom, 25 sides, brush `Panel.Dent` at 0.2.
- Left: scrollable list of categories. Category header = title (`SPOptions.GameKeysGroup.Title.Text`) + a line.
- Option row: 50 px high. Name 325 px, right-aligned (`SPOptions.OptionName.Text`). Control starts 40 px later: checkbox 40 x 40; slider 338 px + value text; dropdown with arrows; integer box 384 px.
- Right: 360 px summary column (title 28 px, text 22 px).
- Buttons at the bottom: Back (300 x 64) and Start Game (300 x 64).

## 13. Unchecked (verify before use)

Phase 1 items were closed on 2026-12-09 (sections 6, 7, 9 and 10). Left for later phases:

- Order of `referencingAssembliesSafe` in `ViewCreatorManager` for two overrides (Phase 2).
- Character creation extension for Phase 3: `CharacterCreationManager.RegisterCharacterCreationContentHandler(handler, priority)`, `AddStage`, `RemoveStage<T>`, narrative menus. Who registers handlers, and when.

## 14. Unattended start (R3, D-006)

Sources: `artifacts/decompiled/` (`AdvancedStartOptionsManager`, `AdvancedStartOption`, `ListAdvancedStartOption`, `CharacterCreationState`, `CharacterCreationManager`, `CharacterCreationContent`, `VideoPlaybackState`, `MBGameManager`, `Utilities`, `MBSubModuleBase`), `artifacts/decompiled-full/SandBox/Sandbox/SandBoxGameManager.cs`, `Campaign.cs`.

- Options as the screen builds them: `AdvancedStartOptionsManager.CreateCampaignStartOptions()` (public static, runs every provider). `AdvancedStartOption.SetValue<T>(T)` works only when the value is an `AdvancedStartData<T>`; otherwise it fails an assert and changes nothing. `ListAdvancedStartOption.GetItems()`; `GetItemCondition(identifier, options, out disabledText)` returns true when the item is disabled.
- Start: `MBGameManager.StartNewGame(MBGameManager)` (public static). `new SandBoxGameManager(CampaignCreatorDelegate)`, with `delegate Campaign CampaignCreatorDelegate()`. `new Campaign(CampaignGameMode, AdvancedStartOptionsData)` (public). `AdvancedStartOptions.GetChangedOptions()` returns `AdvancedStartOptionsData`.
- After loading a new game (`SandBoxGameManager.OnLoadFinished`): outside development mode it pushes a `VideoPlaybackState` (campaign intro, user can skip) whose finish delegate is `LaunchSandboxCharacterCreation` (`CleanAndPushState(CreateState<CharacterCreationState>())`). `VideoPlaybackState.OnVideoFinished()` is public and calls that delegate.
- End of character creation: `CharacterCreationManager.NextStage()` after the last stage calls `ApplyFinalEffects()`, then `CharacterCreationState.FinalizeCharacterCreationState()` (both public). `ApplyFinalEffects` sets renown 0, runs `CharacterCreationContent.ApplyCulture` (it needs `SelectedCulture`: `SetSelectedCulture(culture, manager)` also names the clan), applies the chosen narrative options, and moves the main party to `culture.StartingPoint`.
- Player sex: `CharacterObject.UpdatePlayerCharacterBodyProperties(bodyProperties, race, isFemale)` (player character only). Player age: `CharacterCreationCampaignBehavior` sets `Hero.MainHero.SetBirthDay(CampaignTime.YearsFromNow(-20f))`; the age menu changes it.
- Return to the main menu: `MBGameManager.EndGame()` (public static, async). Quit: `TaleWorlds.Engine.Utilities.QuitGame()`.
- Module hooks: `MBSubModuleBase.OnInitialState()` (public virtual), `OnApplicationTick(float)` (protected internal virtual).
- Launch line in the owner's log (`rgl_log_54968.txt`): `/singleplayer _MODULES_*Native*SandBoxCore*Sandbox*...*_MODULES_ no_watchdog`. The game writes `C:\ProgramData\Mount and Blade II Bannerlord\logs\rgl_log_<process id>.txt`.
- War Sails (`NavalDLC`) requires `StoryMode` (`Modules/NavalDLC/SubModule.xml`: `DependedModule Id="StoryMode" Optional="False"`; `NavalDLC.GauntletUI` references `StoryMode.GauntletUI`). A module list with NavalDLC and without StoryMode exits during load (R3 run 1, S11).

- The screen writes each list row's selected item when it builds the row. `SelectorVM.Refresh` starts the index at -1, so setting it fires the change callback (`StartingOptionVM.OnSelectionChanged` stores the item). A value that is none of the items selects item 0 (`StartingOptionVM.GetSelectedIndex`), and `RefreshValues` moves a disabled selection to the next allowed item (`SelectorVM.ExecuteSelectNextItem`) (`artifacts/decompiled/SelectorVM.cs:38-62, 117-129, 178-193`; `StartingOptionVM.cs:457-465, 531-541, 555-572`).
- A list option's default is "" (`ListAdvancedStartOption` constructor), and unchanged options are left out of the start data (`AdvancedStartOptions.GetChangedOptions`). A start built without the screen therefore has no `KingdomId`: `ResolveKingdom("")` is null and `StartGameAsRuler` throws (`CampaignAdvancedStartingPlayerOptionsCampaignBehavior.cs:258-264, 1037-1045`). Players always have it, because the screen writes it. The R3 runner gives every list option the scenario leaves alone what the screen gives (R3 plan S13).

## 15. User files, modules and versions (release, D-008 to D-010)

Sources: `artifacts/decompiled/` (`FileHelper`, `PlatformFileHelperPC`, `PlatformDirectoryPath`, `PlatformFilePath`, `PlatformFileType`), `artifacts/decompiled-full/.../Campaign.cs`, `SandBox/Sandbox/MapScene.cs`.

- User files go through `TaleWorlds.Library.FileHelper` (static) to `Common.PlatformFileHelper` (`PlatformFileHelperPC` on PC). `PlatformFileType.User` resolves to `Path.Combine(Environment.GetFolderPath(SpecialFolder.Personal), ApplicationName)` plus the directory path; `Application` to ProgramData; `Temporary` to the user folder's `Temp` (`PlatformFileHelperPC.cs:16, 90-106`). `new PlatformDirectoryPath(PlatformFileType, path)`, `new PlatformFilePath(folder, fileName)`.
- `FileHelper.AppendLineToFileString(path, data)` creates the folder, appends `"\n" + data` as UTF-8, catches every exception and returns a `SaveResult` (`PlatformFileHelperPC.cs:73-88`). `GetFiles(folder, pattern, SearchOption)` returns an empty array for a missing folder and **null** after an error (`:245-276`). Also `DeleteFile`, `FileExists`, `GetFileFullPath`.
- Active modules: `TaleWorlds.ModuleManager.ModuleHelper.GetActiveModules()` gives `ModuleInfo` (`Id`, `Version`, `IsActive`, `FolderPath`). The save header writes `Id` and `Version` of each (`Campaign.cs:1734`).
- The project deploys to `Modules\$(ModuleId)\` (`SandboxStartCustomization.csproj`, target `DeployBannerlordModule`), with `SubModule.xml`, the DLL, the pdb when present and `ModuleData\`.

## 16. Equipment (D-013)

Researched 2026-12-11 by the `gear-tier-research` workflow: 4 readers, 4 adversarial checkers; refuted claims were corrected.

- **Hero sets.**
  - A hero has three saved sets: battle, civilian and stealth (`SaveableProperty` 210, 220, 881; `Hero.cs:212-226`).
  - Each set has 12 slots: Weapon0-3 (0-3), the banner slot 4, Head 5, Body 6, Leg 7, Gloves 8, Cape 9, Horse 10, HorseHarness 11 (`EquipmentIndex`).
  - When a field is null, the getters return the shared `Campaign.Current.DeadBattleEquipment` / `DeadCivilianEquipment` (`Hero.cs:222-224`, `Campaign.cs:476-478`).
  - `Equipment`, `EquipmentElement`, `ItemObject` and `ItemModifier` are vanilla saved types (`SaveableCoreTypeDefiner`). So writing vanilla items into a hero's sets needs no saved type of ours.
- **Assigning gear.**
  - `Helpers.EquipmentHelper.AssignHeroEquipmentFromEquipment(hero, src)` picks the hero's set by `src`'s type (stealth, civilian, else battle). It copies all 12 slots with item and modifier (`EquipmentHelper.cs:8-16`).
  - Slot writes are not validated (`Equipment` indexer).
  - Roster and template sets are shared objects; never write into them (`MBEquipmentRoster.cs:110-119`, `BasicCharacterObject.cs:173-210`). Vanilla clones before it assigns (`Equipment.Clone`).
- **Creating a hero.**
  - `CreateSpecialHero`, `CreateChild` and `CreateBasicHero` clone a random battle, civilian and stealth set from the template's roster in the `Hero` constructor, with the global `MBRandom` (`Hero.cs:1309-1314, 2306-2353`).
  - `InitializeHeroFromSettings` keeps those sets for adults. A minor gets a culture `IsLordTemplate|IsChildEquipmentTemplate` civilian set and a battle copy of it (`DefaultHeroCreationModel.cs:326-344`). `OnHeroCreated` then fires (`HeroCreator.cs:341-345`).
  - `CharacterObject.CreateFrom` shares the template's roster.
  - Late parents created dead by `CreateBasicHero(isAlive: false)` never run `OnDeath`, so they keep their cloned sets (`Hero.cs:1547-1552, 2020-2031`).
- **Templates stay lords.** The template sets the occupation (`Hero.cs:2322`), and marriage needs `IsLord` (`DefaultMarriageModel.cs:145`). So gear that fits the start is written onto the created hero; a commoner template cannot be used instead.
- **The player's start gear (index 8; section 6)**, in `CampaignAdvancedStartingPlayerOptionsCampaignBehavior`:
  - `king`: `GetSuitableEquipmentSet(..., IsKingdomRulerTemplate, ...)` (289-292). `vassal`: `IsLordTemplate` (312-315). `fleetadmiral`: the same as vassal (`NavalAdvancedStartingPlayerOptionsCampaignBehavior.cs:152-155`).
  - `trader`: a random same-sex `kingdom.Culture.NotableTemplates` character; a random set from its `BattleEquipments` and one from its `CivilianEquipments`, cloned and assigned (372-377). `merchantventurer`: the same (Naval 196-216).
  - `mercenary`, `outlaw` and `default`: no gear call (332-352, 385-434). The start switch (224-249) has no case for `default` or for an unknown id.
  - `beggar`: clears all 12 slots of the three sets; puts `aso_beggar_robe` on Body in each, `aso_beggar_sword` in battle Weapon0 and `stealth_throwing_stone` in stealth Weapon2 (451-462).
  - `GetSuitableEquipmentSet` needs an exact culture and flag match and has no fallback (542-564).
- **Creation outfits.**
  - Character creation gives the player `player_char_creation_<culture>_<equipmentId>_<f|m>`: the battle set is `DefaultEquipment`, the civilian set a random civilian set (`CharacterCreationCampaignBehavior.cs:174-178, 3484-3497`). A missing roster falls back to `player_char_creation_default` (3344-3348).
  - Child and teen versions: `player_char_creation_childhood_age_<culture>_<equipmentId>_<f|m>` and `player_char_creation_education_age_...` (162-172).
  - Vanilla builds the adult id from `SelectedTitleType`, `guard` by default. Its values are guard, retainer, mercenary, hunter, infantry, skirmisher, kern, bard, seafarer, artisan and vagabond (`CharacterCreationCampaignBehavior.cs:71-91, 2154-2159`; `NavalCharacterCreationCampaignBehavior.cs:73-90, 122-126`). Rosters exist for the backgrounds `6` (every culture) and `shipmaster` (War Sails), but no creation path reaches them: `shipmaster` is only a parent occupation (Naval 286). (Plan-check S5.)
  - Official data: every main culture and War Sails' `nord` has rosters for both sexes. Other ids with the same prefix: `player_char_creation_<culture>`, `player_char_creation_show_<culture>`, `player_char_creation_default` (SandBox and NavalDLC `ModuleData`).
  - Reachable adult rosters: 7-9 backgrounds per culture, body armor 2-16. Weapons are mostly T1-T2, with some T3: aserai `retainer` has `light_mace_t3`, nord `mercenary` has `nord_spear_javelin_1_t3`. The unreachable `6` rosters are heavier: vlandia's has `sleeveless_padded_coat` (18), and `vlandia_6_f` has `morningstar_mace_t3` (`sandbox_equipment_sets.xml:13336`).
  - Childhood and education rosters: 114 of each with War Sails (74 in SandBox, 40 in NavalDLC).
    - Each has exactly one set with no `equipmentType`, so it is a battle set (`MBEquipmentRoster.cs:96-105`).
    - The set fills Body, mostly Leg, sometimes Head or Cape. It never has a weapon or a horse. Its body armor is at most 14 (battania farmer, `battania_woodland_outfit`; `sandbox_equipment_sets.xml:8341-8350, 9449`). (S3.)
  - `MBEquipmentRoster.AllEquipments` returns the shared civilian `EmptyEquipment` for a roster with no sets (`MBEquipmentRoster.cs:12, 20-29`).
- **Notables.**
  - `CultureObject.NotableTemplates` has both sexes for the six main cultures and for nord (`spcultures.xml`, NavalDLC XSLT).
  - Their battle sets come from `npc_armed_wanderer_equipment_template_<culture>`, their civilian sets from `npc_wanderer_equipment_template_<culture>`. Most carry a `sumpter_horse`.
  - A character's battle sets are the union of every roster it names (`BasicCharacterObject.cs:387-412`), and many notables also name a roster of their own. Highest notable battle body armor per culture: empire 6, aserai 14, sturgia 16, vlandia 15, battania 12, khuzait 36, nord 22.
    - Khuzait's 36 is the male `spc_notable_khuzait_0b` in `eastern_plated_leather`; khuzait women reach 12.
    - Nord's 22 is `heavy_gambeson_armor`.
    - Sources: `spspecialcharacters.xml:5881-5916`, `sandbox_equipment_sets.xml:1588`, `body_armors.xml:2408`. (S4.)
- **Lord templates and ladies.**
  - The male `lord_templates` are minor-faction leaders, and their battle armor can be light: vlandia 18 (Boar) or 22 (Brotherhood), battania 12, empire 5-33 (`spcultures.xml:2525-2542`; `sandbox_equipment_sets.xml:2378, 3143, 3839`).
  - Female relatives are copies of living ladies (section 10). Vlandian lady sets run 25-50 (`vla_bat_template_lady`, lowest `mail_shirt` 25; `sandboxcore_equipment_sets.xml:12311`). Empire's `emp_bat_template_stoic` has a 22 set; khuzait runs 15-24. (S1.)
- **Members used.**
  - `EquipmentElement.Invalid` (`EquipmentElement.cs:11`).
  - `AgeModel.HeroComesOfAge` (18) and `BecomeTeenagerAge` (14) (`AgeModel.cs:11`, `DefaultAgeModel.cs:37`).
  - `ItemObject.ArmorComponent.BodyArmor` (`ArmorComponent.cs:75`). (S10.)
- **Stealth set.**
  - In a hideout ambush, a hero spawns in its stealth set when that set is not empty (`HideoutAmbushMissionController.cs:562-589`), so relatives in the party use it.
  - A new hero gets the template's stealth sets, else the culture's `default_stealth_equipment_roster`: seax, falchion, throwing stone, cloth tunic, hood, boots, scarf (`Hero.cs:2325-2351`, `CharacterObject.cs:137-154`). (S9.)
- **Trader's notable culture.** Vanilla `StartGameAsTrader` takes the notable from the culture of a random trade town's kingdom (`CampaignAdvancedStartingPlayerOptionsCampaignBehavior.cs:357-358, 372`), not the player's culture. The mod dresses relatives from the player's culture (D-013). (S21.)
- **The sets always exist.** The `Hero` constructor fills all three sets for every new hero, with a `neutral_culture` fallback (`Hero.cs:2325-2352`). Only `OnDeath` clears them (`Hero.cs:2020-2031`, called from `KillCharacterAction.cs:167`); `CreateBasicHero(isAlive: false)` does not call it. A null stealth field falls back to `Campaign.Current.DefaultStealthEquipment`, the shared default set of `default_stealth_equipment_roster` (`Hero.cs:226`, `Campaign.cs:480, 1142`). (S12.)
- **Randomness.** The `Hero` constructor picks sets with `GetRandomElement`, which uses `Game.Current.RandomGenerator`, not the campaign seed (`Extensions.cs:209-215`, `MBRandom.cs:16-28`).
- **Beggar items.** `aso_beggar_robe`: body armor 1, leg armor 1 (SandBoxCore `items/body_armors.xml`); vanilla's beggar start gives it to both sexes. `aso_beggar_sword`: a crafted one-handed sword (SandBoxCore `weapons.xml`).
- **Item sex flags.** Dresses are `NotUsableByMale`; only `battanian_savage_armor` is `NotUsableByFemale` (`body_armors.xml`). The pickers check only a roster's `IsFemaleTemplate`, so sources chosen by sex stay correct.
- **Culture of a created relative.** `HeroCreator` sets `Culture` before the parents are linked, so a relative gets the template's original culture (`HeroCreator.cs:305`, `DefaultHeroCreationModel.cs:228-247`). With War Sails, a Nord player's relatives made from Sturgian templates are Sturgian. A gear rule must name its culture explicitly.
- **Later changes.**
  - Teen age (14): `AgingCampaignBehavior.OnHeroReachesTeenAge` replaces the civilian set of every hero, the player clan included, with `IsLordTemplate|IsTeenagerEquipmentTemplate` clothes (`AgingCampaignBehavior.cs:131-135, 213-221`). A hero created at 14 or older never gets them.
  - Coming of age (18) re-dresses only heroes that are not `Active` (269-301). An active relative keeps its gear; one who is a prisoner, fugitive or traveling that day gets `IsLordTemplate` sets.
  - No aging event fires when `IsLifeDeathCycleDisabled` (104).
  - Other behaviors leave these relatives' gear alone:
    - banners skip the player clan (`BannerCampaignBehavior.cs:161-171, 225-233`);
    - `CompanionsCampaignBehavior` handles wanderers only;
    - `MarriageAction` and `TeleportHeroAction` touch no gear.
  - A finished crafting order can swap one weapon of a lord who waits in a town.
- **Where gear shows.**
  - Portraits use `CampaignUIHelper.GetCharacterCode`: the civilian set for a noncombatant, else the chosen set without the head slot and shields (`CampaignUIHelper.cs:2885-2913`).
  - The encyclopedia hero page shows the civilian set of a noncombatant who leads no party, else the battle set, both without horse, harness and helmet. Child-age heroes get no model (`HeroViewModel.cs:47-75`).
  - Gear written during `OnCharacterCreationIsOver` needs no visual refresh, because the main party visual is marked dirty before the event (`CharacterCreationState.cs:54-62`; inferred).
