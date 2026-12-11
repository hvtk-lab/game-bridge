# Workshop releases

The release workflow stages one asset named `hvtk-workshop.zip` for the single **Tình Nghĩa Giang Hồ** Workshop item. The ZIP contains the Bridge and Social UI DLLs, the Kotlin sidecar distribution, install instructions, and a manifest of the release ref, source commits, build inputs, and per-file SHA-256 hashes.

## Runner setup

- Use a dedicated Windows x64 self-hosted release runner with the `hvtk-workshop-release` label. Keep it outside the pool used for PRs. Restrict access to the reviewed release workflow, or register a disposable runner only for an approved tag run. A label alone does not restrict access.
- Create the `workshop-release` environment and restrict deployment and creation of `workshop-v*` tags to maintainers. Configure runner access before creating a release tag.
- Install the .NET SDK and Eclipse Temurin JDK pinned in [inputs.json](inputs.json), and set `JAVA_HOME` for the runner account. Install the locked game build, BepInEx IL2CPP and TKUIKit from approved sources, generate the IL2CPP references, then set `HVTK_GAME_ROOT` to that installation. The build checks reference hashes and keeps the game, interop, and TKUIKit files out of the ZIP.
- Update the lock file through review when changing checked-out dependencies, supported game inputs, or toolchains. Players use an external Java 21 runtime and their own BepInEx/TKUIKit installation.

## Stage a release

Create a new `workshop-vX.Y.Z` tag on a reviewed `main` commit. The tag validates the source, then Actions runs Bridge and server tests, builds both components, and attests the exact ZIP. A GitHub-hosted job verifies the signing workflow, tag ref, commit, and ZIP contents before attaching that ZIP to a draft GitHub Release.

Release credentials and Steam upload remain separate. After reviewing the draft, put its exact ZIP in the Workshop item through the supported upload process. Keep its bytes unchanged. If an upload attempt creates an incomplete draft, inspect it before retrying. The workflow never replaces an existing release asset.

## Verify the download

Download `hvtk-workshop.zip` from the GitHub Release and run these commands from the tagged source checkout. Use the full SHA of the reviewed release commit.

```powershell
$ref = 'refs/tags/workshop-vX.Y.Z'
$commit = '<reviewed release commit SHA>'
gh attestation verify ./hvtk-workshop.zip --repo hvtk-lab/game-bridge `
  --signer-workflow hvtk-lab/game-bridge/.github/workflows/workshop-release.yml `
  --source-ref $ref --source-digest $commit
./release/Test-Workshop.ps1 -Package ./hvtk-workshop.zip -SourceRef $ref -SourceCommit $commit
```

Verify the ZIP before upload and repeat the same commands on the ZIP downloaded through Steam. For an unpacked copy, pass `-SteamContentDirectory <directory>` to compare the unpacked files against the verified ZIP. The [clean install and update test](https://linear.app/neronguyen/issue/HVTK-15/verify-workshop-clean-install-and-update-on-windows) covers the supported Steam installation flow.
