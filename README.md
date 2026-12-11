# game-bridge

C# BepInEx plugins for Heroes' Vow: Three Kingdoms and the local AI server.

- **Bridge** (`Hvtk.Bridge.Plugin.dll` and `Hvtk.Bridge.Core.dll`) handles game data, campaign sync, and native commands. Player choices stay pending when Social UI is absent.
- **Social UI** (`Hvtk.Social.UI.dll`) depends on Bridge and TKUIKit. It provides in-game lookup, the journal, and choice popups. The default shortcut is Alt+J.

Build either project in Release with `-p:GameRoot=<path-to-game>` pointing to a game installation with BepInEx IL2CPP and generated interop. The Social UI project also builds Bridge. Install the selected DLLs in the BepInEx plugins directory. Shortcut settings live in `BepInEx/config/io.github.hvtklab.hero-social-ui.cfg`. On the first load, missing shortcut settings are seeded from the legacy Bridge config if present.

The Social UI language button changes the mod's language and saves the choice. Auto follows the in-game language setting for English, Simplified Chinese, Traditional Chinese, Japanese, and Korean. Select **Tiếng Việt** when playing with ToMeoCam on the English game setting. Existing journal entries with only stored text keep their original wording.

> Fan-made project. Not affiliated with, endorsed by, or sponsored by FreeWing. No game assets are distributed here.

See [Workshop releases](release/README.md) for build inputs, staging, and provenance verification.
