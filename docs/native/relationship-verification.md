# Native Relationship Verification

Runtime verification protocol for native bond/relation display bugs.
Consolidated from the untracked `native-social-worksheet.md` and
`native-social-research.md` investigation notes; findings and traced
storage live in `hero-ai-contract/docs/research/native-social/`. This file
is the operational half: how to prove a fix in game, near the code that
mutates native state (`Interop/Bonds/`).

## Guardrail rule (worksheet-first)

> Before any code edit or install/test cycle aimed at a native bond/relation
> display bug, fill the worksheet below for a native-recognized control pair
> **and** the mod pair, both directions separately. If a storage row is `?`,
> the next action is dump/decompile — never a mutation guess (Brother stage,
> favor raise, level entry, bonded value). One hypothesis per install cycle,
> named in advance with the dump that would falsify it.

## Worksheet template

Record A → B and B → A separately. `?` means not yet measured — that is a
finding, not a gap to guess over.

| Observation | Native control pair | Mod-applied pair | Reading |
|---|---|---|---|
| Sworn dict present, each direction | ? | ? | Write path present? |
| Sworn dict value | ? | ? | Value is not assumed to be the cause |
| Spouse/lover dict | ? | ? | Conflict involvement |
| Spouse list | ? | ? | Conflict involvement |
| Level dict entry (presence + value) | ? | ? | Native sworn pairs carry none |
| Relation-entry list | ? | ? | |
| Tier definition index (`BGJEFHOKDCC` slot 1) | ? | ? | Panel section grouping |
| Tier score (`ILJFHKOMGJA` slot 1) | ? | ? | Correlates with definition |
| Profile → Connections rows | ? | ? | One row per bond expected |
| Officer List → Relations rows | ? | ? | Second UI; often still `?` |
| Relation to player changed? | ? | ? | Singleton-leak check |

Reference fill (2026-12-21 duplicate bug): native trio Liu Bei ↔ Guan Yu ↔
Zhang Fei vs mod pair Zhou Yu ↔ Cao Zhen. Both had the sworn dict present
both directions; only the mod pair had a level entry (5) written by a panel
postfix. See the contract research doc for the full verdict.

## Procedure

1. Pick a native-recognized control pair (UI-confirmed in the scenario under
   test, both non-player; e.g. Liu Bei – Quan Vũ – Trương Phi trio members,
   or Tôn Sách – Chu Du) and a close-but-not-sworn control pair (not
   blood-related, not spouses).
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

Status for the 2026-12-21 sworn-duplicate fix: T2 passes (8 consecutive
single-row profile builds, `menuLevel=<none>/<none>` in the
`Sworn bond native profile` log line from `RelationsBuilt`); T3 observed
passively; T4–T7 still open for the tier stamp. Do not mark a milestone
passed without the log/observation for that milestone.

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
- [ ] Player and unrelated relations unchanged; no false blood relation.
- [ ] Absent vs explicit zero kept separate; no invented reverse entry.
- [ ] Bond survives day tick, monthly processing, save/reload (T3–T6).
- [ ] Loading a pre-change save carries no future bond/memory (T7).
- [ ] Retrying the same command creates no duplicate bond/journal entry.
- [ ] Success/journal only on native confirmation (still open: the bridge
      ACKs its own write; no NPC ↔ NPC row appears in the server snapshot).
- [ ] Stale snapshot cannot overwrite a valid result or reactivate a
      completed command.

When reporting a fix, state: game build, pair used, resolver condition,
actual storage written, write path(s) changed, and T0–T7 evidence. If only
simulation was verified, say plainly that the native side is unconfirmed.
