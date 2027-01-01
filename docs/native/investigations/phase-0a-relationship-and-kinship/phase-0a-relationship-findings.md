# Phase 0A relationship findings for Steam build 27142855

This report follows the [investigation plan](phase-0a-relationship-semantics.md). It covers the native code and recorded save evidence, the bridge wire boundary, server reconciliation, and lookup. A → B means owner A toward target B. A role on that row describes B relative to A.

## Baseline and evidence

- **B1, installed game and static analysis.** Steam app 3020510, build 27142855, release version 1.1.1, Unity 2021.3.43f1c1, IL2CPP metadata v31. The installed `GameAssembly.dll` SHA-256 matches [the release pin](../../../../release/inputs.json). Cpp2IL recovery established signatures and enum values. Its recovered bodies for the key methods were stubs, so their behavior was checked against the native ISIL and the resolver's machine-code jump table.
- **B2, repository baseline.** Bridge source is based on main `8a88cfe` with investigation docs. Server `bd02a44` and contract `f687d06` are the release-pinned main revisions, checked out separately. Tests and replay used temporary worktrees or test databases.
- **L1 and L2, pre-existing installed bridge log.** Bridge 1.4.1, server 1.3.0, English labels, repair hook installed and sync active. L1 is Yuan Shao (`WJ10060`), scenario `S10102`, game day 75457, first accepted batch after loading slot 0. L2 is Cao Ren (`WJ10036`), scenario `S10302`, game day 77501, first accepted batch. The full enabled mod list and pending command state at those points are unrecorded. The live server DB was read through a SQLite backup in scratch. Its stored latest roster is an ID/name index, so the original snapshot bytes are unavailable there.
- **H1–H4, prior investigation evidence.** H1 is the [direction survey](https://github.com/hvtk-lab/hero-ai-contract/blob/f687d062d041058ea7c3c059dd08898c1a507351/docs/research/native-social/relationship-model.md). H2 is the [sworn progression reload study](../sworn-progression-reload.md). H3 is the [NPC sworn control replay](../sworn-bond-duplicates.md#existing-npc-controls-on-build-27142855). H4 is the [romance and marriage probe](../romance-target-resolution.md). Limits follow the respective study.
- **N1, new isolated native checkpoint read.** Yuan Shao, `S10102`, 201-06-17, English, disposable copy of manual checkpoint 1715. Same Steam binary as B1, with a separate Unity company name and save directory in the game copy. Unity's application version property returned `1.0`, distinct from the release version in the pins. A temporary BepInEx observer recorded the native deserialization and first world state. Bridge repair, server sync and pending commands were inactive. The display measurement calls the resolver directly, after raw storage capture.
- **N2, new native deserialization sample.** Yuan Shao, `S10102`, later manual checkpoint 1714 dated 201-07-02, sampled with repair inactive. Liu Shi deserialized at stage 7 with sworn value 506, romance value 833, a spouse-list entry, and outgoing level 5 toward Yuan Shao. A retry of the isolated loader returned failure after deserialization. The later atomic player row is therefore unavailable.
- **N3, new isolated repair comparison.** A second disposable copy of checkpoint 1715 ran on the same build, campaign, date and locale as N1. The probe invoked the main revision's deserialization reader, `FinishLoad` and `RestoreLoadedPairs` at their respective boundaries. The probe invoked these methods directly to capture the state between them. The stock bridge lifecycle coordinator and sync were inactive. After storage and display reads, the same bridge revision captured and serialized 17 watched hero observations through `CaptureSocial` and `WireJson`.
- **N4, new matched repeat with repair inactive.** Repeated checkpoint 1715 with the same observer and capture method as N3, leaving the bridge repair routines inactive. The repeat recovered N1's raw storage and display values and serialized the 17 observations.
- **N5, new later native checkpoint and wire capture.** Yuan Shao, `S10102`, checkpoint 1725 dated 201-08-02, English and repair inactive, using the same observer and wire capture. The isolated profile also had copies of the native custom-hero metadata files. Liu Shi's wire row carried stage `COUPLE`, level `BONDED`, favor 837 and total 1132. Both spouse roles remained present, and neither direction had an outgoing level key for the spouse.
- **S1, new synthetic replay.** Contract JSON decoded into the pinned server's inputs and the production `SpecialRelationReconciler` ran against fresh, active, and ended starting rows. No game data was generated or edited for this replay.
- **S2, new checkpoint-derived rewind replay.** Two-hero projections of N1 and N2 entered the real Kotlin session and ingestion services on disposable SQLite databases. The replay constructed JSON from observed storage and the measured N1 player row. It did not use original bridge batches, the rest of the roster, or pending commands.
- **S3, new bridge-wire rewind and lookup replay.** Repeated S2 with N3's 17 actual bridge observations as the earlier input. The later input remained the N2 projection. A test harness supplied the event envelope and called the same session, ingestion and lookup services in isolated databases.
- **S4, new replay with captured wire from both checkpoints.** Fed N5's 17 real bridge observations into the pinned server, rewound the session to N4's date, and then ingested N4's 17 observations. Compared the restored result with a fresh server on N4. The harness sends the captured native fields through the actual contract decoder, ingestion, persistence and both lookup perspectives. It supplies the event envelope instead of a live game connection.

## Field ownership and availability

| Field | Getter, receiver and target | What the current evidence establishes |
|---|---|---|
| Stored outgoing level | A's `AMPFPDCFKML` state, dictionary `CDGIJNJECOF`, key B | Independently available per owner for player or NPC. Null or failed reads omit the map. A complete map may be empty or lack B. An explicit code 0 represents a present key. |
| Player displayed level | `COAEICEFHJA.DDJGFAPIKFN()` on NPC A. It reads the player ID from `FDJBDOAONLG` and calls `KKOJJNOMPCC(playerId)` on A. | NPC → active player only in this overload. The self guard returns 8. `UI_HeroListInfoUI.NEALICDLJEB` calls this overload for the parenthesized number and calls the score getter on the same NPC with the player ID for the total. The target-taking level overload is a separate source. |
| Stage | `COAEICEFHJA.EIFHBOLCBLH` on NPC A, used by the player display resolver for the implicit player target | Codes 0–17 verified against the installed enum. No independent player → NPC stage or NPC-only pair stage has been established. |
| Favor | `COAEICEFHJA.AEGOGDEFHJD(string)` on A, explicit B | Bridge player observation passes the player ID. Other target-taking uses and bond scores do not establish a four-counter NPC relationship. |
| Respect, gratitude, approval | `CKPOBNJJCOL`, `FFNKNEOPCEI`, `LEGJPLMMDKJ` on NPC A, associated with the implicit active player in the bridge sample | Three per-record fields are captured together with favor. Reverse four-counter storage and NPC-only equivalents remain unresolved. |
| Representative total | `COAEICEFHJA.KKOJJNOMPCC(string)` on A with B supplied explicitly | Independent native resolver. Historical samples with matching sums do not establish that it always equals the four counters. |
| Raw role evidence | Owner A's scenario metadata and live state. B is a family entry, a key in `CBNFNNLDMML` or `MMLDBKMOPMP`, or an entry in `DNHEHPOACFA`. | Keep metadata provenance and each live membership. A confirmed absent key requires a complete read. A missing family baseline or conflicting inputs can make the entire normalized role map unavailable. |

**Capture ordering matters.** The no-argument level resolver can remove the NPC key from a native singleton map and clear the NPC's stored stage when the representative score is negative but at least −50 and the key is present. The bridge takes the stage reading before calling that resolver. An atomic wire object can therefore contain a pre-call stage and a post-call level. Capture raw save-deserialization state before invoking display routines and re-read the stage afterwards where that branch is suspected. The survey did not establish that this branch fired in any sampled save.

## Player-display stage and level matrix

This is the B1 mapping for the NPC → active player no-argument resolver on the stage-dispatch branch. The hostile score branch runs first and can return −1 through −6. Stage 0 uses the sign of the counter sum for 0 or 1. The self return of 8 is out of pair scope. Values in this table do not predict where a transition occurs.

| Native stage codes | Displayed level on stage dispatch | Recorded controls |
|---|---:|---|
| 0 | 0 or 1 | L1 recorded both, plus hostile level −4 with stage 0 |
| 1, 2 | 2 | L1 stage 1 |
| 3, 4 | 3 | L1 and L2 stage 3 |
| 5, 6, 10, 14 | 4 | L2 stage 5 |
| 7, 11, 15 | 5 | L1 sworn, spouse and blood; H2 stage 7 |
| 8, 12, 16 | 6 | H2 stage 8; the other two are resolver-confirmed |
| 9, 13, 17 | 7 | H2 stage 9; the other two are resolver-confirmed |

For **each** of 5, 6 and 7, level alone collides across stages in this resolver. Each level identifies one stage on stage dispatch if the sworn, romance, or blood branch is independently established. A confirmed actor-relative role can supply that branch only where its equivalence to the native progression branch is independently established. Scenario kinship and romance storage can coexist with independent stage evidence, and an inferred role from stage cannot serve as independent input. The general level-plus-role inference remains unresolved. A romance or blood observation of 6 or 7 currently travels as an unknown raw level because [the bridge maps those values only for stages 7–9](../../../../src/Hvtk.Bridge.Plugin/Interop/World/NativeRelationCodes.cs).

Keep a separate matrix for stored outgoing levels. NPC-only pairs have no confirmed stage join for that source. Historical sworn NPC controls H3 have no level key in either direction. L1's Yuan Shao/Ju Shou reload log reports stored world level 3 on both directions, alongside the NPC → player displayed level 5 and stage 7. That outgoing entry is a separate observation and does not populate the player-display matrix.

## Reciprocal roles

| Observation B relative to A | Possible reverse description A relative to B | Evidence required to share the structural fact |
|---|---|---|
| `CHILD` | `FATHER` or `MOTHER` | Confirm a matching parent field on B for A or equivalent trusted native metadata. A child label alone leaves the inverse unresolved. |
| `FATHER`, `MOTHER` | `CHILD` | A typed parent field identifies the structural connection. Keep an independently missing child entry missing in the observation. |
| `BROTHER`, `SISTER` | `BROTHER` or `SISTER` | Verify sibling membership and the reverse target's sex. The bridge uses the target's gender for each label. The sworn stage named `BROTHER` is independent. |
| `SWORN_BOND` | `SWORN_BOND` | Verify the bond's two endpoints and memberships. One direction leaves the other storage and its value unresolved. |
| `SPOUSE` | `SPOUSE` | Verify marriage independently of a romance dictionary key, and preserve each direction's live list membership. Record death and a severed marriage separately. |
| `BELOVED`, `LOVER` | Often the same label when the reverse source confirms it | The bridge uses a romance dictionary and spouse list, and uses player courtship stage to recognize beloved status. A stage-resolution fallback proves no reverse membership. NPC-only distinction and lifecycle rules require controls. |

Keep conflicting source memberships and their dates. A normalized one-role map loses the disagreement and can omit unrelated roles when normalization fails. Pair identity and structural claims with corroborating evidence can be shared. Native membership, resolved label, attitude, progression, and availability belong to directed observations.

## Paired controls and remaining sample coverage

| Run and pair | A → B | B → A | Scope |
|---|---|---|---|
| H1 / B1 / N4, Zhang He → Zhang Xiong | `CHILD` | `FATHER` | The installed scenario input and N4 bridge wire both carry the paired roles. The parent ID sorts first. The child is marked unshown in N4. L1 server storage from another checkpoint has the child row only. |
| B1 / N4, Liu Shi → Yuan Shang | `CHILD` | `MOTHER` | The installed child and mother entries agree and N4 bridge wire carries both. The child ID sorts first. |
| B1 / L2 / N4, Cao Ren → Cao Chun | `BROTHER` | `BROTHER` | Both scenario sibling memberships appear in N4 bridge wire and L2 persisted role rows. L2 native display on Cao Chun → Cao Ren is stage 15, level 5, counters 658/92/81/98. The DB copies that stance in reverse. |
| B1 / N4, Yuan Shang → Yuan Sique | `SISTER` | `BROTHER` | N4 bridge wire follows the target's gender in each direction, matching both raw scenario sibling entries. |
| H1 / N1, Guo Tu → Zhang He | Outgoing −3 | Entry absent in captured map | N1 reproduced both directions before display probing. The L1 DB has seeded favor −350 for Guo Tu and a zero-initialized reverse stance. The reverse zero is a server value. N1 had no explicit 0 in the outgoing maps of heroes marked shown. |
| H2, Lu Su → Lu Meng | Sworn entry present, no outgoing level before repair; stages 7/8/9 and display 5/6/7 in separate captures | Sworn entry present, no outgoing level before repair; no independent stage or counters | Stage 8 and stage 9 survived reload in the follow-up. The older downgrade occurred in the repair-enabled run, with the pre-repair boundary unresolved. |
| H3, Liu Bei → Guan Yu | Sworn value 100, no outgoing level | Sworn value 100, no outgoing level | The 22 previously replayed captures cover six NPC sworn pairs and show neither direction requires a level key. |
| H4 / L1, Liu Shi → Yuan Shao | H4 spouse-list and romance dictionary present; L1 stage 11, level 5, counters 912/97/100/98 | H4 spouse-list and romance dictionary present; progression toward the NPC unmeasured | L1 DB stores both directed spouse roles and mirrors the counters and stage. H4 and L1 are distinct snapshots from N1 below. |
| B1 / N1 / L2, Cao Cao → Cao Ren | No direct family entry in the baseline; N1 outgoing 3 | No direct family entry in the baseline; N1 outgoing 4 | N1 demonstrates two independent positive levels in the same NPC pair. L2 shows Cao Cao → Cao Ren ordinary Good Friend (stage 3, level 3) with Cao Ren as the active player in that separate run. |
| B1 / N1, Lu Bu → Yan Shi | No live sworn or romance key or spouse-list entry at the sampled date | The same three live sources lacked the reverse membership | Both records are marked dead in N1. The installed scenario rows identify both as parents of Lu Ji. Their earlier marriage and its death lifecycle cannot be reconstructed from this checkpoint alone. |

### N1 storage and display disagreement

Liu Shi (`WJ10290`) and Yuan Shao held romance value 833, a spouse-list entry, sworn value 503, and outgoing level 5 in **both** directions before display probing. The NPC stage was 7 at deserialization and in the first world state. The NPC display getter returned level 5 with stage 7 and counters 503/97/100/98, representative total 798. The player record's raw stage slot was 0. That slot is not a stage observation toward Liu Shi. These conflicting sources were already present in the saved checkpoint and survived the repair-free load. A normalized spouse label alone cannot explain the stage or reproduce the storage evidence.

On that same checkpoint, Zhang He and Yuan Shao held sworn value 800 and outgoing level 5 in both directions, with no romance membership or spouse-list entry. Zhang He's NPC observation was stage 7, level 5, counters 800/187/100/68 and representative total 1155. This is a separate sworn control from the overlapping spouse case.

### Controlled reload comparison

| Checkpoint 1715 boundary | Liu Shi → Yuan Shao | Yuan Shao → Liu Shi |
|---|---|---|
| N1, N3 and N4 deserialization and first world before repair | Sworn 503, romance 833, spouse list present, stored level 5, stage 7 | Sworn 503, romance 833, spouse list present, stored level 5 |
| N1 and N4 first display read with repair inactive | Native stage 7, displayed level 5, favor 503, representative total 798 | No player row in this direction |
| N3 immediately after `FinishLoad` | Sworn key absent, romance 833, spouse list present, stored level 5, stage 7 | Sworn key absent, romance 833, spouse list present, stored level 5 |
| N3 after restore and first display read | Sworn key still absent, stage 7, displayed level 5, favor 833, representative total 1128 | No player row in this direction |
| N3 and N4 serialized role and progression | Both send `SPOUSE`, `BROTHER` and `BONDED`. N3 sends 833/97/100/98 and total 1128; N4 sends 503/97/100/98 and total 798. | Both send `SPOUSE` and outgoing `BONDED`, with no `playerRelationship`. |

The first repair sweep removed exactly those two sworn keys and zero level entries. The next sweep removed nothing. The control pair Zhang He/Yuan Shao kept its sworn entries and NPC observation through repair. Liu Shi's stage stayed at 7 despite the confirmed removal, and the favor getter switched from the former sworn value to the romance value. Thus this checkpoint provides a real bridge observation with a stale-looking sworn stage alongside confirmed spouse storage after repair. It has no post-tick measurement.

## Cross-repository trace

| Source or case | First point where semantics change |
|---|---|
| Raw family, sworn and romance memberships | The [Bridge normalizer at baseline B2](https://github.com/hvtk-lab/game-bridge/blob/8a88cfe842a462188b985dda18a21327981e36e0/src/Hvtk.Bridge.Plugin/Interop/Bonds/SpecialRelationsNormalizer.cs) selected one role per owner and partner. The bridge could omit the owner's whole map when it could not normalize one input. The contract distinguished an omitted or null map from an empty map, and an absent key from an explicit zero in a complete level map. |
| Unknown level and stage codes | [Bridge code mapping](../../../../src/Hvtk.Bridge.Plugin/Interop/World/NativeRelationCodes.cs) retains unknown integers in wire wrappers. The [server outgoing reconciler](https://github.com/hvtk-lab/hero-ai-server/blob/bd02a44f50b5a96c1928faf290c4c0f79490b8c6/src/main/kotlin/io/github/hvtklab/heroai/server/service/NativeOutgoingReconciler.kt) skips unknown levels when applying simulated changes. |
| Directed native level without counters | The [server seeding rule](https://github.com/hvtk-lab/hero-ai-server/blob/bd02a44f50b5a96c1928faf290c4c0f79490b8c6/src/main/kotlin/io/github/hvtklab/heroai/server/domain/social/model/NativeSocialRules.kt) creates synthetic counters and stage. Level 5 without role seeds a friendship branch. Known level 6 or 7 without role seeds sworn progression. For the installed bridge's outgoing map, raw 6/7 are unknown wrappers and cannot enter that known-level fallback. A synthetic payload with known outgoing 6/7 can. |
| Native player row, stage and counts | [Native player reconciliation](https://github.com/hvtk-lab/hero-ai-server/blob/bd02a44f50b5a96c1928faf290c4c0f79490b8c6/src/main/kotlin/io/github/hvtklab/heroai/server/domain/social/seeding/NativePlayerBonds.kt) uses the NPC observation and places the resulting stance into both directions when allowed by pending-command guards. L1 and L2 persisted rows show this copying. The representative score and observed level are separate from the tier later calculated from the simulated stance. |
| Directed role missing in lookup | [Server lookup](https://github.com/hvtk-lab/hero-ai-server/blob/bd02a44f50b5a96c1928faf290c4c0f79490b8c6/src/main/kotlin/io/github/hvtklab/heroai/server/service/SocialOverviewService.kt) chooses the requested directional stance but falls back to the pair-wide role if the viewer has no directed row. It recomputes level from metrics, stage and resolved role. [Bridge formatting](../../../../src/Hvtk.Social.UI/Formatting/LookupDetailFormatter.cs) renders that projection. A missing reverse `FATHER` can consequently appear as the pair-wide `CHILD` in lookup. |
| Stale stage with missing live role | [Special-role reconciliation](https://github.com/hvtk-lab/hero-ai-server/blob/bd02a44f50b5a96c1928faf290c4c0f79490b8c6/src/main/kotlin/io/github/hvtklab/heroai/server/service/SpecialRelationReconciler.kt) creates a stage-derived role when the map is unavailable, and overlays it when the map is complete. S1 demonstrates both paths. A complete map missing the partner can end an active native role with reason `DIVORCED` when no stage-derived role or pending guard protects it. |

## S1 synthetic stale-stage replay

Same pair and metrics in each input. The role map is absent or `{}`. The NPC stage is either `GOOD_BROTHER` or `NONE`. The synthetic observation carries level `BONDED`, counters 700/300/100/100 and representative total 1200 to hold other inputs fixed. This deliberately permits a stage/level mismatch. The player contributes no reciprocal role. The initial native `SWORN_BOND` row, where supplied, is on NPC → player.

| Stage | Role map | Fresh | Active row | Previously ended row |
|---|---|---|---|---|
| GOOD_BROTHER | Omitted | Create | Retain | Recreate |
| GOOD_BROTHER | Complete with no partner | Create | Retain | Recreate |
| NONE | Omitted | No change | Retain | No change |
| NONE | Complete with no partner | No change | End as DIVORCED | No change |

The recreated rows are new directed `NATIVE` rows. This replay verifies reconciliation at the contract/server boundary. Existing integration tests also exercised server session rewind and historical death and divorce on synthetic events.

## Earlier-checkpoint rewind and lookup

The replay projected `SPOUSE` in both directions from confirmed spouse-list and romance entries, and level 5 from each outgoing map. It included the conflicting N1 NPC observation at stage 7 and left the atomic player row omitted for N2 because its post-load counters and displayed level were unmeasured. The earlier and later checkpoints show overlapping storage. They do not bracket a documented ceremony or severance.

| Server phase | Yuan Shao → Liu Shi role row | Liu Shi → Yuan Shao role row | Pair-wide role and stances |
|---|---|---|---|
| Later projection ingested | SPOUSE | SPOUSE | SPOUSE, COUPLE both ways |
| Earlier date accepted by session rewind, before ingestion | No active row | No active row | No active pair |
| Earlier projection ingested after rewind | SPOUSE | SWORN_BOND | SPOUSE, COUPLE both ways, favor 503 both ways |
| Earlier projection ingested on a fresh server | SPOUSE | SWORN_BOND | SPOUSE, COUPLE both ways, favor 503 both ways |

After rewind, the later rows were removed from the active view. The fresh database reproduced the conflicting directed role, so this fixture locates it in ingestion of the earlier observation. The server's stage-derived directed role and pair-wide relationship can disagree on the same batch. There were zero active memories and unacknowledged commands in these two-hero fixtures, so this result does not cover the fate of a real pending command or a future journal entry.

In S3 the same directed role conflict appeared with the actual N3 wire after rewind and in the fresh database. The stored pair was `SPOUSE`, stage `COUPLE` in both directions, with favor 833 in both directions. Switching the server lookup viewer showed `SPOUSE` from Yuan Shao's view and `SWORN_BOND` from Liu Shi's view. Both views returned `COUPLE` and computed level `BEST_FRIEND`, while the wire held `BROTHER` and `BONDED` on the NPC row. This identifies the first loss of the conflict at stage-derived special-role reconciliation and the later replacement of the observed level at the lookup projection.

S4 repeated the sequence with captured bridge observations on both sides of the rewind. After the August batch, both directed rows and both lookup views said `SPOUSE`. The accepted rewind cleared the August pair and its active role rows before the June batch was ingested. The June batch restored favor 503 in both stances and yielded `SPOUSE` from Yuan Shao's view and `SWORN_BOND` from Liu Shi's view. Both lookup views showed stage `COUPLE` and computed level `GOOD_FRIEND`. A fresh database on the June batch produced the same output. Zhang He and Zhang Xiong's lookup views showed `CHILD` and `FATHER` in all three ingested states. The role conflict comes from interpreting that checkpoint's observations, rather than from carrying an active role forward from August.

S4 covers the server side of T7 using captured batches from two isolated game loads. No live transport, pending-command carryover, ordinary transition between the checkpoints, or following game tick was exercised. The matched repair trial and rewind replay do not account for divorce, partner-death, or NPC-only relationship lifecycle changes.

## Regression cases and Phase 0B handoff

- Keep exact native observations by source, owner, target, time, and build. Use canonical pair ordering for identity. Preserve source unavailability, complete absence, explicit zero, and unknown codes as separate states.
- Keep native progression separate from inferred roles and simulated tiers. An observed level 5, 6 or 7 alone cannot create or revoke a bond. Apply the same rule to stale stage evidence and a single directional membership.
- Regression cases cover swapped lexical IDs and both UI perspectives with reciprocal parent labels; a missing reverse role with a known pair-wide role; asymmetric negative affinity with zero versus absent versus unavailable; level-only 5/6/7 on the outgoing and player rows; known `NONE` versus unknown stage; and stale stage with omitted/complete role maps against fresh, active and ended rows. Native replays also need post-transition reload with repair on/off, the T7 earlier checkpoint restore, and separate divorce and partner-death cases.
- Automated checks passed on the pinned versions. Bridge targeted suite 43/43, server targeted suites 17/17, S1 covered all 12 table cells, and S2–S4 exercised earlier inputs after rewind and on a fresh server.

The model can proceed with directional observations, shared identity and a way to retain unresolved evidence. Remaining areas include a fully joined NPC-only progression source, a live explicit-zero control, NPC-only unmarried versus affair controls, complete lifecycle captures, and a native panel check and lookup replay with a missing reverse role. The evidence for automatic bond repair from partial or contradictory observations remains insufficient.
