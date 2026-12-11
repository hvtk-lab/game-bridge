# game-bridge

C# BepInEx plugins for Heroes' Vow: Three Kingdoms and the local AI server.

- **Bridge** (`Hvtk.Bridge.Plugin.dll` and `Hvtk.Bridge.Core.dll`) handles game data, campaign sync, and native commands. Player choices stay pending when Social UI is absent.
- **Social UI** (`Hvtk.Social.UI.dll`) depends on Bridge and TKUIKit. It provides in-game lookup, the journal, and choice popups. The default shortcut is Alt+J.

Build either project in Release with `-p:GameRoot=<path-to-game>` pointing to a game installation with BepInEx IL2CPP and generated interop. The Social UI project also builds Bridge. Install the selected DLLs in the BepInEx plugins directory. Shortcut settings live in `BepInEx/config/io.github.hvtklab.hero-social-ui.cfg`. On the first load, missing shortcut settings are seeded from the legacy Bridge config if present.

> Fan-made project. Not affiliated with, endorsed by, or sponsored by FreeWing. No game assets are distributed here.
