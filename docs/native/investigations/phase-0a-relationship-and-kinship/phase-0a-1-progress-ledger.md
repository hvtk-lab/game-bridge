# Phase 0A.1 progress and evidence ledger

Last updated: 2026-12-30. Status: **ready for Phase 0B handoff** (all A1–A10 decisions have verified evidence or explicitly bounded unknowns). The authoritative scope is [the investigation plan](phase-0a-1-household-and-kinship.md); K1–K19 observations and qualifications are in [findings](phase-0a-1-household-and-kinship-findings.md).

## Resume point & clean workspace state

- **Private archive** at `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\` includes screenshots for Tests 1–3, Steam logs, replay sources, K14 XML, patches and backups. The larger earlier K14 input and K15 ISIL are absent.
- **Cleaned redundant pollution (~4.25 GB reclaimed):** Removed `%TEMP%\hvtk-phase0a-27142855` (duplicate `game/` copy + ISIL dump + scratch worktree), `%TEMP%\hvtk-phase0a1-27142855` (scratch bridge worktree + probe builds), old fragmented `phase0a1-evidence-27142855`, and `%USERPROFILE%\AppData\LocalLow\HvtkTest` (unmodded Unity profile). All 4 repo worktrees are clean.
- **Further checks** use the current checkout, Steam installation and existing profile. Preserve mods, back up saves and use confirmed empty slots. Record the actual plugin list and leave unmatched comparisons open.

## Coverage and remaining checks

| Control | Recorded evidence (K1–K19) | Remaining checks |
|---|---|---|
| H1 | K15 reports no household read in the scored resolver. K16 shows an unrelated retainer displayed as Good Friend. | Covered for Xu Shu. Verify resolved targets and mother-only behavior separately. |
| H2 | K9 free officer ineligible; K12 level-4 disabled with low social will; K13 dispatched level-4 same-faction refusal; **K16 Steam Test 1** accepted free-officer invitation (`Xu Shu`). | **Closed** for free-officer acceptance & level-4 same-faction refusal (level-5 same-faction non-sworn remains optional). |
| Primary (Cao Cao ↔ Xun Yu) | K10 mod-assisted oath + overlap + reload; K11 dismissal, re-entry, reload, native rewind; K13 cancelled stock oath; **K17 Steam Test 2** confirmed **stock Swear Brotherhood** in this run added `Xun Yu` to Cao Cao's personal retainer roster alongside `Sworn(5)` / `Sworn Bond 822` with sworn stage sampled through day four (`74467 → 74471`). | Only 1 matched **repair-off vs repair-on reload** (T5–T6) on the stock-oath save remains if needed. |
| H2 / H7 | [K19](phase-0a-1-household-and-kinship-findings.md#k19--zheng-hun-and-the-zheng-clan-of-xingyang) shows a level-4 refusal, then a sworn connection and player roster entry for the Zheng Family Head. | Original leadership, membership and appointment require separate sources when implementing those features. |
| H9 | K2 traces a missed-payment penalty. K18 records different gains with live sync and three monthly processing boundaries. | Avoid synthetic gains. Causality and loyalty effects remain open. |
| H3 / H4 / H6 / H7 / H8 | K1 full catalogue audit; K3/K4/K8 controls; **K15 identifies** runtime `COAEICEFHJA` family fields (`GFLAPCGOHMM`, `PPGAGIAPNOE`, `DLPNFPNPEHG`, `FBEGOHJCMHH`) for A9. | Optional spot-checks if saves permit: unmarried romance/spouse invite (H3), fellow-retainer check (H6), captivity/head-death succession (H7), and generated child/custom hero runtime read (H8). |
| §6 / A10 Rewind | K6–K7 baseline rewind + **K14 (`Phase0APendingRewindTest`)** nonempty pending commands & memories (exposed `rewound-after` vs `fresh-after` reconciler divergence). | XML records the divergence. Restore reproducible fixture coverage before claiming replay parity. Household transport remains open. |

## Work log

- **K1–K13:** Static catalogue audit, native ISIL traces, isolated checkpoints, Guandu oath/retainer overlap, dismissal/re-entry, native rewind, and June 19 level-4 refusal (see [findings](phase-0a-1-household-and-kinship-findings.md)).
- **K14 (2026-12-29):** Verified `Phase0APendingRewindTest` JUnit XML — confirmed rollback of `future`/`backdated-future` memories and `future-pending`, un-acking of `early-applied-late`, and captured `rewound-after` vs `fresh-after` `special_relation` divergence under pending `set_relation` commands.
- **K15 (2026-12-29)** recorded runtime family fields, an apparent mother-only guard omission and a target-resolution issue. See the findings for controls before changing any probes.
- **K16–K17 (2026-12-29):** Real Steam Guandu Test 1 (`Xu Shu` unrelated retainer-only → `Good Friend(3)` / `Friend`, `mapped['Relative']` unchanged `14 → 14`, H1 / A8 sample) and Test 2 (stock `Cao Cao ↔ Xun Yu` Swear Brotherhood → auto-added to personal retainer roster alongside `Sworn(5)` / `Sworn Bond 822`, sworn stage sampled through day four `74467 → 74471`). Screenshots and `LogOutput.log` archived in `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\`.
- **K18 (2026-12-29)** shows Xun Yu absent from the final roster with Sworn 822 and Xu Shu present with +38 Friendship. Paired profiles show loyalty 200 → 200 and 120 → 120 respectively. Other loyalty deltas are unknown. Xun Yu's district display changed. Follow up in [0A.3](phase-0a-3-governance-and-authority.md).
- **Workspace cleanup (2026-12-29):** Consolidated private evidence into `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\` (`102.9 MB`), pruned/removed all 3 temp git worktrees, deleted `%TEMP%\hvtk-phase0a*` and `LocalLow\HvtkTest` (~4.25 GB reclaimed), and updated plan §3 hygiene rules.
- **K19 (2026-12-30)** Ten screenshots from 123631 to 124005 are archived privately under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\screenshots\K19`. The last pre-completion menu still shows the clan and Best Friend (4). No post-transition Zheng Family Details or isolated admission control.
