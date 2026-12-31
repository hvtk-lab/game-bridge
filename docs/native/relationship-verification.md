# Native Relationship Verification

Runtime verification protocol for native bond/relation display bugs.
Use the [binding map](binding-map.md) for code locations and the
[native social findings](https://github.com/hvtk-lab/hero-ai-contract/blob/main/docs/research/native-social/README.md)
for cross-repo semantics. Compare the [sworn panel](investigations/sworn-bond-duplicates.md)
and [ceremony targets](investigations/romance-target-resolution.md) for examples.

## Guardrail rule (worksheet-first)

> Before any code edit or install/test cycle aimed at a native bond/relation
> display bug, fill the worksheet below for a native-recognized control pair
> **and** the mod pair, both directions separately. If storage needed to test the hypothesis is `?`,
> the next action is dump/decompile — never a mutation guess (Brother stage,
> favor raise, level entry, bonded value). One hypothesis per install cycle,
> named in advance with the dump that would falsify it.

## Choosing evidence

Start with static data and resolver call sites, then check recorded traces.
Use a focused in-game run for remaining questions about behavior, side
effects and persistence. A label mapping backed by a numbered resource,
the in-game localization key and an observed code can be tested offline.
Do not infer a transition threshold, modifier or command result from a label.

On build 27142855, match numbered entries in `Language/en.json` to
`ThreeKingdom_Data/StreamingAssets/Language/English.json` by source key.
The two English translations sometimes differ. The December 25 roster
snapshot contained these directed observations among 70 distinct pairs.

| Code | In-game label | Count |
|---:|---|---:|
| -1 | At Odds | 17 |
| -2 | Grudge | 12 |
| -3 | Antagonistic | 20 |
| -4 | Bitter Enemies | 17 |
| -5 | Mortal Enemies | 2 |
| -6 | Blood Feud | 6 |

Four pairs were negative both ways, four had a positive reverse entry,
54 had no reverse entry and eight had no captured reverse map. Preserve
these distinctions. Historical initialization indexes are a separate source.

## Worksheet template

Record A → B and B → A separately. `?` means not yet measured — that is a
finding. Mark unrelated fields N/A and explain why.

| Observation | Native control pair | Mod-applied pair | Reading |
|---|---|---|---|
| Sworn dict present, each direction | ? | ? | Write path present? |
| Sworn dict value | ? | ? | Value is not assumed to be the cause |
| Spouse/lover dict | ? | ? | Conflict involvement |
| Spouse list | ? | ? | Conflict involvement |
| Level dict entry (presence + value) | ? | ? | Native NPC sworn controls had no level entry |
| Relation-entry list | ? | ? | |
| Tier definition index (`BGJEFHOKDCC` slot 1) | ? | ? | Panel section grouping |
| Tier score (`ILJFHKOMGJA` slot 1) | ? | ? | Correlates with definition |
| Profile → Connections rows | ? | ? | One row per bond expected |
| Officer List → Relations rows | ? | ? | Second UI; often still `?` |
| Unintended changes to player relations? | ? | ? | Singleton-leak check |
| Player-pair displayed type text | ? | ? | Raw string before mapping; unrecognized text must omit, never guess |
| Player-pair stage code | ? | ? | Codes 0–17; unknown codes preserved |
| Player-pair displayed level | ? | ? | Parenthesized number next to the type text in the Officer List |
| Player-pair four counters | ? | ? | Favor/Respect/Gratitude/Approval as read together |
| Player-pair representative score | ? | ? | Displayed row value; not assumed to be the counter sum |
| Special role per direction | ? | ? | One role per partner; spouse in both romance sources counts once |

Reference fill (2026-12-21 duplicate bug): native trio Liu Bei ↔ Guan Yu ↔
Zhang Fei vs mod pair Zhou Yu ↔ Cao Zhen. Both had the sworn dict present
both directions; only the mod pair had a level entry (5) written by a panel
postfix. See the contract research doc for the full verdict.

## Player-pair capture checks

For PR #69 capture, record against the game UI (Officer List row text and
the bridge log of the same tick):

- Guo Tu → Zhang He level `-3` with the reverse direction absent.
- A Stranger row can legitimately show stage `NONE`, level `ANTAGONISTIC`
  (-3) and a negative representative score together; type text must map
  strictly — log the raw text when it does not.
