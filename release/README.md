# Workshop releases

The release workflow stages one asset per tag, for example `heroes-have-souls-0.2.0-beta01.zip` for the single **Heroes Have Souls** Workshop item. The ZIP contains `Plugins/` (`Hvtk.Bridge.Core.dll`, `Hvtk.Bridge.Plugin.dll`, `Hvtk.Social.UI.dll`, `Hvtk.Sidecar.Host.dll`), MODs loader metadata (`ModInfo.json`, `tkplugin.json`), the Kotlin sidecar distribution including its bundled Windows x64 Java 21 runtime (`sidecar/runtime/`), install instructions, and a manifest of the release ref, source commits, build inputs, and per-file SHA-256 hashes.

Follow the [suite runbook](https://github.com/hvtk-lab/game-companion/blob/main/docs/RELEASE_RUNBOOK.md) for release order. When changing pins, apply the [plugin version check](../AGENTS.md#2-boundary-invariants-game-bridge) before tagging.

## Runner setup

- Use a dedicated Windows x64 self-hosted release runner with the `hvtk-workshop-release` label. Keep it outside the pool used for PRs. Restrict access to the reviewed release workflow, or register a disposable runner only for an approved tag run. A label alone does not restrict access.
- Run `./release/Start-ReleaseRunner.ps1` locally to register and launch a disposable `--ephemeral` runner against an approved tag run.
- Create the `workshop-release` environment and restrict deployment and creation of `v*` tags to repository admins. Configure runner access before creating a release tag.
- Install the .NET SDK pinned in [inputs.json](inputs.json), PowerShell 7.2+ and GitHub CLI with support for attestation verification. Building the package no longer requires Java or Gradle. Install the locked game build, BepInEx IL2CPP and TKUIKit from approved sources, generate the IL2CPP references, then set `HVTK_GAME_ROOT` to that installation. The build checks reference hashes and keeps the game, interop, and TKUIKit files out of the ZIP.
- Update the lock file through review when changing upstream releases, supported game inputs, or toolchains. Players use the bundled `sidecar/runtime` Java 21 runtime and their own BepInEx/TKUIKit installation.

## Upstream inputs

Both PR CI and the release job run Get-WorkshopInputs.ps1 with a fresh directory. GitHub CLI checks each ZIP against the producing repository, publish.yml, tag and commit before Expand-WorkshopInputs.ps1 checks both SHA-256 values and extracts the files. Only the download step needs GH_TOKEN. The Bridge tests receive fixtures/v1 via ContractFixtures. Local dotnet test still defaults to the sibling Contract checkout.

When upgrading either release, review its version, commit and ZIP digest together. Confirm the Server bundles the pinned Contract JVM modules. All three repositories use the same LICENSE at these revisions. Check this again on upgrades and package distinct notices if needed. The Workshop ZIP ships `sidecar/bin/hero-ai-server.bat`, `sidecar/lib/*.jar`, and `sidecar/runtime/` (including `runtime/legal/`).

## Stage a release

Use the [shared tag format](https://github.com/hvtk-lab/.github/blob/main/VERSIONING.md). The [Workshop workflow](../.github/workflows/workshop-release.yml) stages a draft and sets the prerelease flag for suffixed tags.

Create a new tag on a reviewed `main` commit. The tag validates the source, then Actions verifies both upstream releases, runs Bridge tests, builds the plugins and attests the exact Workshop ZIP. A GitHub-hosted job verifies the signing workflow, tag ref, commit, and ZIP contents before attaching that ZIP to a draft GitHub Release.

Release credentials and Steam upload remain separate. After reviewing the draft, put its exact ZIP in the Workshop item through the supported upload process. Keep its bytes unchanged. If an upload attempt creates an incomplete draft, inspect it before retrying. The workflow never replaces an existing release asset.

## Verify the download

Download `heroes-have-souls-0.2.0-alpha01.zip` from the GitHub Release and run these commands from the tagged source checkout. Use the full SHA of the reviewed release commit.

```powershell
$ref = 'refs/tags/v0.2.0-alpha01'
$commit = '<reviewed release commit SHA>'
gh attestation verify ./heroes-have-souls-0.2.0-alpha01.zip --repo hvtk-lab/game-bridge `
  --signer-workflow hvtk-lab/game-bridge/.github/workflows/workshop-release.yml `
  --source-ref $ref --source-digest $commit
./release/Test-Workshop.ps1 -Package ./heroes-have-souls-0.2.0-alpha01.zip -SourceRef $ref -SourceCommit $commit -SmokeTest
```

Verify the ZIP before upload and repeat the same commands on the ZIP downloaded through Steam. For an unpacked copy, pass `-SteamContentDirectory <directory>` to compare the unpacked files against the verified ZIP. The [clean install and update test](https://linear.app/neronguyen/issue/HVTK-15/verify-workshop-clean-install-and-update-on-windows) covers the supported Steam installation flow.
