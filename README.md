# game-bridge

C# BepInEx plugins for Heroes' Vow: Three Kingdoms and the local AI server.

- **Bridge** (`Hvtk.Bridge.Plugin.dll` and `Hvtk.Bridge.Core.dll`) handles game data, campaign sync, and native commands. Player choices stay pending when Social UI is absent.
- **Social UI** (`Hvtk.Social.UI.dll`) depends on Bridge and TKUIKit. It provides in-game lookup, the journal, and choice popups. Open it with **Alt+U** or, with TKManager enabled, **F10 → Heroes Have Souls → Open** in a campaign.

Build either project in Release with `-p:GameRoot=<path-to-game>` pointing to a game installation with BepInEx IL2CPP and generated interop. The Social UI project also builds Bridge. Install the selected DLLs in the BepInEx plugins directory. Shortcut settings live in `BepInEx/config/io.github.hvtklab.hero-social-ui.cfg`. The first upgrade imports SocialShortcut from Social UI or the legacy Bridge config. Alt+J becomes Alt+U to leave J for quests. Other bindings carry over. Change SocialHotkey and SocialModifier to rebind, or set SocialHotkey to None for manager-only access.

Under **F10 → Heroes Have Souls**, Bridge exposes six live simulation settings. ConflictLevel uses 1 (low), 2 (normal) or 3 (high). The other controls set the target interactions per hero per year, days between rounds, NPC sworn sibling limit, maximum romance age gap and annual decay percentage (0 disables decay). These settings are stored in the Bridge config and work independently of Social UI. A server without `PUT /api/v1/social/settings` keeps its own defaults and logs a compatibility warning in Bridge.

TKManager also exposes Social UI controls. Bridge reads optional developer overrides at startup from `BepInEx/config/io.github.hvtklab.hero-social-bridge.cfg` without listing them in F10. Existing `[Bridge]` keys `Enabled` and `Port` and `[Campaign]` keys `ScenarioId` and `BranchId` still work. Restart the game after editing them.

The Social UI language button changes the mod's language and saves the choice. Auto follows the in-game language setting for English, Simplified Chinese, Traditional Chinese, Japanese, and Korean. Select **Tiếng Việt** when playing with ToMeoCam on the English game setting. Existing journal entries with only stored text keep their original wording.

> Fan-made project. Not affiliated with, endorsed by, or sponsored by FreeWing. No game assets are distributed here.

See [Workshop releases](release/README.md) for build inputs, staging, and provenance verification.
