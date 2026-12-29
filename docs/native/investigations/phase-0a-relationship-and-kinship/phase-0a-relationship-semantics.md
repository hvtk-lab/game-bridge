# Phase 0A — Native relationship semantics and directionality

**Status** — Investigation underway. See the [build 27142855 findings](phase-0a-relationship-findings.md) for evidence, completed checks and open cases.

**Decision for Phase 0B** — Which facts can the domain model share across a pair, which must retain an owner and target, and which cannot be resolved from available native evidence?

This phase precedes the relationship model redesign and automatic kinship repair. It covers the game, bridge capture, wire contract, server interpretation and lookup display. It produces evidence and regression cases. Schema changes, new DTOs, inferred reciprocal writes, stage setters and save repair are outside this phase.

## 1. Questions to settle

| Question | Evidence needed for a decision |
|---|---|
| What identifies one relationship across two perspectives? | Link the same two hero IDs in both views. Compare native family data, live containers, resolved roles and their lifecycles. |
| When may a role be reversed? | Establish valid inverse roles and the extra information required to select one. Record missing and conflicting reverse observations. |
| What belongs to one direction? | Compare A → B and B → A levels, stages and all four metrics independently for player and NPC pairs. Establish the owner and target of each field from its getter. |
| What do levels 5, 6 and 7 establish? | Compare displayed levels, stored outgoing entries and stages across paths. Determine whether the same level can describe different stages or paths. |
| What survives a reload or a change in bond status? | Compare role, storage, progression, metrics and UI before and after a documented transition and reload. Separate native behavior from mod repair. |

