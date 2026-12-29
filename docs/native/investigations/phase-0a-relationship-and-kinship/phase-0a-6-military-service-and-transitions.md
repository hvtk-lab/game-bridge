# Phase 0A.6 — Military service and transitions

[Roadmap](README.md) · [Households](phase-0a-1-household-and-kinship-findings.md) · [Capabilities](phase-0a-2-hero-capabilities-findings.md) · [Governance](phase-0a-3-governance-and-authority-findings.md) · [Internal affairs](phase-0a-4-internal-affairs-findings.md) · [External affairs](phase-0a-5-external-affairs-findings.md)

**Status — planned.** Steam reference build `27142855`, release `1.1.1`. Older diagrams use `0A.2d`. This is the last native investigation before 0B. Examples are hypothetical unless linked to prior evidence.

**Central question.** A Governor leaves a civil duty to serve under another commander. The army loses, the Governor is captured and the city changes hands. Who can give the next order, what commitments survive, and what could each person reasonably know about the loss?

## 1. Decisions for Phase 0B

| Decision | Discriminating evidence |
|---|---|
| Who commands whom, for how long? | Civil office, unit ownership, temporary field command and household obligations can point to different people. |
| When can a hero act again? | Departure, final operation, recall, release, arrival and eligibility for another duty may have separate dates. |
| Which service ended? | Loss of a posting, change of city control, captivity and confirmed new employment have different consequences. |
| Who shares an experience? | A battle roster identifies sides. A witness or named report may separately identify an order, rescue or act of individual courage. |
| What should the mod decide? | Identify the current decision maker, available information, competing options, execution authority and observable confirmation before proposing any takeover. |
| Which history remains valid? | A correction changes what someone believes. A rewind can remove the event, report, resulting intent and command. |

Read the sibling `hero-ai-contract` checkout’s `docs/architecture/relationships/faction-and-service.md` §0A.6, `docs/architecture/activities/outcomes-and-attribution.md`, `docs/vision/authority-and-delegation.md` and `docs/vision/information-and-beliefs.md`. Compare with the accepted `hero-agency`, `battle-consequences`, `campaign-continuity`, `native-social-observations` and `social-simulation` specs under `openspec/specs/`.

**Stop rule.** Follow a discrepancy only if it changes authority, availability, service history, attribution, learning or restore behavior. Leave combat math, AI weights, exhaustive permutations, production changes and replacement logic to later work. Record a consequential unknown with its smallest resolving observation.

### Eight questions for each primary case

| Question | Record from that hero’s perspective |
|---|---|
| Why reconsider now? | Summons, threat, release, vacancy, routine responsibility or personal commitment. |
| What clue existed? | Order, visible deployment, missing commander, report or offer, with source and date. |
| Who could receive it? | Participant, office holder, household contact or messenger. Separate access from receipt. |
| What could help interpretation? | Prior campaigns, local knowledge, skill or trust in the source. Keep recognition uncertain without evidence. |
| How long could they act? | First and last opportunity, travel, deadline, delay and any new restriction. |
| What competed for attention? | Civil duty, troop obligations, divided loyalty, family risk or another claim on the same officer. |
| Which choices were available? | Actual options and disabled reasons for accepting, refusing, delegating, waiting or returning. |
| Who experienced consequences? | Direct participants, affected people and informed observers. Separate measured growth, credit and possible personal learning. |

## 2. Run the smallest useful investigation

