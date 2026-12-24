# Player profile trace

Steam build 27142855, 2026-12-24. Recheck after updates. The native methods
below were inspected statically. The first live trace recorded labels,
stages, levels and counters. A second capture added active traits and
profile inputs.

## Read paths

- `InteractOptionUI.RefreshRelationShip` and `UI_HeroInfoUI.OCOPNLNLADF`
  call the [profile getters](../binding-map.md) for Respect, Gratitude,
  Approval and Social Effects. The scalar percentage is a UI result.
- The latter profile branch inlines the Friendship ceiling. It selects
  700 at level 3, 800 at level 4 and 600 otherwise, then applies the
  optional 100 bonus. The ordinary Favor write branch uses 800 for
  levels **at least** 4. Do not extrapolate either path to special bonds.
- `CMPHILOMNMC` dispatches by stage. It tests a representative score,
  separate Favor minima and active traits. At entry it checks gender and
  prefers LikeFriends over CautiousFriends. A Sincere promotion adds 20
  before `PEPEPDBFHMM` checks the cap. Friend falls to None below 150.
  GoodFriend falls below 400, the opposite-sex variant below 500.
- `DDADPOEFEJI` produces a localized label such as Acquainted or Friend.
  `AEGOGDEFHJD(other, ref score)` returned Friendship for both in the
  control. The bridge fallback stayed STRANGER. A Relative label appeared
  with both Family and Friendship kinds in another save. Keep the sources
  distinct and require direct evidence for specific kinship.

## Signed adjustment

`NNFFLLGBNGB` passes the trailing flag through to `MEKHNHILHNF`.
It also controls an earlier adjustment via `ACAEGEJEFEF` and a later
transition check after a nonzero change. A comparison of true and false
can therefore change the applied amount as well as the resulting stage.

For the true branch with an already adjusted negative integer input,
the observed code computes the following intermediate result with
single-precision arithmetic and truncation toward zero.

```text
factor = max(0.1, 1.3 - (socialPlayerStat - 50) * 0.01)
if playerRelationLevel < 3:
    factor *= 0.75 + compatibilityDistance * 0.01
adjusted = trunc(input * factor)
```

The distance is the shorter distance around a 100-point scale. Earlier
adjustments, status effects, clamping, stage changes and additional events
can change the final amount. The positive branch also consults level,
stage, player and NPC attributes, traits and current score. Never subtract
100 from the UI percentage to predict a loss. No universal mapping from
the event input to the final counters has been verified.

## Four metric setters

Static inspection of the surveyed build found both flag values at native call
sites for every setter. The following examples identify the caller and the
ISIL call index of the transition check inside the setter.

| Metric | Setter | False caller | True caller | Transition call |
|---|---|---|---|---:|
| Favor | NNFFLLGBNGB | FDJBDOAONLG.IKMOJPFLANJ | FDJBDOAONLG.EPFHDLCPDJK | 525 |
| Respect | DMKBMLDFPNF | GGHPJPBDPAO.DMKFLHOHBII | GGHPJPBDPAO.GHBBEIDIDKM | 154 |
| Gratitude | DIDALFKPLKP | FDJBDOAONLG.NJOHMKGCDFG | FDJBDOAONLG.EECLGCHPMBI | 118 |
| Approval | BNFCIGPNOKO | UI_StrategyUI.KOHDBECLOIH | UI_StrategyUI.MCJIHPBCNPN | 133 |

Each setter returns an integer and gates its final transition check on a
nonzero change and the flag. All four also pass the flag to the adjustment
helper. Enabling it for every counter could change both the amount and the
number of transitions in a single command.

The current player command applies Respect, Gratitude and Approval first.
It subtracts their observed Favor change from the requested Favor delta
before applying the remainder. The command returns success when the call
completes. It does not confirm the final counters or a transition. A native
event trace alone cannot verify that command. Keep the production flags
unchanged until a controlled comparison is available.

## Control and next capture

Lu Su toward Lu Meng in S10202, with the other three counters at zero.
No change to the pair's outgoing level dictionaries was observed. The
reverse direction has no equivalent player-profile observation.

| Favor | Stage | Level | Observation |
|---:|---:|---:|---|
| 0 | 0 | 0 | Unacquainted |
| 124 and 242 | 0 | 1 | Acquainted |
| 380 | 1 | 2 | Friend, banner, dialogue and reward |
| 347 and 257 | 1 | 2 | Friend retained |
| 130 | 0 | 1 | Acquainted, no visible banner reported |

The second capture confirmed Sincere, Appreciate, Grate and Free at
both 0 and 380. At 380 the UI matched the derived Friendship ceiling
of 600 and the three native limits of 300/300/100. Social Effects was
118, compatibility distance was 0 and the player stat was 72. The
predicted entry marker was 350. The GoodFriend branch requires Favor
above 200 and total above 750. These comparisons are derived from the
transition code, not additional UI getters.

| Control | Observed Favor | Notes |
|---|---|---|
| First run, +500 at 380 | 503 | +123 |
| First run, +100 at 503 | 522 | Profile screenshot only |
| Reload, +100 at 380 | 404 | +24 |
| Reload, +500 then +100 at 404 | 540 | Combined observation only |
| Follow-up at 540 | 600 | Friend, stage 1, level 2, all other counters zero |

The 600-point capture covered 558 heroes and 557 player pairs. All 1,671
native secondary limits matched the three trait rules. None had the extra
Friendship cap flag. The trace shows smaller gains at higher scores, but
does not isolate the cause. Reaching 600 does not prove how an additional
event at the ceiling behaves.

The [sworn control](sworn-progression-reload.md) later reached Favor 1831.
The profile displayed an unlimited sworn scale. The derived friendship cap
is outside its survey range there. Prior trace files can contain a misleading
700 prediction for that branch. Use the recorded counters and profile instead.

For a direct command comparison, reload the same control before every run.
Start with a single nonzero metric below its ceiling and record input,
immediate four-counter changes, stage, level, any visible event and next-day
state. Repeat for the remaining metrics before checking a mixed command.
Keep a separate near-threshold control for promotion. Never retry a write
solely because the observed change differs from its input.
