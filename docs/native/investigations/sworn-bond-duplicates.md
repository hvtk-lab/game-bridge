# Duplicate NPC sworn rows after panel navigation

## Existing NPC controls on build 27142855

Replaying six roster traces from December 25 yielded 22 recorded snapshots
across reloads and alternate runs. These are repeated observations of the
same campaign, not independent samples. Each pair below had both sworn keys
with value 100 in each direction. Neither direction had a level entry, a
romantic dictionary entry or a spouse list entry. Both normalized roles
were SWORN_BOND.

| A | B |
|---|---|
| Liu Bei | Guan Yu |
| Liu Bei | Zhang Fei |
| Guan Yu | Zhang Fei |
| Ma Teng | Han Sui |
| Li Yan | Tong Yuan |
| Jiang Yun | Zheng Qi |

These controls establish stored state only. The trace does not identify
the original writer or verify a fixed NPC score. Tier arrays, skill grants,
Officer List and fresh NPC settlement still require separate evidence.

## Prior panel investigation

[Bridge #55](https://github.com/hvtk-lab/game-bridge/pull/55) · 2026-12-21 ·
[surveyed build](native-layout.md). The check covered Profile → Connections.
Follow the [verification protocol](../relationship-verification.md) for a new run.

## Reproduction and observed differences

Compare Liu Bei, Guan Yu and Zhang Fei as native controls with Zhou Yu and
Cao Zhen after a bridge command. Inspect both directions after the write,
on first panel open and after clicking through to a partner and back.
Cao Pi and Cao Zhen, Cao Zhen and Zhou Tai, and Zhou Yu and Jiang Qin
also exhibited the symptom.

| Observation | Native control | Affected pair |
|---|---|---|
| Sworn dictionary | Present both ways | Present both ways. Values 100 and 800 both reproduced the bug. |
| Romantic dictionary and spouse list | Empty | Empty |
| Level entry | Absent | Absent immediately after apply, then 5 after panel build |
| Relation-entry list | Empty | Empty even after navigation |
| Slot 1 definition | 6 | 5 at apply, 6 after normalization |
| Example tier score | Liu Bei 8080 | Zhou Yu 6064 |
| Panel rows | One | One initially, two on subsequent builds |

## Confirmed cause and result

`NormalizeSworn` registered the pair via `TrackPair`. The panel and lookup
postfixes then ran `PromoteLevel` for NPC pairs. The next panel rendered
Best Friend from that level alongside Sworn Bond from the sworn dictionary.
The level could persist in the save even after promotion was disabled.

The fix restricted promotion to player pairs and cleared stale NPC entries.
Eight consecutive panel builds showed one sworn row with both level entries
absent. The load sweep in #55 also cleared eight conflicting sworn entries
and four stale levels in a manufactured save. A second sweep cleared zero.

## Limits

The passing run included `SetSwornTier`. Its necessity and the native writer
for slot 1 were not isolated.
The run established panel behavior after navigation, with no clean pre-command
baseline or controlled day tick, monthly, reload, rewind or Officer List result
for the tier change. Inspect all writers, including UI postfixes, when comparing
the state immediately after apply with the next panel build.

## Ceremony investigation

The December 25 static review ruled out the earlier candidate
`JGPEBEJLCDM.OBMHKEHJGCK(int, bool)` on this build. It formats numbers as
text and returns a string. It does not identify a pair or write a bond.

The player mission 1000705 lists event 1915805 in its finish events.
That event selects conversation 10149405. Its lines reference 35 distinct
events, including type 200 with options 44 through 49 and 106. These are
references across branches, not a list to replay. The data does not
identify which handler settles a bond between two NPCs. Trace the writer
and both participant IDs before invoking any settlement outside the player
ceremony. Do not replay rewards to repair a stored pair.

## Follow-up: NPC romantic bond duplicates (2026-12-26)

In a live save (`Zhang He WJ10008 ↔ Yuan Sique WJ10981`), the native Officer
Profile → Connections panel rendered **two** cards after a romantic bond was
applied (`Yuan Sique — Lover` and `Yuan Sique — Good Friend`). Unlike
`NormalizeNpcSworn`, `WorldInterop.SetRelation` had previously called only
`ClearSworn` without removing pre-existing `CDGIJNJECOF` (`RelationLevels`)
entries on `SPOUSE`/`BELOVED`/`LOVER`, and `SweepStaleBonds` scanned only
`SwornBonds`.

Fixed in `game-bridge#91`: `BondInterop.ClearRelationLevels` removes
`CDGIJNJECOF` in both directions when applying NPC–NPC romantic bonds, and
`SweepStaleBonds` clears stale NPC–NPC `RelationLevels` beside `SpouseBonds`
on load. Verified at apply time on `Zhang He ↔ Yuan Sique`
(`removed duplicate level entries`). Note that native Profile still renders
`Lover` for unmarried NPC–NPC entries in `MMLDBKMOPMP` because NPC pairs lack
the player-only `NICEEFBKNMH` stage field (`GirlFriend=10` vs `Lover=14`).
