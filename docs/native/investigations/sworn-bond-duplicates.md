# Duplicate NPC sworn rows after panel navigation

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
for slot 1 were not isolated. The ceremony path `OBMHKEHJGCK` is a hypothesis.
The run established panel behavior after navigation, with no clean pre-command
baseline or controlled day tick, monthly, reload, rewind or Officer List result
for the tier change. Inspect all writers, including UI postfixes, when comparing
the state immediately after apply with the next panel build.
