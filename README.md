# game-bridge

[Local development](AGENTS.md) · [Suite documentation](https://github.com/hvtk-lab/hero-ai-contract/blob/main/docs/README.md) · [Shared changes](https://github.com/hvtk-lab/hero-ai-contract/blob/main/openspec/README.md)

For capture and reload changes, check [native social observations](https://github.com/hvtk-lab/hero-ai-contract/blob/main/openspec/specs/native-social-observations/spec.md) and [campaign continuity](https://github.com/hvtk-lab/hero-ai-contract/blob/main/openspec/specs/campaign-continuity/spec.md). Match the installed package to the [feature map](https://github.com/hvtk-lab/hero-ai-contract/blob/main/openspec/feature-map.md#capability-coverage) before interpreting observed behavior.

Heroes Have Souls runs through one BepInEx entry point, `Hvtk.Social.UI`. It loads the bridge for native observations and commands, then starts the sidecar host. The package includes all four assemblies, including Bridge Core. See [package installation](release/Install.txt) and [build checks](AGENTS.md#3-build-and-verification).

## Open the panel

Load a campaign and use **Alt+U** or **F10 → Heroes Have Souls → Open** with TKManager. If both fail, check [binding diagnostics](docs/native/binding-map.md#startup-compatibility) before changing hotkeys.

## Settings

Shortcut settings live in `BepInEx/config/io.github.hvtklab.hero-social-bridge.cfg`. The first upgrade imports SocialShortcut from Social UI or the legacy Bridge config. Alt+J becomes Alt+U to leave J for quests. Other bindings carry over. Change SocialHotkey and SocialModifier to rebind, or set SocialHotkey to None for manager-only access.

Under **F10 → Heroes Have Souls**, Social UI exposes six live simulation settings alongside the UI controls. ConflictLevel uses 1 (low), 2 (normal) or 3 (high). The other controls set the target interactions per hero per year, days between rounds, NPC sworn sibling limit, maximum romance age gap and annual decay percentage (0 disables decay). These settings are stored in the Social UI config (`[Simulation]`) and forwarded to the server through Bridge. A server without `PUT /api/v1/social/settings` keeps its own defaults and logs a compatibility warning in Bridge.

Advanced infra overrides are not config-file settings: set the `HVTK_PORT` (default `18420`), `HVTK_LAUNCHER_PATH` (default: auto-resolved `sidecar/bin/hero-ai-server.bat`) and `HVTK_DB_PATH` (default: the server's `%LOCALAPPDATA%\HVTKLab\hero-ai-server\data\memory.db`) OS environment variables, or put the same `KEY=VALUE` lines in `BepInEx/config/hvtk.env` (`#` comments allowed). OS variables win over the file. Restart the game after editing either. The old `[Bridge] Enabled`/`Port`, `[Campaign] ScenarioId`/`BranchId` and `[Ceremonies] SkipWeddingCeremony` config keys are no longer read; marriage always uses the native wedding mission sequence.

The Social UI language button changes the mod's language and saves the choice. Auto follows the in-game language setting for English, Simplified Chinese, Traditional Chinese, Japanese, and Korean. Select **Tiếng Việt** when playing with ToMeoCam on the English game setting. Existing journal entries with only stored text keep their original wording.

> Fan-made project. Not affiliated with, endorsed by, or sponsored by FreeWing. No game assets are distributed here.

See [developer probes](docs/native/devtools-ipc.md) for the optional Command Playground. See [Workshop releases](release/README.md) for build inputs, staging, and provenance verification.