- Zhang He → Zhang Xiong reports `CHILD` even outside the roster, with
  the display name resolved through `referencedHeroNames`.
- Native spouse (both romance sources) appears once as `SPOUSE`; a lover
  absent from the spouse list appears as `LOVER`; stale sworn beside
  either resolves to the romantic role in capture while native storage
  stays untouched by capture.
- Player row carries no `playerRelationship`; NPC rows are atomic.
- Research hypothesis only: the game guide suggests a clan's standing
  with the player may affect relations with its retainers by quarter.
  Compare the same pair across a quarter boundary, both directions,
  before/after tick and reload. Do not generalize to NPC↔NPC and do not
  implement any adjustment from this alone.

## Procedure

1. Match the control to the participant roles and bond under test.
   For NPC pairs, keep the player outside the pair. For player bonds,
   use the same player and a native partner of the expected type.
   Confirm the positive control in the UI. For sworn bonds, compare
   with close friends who are unrelated and unmarried. For romance,
   compare a lover with a spouse and check spouse-list membership.
2. Snapshot the mod pair before/after the command: game build, save, game
   date, player ID, A/B IDs, command ID. Per direction record presence and
   value, resolver overload, arguments and result. Mark unread data `?`.
3. Trace backwards from **both** UIs (Profile → Connections and Officer
   List → Relations): the branch deciding the label, its priority order
   (family/spouse/special role/fallback), and the actual field it reads.
   Check global managers if the call site leads there.
4. Find **every** writer of that storage: assignment, Add/remove, gameplay
   action, historical initialization, (de)serialization, cache refresh —
   and Harmony postfixes. The 2026-12-21 bug lived in postfixes
   (`SwornBondSaveInterop.RelationsBuilt` / `RelationLookup`), not in the
   apply path. Compare the player-involved path with the two-NPC path.
5. Reconcile command vs snapshot at the milestones below; find the first
   moment the state goes wrong.

## Milestones T0–T7

```text
T0  Before command
T1  Immediately after native call
T2  After UI refresh (incl. click-navigation away and back)
T3  After day tick
T4  After monthly processing
T5  Save
T6  Reload the save just written
T7  Load an earlier (pre-change) save again
```

At T7, check both game and server: no future bond, memory or command may
be re-applied into the restored timeline.

Track progress and missing checks in the issue or PR. A reusable investigation
records the tested build, scenario, control, reproduction steps, observations,
fix reference and limits of that run. Mark unobserved milestones explicitly.

## Symptom triage (hypotheses to falsify, not conclusions)

| Symptom | Check first |
|---|---|
| Server reports success, game unchanged | ACK timing and native confirmation evidence |
| Favor/level up but type still Friend | Missing explicit-role storage |
| Only one direction correct | ID order, direction of writes, HeroPair normalization |
| Player's relation changed too | Player singleton / implicit main-hero ID |
| Resolver right, UI wrong | Cache, refresh, filtering, wrong overload |
| Right after call, wrong after tick | Native progression rewriting stage, or stale snapshot overwriting |
| Right before save, lost after reload | Runtime-only cache vs serialized state, reload path |
| Mod reports bond, game does not recognize it | Simulation bond kept separate from native observation |
| Pair became blood relatives | Brother vs SameBlood branch mapping |
| Game right, server "fixes" it back | Snapshot/pending-command ordering |

## Completion checklist

- [ ] Control pair native-recognized; both directions and both UIs checked.
- [ ] Only intended player and pair changes observed; no false blood relation.
- [ ] Absent vs explicit zero kept separate; no invented reverse entry.
- [ ] Bond survives day tick, monthly processing, save/reload (T3–T6).
- [ ] Loading a pre-change save carries no future bond/memory (T7).
- [ ] Retrying the same command creates no duplicate bond/journal entry.
- [ ] Success/journal only on native confirmation. Check the follow-up snapshot
      independently of the command ACK.
- [ ] Stale snapshot cannot overwrite a valid result or reactivate a
      completed command.

When reporting a fix, state: game build, pair used, resolver condition,
actual storage written, write path(s) changed, and T0–T7 evidence. If only
simulation was verified, say plainly that the native side is unconfirmed.

## Read-only probes