1. **Start offline.** Review K16–K18, G-series offices, I1–I3 and I7–I8, E2–E3 and E5–E10. Check existing logs, battle captures and tests. Search installed help, English labels, `InteractOption`, `Mission`, `Strategy` and related data for orders, deployment, return, custody and changes of allegiance. Record build, file, ID and exact gate. Distinguish text, signature, observed execution and inference.
2. **Choose two cases.** A follows one identifiable officer from a civil posting through deployment and return or interruption. Prefer a Governor with a visible task and one officer who stays behind. B follows an existing captive through release, refusal or confirmed service. Reuse an existing battle or natural transition for both where possible. A blocked option plus existing evidence can substitute for an unavailable case.
3. **Protect the campaign.** Use the current checkout, Steam installation, profile, mods and settings. Back up relevant saves and account for autosaves before live play. Use only confirmed empty manual slots. No new worktree, Workset or profile. Prefer Guandu `S10102`, Cao Cao `WJ10001`, after checking actual offices and rosters. Do not force defeat, death, betrayal or loss of a city to complete a row.
4. **Archive privately.** Under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a6\run1\` record build, scenario, language, difficulty, mods, player, starting day, save hash, parent branch, sync state, epoch and dated screenshot/log references. Label each reload separately. Keep raw catalogues, private captures and dumps outside git.
5. **Inspect selectively.** Follow [native inspection rules](../../../../AGENTS.md#4-native-inspection--decompile-tools). Use `ilspycmd` for signatures first. Only inspect a narrow `cpp2il` reader or writer if a material distinction remains. Avoid changes to game state or production code for measurement.

## 3. One record per episode

Use stable hero and unit identifiers where available. Keep date ranges when timing is uncertain. At each boundary record the source, viewer, active authority, task, location and next permitted action. Record a skipped stage as such.

| Boundary | Case A — deployment | Case B — custody or service |
|---|---|---|
| B0 Before | Office, district, unit, household, active work, city control, available orders | Employer, captor, custody location, prior appointment, existing ties |
| B1 Decision | Issuer, commander, deputy, consent, blocked option and displaced work | Who can offer, release or intervene, who responds, actual terms |
| B2 Underway | Departure, route, actual position, visit and reassignment options | Continued detention, negotiation, travel or changed custodian |
| B3 Outcome | Result and named participants, recall, capture or interruption | Refusal, acceptance, rescue, release or other explicit result |
| B4 Consequences | Return, replacement, restored or lost task, first confirmed availability | Arrival, service, new posting, independent household status and first available action |
| B5 Restore | Compare next tick, same-save reload and earlier checkpoint | Check surviving custody, response, employer, memories and queued decisions |

## 4. Military authority, availability and consequences

### M1 — Unit ownership and command

Compare faction armies, household troops, deputies and hired forces. Identify troop owner, payer, commander, issuing principal, delegated scope and dates. Check whether control of a force gives the same authority over its officers outside deployment. Preserve any unobserved role.

### M2 — Deployment and civil office

Compare one officer before selection, on campaign and after return. Check who may mobilize, redirect, replace or recall them. Does the Governor retain title, jurisdiction and income while serving under another commander? Check a remaining officer for acting authority. A title alone cannot establish who handled civil work.

### M3 — Availability across competing duties

For each observed phase record home, affiliation, assigned city, actual location, destination, task and separate eligibility to visit, command and accept work. Compare one interrupted duty with I2 Economy or I8 Research. Did it pause, end, resume or pass to a replacement? Use E2 envoy return and E7 scheme expiry as comparisons. Check recall versus actual release from duty. If a truce affects travel, verify the exact route restriction and resulting mission state.

### M4 — Participation, outcomes and development

Match one deployment to the battle result by participants, sides, place and interval. Distinguish assigned, arrived, fought, withdrew, wounded, captured and deceased where evidenced. Compare named credit, Merit, Renown, Loyalty and proficiency with the earlier profile. Require a linked result for attribution. Record what the hero could learn even when no numeric growth is visible. Compare the observable outcome with the server behavior in M10.

## 5. Captivity, allegiance and continuity

### M5 — Custody and release

Record captive, captor, custodian, detention site, rescuer, sponsor and destination independently. Compare rescue, ransom, diplomatic return, release and escape where described. Look for E5–E7 result wording if encountered. Check when a freed officer can receive orders. Use the [relationship worksheet](../../relationship-verification.md) to distinguish gratitude toward rescuer, sponsor and player.

### M6 — Recruitment and returning service

Follow a captive offer or returning officer. Separate approach, refusal or retry, acceptance, exit from custody, travel, roster membership and first appointment. Compare with I5 free recruitment. Identify gaps between service periods, retained ties and any old claims. Confirm household admission and military command independently. A returning officer may have a new mandate under the same ruler.

### M7 — Withdrawal, defection and territorial change

Compare voluntary departure, defection, rebellion, reassignment and capture with a city changing hands. Inspect the former and new rosters, incumbents, unit control and pending work. Check I8 research ownership if a host or contributor changes. Use Zhen Mi’s disappearance from Ye in E7 as a control. A missing row or falling hero count cannot name a cause. State which event or identity match would resolve it.

### M8 — Death, succession and dissolution

Use existing evidence first. Separate death confirmation from absence, succession from territorial conquest and new employment from inherited authority. Recheck command, treaties, pending missions, custody and personal promises after a ruler change. For an execution, distinguish the order, executor, surviving relatives and who learned what. Kinship alone cannot establish knowledge or retaliation.

## 6. M9 — Three accounts and ownership of decisions

Choose one episode with competing interpretations. Record **occurrence → access → receipt → recognition → response** separately for a participant, an affected authority and an absent colleague or relative. Keep the player log separate. Give one alternative explanation per viewer. A commander may know a deputy failed to return long before learning the deputy was captured.

For one consequential decision, such as assigning a replacement, answer the following.

| Question | Evidence needed before 0B |
|---|---|
| Who decides today? | Player, identified native automation, delegated officer or unknown. Distinguish who issued the order from who executed it. |
| What could explain the choice? | Information available then, feasible alternatives, preferences, obligations and constraints. Label inferred motives. |
| What could the mod own? | First observe the action and model informed NPC reactions. Identify a candidate for later mod selection only if native execution and confirmation are distinguishable. |
| What prevents a conflicting order? | Identify the existing decision source, when its mandate ends, how to detect a competing action and when to defer. Recheck eligibility before execution. |
| How would we explain the outcome? | Preserve the reason for the choice separately from uncertainty, refusal and actual execution. A plausible story after the event cannot establish the original motive. |

Preserve native directional relationships and special roles. Keep simulated NPC beliefs and personal changes tied to evidence available to each hero. Two reports of one rescue can teach different people without granting a second reward.

## 7. M10 — Capture, replay and rewind

Trace [battle capture](../../../../src/Hvtk.Bridge.Plugin/Capture/BattleEventCapturer.cs), [battle interop](../../../../src/Hvtk.Bridge.Plugin/Interop/World/BattleInterop.cs), [events](../../../../src/Hvtk.Bridge.Core/Wire/EventWire.cs) and [hero observations](../../../../src/Hvtk.Bridge.Core/Wire/HeroWire.cs) through accepted sync, `EventIngestionService`, `BattleBondProcessor` and `SessionService`. For each case classify direct evidence, interval inference, UI only, unavailable and conflicting observations. Preserve absent, unreadable, empty, zero and literal dash.

- Compare the UI roster with `BattleEnded` sides, winner, participants and optional troop counts. Review the capture filters for fewer than two distinct officers and unchanged known troop counts. A missing event alone cannot prove that no deployment occurred.
- Check the accepted battle scenarios against existing tests. One eligible two-sided battle creates a shared memory with comrade effects restricted to same-side pairs. A repeated single officer gets no battle outcome. An NPC-only defeat must not notify the player as a participant. Shared participation does not reveal every private order.
- Separate pointer/date capture suppression, batch retries, duplicate reports and distinct battles on the same day. Check that no reward or experience is duplicated. Verify any use of `DeceasedHeroIds` against a named source.
- **Restore example.** A commander is captured on day 10, a deputy learns on day 12 and orders a replacement on day 13. Restore day 11 and compare with a fresh load of that checkpoint. Custody should match the save while later knowledge and dependent orders disappear. Restore day 9 and check that capture also disappears. On continued play a corrected report should preserve the history of earlier decisions.
- Use disposable SQLite only for transported data. Label live checks, source review, replay and design expectations separately. Record missing observations wherever runtime verification is impossible.

## 8. Completion and handoff

Publish `phase-0a-6-military-service-and-transitions-findings.md` beside this plan and link it from the roadmap. For each check record the strongest source, decision, uncertainty and smallest useful follow-up.

- [ ] M1–M4 identify a command interval, civil overlap, availability and independently supported battle consequences.
- [ ] M5–M8 distinguish custody, service, territorial control and succession. Document blocked or unobserved paths without manufacturing outcomes.
- [ ] Both primary cases cover the eight agency questions and B0–B5 or name the unavailable boundary and best substitute.
- [ ] M9 gives three viewer accounts, a separate player view and one decision assessed for possible later mod ownership.
- [ ] M10 compares capture with the accepted battle guarantees and identifies duplicate, rewind and stale-order risks.
- [ ] Hand 0B a short list of decisions supported across 0A, unresolved conflicts and which observation would change each decision. Keep build-specific evidence in `game-bridge`. Propose shared design or spec changes only where the findings justify them.
