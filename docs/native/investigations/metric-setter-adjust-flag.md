# Native player-metric setters and the `adjust` flag

Controlled in-game verification of the four native player-metric setters
(`AddFavor`, `AddRespect`, `AddGratitude`, `AddApproval`) executed directly
through the DevTools Command Playground (`-p:DevTools=true`) on Steam build
27142855 (`2026-12-25`).

## Method

- Each probe invoked only the requested non-zero native setter via
  `HeroInterop.ApplyDirect` (no production `residualFavor` compensation) on
  the game main thread and read back counters, `RelationStageCode`,
  `PlayerRelationLevel`, `DisplayedRelationType`, and `ProfileLimits`
  before and after the call.
- Two non-bonded NPCs were tested on identical reload baselines:
  - **Lu Jun (`WJ1040715`)** — Caps `200/200/200`, initial Social Effects `130%`.
  - **Ma Midi (`WJ10498`)** — Caps `200/300/300`, Social Effects `117%`.
- Both `adjust=false` and `adjust=true` outcomes were saved to a scratch
  slot and reloaded to verify persistence.

## Key observations

| Behavior | `adjust = false` | `adjust = true` |
|---|---|---|
| Stage / level promotion & banner | **Not triggered.** Crossing thresholds left Ma Midi at `Acquainted(1)` with `Total 510` (`Friendship 510/600`, progress bar pinned past `Friend(2) 300`), and left Lu Jun at `Acquainted(1)` at `478` and `Friend(2)` at `Total 800`. | **Triggered.** Crossing thresholds immediately promoted stage/level and showed the native banner (`Acquainted(1) → Friend(2) → Good Friend(3) → Best Friend(4)`). |
| Scaling multiplier (positive) | Scaled below displayed Social Effects (`Lu Jun 130%`: `+50 → +59`; `Ma Midi 117%`: `+50 → +51`). | Matched displayed Social Effects (`Lu Jun 130%`: `Favor +50 → +65`, secondary `+50 → +64`; at `Good Friend 142%`: `+50 → +71`; `Ma Midi 117%`: `Favor +50 → +59`). |
| Caps | Enforced (`Favor` capped at `600`, `Respect`/`Gratitude` capped at `200`). | Enforced. When a counter was already at cap (`+0` applied), the stage check did **not** fire (early return). |
| Cross-metric side effects | **None.** Mutating `Respect`, `Gratitude`, or `Approval` left `Favor` unchanged (`+0`). | **None.** All four counters remained independent. |
| Negative delta (`Favor -100`) | Not probed separately in this run. | Scaled independently (`600 → 478`, `-122` on Lu Jun `130%`). |
| Persistence across reload | Preserved. | Preserved. |

## Representative probe trace

### Lu Jun (`WJ1040715`, Caps `200/200/200`)

| Adjust | Requested | Favor | Respect | Gratitude | Approval | Stage | Level | Type | Eff% |
|---|---|---|---|---|---|---|---|---|---|
| `false` | `Favor +50` (baseline 0) | `0→59 (+59)` | `0→0` | `0→0` | `0→0` | `0→0` | `0→1` | `Unacquainted→Acquainted` | `130%` |
| `false` | `Respect +50` | `59→59 (+0)` | `0→59 (+59)` | `0→0` | `0→0` | `0→0` | `1→1` | `Acquainted→Acquainted` | `130%` |
| `true` | `Favor +50` (baseline 0) | `0→65 (+65)` | `0→0` | `0→0` | `0→0` | `0→0` | `0→1` | `Unacquainted→Acquainted` | `130%` |
| `true` | `Favor +500` | `65→600 (+535)` | `64→64` | `64→64` | `64→64` | `0→1` | `1→2` | `Acquainted→Friend` | `130%` |
| `true` | `Favor -100` | `600→478 (-122)` | `64→64` | `64→64` | `64→64` | `1→1` | `2→2` | `Friend→Friend` | `130%` |
| `false` | `Favor +50` ×8 (`6→478`) | `6→478 (+59 ea)` | `0→0` | `0→0` | `0→0` | `0→0` | `1→1` | `Acquainted→Acquainted` | `130%` |
| `true` | `Favor +50` | `478→543 (+65)` | `0→0` | `0→0` | `0→0` | `0→1` | `1→2` | `Acquainted→Friend` | `130%` |
| `false` | `Respect +50` ×4 (`0→200`) | `600→600` | `0→200` | `0→0` | `0→0` | `1→1` | `2→2` | `Friend→Friend` | `130%` |
| `true` | `Respect +50` (at cap) | `600→600` | `200→200 (+0)` | `0→0` | `0→0` | `1→1` | `2→2` | `Friend→Friend` | `130%` |
| `true` | `Gratitude +50` | `600→600` | `200→200` | `0→64 (+64)` | `0→0` | `1→3` | `2→3` | `Friend→Good Friend` | `142%` |
| `true` | `Gratitude +50` ×2 (`64→200`) | `600→600` | `200→200` | `64→200` | `0→0` | `3→3` | `3→3` | `Good Friend→Good Friend` | `142%` |
| `true` | `Approval +50` (`Total 1000→1071`) | `600→600` | `200→200` | `200→200` | `0→71 (+71)` | `3→5` | `3→4` | `Good Friend→Best Friend` | `142%` |

### Ma Midi (`WJ10498`, Caps `200/300/300`, Eff `117%`)

| Adjust | Requested | Favor | Stage | Level | Type |
|---|---|---|---|---|---|
| `false` | `Favor +50` ×10 (`0→510`, `+51` each) | `0→510` | `0→0` | `0→1` | `Unacquainted→Acquainted` (stuck at `Acquainted(1)` despite `Total 510 > 300`) |
| `true` | `Favor +50` ×6 (`0→354`, `+59` each) | `0→354` | `0→1` | `0→2` | `Unacquainted→Acquainted→Friend` (promoted on `295→354` with native banner) |

## Implications & follow-up

- **Production behavior updated (`adjust=true`, no `residualFavor`):** Based
  on the evidence above, production `HeroInterop.Apply` now invokes
  `ApplyDirect(npc, delta, adjust: true)` so native Social Effects scaling
  and friendship stage checks/banners run instead of leaving NPCs stuck at
  prior stages.
- **Open follow-up (sworn ceremony bonus & stage):** On a subsequent test
  with Ma Midi (`WJ10498`, baseline `Favor=472, stage=5`), accepting a
  server `SWORN` proposal (which sent `AdjustRelationMetrics(+100)` with
  `adjust=false` followed by `[1612805, 1916305, 1920205]`) ended at
  `Favor=597` (`+125`) and remained `stage=5` (`Best Friend`) even after a
  follow-up `Favor +1 (adjust=true)` probe. Trace Swift Bonds Quick Sworn
  (`900005qk7mr`, same three event IDs) on the same baseline to isolate the
  native ceremony's own favor bonus and `stage=7` writer before changing
  server-side `SWORN_ACCEPT_FAVOR`.
