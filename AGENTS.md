# Agent Instructions — `game-bridge`

*Repository-specific instructions for `hvtk-lab/game-bridge` only.*

## 1. Governance & Context
1. **Org Constitution & Workflow**: `hvtk-lab/.github` ([`CONSTITUTION.md`](../.github/CONSTITUTION.md), [`WORKFLOW.md`](../.github/WORKFLOW.md))
2. **Hero AI Architecture & Feature Map**: [`hero-ai-contract/docs/README.md`](../hero-ai-contract/docs/README.md)
3. **Workshop Release Process**: [`release/README.md`](release/README.md)

## 2. Boundary Invariants (`game-bridge`)
- **`Hvtk.Bridge.Core`** must stay pure C# (`net6.0`, organized into `Wire/`, `Sync/`, `Sidecar/`) with zero Unity, BepInEx, Harmony, IL2CPP, or TKUIKit dependencies.
- **`Hvtk.Bridge.Plugin/Interop/`** is the sole Anti-Corruption Layer allowed to reference obfuscated 11-letter IL2CPP identifiers (`\b[A-Z]{11}\b`) or `Assembly-CSharp.dll` internals; `Capture/`, `Commands/`, and `Lifecycle/` stay clean and one-way.
- **`Hvtk.Social.UI`** is the single `[BepInPlugin]` entry-point (so TKManager F10 displays one version) and bootstraps **`Hvtk.Sidecar.Host`** and **`Hvtk.Bridge.Plugin`** (`Social.UI` talks to Bridge only through `SocialSession` / `Plugin.ActiveSocialSession`, with zero `Assembly-CSharp.dll` dependency).
- **Thin Bridge Boundary**: keep `game-bridge` limited to IL2CPP interop, sidecar supervision, async HTTP transport, and thin UI/locale rendering of `hero-ai-contract` DTOs. Put all new domain rules, scoring, filtering, ranking, and view-model aggregation in `hero-ai-server`, and wire shapes/shared vocabulary in `hero-ai-contract`.
- Keep BepInEx plugin GUIDs, wire JSON (`fixtures/v1`), and Steam Workshop packaging free of test/Roslyn assemblies; all boundaries are enforced by Roslyn + `.csproj` XML tests in `tests/Hvtk.Bridge.Tests/Architecture/`.
- **Worksheet-first for native social bonds**: before any code edit or install/test cycle aimed at a native bond/relation display bug, fill the worksheet in [`../native-social-worksheet.md`](../native-social-worksheet.md) (companion to `../native-social-research.md`) for a native-recognized control pair **and** the mod pair, both directions separately, with absent-vs-zero kept distinct. If the storage row is `?`, the next action is dump/decompile — never a mutation guess (Brother stage, favor raise, level entry, bonded value). One named hypothesis per install cycle, with the dump that would falsify it. This rule exists because the NPC sworn duplicate burned ~7 install cycles on exactly those guesses before the tier-definition difference was traced.
- **Plugin version bumps ride release-pin changes only**: a PR that touches `release/inputs.json` (server/contract pins) must bump `VersionPrefix` in `src/Hvtk.Social.UI/Hvtk.Social.UI.csproj` in the same PR (patch for pin updates, minor when the stacked bridge changes are substantial). Changes under `src/**` alone do not bump: `release/Build-Workshop.ps1` overrides the version from the Workshop tag at publish time and Cecil-verifies the attribute, so the tag must be ≥ the in-repo default. CI enforces the pin-gated bump via `release/Check-VersionBump.ps1` (Bridge contract tests workflow); never leave the default at `0.0.0`.

## 3. Build & Verification Commands
```powershell
dotnet test tests/Hvtk.Bridge.Tests/Hvtk.Bridge.Tests.csproj
```
When `$env:HVTK_GAME_ROOT` points to a local BepInEx IL2CPP game install, also verify all 3 plugins compile cleanly:
```powershell
dotnet build src/Hvtk.Bridge.Plugin/Hvtk.Bridge.Plugin.csproj
dotnet build src/Hvtk.Sidecar.Host/Hvtk.Sidecar.Host.csproj
dotnet build src/Hvtk.Social.UI/Hvtk.Social.UI.csproj
```
