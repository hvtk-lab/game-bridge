# Agent Instructions — `game-bridge`

*Repository-specific instructions for `hvtk-lab/game-bridge` only.*

## 1. Start here

[Local overview](README.md) · [Constitution](https://github.com/hvtk-lab/.github/blob/main/CONSTITUTION.md) · [Workflow](https://github.com/hvtk-lab/.github/blob/main/WORKFLOW.md) · [Documentation ownership](https://github.com/hvtk-lab/.github/blob/main/DOCUMENTATION.md)

For shared Hero AI work, read the [OpenSpec guide](https://github.com/hvtk-lab/hero-ai-contract/blob/main/openspec/README.md) and run `openspec context` here. Confirm the `hero-ai` store points to the intended `hero-ai-contract` checkout and check its branch before writing. Run `openspec list` here. Keep plans and specs in the shared store. Follow the relevant Handoff and declared paths. Check the current checkout for unrelated work. Use the existing installation and player profile.

[Native verification](docs/native/relationship-verification.md) · [Developer IPC](docs/native/devtools-ipc.md) · [Workshop packaging](release/README.md)

## 2. Boundary Invariants (`game-bridge`)
- **`Hvtk.Bridge.Core`** must stay pure C# (`net6.0`, organized into `Wire/`, `Sync/`, `Sidecar/`) with zero Unity, BepInEx, Harmony, IL2CPP, or TKUIKit dependencies.
- **`Hvtk.Bridge.Plugin/Interop/`** is the sole Anti-Corruption Layer allowed to reference obfuscated 11-letter IL2CPP identifiers (`\b[A-Z]{11}\b`) or `Assembly-CSharp.dll` internals; `Capture/`, `Commands/`, and `Lifecycle/` stay clean and one-way.
- **`Hvtk.Social.UI`** is the single `[BepInPlugin]` entry-point (so TKManager F10 displays one version) and bootstraps **`Hvtk.Sidecar.Host`** and **`Hvtk.Bridge.Plugin`** (`Social.UI` talks to Bridge only through `SocialSession` / `Plugin.ActiveSocialSession`, with zero `Assembly-CSharp.dll` dependency).
- **Thin Bridge Boundary**: keep `game-bridge` limited to IL2CPP interop, sidecar supervision, async HTTP transport, and thin UI/locale rendering of `hero-ai-contract` DTOs. Put all new domain rules, scoring, filtering, ranking, and view-model aggregation in `hero-ai-server`, and wire shapes/shared vocabulary in `hero-ai-contract`.
- Keep BepInEx plugin GUIDs, wire JSON (`fixtures/v1`), and Steam Workshop packaging free of test/Roslyn assemblies; all boundaries are enforced by Roslyn + `.csproj` XML tests in `tests/Hvtk.Bridge.Tests/Architecture/`.
- **Worksheet-first for native social bonds**: follow the [tracked verification protocol](docs/native/relationship-verification.md#guardrail-rule-worksheet-first) before editing or testing a native bond display fix. Record the control and affected pairs in both directions, distinguishing absent from zero. Resolve unknown storage with a dump or decompile before mutation.
- **Plugin version bumps ride release-pin changes only**: a PR that touches `release/inputs.json` (server/contract pins) must bump `VersionPrefix` in `src/Hvtk.Social.UI/Hvtk.Social.UI.csproj` in the same PR (patch for pin updates, minor when the stacked bridge changes are substantial). Changes under `src/**` alone do not bump: `release/Build-Workshop.ps1` overrides the version from the Workshop tag at publish time and Cecil-verifies the attribute, so the tag must be ≥ the in-repo default. Run `./release/Check-VersionBump.ps1 -BaseRef origin/main` on the proposed commits. The [test workflow](.github/workflows/test.yml) checks published fixtures and does not invoke this guard. Never leave the default at `0.0.0`.

## 3. Build and verification

Use .NET SDK 10 and a sibling `hero-ai-contract` checkout for local fixtures. For packaging use the [locked inputs](release/inputs.json).
```powershell
dotnet test tests/Hvtk.Bridge.Tests/Hvtk.Bridge.Tests.csproj
```
When `$env:HVTK_GAME_ROOT` points to a local BepInEx IL2CPP game install, also verify the three game-facing projects compile cleanly:
```powershell
dotnet build src/Hvtk.Bridge.Plugin/Hvtk.Bridge.Plugin.csproj
dotnet build src/Hvtk.Sidecar.Host/Hvtk.Sidecar.Host.csproj
dotnet build src/Hvtk.Social.UI/Hvtk.Social.UI.csproj
```

## 4. Native Inspection & Decompile Tools
When investigating obfuscated IL2CPP types or verifying native behavior before writing interop code, use the local CLI tools in `PATH` against `$env:HVTK_GAME_ROOT`:
- **`ilspycmd` (fast signatures & stubs only):** inspect `"$env:HVTK_GAME_ROOT\BepInEx\interop\Assembly-CSharp.dll"` for type, field, and method signatures (BepInEx interop DLLs contain IL2CPP wrapper stubs, not real game method bodies):
  ```powershell
  ilspycmd --disable-updatecheck -t <TypeName> "$env:HVTK_GAME_ROOT\BepInEx\interop\Assembly-CSharp.dll"
  ```
- **`cpp2il` (real method bodies):** recover actual game logic from `"$env:HVTK_GAME_ROOT"` (`GameAssembly.dll` + `global-metadata.dat`) with `--output-as dll_il_recovery` (then inspect the recovered `Assembly-CSharp.dll` via `ilspycmd`) or `--output-as isil`:
  ```powershell
  cpp2il --game-path "$env:HVTK_GAME_ROOT" --output-as dll_il_recovery --output-to "$env:TEMP\hvtk-cpp2il"
  ```
- **Hygiene:** always write decompile outputs to `$env:TEMP` or scratch outside the repo; never commit decompiled game assemblies, ISIL dumps, or raw metadata. Record only curated findings and build-specific symbols under `docs/native/investigations/`.
