# Phase 0A.1 — Kinship, gentry and household service

**Status — Ready for Phase 0B handoff (K1–K19).** The [findings report](phase-0a-1-household-and-kinship-findings.md) records the catalogue audit, native resolver trace, checkpoint observations, ISIL verification and real-Steam gameplay trials. The separate [semantics handoff](phase-0a-1-household-and-kinship-semantics.md) records the proposed Phase 0B model. This phase follows the [Phase 0A findings](phase-0a-relationship-findings.md) and the [personal bonds and household design discussion](https://github.com/hvtk-lab/hero-ai-contract/blob/04ec81dbb3c8cdb1445c8a01dde600f9bebd55e0/docs/architecture/relationships/personal-and-household.md).

**Primary question.** Cao Cao and Xun Yu swear brotherhood. Cao Cao later invites Xun Yu into his household. Which facts coexist, which change, and what survives dismissal, reload and an earlier-save restore?

The deliverable is an evidence report for the Phase 0B model. Phases 0A.3–0A.6 cover government, duties, recruitment, diplomacy, schemes and military service. Record any changes to those systems at the household boundary. Leave their detailed rules to those phases. This investigation does not change production code, schemas, balance, eligibility or live saves.

## 1. Decisions the investigation must support

| Area | Decision | Evidence that would change the design |
|---|---|---|
| A1 · Direct family | Which typed parent, child and sibling links can establish one shared fact? | A reverse label is missing, depends on gender, or disagrees with the typed parent field. |
| A2 · Extended kin | Which ancestors, cousins, step-relatives and in-laws can be derived at a given date? | An intermediate hero is dead, absent or reverted, or a marriage ended through divorce rather than death. |
| A3 · Gentry | Can we preserve every historical membership while evaluating surname separately? | Multiple memberships, different surnames within one group, missing names or a household event changing a membership. |
| A4 · Household | What identifies the household, head, retainer and service interval? | The head changes but the organization survives, or the only observable fact is a player-relative flag. |
| A5 · Concurrent bonds | Can service coexist with an oath, marriage, courtship or blood link? | A raw entry disappears, the stage changes, or normalization hides a surviving entry. |
| A6 · Lifecycle | Which facts start or end on acceptance, refusal, dismissal, re-entry and succession? | Service changes without an equivalent change to faction, title or personal bond, or vice versa. |
| A7 · Metrics | Which counters and resolved values change on joining or at periodic updates? | A getter switches sources, the game already awards a gain, or a salary effect changes loyalty alone. |
| A8 · Family classification | What causes each native Family label, condition and panel row? | A retainer-only, spouse-only or sworn-only control triggers a supposed blood signal. |
| A9 · Generated heroes | Which records survive without scenario metadata? | A generated relative appears only in a player stage, runtime list or one direction. |
| A10 · Persistence | Can the same facts be reconstructed from the restored timeline? | A future membership, role, metric, memory or command survives rewind. |

## 2. Starting evidence and hypotheses

- **Game text.** In the installed `StreamingAssets/Json` catalogue, `InteractOption.json` option `1000504` describes *Invite to Family* (邀入家族) as household retainer service (家将). It advertises age 12 and level 3 minimums, level 5 for same-faction officers and restrictions on foreign rulers and their relatives. Check the actual decision branch. A description cannot establish success or the level source.
- **Conversation routes.** In `ConversationInfo.json`, start at `10001405`. Compare sworn `10006005`, spouse `10015305`, relative `10015805`, ordinary acceptance `10016005`, same-faction restriction `10016105`, capacity `10016305`, loyalty refusals `10015905` and `10017105`, re-entry `10000919` and faction entry `10008809`. Verify the executed effects, not just the remarks.
- **Recorded behavior.** Phase 0A runs N3/N4 showed that removing sworn keys could change effective favor from 503 to 833 while leaving stage 7. N4/N5 showed a spouse role and level 5 at both stage 7 and stage 11. Never reconstruct progression from role and tier alone.
- **Bridge behavior.** [HeroInterop](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs) combines faction, special roles, retainer and non-spouse-relative conditions for player-circle inclusion. Log each predicate independently. A combined result cannot identify its cause.

Test three competing explanations for each changed label. The underlying membership may have changed, a resolver may prefer a different surviving source, or the bridge/server may have collapsed several facts into one. Locate the earliest difference before assigning a cause.

## 3. Prepare a controlled run

1. Read the [worksheet-first protocol](../../relationship-verification.md#guardrail-rule-worksheet-first) and [binding map](../../binding-map.md). Record the current Steam build, binary identity, locale, scenario, date, player, installed mods, bridge/contract/server revisions and local changes. Confirm IDs against this installation.
2. **Workspace, profile, DB and cleanup hygiene (no disk pollution).** Test directly in the real Steam game installation so mod support (`TKUIKit`, `HVTK`, `Swift Bonds`) stays intact and no redundant multi-GB game copy or separate Unity profile (`LocalLow\HvtkTest`) is created. Before any trial, back up baseline Steam saves into the single consolidated private evidence folder (`%LOCALAPPDATA%\HVTKLab\phase0a-evidence\saves\`) and save trial checkpoints only into unused high slots (for example slots 11–15). When a control specifically requires repair-off or native-only behavior, temporarily move only the relevant plugin DLL out of `BepInEx\plugins` and restore it right after—disabling sync alone does not bypass `FinishLoad`. For server replay, always use disposable temp SQLite databases created and deleted by the test (`Files.createTempDirectory`) and never mutate `%LOCALAPPDATA%\HVTKLab\hero-ai-server\data\memory.db`. Delete transient Cpp2IL/ISIL dumps and keep all work in the current checkout. Record any pending commands and whether UI was opened.
3. Complete the [storage worksheet](../../relationship-verification.md#worksheet-template) for both directions of a native control and the affected pair. Use existing mod-applied examples where available. For each trial specify one hypothesis, the variable changed and what would disprove it.
4. Start with static data and recorded traces. Follow the [inspection rules](../../../../AGENTS.md#4-native-inspection--decompile-tools) for unresolved fields. Verify native bodies or runtime reads before claiming behavior. Keep all curated traces, backup saves, patches and scratch tests grouped under one private evidence package (`%LOCALAPPDATA%\HVTKLab\phase0a-evidence\`) outside source control; never leave duplicate game installs, orphaned worktrees or raw dumps on disk. Use normal gameplay on unused save slots for transitions. Do not inject bonds or edit counters to manufacture a control.
5. Capture raw storage before any display call. Phase 0A found a resolver branch that can clear stage state. Read the stage again after the call and note any side effect. If an earlier boundary is inaccessible, record that limit.

## 4. Establish independent sources before testing invitations

| Source | Investigation procedure |
|---|---|
| Scenario family | Trace `Hero.json` through [GameMetadataReader](../../../../src/Hvtk.Bridge.Plugin/Capture/GameMetadataReader.cs). Record father, mother, children, family and target gender separately. Keep `brother` (sworn) distinct from biological siblings and `couple` from a current live marriage. |
| Historical gentry | Build both hero-to-gentries and gentry-to-members indexes from `GentryInfo.json`. Count missing IDs, duplicate entries, multiple memberships, blank surnames, mixed surnames and singleton buckets. Compare raw membership, shared surname and their intersection. Keep singleton and mixed groups in the evidence. |
| Live household | Trace the household panel, invitation effect and dismissal handler to their backing records. Identify the owner or singleton, household key if any, head, member list, reverse affiliation, service type and availability. Check NPC households separately. A player-only flag cannot identify every household. |
| Family signals | Compare `4/家将/3/0/0/`, `4/配偶之外的亲属/3/0/0/`, partner-specific native relation kind, player-facing stage 15–17, scenario roles and UI labels. Record the receiver, explicit or implicit target, raw result, score and call order. |
| Personal bonds | Read sworn dictionary and hero list, romance dictionary, spouse list and related hero entries before the [legacy normalization used for the Phase 0A baseline](https://github.com/hvtk-lab/game-bridge/blob/8a88cfe842a462188b985dda18a21327981e36e0/src/Hvtk.Bridge.Plugin/Interop/Bonds/SpecialRelationsNormalizer.cs). Preserve every simultaneous membership and value, including contradictory ones. |
| Progression and availability | Separate outgoing map entries from player displayed level, stage, four counters and representative score. Track shown, dead, captive and off-roster status. Reconstruct [roster trace deltas](../../relationship-verification.md#read-only-probes) against the baseline before interpreting absence. |

For extended kin, write each derivation as a path of dated, directed facts. Test ancestors two and three generations away, siblings sharing one parent, an uncle or aunt, cousins, step-parent and parent-in-law in both views. Include a deceased parent bridge such as Sun Ce → Sun Jian → Wu Guotai if supported by the scenario. Compare active, partner-died, divorced, superseded and reverted spouse evidence separately. Report the native label, inferred connection and proposed policy as three distinct results.

## 5. Primary experiment — Cao Cao and Xun Yu

Use Cao Cao (`WJ10001`) as player and Xun Yu (`WJ10082`) as the candidate. Confirm scenario availability, actual sworn status, household, faction, age, loyalty, capacity, location and other eligibility gates. If the pair cannot perform a route, preserve the refusal and repeat with an eligible substitute. Keep substitute results separately identified.

```mermaid
flowchart TB
    B["B0 · Eligible pair before either action"] --> S["S0 · Confirm oath"]
    B --> H["H0 · Confirm household service"]
    S --> C["Control · No invitation"]
    S --> I["Invite after oath"]
    I --> A["Accepted · Verify service"]
    I --> R["Refused or cancelled"]
    H --> O["Attempt oath after service"]
    A --> D["Dismiss from household"]
    D --> J["Attempt re-entry"]
    A --> L["Reload with repair off and on"]
    L --> W["Restore pre-invitation S0"]
```

- **Oath first.** Capture B0, then confirm the oath using independent storage and both views. Save S0 before inviting. Fork S0 into an invitation run and a no-invitation run advanced through the same dates. Record the conversation branch, actual household entry and any simultaneous faction transfer.
- **Service first.** Return to B0 for an H0 branch if permitted. Attempt the oath only after confirming service. If same-faction eligibility makes H0 unreachable, document the gate. A different faction or pair is a separate comparison, not a matched reversal.
- **Exit and return.** From confirmed overlap, dismiss, observe the next tick, then try re-entry. Compare the identity of the household and the service interval. Check for duplicate personal or organizational entries.
- **Interpretation.** Call coexistence confirmed only when a household source and independent bond evidence refer to the same participants at the same boundary. Report separately whether this persists through the next tick and reload. If an invitation also changes faction, isolate a same-faction control before attributing changes to service.

### Steam comparison at Guandu

Use the user-prepared Cao Cao campaign in Battle of Guandu (`S10102`) as a separate same-faction comparison with HVTK, TKUIKit and Swift Bonds. Preserve a clean starting save before a dev-tools metric adjustment or quick action. Record which mod option and native event chain ran, when the personal roster changed, and whether the native Proposal menu changes afterward. The original 190 campaign remains the free-officer path for observing the stock eligibility conditions.

### Additional controls

| Run | Case | Comparison and falsifier |
|---|---|---|
| H1 | Ordinary unrelated retainer, same faction without service, unrelated outsider | Compare every Family signal. A positive retainer-only result rules out using that signal alone as proof of blood. |
| H2 | Same-faction level 4 versus 5, and eligible free officer | Record displayed level, stored level, stage, route and outcome. Compare capacity, loyalty, age and ruler-relative restrictions. Do not infer a threshold from unmatched saves. |
| H3 | Spouse invited, retainer later married, unmarried romance where available | Compare list-backed spouse, dictionary-only romance and stage. Record whether service is automatic, optional, blocked or independent. |
| H4 | Parent and child, siblings, step-relative | Use Zhang He and Zhang Xiong, Liu Shi and Yuan Shang, Cao Ren and Cao Chun or equivalents. Swap viewer and ID ordering. Test before and after service. |
| H5 | Cao Cao and Cao Ren, mixed-surname gentry pair, multi-gentry hero | Verify shared historical membership without direct parent evidence. Compare Meng Huo and Zhurong and both memberships of Zhuge Liang where present. A gentry match alone does not prove genealogy. |
| H6 | Two fellow retainers, another household, borrowed officer or mercenary | Check whether service belongs to one head, household, temporary assignment or residence. Look for false sibling or clan labels. |
| H7 | Transfer, withdrawal, captivity or head death | Compare active head, successor, member list, faction and personal bonds. Distinguish temporary roster loss from dismissal. |
| H8 | Generated child, custom hero and missing metadata control | Compare player and NPC-only pairs. Inspect runtime family lists independently of static files. A blood stage without a typed role leaves the specific inverse unknown. |
| H9 | Salary, residence and family standing | Follow the matched comparisons below. Check for changes without personal interaction. |
| H10 | Refusal, cancellation, dismissal and re-entry | Compare pre-action and final membership, pending state and journal. Failure or UI closure alone cannot establish a completed transition. |

### H9 · Measure effects without counting them twice

Compare equal elapsed time in service and no-service branches. Where normal saves permit, vary salary payment, residence comfort or safety, and family standing one factor at a time. Compare levels 4, 5 and 6 around a missed household payment. Identify which getter the rule reads. Record the first day, monthly and quarterly boundaries separately, including intervening events, salary, city funds, traits and active modifiers.

For each owner, record before and after values and calculate **change in the service branch minus change in the control branch** for each counter, representative score and political loyalty independently. A source switch, unmatched event or simultaneous faction change prevents a causal estimate. Preserve the observations and flag the confounder. Compare native-only and sync-enabled results before proposing any simulation gain.

## 6. Timing, persistence and server replay

Apply the [T0–T7 protocol](../../relationship-verification.md#milestones-t0t7) to the primary invitation and dismissal. Save a pre-action checkpoint for each transition.

| Boundary | Required observation |
|---|---|
| T0–T1 | Immediately before and after the native effect, before display or sync. Record raw memberships and the actual result. |
| T2 | Refresh both profiles, Connections, Officer List and household panel. Switch viewer where supported. Compare raw state before and after UI reads. |
| T3–T4 | Next day and monthly processing. Extend H9 through the quarter boundary. Check role changes, counters, eligibility and journal. |
| T5–T6 | Save and reload the same checkpoint twice from the same unused trial slot in the existing profile. Compare deserialization, first world state, repair sweep, first capture and first accepted sync. Hold all other settings fixed. |
| T7 | Ingest the later state, then restore the earlier save. Compare before sync, after the first accepted batch and after the next tick with a fresh database initialized from the earlier save. |

Trace native source → bridge capture → serialized observation → contract decode → directed role rows and pair stances → lookup from each viewer. Record exactly where a value becomes unavailable, mirrored, synthesized or replaced. If the wire omits household identity, stop that trace at the omission. Do not reconstruct it from player-circle inclusion.

Use disposable SQLite databases and match production session and ingestion dependencies, including `nativeOutgoingBaselineDao` for **both** services. Include an asymmetric NPC control alongside the player pair. Record campaign key, epoch, batch, date, pending commands and repair setting. Label synthetic envelopes and reduced rosters. Report any differences from production.

- Replay an omitted role map, an empty map, a complete map lacking the partner and a conflicting role with fixed progression. Compare fresh, active and ended starting rows. Include absent, zero and unknown outgoing levels.
- Compare both viewer labels with and without a reverse role. Track whether stage evidence alone recreates a sworn row, hides a spouse, or turns service into blood.
- Compare active rows, reverted history, outgoing baselines, proposals, crush flags, memories and unacknowledged commands after rewind. Test pending changes in isolated server fixtures without dispatching them to the game.
- Record expected and actual values with assertions for repeatable cases. Preserve sanitized fixture descriptions, inputs, commands and results so later tests can reproduce a failure without shipping game data.

## 7. Evidence worksheet

Copy one record per pair, run and boundary. Link each to the full storage worksheet and a curated trace reference. Keep the UI viewer separate from the owner of a measured value.

**Run** — ID, build, scenario, player, date, checkpoint, branch, control, T boundary, repair and sync state.

**Question** — prediction, falsifier, changed variable and other differences.

**Organization** — household key, head, roster read status, service dates, faction, gentry IDs, surname comparison, residence and assignment.

| Observation | A → B | B → A |
|---|---|---|
| Owner, target, getter, viewer | ? | ? |
| Typed family roles, source and dated derivation | ? | ? |
| Retainer, relative and native Family predicates | ? | ? |
| Raw sworn, romance and spouse storage | ? | ? |
| Outgoing map, key and value | ? | ? |
| Stage before and after display, path and displayed level | ? | ? |
| Favor, respect, gratitude, approval, representative score | ? | ? |
| Normalized role, wire presence, server row and lookup | ? | ? |
| First discrepancy, side effects and evidence reference | ? | ? |

Use `?` for unmeasured, `unavailable` for a failed or unsupported read, `{}` for an empty map, `absent` for a missing key in a complete map, `0` for explicit zero and `unknown(n)` for an unmapped code. A measured `NONE` stage is distinct from all missing states. Mark each conclusion confirmed, inferred or unresolved with its build and direction.

## 8. Deliverables and decision gates

Write a companion findings report in this directory. Include the following items.

- [ ] A1–A10 coverage ledger with run IDs, controls, gaps and evidence for each result. Distinguish static data, game text, resolver logic, gameplay and synthetic replay.
- [ ] Source ownership map and Family signal comparison covering household-only, blood-only, spouse-only, sworn-only, clan-only, overlap and unrelated controls.
- [ ] Cao Cao and Xun Yu timeline with both directions, sequence reversal, refusal, dismissal, re-entry and T0–T7 results. Name any substitute or inaccessible boundary.
- [ ] Gentry audit and dated kinship paths, including multi-membership, generated heroes, death, divorce and rewind.
- [ ] Metric comparison with source changes and confounders. Identify any effect that the game already applies.
- [ ] Reproducible server cases and a handoff separating observed membership, derived labels, independent attitudes and unresolved conflicts. Pass faction changes, title effects, political loyalty and officer availability to phases 0A.3–0A.6.

**Clan heads entering service.** [K19](phase-0a-1-household-and-kinship-findings.md#k19--zheng-hun-and-the-zheng-clan-of-xingyang) extends A3–A7. At implementation, compare the original Family Details and appointment with the player roster before relying on a missing profile label. Preserve individual service, temporary borrowing and family annexation separately.

**Proceed to 0B design** when each decision has evidence or an explicit unknown that the model can preserve. An unavailable control leaves the corresponding claim open. If a household-only control triggers Family, exclude that signal as standalone proof of blood. If concurrent facts collapse into one role, require separate representation. If removal changes effective metrics or sources disagree, defer automatic repair. No conclusion in this phase authorizes revoking a marriage or modifying an existing campaign.
