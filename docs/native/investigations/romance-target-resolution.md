# Player Romance and Marriage Probe (2026-12-22)

[Bridge #57](https://github.com/hvtk-lab/game-bridge/pull/57) ·
[verification protocol](../relationship-verification.md). Exact game build ID
unrecorded. Accept the confession and marriage proposals, trace the participant
at the writer, then compare both directions with an existing spouse.

Direct reads from the running Yuan Shao save after the accepted commands
drained. The existing native spouse `WJ10290` is the control.

| Direction | Hero stage | Partner dict entry | Spouse-list entry | Level entry |
|---|---|---|---|---|
| Yuan Shao → WJ10290 | None | 833 | Present | Absent |
| WJ10290 → Yuan Shao | Couple | 833 | Present | Absent |
| Yuan Shao → Wang Yi | None | Absent | Absent | Absent |
| Wang Yi → Yuan Shao | None | Absent | Absent | Absent |
| Yuan Shao → Qin Luofu | None | Absent | Absent | Absent |
| Qin Luofu → Yuan Shao | None | Absent | Absent | Absent |

Both apply commands had `acked=0` in SQLite, while the server's relationship
rows showed the accepted proposal labels independently of native state. The
native wedding group `10147705` ran in mission context `1000405`; its local
participant list was empty after the run.

## What the instrumented run proved

Both calls selected the wrong target. Neither exercised the writer on the intended NPC.

- Confession (event `1172008`) passed an empty NPC ID to the writer. The
  native handler uses selector mode 0, which reads the current dialogue NPC
  under ordinary interaction context — so binding the participant requires
  the ceremony/dialogue context to actually carry the intended NPC.
- Marriage resolved slot 0 to `WJ1017305`, and the native relationship
  writer received that ID for `1135808` and the later wedding writes.

Both intended pairs remained absent in both directions and both commands
still had `acked=0` after the ceremony closed. An observed writer call for
the expected NPC with no native change would have ruled out target
selection for that call; that is not what happened here.

## Fix and evidence limits

Bridge #57 bound the accepted participant and checked native bond storage at
settlement. Its retest reported the intended server labels. For a new run,
also verify the writer ID, both native directions and the result after reload.
[Bridge #62](https://github.com/hvtk-lab/game-bridge/pull/62) addressed the
opening speaker separately. A correct speaker alone cannot establish a write.
The probe did not test NPC-only ceremonies or removal of existing bonds.
