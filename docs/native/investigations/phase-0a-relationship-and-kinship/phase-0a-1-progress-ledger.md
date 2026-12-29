# Phase 0A.1 progress and evidence ledger

Last updated: 2026-12-29. Status: **ready for Phase 0B handoff** (all A1–A10 decisions have verified evidence or explicitly bounded unknowns). The authoritative scope is [the investigation plan](phase-0a-1-household-and-kinship.md); K1–K18 observations and qualifications are in [findings](phase-0a-1-household-and-kinship-findings.md).

## Resume point & clean workspace state

- **Consolidated evidence package (outside git):** `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\` (`102.9 MB` total: `tests/`, `patches/`, `traces/`, `saves/`, `README.md`).
- **Cleaned redundant pollution (~4.25 GB reclaimed):** Removed `%TEMP%\hvtk-phase0a-27142855` (duplicate `game/` copy + ISIL dump + scratch worktree), `%TEMP%\hvtk-phase0a1-27142855` (scratch bridge worktree + probe builds), old fragmented `phase0a1-evidence-27142855`, and `%USERPROFILE%\AppData\LocalLow\HvtkTest` (unmodded Unity profile). All 4 repo worktrees are clean.
- **How remaining in-game tests run:** Directly in the real Steam game installation (preserving `TKUIKit`, `HVTK`, and `Swift Bonds`), writing trial checkpoints only to **unused high slots (11–15)** while original Steam `Save3.dat` / `Save4.dat` remain backed up in `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\saves\`. For any native-only / repair-off check, temporarily move the single plugin DLL out of `BepInEx\plugins` and move it back afterward.

## Coverage — Offline Verified vs Remaining In-Game Only

| Control | Verified evidence (K1–K15) | Still requires live in-game test (cannot verify offline) |
|---|---|---|
| H1 | K3–K4 signals; K8 spouse/child retainer rows; **K15 ISIL** (`AEGOGDEFHJD` never reads `0x21c`); **K16 Steam Test 1** (`Xu Shu` retainer-only displays `Good Friend(3)` / `Friend`, `mapped['Relative']` unchanged `14 → 14`). | **Closed.** |
| H2 | K9 free officer ineligible; K12 level-4 disabled with low social will; K13 dispatched level-4 same-faction refusal; **K16 Steam Test 1** accepted free-officer invitation (`Xu Shu`). | **Closed** for free-officer acceptance & level-4 same-faction refusal (level-5 same-faction non-sworn remains optional). |
| Primary (Cao Cao ↔ Xun Yu) | K10 mod-assisted oath + overlap + reload; K11 dismissal, re-entry, reload, native rewind; K13 cancelled stock oath; **K17 Steam Test 2** confirmed **stock Swear Brotherhood** auto-adds `Xun Yu` to Cao Cao's personal retainer roster alongside `Sworn(5)` / `Sworn Bond 822` and persists across 4 day ticks (`74467 → 74471`). | Only 1 matched **repair-off vs repair-on reload** (T5–T6) on the stock-oath save remains if needed. |
| H9 | K2 native unpaid-salary path (`-5` favor for `< level 5`); **K18 Steam Test 3** 3-month / quarter-boundary comparison (`Xu Shu` in-household `+38` Friendship, `WJ10764` `+42` Love vs dismissed `Xun Yu` `+0` and non-retainers `+1`; Respect/Gratitude/Approval/Loyalty `+0`). | **Closed for Phase 0B gating** (do not stack synthetic household favor/loyalty buffs; pure native-only causal isolation deferred if buffs are ever proposed). |
| H3 / H4 / H6 / H7 / H8 | K1 full catalogue audit; K3/K4/K8 controls; **K15 identifies** runtime `COAEICEFHJA` family fields (`GFLAPCGOHMM`, `PPGAGIAPNOE`, `DLPNFPNPEHG`, `FBEGOHJCMHH`) for A9. | Optional spot-checks if saves permit: unmarried romance/spouse invite (H3), fellow-retainer check (H6), captivity/head-death succession (H7), and generated child/custom hero runtime read (H8). |
| §6 / A10 Rewind | K6–K7 baseline rewind + **K14 (`Phase0APendingRewindTest`)** nonempty pending commands & memories (exposed `rewound-after` vs `fresh-after` reconciler divergence). | Covered offline; only live transport + household wire replay waits on Phase 0B wire additions. |

## Work log

- **K1–K13:** Static catalogue audit, native ISIL traces, isolated checkpoints, Guandu oath/retainer overlap, dismissal/re-entry, native rewind, and June 19 level-4 refusal (see [findings](phase-0a-1-household-and-kinship-findings.md)).
- **K14 (2026-12-29):** Verified `Phase0APendingRewindTest` JUnit XML — confirmed rollback of `future`/`backdated-future` memories and `future-pending`, un-acking of `early-applied-late`, and captured `rewound-after` vs `fresh-after` `special_relation` divergence under pending `set_relation` commands.
- **K15 (2026-12-29):** Verified `COAEICEFHJA.AEGOGDEFHJD` (blood/family-only, never reads `0x21c`, plus 2-arg mother-check bug and 4 runtime family fields), `CNEEFPNMABM.IIJNIENKJOF` (`ICOAFCDEMMP.Other (100)` vs `Hero (9)` root cause for K3/K4 `false` probes), and `FDJBDOAONLG` (`public static class`).
- **K16–K17 (2026-12-29):** Real Steam Guandu Test 1 (`Xu Shu` unrelated retainer-only → `Good Friend(3)` / `Friend`, `mapped['Relative']` unchanged `14 → 14`, closes **H1 / A8**) and Test 2 (stock `Cao Cao ↔ Xun Yu` Swear Brotherhood → auto-added to personal retainer roster alongside `Sworn(5)` / `Sworn Bond 822`, persisted 4 day ticks `74467 → 74471`). Screenshots and `LogOutput.log` archived in `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\`.
- **K18 (2026-12-29):** Real Steam Guandu Test 3 (3-month / quarter-boundary `gameDay=74463 → 74559`): confirmed multi-month dismissal persistence for `Xun Yu` (`Sworn(5)` `822` `+0`, absent from `Reassign`) and observed `+38` Friendship for in-household `Xu Shu` (`+42` for `WJ10764`) vs `+0`/`+1` for non-retainers (`Respect`/`Gratitude`/`Approval`/`Loyalty` all `+0`). **Phase 0A.1 ready for Phase 0B design.**
- **Workspace cleanup (2026-12-29):** Consolidated private evidence into `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\` (`102.9 MB`), pruned/removed all 3 temp git worktrees, deleted `%TEMP%\hvtk-phase0a*` and `LocalLow\HvtkTest` (~4.25 GB reclaimed), and updated plan §3 hygiene rules.
