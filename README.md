# Better Sandbox Start Options

Version 0.9.1 (beta) for *Mount & Blade II: Bannerlord* 1.5.7. *War Sails* is optional.

Bannerlord 1.5.7 added Advanced Starting Options to the sandbox start. This mod adds more options to that same screen: how many companions you start with, a spouse, children and siblings, which towns and castles you hold, your gold and your clan tier.

## Requirements

- Bannerlord 1.5.7, singleplayer.
- Optional: War Sails 1.3.7. Its two start types work with every option.
- No other mod is needed. The mod uses no Harmony patches and changes no game files.

## Install

1. If you downloaded the zip, right-click it, choose **Properties**, tick **Unblock** and press **OK**. Windows can otherwise block the mod's DLL.
2. Unpack the zip into the game's `Modules` folder, so that this file exists: `Modules\BetterSandboxStartOptions\SubModule.xml`.
   - Steam: `...\steamapps\common\Mount & Blade II Bannerlord\Modules`.
3. In the launcher, tick **Better Sandbox Start Options**. Keep it below the official modules (Native, SandBox Core, Sandbox, StoryMode, War Sails).

## Use

Start a new **Sandbox** campaign and open **Advanced Starting Options**. The new options appear in the same list as the game's own:

| Category | Option | Choices | What it does |
| --- | --- | --- | --- |
| Scenarios | Unlock all start types | off, on | King, Vassal, Mercenary and Fleet Admiral can be chosen without a finished playthrough. |
| Household | Companions | Vanilla, 0 to 8 | The total number of wanderer companions in your clan. Fewer than your start gives releases the newest ones, never a caravan leader. Numbers above your clan's companion limit are greyed out, with the reason. |
| Household | Start married | off, on | A spouse of the other sex from your culture joins your clan and your party. Your spouse's gear fits your start, as yours does: a beggar's robe for Beggar, a town notable's outfit for Trader and Merchant Venturer, a lord's gear for Vassal, King and Fleet Admiral, and simple gear in the other starts. |
| Household | Children | 0 to 4 | Your children with your spouse, at your home. Shown only when you start married. Ages run from 1 up to the younger parent's age minus 18. Their gear fits your start, as yours does: a beggar's robe for Beggar, a town notable's outfit for Trader and Merchant Venturer, a lord's gear for Vassal, King and Fleet Admiral, and simple gear in the other starts. Outside Vassal, King and Fleet Admiral starts, children under 18 wear simple clothes, or a beggar's robe in a Beggar start. At 14 the game itself gives them noble town clothes. |
| Household | Siblings | 0 to 4 | Brothers and sisters in your clan, within 10 years of your age. Adults join your party. They share your late parents, who are added to your family tree. Their gear fits your start, as yours does: a beggar's robe for Beggar, a town notable's outfit for Trader and Merchant Venturer, a lord's gear for Vassal, King and Fleet Admiral, and simple gear in the other starts. Outside Vassal, King and Fleet Admiral starts, siblings under 18 wear simple clothes, or a beggar's robe in a Beggar start. At 14 the game itself gives them noble town clothes. |
| Holdings | Towns, Castles | Vanilla, 0 to 4 | Fiefs of your kingdom, next to your other fiefs. Only King and Vassal starts receive fiefs. Fewer than your start gives returns the rest to their previous owners. |
| Means | Gold | Vanilla, 0 to 250k | Replaces the gold your start type gives. |
| Means | Clan tier | Vanilla, 0 to 6 | Raises your clan tier through renown. Tiers below your start type's minimum are greyed out, with the reason. |

- "Vanilla" keeps what your start type gives. Leave every new option at Vanilla, off or 0 and you get exactly the game's own start.
- After character creation, a **Your start** window lists what was applied and anything that could not be.

## Saves

- The mod acts once, at the start of a new sandbox campaign. Heroes and fiefs it gives you are ordinary game data. It adds no data types to your save.
- You can add it to an existing campaign; it does nothing there.
- You can remove it later. The game may then warn that the save was made with a module that is no longer active.

## Known limits (beta)

- Family members come from your culture's lord templates. When none fits, a living lord of the right sex is copied and given a new face. If no lord of that sex exists at all, the member is skipped and the Your start window says how many.
- Family gear is set once, at the start. At 14 the game itself gives every young relative noble teen clothes for town wear, and at 18 it does not change their gear. In a culture from another mod without its own outfits, relatives get the game's default creation outfit, as a player of that culture does; in a Trader start without a town notable of their sex, simple creation gear. If no fitting outfit exists at all, a relative keeps the gear the game gave it, and the Your start window says how many.
- The game's marriage rules can refuse a spouse. The window then says so, and no children are added.
- Other mods that change the sandbox start may conflict.
- Texts are in English.

## Bug reports

The mod writes a small log file you can attach to a bug report. It shows nothing in game.

- **Where:** `Documents\Mount and Blade II Bannerlord\Logs\BetterSandboxStartOptions\`
  - One file per game session in which you started a sandbox campaign: `session-<date>-<time>-p<number>.log`.
  - The newest 5 files are kept. Each stops at 1 MB.
- **What it holds:** the mod's version, your active modules (ids and versions), the start type and the options you chose, what the start did (heroes created with their game-generated names, fiefs moved, companions), the lines of the Your start window, and any error with its technical details.
- **What it never holds:** your Windows user name and PC name, and the paths of your user folder, your Documents folder and the game folder. They are written as `<user>`, `<pc>`, `<profile>`, `<documents>` and `<game>`. A path elsewhere, for example on another drive, can still appear in an error's details.
- The game's own log (`C:\ProgramData\Mount and Blade II Bannerlord\logs\rgl_log_*.txt`) is not cleaned by this mod. Read it before you share it. If the mod cannot write its file, the reason appears only there, in a line that starts with `[BetterSandboxStartOptions]`.

To report a bug, attach the newest session log and say what you chose and what happened instead.

## Changes

See `CHANGELOG.md`.

## License

MIT. See `LICENSE`.
