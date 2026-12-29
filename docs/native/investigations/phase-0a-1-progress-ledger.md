# Phase 0A.1 progress and evidence ledger

Last updated: 2026-12-29. Status: **in progress**; do not treat unchecked controls as completed. The authoritative scope is [the investigation plan](phase-0a-1-household-and-kinship.md); K1–K15 observations and qualifications are in [findings](phase-0a-1-household-and-kinship-findings.md).

## Resume point & clean workspace state

- **Consolidated evidence package (outside git):** `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\` (`102.9 MB` total: `tests/`, `patches/`, `traces/`, `saves/`, `README.md`).
- **Cleaned redundant pollution (~4.25 GB reclaimed):** Removed `%TEMP%\hvtk-phase0a-27142855` (duplicate `game/` copy + ISIL dump + scratch worktree), `%TEMP%\hvtk-phase0a1-27142855` (scratch bridge worktree + probe builds), old fragmented `phase0a1-evidence-27142855`, and `%USERPROFILE%\AppData\LocalLow\HvtkTest` (unmodded Unity profile). All 4 repo worktrees are clean.
- **How remaining in-game tests run:** Directly in the real Steam game installation (preserving `TKUIKit`, `HVTK`, and `Swift Bonds`), writing trial checkpoints only to **unused high slots (11–15)** while original Steam `Save3.dat` / `Save4.dat` remain backed up in `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\saves\`. For any native-only / repair-off check, temporarily move the single plugin DLL out of `BepInEx\plugins` and move it back afterward.

## Coverage — Offline Verified vs Remaining In-Game Only

| Control | Verified evidence (K1–K15) | Still requires live in-game test (cannot verify offline) |
|---|---|---|
| H1 | K3–K4 signals; K8 spouse/child retainer rows; **K15 ISIL proves** `AEGOGDEFHJD` never reads `0x21c` and explains why `HeroInterop`'s `4/家将/3/0/0/` returned `false`. | **In-game #1:** Invite one unrelated, non-sworn, non-spouse free officer to confirm what label the UI (**Retainer Info → Relations** & **Connections**) displays for retainer-only service. |
| H2 | K9 free officer ineligible; K12 level-4 disabled with low social will; K13 dispatched level-4 same-faction refusal. | **In-game #2 (paired with #1):** Observe an accepted level-3+ free officer invitation (or level-5 same-faction invitation) to confirm stock acceptance behavior. |
| Primary (Cao Cao ↔ Xun Yu) | K10 mod-assisted oath + retainer overlap + reload; K11 dismissal, same-visit re-entry, reload, native rewind; K13 cancelled stock oath. | **In-game #3:** Confirm stock **Swear Brotherhood** (not Swift Bonds) from Guandu slot 3 (saved to slot 12), check immediately whether stock oath auto-adds him to retainers, advance 1 day (T3), and compare repair-off vs repair-on reload (T5–T6). |
| H9 | K2 native unpaid-salary path (`-5` favor for `< level 5`); K10 score jump on source switch. | **In-game #4:** Fork a matched service vs no-service pair across 1 month / quarter boundary to measure native favor & loyalty deltas. |
| H3 / H4 / H6 / H7 / H8 | K1 full catalogue audit; K3/K4/K8 controls; **K15 identifies** runtime `COAEICEFHJA` family fields (`GFLAPCGOHMM`, `PPGAGIAPNOE`, `DLPNFPNPEHG`, `FBEGOHJCMHH`) for A9. | Optional spot-checks if saves permit: unmarried romance/spouse invite (H3), fellow-retainer check (H6), captivity/head-death succession (H7), and generated child/custom hero runtime read (H8). |
| §6 / A10 Rewind | K6–K7 baseline rewind + **K14 (`Phase0APendingRewindTest`)** nonempty pending commands & memories (exposed `rewound-after` vs `fresh-after` reconciler divergence). | Covered offline; only live transport + household wire replay waits on Phase 0B wire additions. |

## Work log

- **K1–K13:** Static catalogue audit, native ISIL traces, isolated checkpoints, Guandu oath/retainer overlap, dismissal/re-entry, native rewind, and June 19 level-4 refusal (see [findings](phase-0a-1-household-and-kinship-findings.md)).
- **K14 (2026-12-29):** Verified `Phase0APendingRewindTest` JUnit XML — confirmed rollback of `future`/`backdated-future` memories and `future-pending`, un-acking of `early-applied-late`, and captured `rewound-after` vs `fresh-after` `special_relation` divergence under pending `set_relation` commands.
- **K15 (2026-12-29):** Verified `COAEICEFHJA.AEGOGDEFHJD` (blood/family-only, never reads `0x21c`, plus 2-arg mother-check bug and 4 runtime family fields), `CNEEFPNMABM.IIJNIENKJOF` (`ICOAFCDEMMP.Other (100)` vs `Hero (9)` root cause for K3/K4 `false` probes), and `FDJBDOAONLG` (`public static class`).
- **Workspace cleanup (2026-12-29):** Consolidated private evidence into `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\` (`102.9 MB`), pruned/removed all 3 temp git worktrees, deleted `%TEMP%\hvtk-phase0a*` and `LocalLow\HvtkTest` (~4.25 GB reclaimed), and updated plan §3 hygiene rules.