For a local full-roster build, pass `-p:RosterTrace=true` to `dotnet build`.
The default build leaves file tracing off. With tracing enabled, world entry
logs `social_roster_trace path=...` and the first completed capture writes
a baseline under `%LOCALAPPDATA%\HVTKLab\diagnostics\social-*.jsonl`.
No watchlist is required. Keep a copy of the save for controlled tests.

With tracing enabled, an existing `adjust_relation_metrics` command also
emits `social_metric_command` lines to the bridge log. Match the command ID
and owner across `before` and `after`. The requested values are deltas and
the actual values are absolute counters. Compare the difference to the
next snapshot. A missing after-line leaves the result unverified. The probe
does not generate commands or replay a failed write.

Each subsequent line contains only changed source values and removed keys.
Apply `changes` as replacements and remove keys listed in `removed`. A key
leaving the observation set does not prove the game deleted a relationship.
Identical captures produce no new lines. Each owner has raw state collections,
hero bond lists and normalized special roles. NPCs also have a player row,
including unmapped labels, or an error entry if the read failed. The probe
enumerates stored entries without synthesizing partner pairs. Use the
optional watchlist for computed pair scores or explicit absence checks.

The [profile worksheet](investigations/player-profile.md) distinguishes
native reads under `owner/profile/player` from predictions under
`owner/profile/player/derived`. The local trace includes active traits
even when the UI conceals them. Keep these files private. The field
`legacyBridgeType` (previously `legacy`) comes from the bridge fallback
path. A difference from the localized label is not a failed native read.

On world entry the bridge reads `HVTK_SOCIAL_WATCH` from the game process
environment. Set it before starting the game. An empty value disables pair
storage probes. Use at most eight comma-separated hero IDs. Include both
endpoints for each NPC pair. A single NPC ID tracks its player observation.
Remove the variable and restart after verification.

- `social_display` counts mapped and omitted labels across a complete roster.
  It reports changes, with at most 32 distinct labels plus overflow.
- `social_player` samples the first two owners per label and all watched
  NPCs. Compare the raw UI label, native kind and score, stage, level,
  representative score, metrics, legacy type and normalized special role.
  Unknown labels still omit the atomic player observation on the wire.
- `social_storage` records each watched direction on first read and change.
  The state and hero fractions count non-null collections read over matching
  properties discovered. A zero score is distinct from `absent`,
  `unavailable` and `failed(...)`. Property names are build-specific.

For the observation beta, repeat the probe with
`HVTK_SOCIAL_WATCH=WJ10291,WJ10066,WJ10062` on the original save.
The first run yielded these control readings. Its sentinel could mean a
missing key, missing map or failed read. No mod write was verified.

| Owner → partner | Representative score | Level |
|---|---:|---:|
| WJ10291 → WJ10066 | 600 | 3 |
| WJ10066 → WJ10291 | 600 | 3 |
| WJ10291 → WJ10062 | -300 | -3 |
| WJ10062 → WJ10291 | 0 | ? |
| WJ10062 → WJ10066 | 0 | ? |
| WJ10066 → WJ10062 | 0 | ? |

Compare both directions on the same game day before inferring that a
missing level is intentional. The server histograms count only transmitted
observations. Use bridge samples to investigate omitted player rows.

## Issue 68 repair worksheet

The reference control comes from the December 21 duplicate investigation above. The affected rows are synthetic verifier observations. No in-game conclusion follows from these rows.

| Direction | Sworn dictionary | Level before | Expected after stale delivery |
|---|---|---|---|
| Liu Bei to Guan Yu and reverse, historical control | Present both ways | Absent both ways | Unchanged |
| A to B, expired oath | Absent | 5 | 5, no removal or level write |
| B to A, expired oath | Absent | 5 | 5, no removal or level write |

The pre-fix test observed 4 and 3. For live Guandu QA record the actual control and affected IDs, build, save, dictionary, list, stage, levels (absent versus zero), both Profile and Connection rows, parent links and unrelated player relations before and after reload and rewind. All live fields remain unknown. Do not exercise separation on a marriage.

### Unpaused delivery (#68)

On the disposable Guandu save, queue an eligible NPC oath repair and advance
past midnight before polling. Repeat at fast speed. Record both days, the
command ID, result and both native directions. Expect one completion without
repeated `obsolete_capture`. If a partial retry occurs, verify the remaining
side and levels after the next tick. Reload or rewind with an outstanding
command and confirm the old ID yields `SUPERSEDED` without a write. Record
any case that could not be exercised as unverified.