Use the [relationship domain](https://github.com/hvtk-lab/hero-ai-contract/blob/main/docs/architecture/relationship-domain.md) terminology throughout. **A → B** means A is the owner and B is the target. The role in that row describes **B relative to A**. Canonical pair ordering is only an identity key.

For example, Zhang He → Zhang Xiong reports `CHILD` and Zhang Xiong → Zhang He reports `FATHER`. The two observations describe one parent–child connection. Neither direction supplies the other person's favor, stage or level. A lone `CHILD` observation cannot distinguish a father from a mother.

## 2. Starting evidence and open hypotheses

| Existing evidence | Scope and limitation |
|---|---|
| The [direction survey](https://github.com/hvtk-lab/hero-ai-contract/blob/main/docs/research/native-social/relationship-model.md) recorded Guo Tu → Zhang He at −3 with no reverse entry. | A missing reverse entry is meaningful. The survey did not establish full NPC-to-NPC counters or stages. |
| The [progression survey](https://github.com/hvtk-lab/hero-ai-contract/blob/main/docs/research/native-social/relationship-progression.md) recorded player sworn stages 7, 8 and 9 with displayed levels 5, 6 and 7. Several stages can share level 5. | These are samples from a limited scope. Totals are not proven thresholds. Romance, blood and NPC-only mappings remain open. |
| The [initial reload study](../sworn-progression-reload.md) recorded stage 8 and display level 6 before reload, then stage 7 and display level 5 after reload with repair. The four counters were unchanged. | The stage before repair was unmeasured in that run. The change cannot be attributed to native reload alone. |
| In the [follow-up verification](../sworn-progression-reload.md#verification-on-2026-12-25), the same Kindred save deserialized at stage 8 and kept it through lookup and subsequent ticks. A later Lifebound save retained stage 9 across reload. | These are prior observations for the NPC → player direction on the study build. Use them as controls for the planned reload comparison. |
| [NativeRelationCodes.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/World/NativeRelationCodes.cs) recognizes −6 through 5 generally. It recognizes 6 and 7 only for player stage codes 7–9. | This is bridge behavior. An unrecognized raw code can still have a native meaning. Never use enum ordinal order as the code table. |

Test three hypotheses separately. A counterexample is a useful result.

1. A shared structural fact can have distinct reciprocal labels. Check whether one-sided storage, missing metadata or a changed lifecycle explains a missing inverse.
2. A high level identifies a unique progression stage within a given source and path. One level observed at two different stages in that scope disproves uniqueness. Apply the evidence rules in §3D to level alone and level plus role.
3. The player-facing record represents both directions equally. Trace its owner and look for an independent reverse getter. A single exposed record leaves symmetry unresolved.

## 3. Investigation sequence

### A. Establish a reproducible baseline

- [ ] Record Steam build ID, game version, scenario, save alias, game day, player ID, locale, bridge/server/contract revisions, local changes and enabled mods. Record whether sync, automatic repair or pending commands can affect the sample.
- [ ] Follow the [worksheet-first protocol](../../relationship-verification.md#guardrail-rule-worksheet-first). Select a native-recognized control and an affected or mod-applied comparison from existing saves. Fill both directions before any display-fix experiment.
- [ ] Start with existing traces and static data. Use disposable save copies for remaining observations. Keep native-only and mod-enabled runs separate. Do not create invalid relationships or edit game storage to populate empty cells.
- [ ] Assign each capture a run ID and each hypothesis a falsifying observation. Change one variable at a time. If a suitable control is unavailable, record the gap.

### B. Trace native reads and bridge translation

- [ ] Use the [binding map](../../binding-map.md) and [inspection instructions](../../../../AGENTS.md#4-native-inspection--decompile-tools). Confirm getter signatures, return types and callers. For each field, record the getter, receiver ID or singleton, resolved owner ID, and target ID. Record how an explicit argument, map key or implicit player selection supplies the target. Wrapper stubs establish signatures only. Inspect recovered logic or obtain runtime evidence for behavior.
- [ ] Trace family metadata, sworn storage, the romance dictionary, spouse list and hero bond lists through [BondInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/Bonds/BondInterop.cs). Record raw memberships before role normalization, including overlaps and failed reads.
- [ ] Trace player stage and displayed level independently from outgoing map entries. The current [bridge capture](../../../../src/Hvtk.Bridge.Plugin/Interop/Bonds/BondInterop.cs) reads player progression from the NPC record and can collect outgoing entries from either hero. Verify each field's direction at the getter. A change of viewer establishes a new UI perspective only. Check whether NPC pairs have a separate stage or four-counter source. Distinguish an unavailable binding from proven absence in the game.
- [ ] Verify stage codes 0–17 and level codes −6 through 7 against the sampled build. Record raw values, mapped names, unknown codes and the relevant resolver or UI call site. Derive a path only from an established stage.
- [ ] Keep binaries, game JSON, raw dumps and recovered code outside the repositories. Store only curated findings and build-specific symbols in the bridge investigation notes.

### C. Collect paired observations

Run player–NPC and NPC–NPC cases separately wherever available. Each case requires two directional rows, even when the reverse source is unavailable.

| ID | Case | Discriminating check |
|---|---|---|
| R1 | Zhang He and Zhang Xiong, then a mother and child | Verify `CHILD` ↔ `FATHER` and `CHILD` ↔ `MOTHER`. Swap the viewer and repeat with parent IDs sorting both before and after child IDs. |
| R2 | Mixed-sex and same-sex siblings | Check whose sex determines `BROTHER` or `SISTER`. Separate the blood role `BROTHER` from the sworn stage with the same name. |
| R3 | Guo Tu and Zhang He, plus an explicit zero control | Distinguish a negative entry, absent partner, explicit zero and unavailable reverse map. |
| R4 | Lu Meng and Lu Su, plus an NPC sworn pair | Compare sworn storage, outgoing entries, displayed levels and stages. Check for a valid bond with no outgoing entry. |
| R5 | Confirmed unmarried partners, affair and marriage | Compare `BELOVED`, `LOVER` and `SPOUSE` in both directions. Check dictionary-only, list-backed and overlapping evidence. Do not assume reciprocity from one entry. |
| R6 | High-affinity friends, blood relatives and spouses | Seek levels 5–7 across paths. Include negative affinity within an existing family or spouse relation if available. |
| R7 | Cao Cao and Cao Ren, plus Lu Bu and Lady Yan | Separate shared clan metadata from direct family evidence and an existing marriage. Check for conflicting facts hidden by normalization. |
| R8 | Existing incomplete snapshot or generated hero | Compare unavailable roles with a known stage, and known roles with unavailable progression. Retain unresolved inverses. |

For lifecycle cases, capture the same pair at baseline, immediately after an ordinary game transition, after the next tick and after a same-day reload when possible. Include recorded divorce and partner-death cases separately. Retain historical evidence without assuming both events preserve the same structural links.

- [ ] **Reload the post-transition checkpoint.** Use disposable copies of the same checkpoint on the same game build. Compare a run with the repair hooks active with a run where those hooks are absent or bypassed, holding other conditions fixed where possible. Keep sync and pending commands inactive for this comparison. Verify whether repair ran. `FinishLoad` invokes a local sweep during load even with sync disabled. Capture the pre-load state, deserialized state before repair, and first post-load observation before UI interaction or sync. Where sync is exercised in a separate run, capture the first post-sync observation too. If a boundary is unobservable or the comparison changes more than repair, document the limitation and leave attribution unresolved. See [SwornBondSaveInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/Bonds/SwornBondSaveInterop.cs).
- [ ] **Restore the pre-transition checkpoint.** Follow [milestone T7](../../relationship-verification.md#milestones-t0t7). After the server ingests the post-transition state, load the earlier checkpoint and capture the same pair before and after the first accepted sync. Trace the restored native role and stage, the server's persisted and effective bond state, and any later bond, journal entry or pending command that could carry over from the discarded timeline. Compare with a fresh server state initialized from the earlier checkpoint.

### D. Complete the level and stage matrix

Use one row per **build × source × direction × stage**. Expand the ranges below into individual stages. In each level column enter run IDs, or `?` for unmeasured. Use separate sheets for player display and outgoing storage. Record other levels alongside these results.

Enter a level under a specific stage only when both were established for the same owner, target and capture time point. Record an outgoing level under **Stage unavailable or unknown** when its direction lacks a confirmed stage. Keep any raw stage code and its source in the worksheet. A stage from the reverse direction or an assumed stage from the level or role cannot populate a stage cell.

| Path or stage group | Bridge stage codes to verify | 5 | 6 | 7 |
|---|---|---|---|---|
| None | 0 | ? | ? | ? |
| Friendship | 1, 3, 5 | ? | ? | ? |
| Opposite-sex friendship | 2, 4, 6 | ? | ? | ? |
| Sworn brotherhood | 7, 8, 9 | ? | ? | ? |
| Girlfriend, couple, soulmate, love until death | 10, 11, 12, 13 | ? | ? | ? |
| Lover | 14 | ? | ? | ? |
| Blood relation | 15, 16, 17 | ? | ? | ? |
| Stage unavailable or unknown | Preserve raw evidence | ? | ? | ? |

For each of 5, 6 and 7, classify the level alone and the level plus a confirmed role separately. State the build, source, direction and any path restriction. For the role-conditioned result, use a role confirmed independently of the stage being tested.

| Outcome | Required evidence |
|---|---|
| Collision observed | The same level, or the same level and confirmed role for the role-conditioned result, occurs at two or more distinct stages within the stated scope. Cite the observations. |
| Uniqueness established | A verified native resolver or exhaustive enumeration of the cases in scope establishes exactly one possible stage for that input. Cite the resolver or enumeration and its coverage. |
| Unresolved | Record the observed stage or stages and the gaps in coverage. Matching samples and empty cells leave uniqueness unresolved. |

If proposing a threshold, compare below, equal and above with the same starting stage, traits and other relevant inputs.

### E. Trace information loss across repositories

For each representative sample compare native observation → bridge wire value → contract decode → server seed/sync → persisted state → journal and lookup. Identify the first point where a fact is dropped, guessed, mirrored or overwritten.

| Checkpoint | Question to answer |
|---|---|
| [Snapshot design](https://github.com/hvtk-lab/hero-ai-contract/blob/main/docs/engineering/technical-designs/0002-native-social-snapshots.md) and `NativeSocialSnapshot` | Are null maps, empty maps, absent keys, explicit zero, known `NONE` and unknown codes distinguishable? |
| `NativeSocialRules.seedStanceFromLevel` and `NativeOutgoingReconciler` | Which inputs can reach the level 6/7 sworn fallback without role evidence? Separate synthetic test inputs from actual bridge output. |
| `Relationship`, `FriendshipStages.levelForPoints` and `HistoricalRelationSeeder` | Does a computed tier replace an observed one? Does a pair-wide role lose the inverse or assign a branch without evidence? |
| `NativePlayerBonds` and `SpecialRelationReconciler` | When is one player's observation copied to both stances? Can stale stage data recreate a removed bond? |
| `SocialOverviewService` and `LookupDetailFormatter` | Does switching the viewer correctly select the partner role, stance and level when one directed row is absent? |

For the stale-stage regression, plan a controlled replay for the same pair. Hold the player stage and other inputs fixed while comparing an omitted `specialRelations` map with a successfully read map that lacks the partner. Replay each input against fresh server state and against server state seeded with a previously confirmed bond. Record whether each path creates, retains, ends or recreates the bond, and cite the rule or observation that caused it. Keep synthetic payloads labeled and link the replay to the earlier-save restore case.

## 4. Reusable observation worksheet

Copy this block for each run and time point. Fill the [full storage worksheet](../../relationship-verification.md#worksheet-template) alongside it for native bond cases.

**Run / build / save / day / time point** — …

**Control or comparison / player ID / sync and repair state** — …

**Hypothesis / falsifier / evidence reference** — …

| Observation | A → B | B → A |
|---|---|---|
| Owner ID and target ID | ? | ? |
| Family metadata and raw bond memberships | ? | ? |
| Partner role before and after normalization | ? | ? |
| Outgoing map availability, key presence and raw value | ? | ? |
| Displayed level and raw level code | ? | ? |
| Raw stage, mapped stage and derived path | ? | ? |
| Favor, respect, gratitude, approval | ? | ? |
| Wire observation and server-computed values | ? | ? |
| Persisted role and lookup label | ? | ? |

For each native field, attach its getter or read path, receiver ID or singleton, resolved owner and target IDs, and target selection method. Record the viewer separately for UI observations. For reload and replay captures, also record the checkpoint, capture boundary, repair hook activity, sync batch or session when available, and whether the server started fresh or held a previously confirmed bond.

Use `?` for unmeasured, `unavailable` for an unreadable source, `absent` for a missing key in a successfully read map, `0` for explicit zero and `unknown(n)` for an unmapped raw code. Record an empty map as `{}`. Use `N/A` only with an explanation. Label evidence **Confirmed**, **Inferred** or **Unknown** and state its scope.

## 5. Deliverables and Phase 0B entry criteria

- [ ] A build-specific investigation report in this directory links each conclusion to a worksheet, trace or resolver. It distinguishes previously reported results from new measurements.
- [ ] A reciprocal-role table specifies the meaning of each direction, required metadata, behavior with a missing inverse and treatment of contradictory observations.
- [ ] A source availability table covers player-facing and NPC-only roles, levels, stages and metrics. For each high-level mapping, report a collision, established uniqueness or an unresolved result using the evidence rules in §3D.
- [ ] The cross-repository trace identifies where native observations become simulated values. Include regression cases for reversed hero IDs, asymmetric affinity, level-only 5/6/7, missing versus zero, unknown codes, stale stages after reload, and earlier-save restores. Include the replay results for omitted maps and absent partner keys against fresh and previously seeded server state.
- [ ] The Phase 0B handoff states which facts may be shared, which remain directional and which require more evidence. For unresolved cases preserve the raw observation, leave the stage or inverse unresolved and prohibit automatic bond creation or revocation from that evidence alone.

**Decision rule** — Phase 0B can proceed with documented unknowns if its model can preserve them without guessing. Defer any mapping or automatic repair that depends on an unresolved assumption. Approval of the model does not authorize changes to existing saves.
