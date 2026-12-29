# Phase 0A.4 — Internal affairs, recruitment and technology research

[Roadmap](README.md) · [Households](phase-0a-1-household-and-kinship-findings.md) · [Capabilities](phase-0a-2-hero-capabilities-findings.md) · [Governance](phase-0a-3-governance-and-authority-findings.md)

**Status — planned.** Reference build `27142855`, release `1.1.1`. No new gameplay findings are asserted here. Use the sibling `hero-ai-contract` checkout. Read `docs/architecture/hero-agency/README.md` and `activities/README.md` under that architecture directory. The shared design criteria are in `openspec/specs/hero-agency/spec.md` (change `introduce-hero-agency`). Use `openspec/README.md` there for handoff conventions. Keep native evidence here.

**Central question.** Cao Cao needs food, a new administrator and a technology upgrade. If Xun Yu could help with all three, what can he actually do, who can ask him, what opportunity would the faction give up and what could each participant learn afterward?

## 1. What this phase should decide

| Decision for Phase 0B | Evidence that would change the design |
|---|---|
| How should a duty be represented? | Continuous posting, one-off commission, repeated work or a project shared by several officers |
| How should authority be represented? | An officer may propose work, approve it, execute it, spend funds or receive benefits in different capacities. |
| When has recruitment succeeded? | An approach, acceptance, departure, arrival, confirmed service and first assignment may occur at different times. |
| Who owns research? | A city can host work while a household or faction pays, gains an unlock or retains it after a transition. |
| How does experience affect a hero? | Native learning, actual performance, recognition and the opinions of witnesses can change independently. |
| What can the bridge report responsibly? | A direct action result may identify participants. Two snapshots may establish only that something changed between them. |

**Stop rule.** Pursue a native detail only when competing explanations would change an entity, relationship, decision, observation, attribution or learning opportunity. Accept a native rating or result when its meaning and scope are clear. Defer production formulas, success probabilities, rounding, exhaustive permutations and balancing. This phase designs no DTOs, tables, scoring rules, commands or repair logic.

### Eight questions for the same three episodes

Apply these questions to the existing domestic, recruitment and research examples. Use one short note per case and expand the clearest one in I9. An unknown answer is valid. No extra trial is required solely to fill a field.

| Ask from the hero's perspective | Record when available |
|---|---|
| Why reconsider now? | A request, change, opportunity, deadline or routine duty. Label inferred pressure as hypothetical. |
| What clue was available? | Inventory report, vacant post, referral, available project or order and its age. |
| Who could receive it? | A participant, office holder, witness or contact. Separate possible access from confirmed receipt. |
| What could help interpret it? | Skill, experience, trust in the source or knowledge of a local condition. A rating cannot prove recognition. |
| How long was action possible? | First and last known opportunity, delay, travel and expiry. Preserve uncertain intervals. |
| What competes for attention? | Existing work, promises, divided loyalties, resources or another urgent need. |
| What alternatives remained? | Act, ask, refuse, counter, delegate, defer or continue. Identify which options actually existed. |
| Who experienced consequences? | Executor, sponsor, affected people and informed observers. Separate outcomes from possible learning. |

**Evidence boundary.** The bridge can report an observable warning, assignment or refusal. An NPC's concern, recognition time and reason for waiting remain unknown unless independently evidenced. Keep AI interpretations in a separate column. Do not search for internal pressure formulas or invent a native timer.

## 2. Run the smallest useful investigation

1. **Reuse existing evidence first.** Cross-reference K16–K18, C3–C6, C8, C11–C12 and G1–G8. Review the installed menus, help text, existing traces and the current bridge projection. Report differences between versions. A tooltip describes a possible rule. It cannot establish who acted in a particular save.
2. **Use the current checkout, installed Steam game and existing player profile.** No separate worktree, game copy or test profile. Keep the current mods and settings. Before gameplay, back up relevant saves, account for autosaves and use only confirmed empty manual slots. Keep existing evidence intact.
3. **Choose one useful baseline.** Prefer Guandu `S10102` with Cao Cao `WJ10001`, Xun Yu `WJ10082` and Xu Shu `WJ10111` if the save supports the case. Recheck the roster, office, posting, household, current task and available candidates. A previously recruited Xu Shu cannot serve as a free candidate on that date. Use another available candidate and record why.
4. **Record provenance once.** Under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a4\<run>\` keep scenario, build, player, language, difficulty, loaded mods, sync state, save hash, game day, parent run and references to logs or screens. Keep private data out of git. Use disposable SQLite only for replay of fields already transported.
5. **Observe through ordinary play.** Prefer an existing assignment, one recruitment approach and one available research project. Reuse these cases across the checks below. Add a comparison only to resolve an important ambiguity. If blocked, preserve the exact unavailable action or missing perspective and proceed with independent cases.
6. **Escalate selectively.** If a material question survives the observations, follow the [inspection rules](../../../../AGENTS.md#4-native-inspection--decompile-tools) for the smallest relevant reader, writer or permission check. Keep dumps outside git. Do not change production code or manufacture a state to complete the matrix.

## 3. A common record for all three activities

```mermaid
flowchart LR
    P["Proposal or direct order"] --> A["Accepted assignment"]
    P --> F["Refused or unavailable"]
    A --> W["Work or travel"]
    W --> I["Interrupted or reassigned"]
    I --> W
    W --> R["Result reported"]
    R --> S["State change confirmed"]
    R --> U["Outcome unresolved"]
```

This is a guide to possible observations. Local duties may start immediately. Continuous work may have repeated settlements. A valid failure can leave the world unchanged. Do not insert unseen steps or treat every tick as a new assignment.

| Boundary | Record only what is observable |
|---|---|
| B0 Before | Viewer, date, authority, candidates, availability, current work, relevant rating, active effects, resources and prior affiliations |
| B1 Decision | Requester, principal, approver, actual issuer, target, quoted cost, preview, restrictions and reason if refused |
| B2 Underway | Executor, contributors, posting, current location, travel, active task, resource reservation, conflicting actions and changes of mandate |
| B3 Resolution | Result message, who received it, actual state changes, costs, rewards, credit and earliest confirmed date |
| B4 Afterward | New availability, service, assignment, ownership, experience, related reports and unresolved consequences |
| B5 Restore if useful | Compare the same checkpoint after reload or an earlier save with its original state. Check for duplicate or future evidence. |

Use the same activity reference for its attempts, participants and outcomes. Distinguish a continuing assignment from repeated settlement events. If linkage is uncertain, keep separate observations until a common source confirms it.

## 4. Domestic work

### I1 — Classify work and identify who can assign it

Survey the native task menu once. Use Economy, Agriculture, Commerce, Construction, Order, Inspection, Explore, Drill, Conscript and Fortification as search terms. Determine which are actual assignments, categories, output ratings or separate actions. In the earlier Guandu screenshots the task was Economy while the panel showed both Commerce and Agriculture. Do not infer two separate duties from those ratings.

- Select one ordinary officer and one administrator. Compare self-selection, a ruler's direct assignment, an officer's proposal and delegated work where available. Record whose Influence or budget is spent.
- Verify the target city and issuer independently. A menu opened by Cao Cao cannot establish a Viceroy's permission. Distinguish unavailable, offered, submitted, approved and actually started.
- Record whether a second assignment replaces, queues behind or coexists with the first. Check whether travel or existing office responsibilities affect the choice.

**Deliverable.** a short activity inventory and an authority table by action and role. Leave controls open where the perspective is unavailable.

**Agency example.** A falling supply figure may expose a shortage to the player. Check whether a Governor received a report, could release supplies or could only request aid. If the route closed before a reply, preserve the lost opportunity. Do not infer negligence from silence.

### I2 — Follow one assignment to a result

Prefer a task with a visible preview and a named executor. Record its start, any travel, actual work and first result or settlement. Compare the city, faction and officer separately. If multiple officers work on one target, look for an individual contribution record before assigning credit.

Use the native task rating in its observed context. Record active modifiers once. For example, an Agriculture rating of 198 is neither a harvest quantity nor permission to add another strategy bonus. If explaining a difference matters, hold officer, city, duty and date constant and vary one condition. Otherwise keep the observation descriptive.

Check a normal completion, reassignment or naturally occurring interruption. Identify who can stop work, whether partial progress survives, when the officer becomes available and whether the original duty resumes. Pass captivity and military interruptions to 0A.6.

### I3 — Separate performance, recognition and development

For the same episode compare four records:

| Record | Evidence | Avoid inferring |
|---|---|---|
| Work | Actual output or a dated change in city resources | That one officer caused the entire change |
| Career | Merit, quarterly standing, Influence, rank or award message | That a superior receiving credit performed the work |
| Learning | Comparable before/after attribute, EXP or proficiency observations | That elapsed time or a temporary bonus represents permanent growth |
| Recognition | Named praise, recommendation, review or witness report | That every colleague knows, approves or feels jealous |

If Xun Yu is both a household retainer and a faction officer, preserve both roles. G7's two 62-day branches cannot isolate a household transfer. Seek a named award only when it changes attribution. Leave an unlinked balance change unassigned.

## 5. Recruitment and sponsorship

### I4 — Distinguish routes into service

Use a free officer as the primary case. Classify the following alternatives using existing evidence first. These are coverage questions, not a requirement to reproduce every route.

| Route | Distinction to establish |
|---|---|
| Direct approach or dispatched recruiter | Hiring faction, sponsor, actual recruiter, candidate and decision maker |
| Recommendation | Who recommended whom, who approved, any Influence change and actual service outcome |
| Household invitation or oath | Reuse K16–K17. Check household and faction independently. A formal hire need not create an oath or household role. |
| Talent Selection or Talent Selection+ | Separate strategy holder, activator, candidate source, person selecting and receiving faction |
| Serving, returning or captive officer | Record earlier service, custody, release and new employer separately. Defer defection and captivity mechanics to 0A.6. |

For each available route record the gate shown by the game. Distinguish candidate willingness, recruiter effectiveness, ruler context, personal relationship and current loyalty. Do not turn one refusal into a probability rule.

### I5 — Follow a candidate from proposal to confirmed service

1. At B0 record candidate identity, existing ties and faction, availability, destination and what the recruiter knows. Capture relevant personal evidence in each observable direction using the [relationship worksheet](../../relationship-verification.md).
2. Follow one approach through selection, dispatch and response. If possible compare one unsuccessful attempt. Distinguish a locked option, cancelled proposal, unreachable candidate, personal refusal, pending answer and competing offer.
3. After acceptance, check actual faction membership, location, posting, title, office, household and first assignment independently. Record the first confirmed service date or observation interval. A return journey can outlast the candidate's decision.
4. If a mission retries, retain each response under one mission. If another faction secures the candidate, record the observed destination without inventing a betrayal. Preserve earlier service intervals for returning officers.
5. Compare any gratitude, approval, friendship or formal reward toward the recruiter and ruler separately. Record who witnessed the recommendation. Sponsorship may become relevant to later mentorship, but it does not by itself establish a lasting personal obligation.

**Agency example.** A recommendation may reach Cao Cao while Xun Yu is already committed elsewhere. Compare when each party heard about the candidate, who could authorize an approach and when another offer made the original plan obsolete. Keep the recruit's response independent of the sponsor's wish. Treat unanswered, declined and unavailable separately.

### I6 — Resolve the meaning of Talent Selection+

The earlier menu showed instant activation while the description mentioned a month. If available, distinguish order accepted, points spent, candidate search, choice presented, cooldown started and service confirmed. An immediate menu response may precede the result.

Compare available candidate identities before and afterward. A newly visible officer may have been hidden, generated or drawn from an existing pool. Require source evidence before selecting one explanation. If the activating officer or strategy holder changes office during the wait, identify which commitment persists. Avoid spending scarce resources solely to measure cooldowns.

## 6. Technology research

### I7 — Identify authority, host and owner

Use `Technology.json` and `CityTechnology.json` as vocabulary. Inspect the research screen and available project history. The installed help describes automatic Viceroy research, a restriction setting and Family Technology. Record the current setting without changing the player's configuration.

| Role | Evidence to seek |
|---|---|
| Initiator and approver | Player selection, attributed Viceroy announcement or automatic start |
| Host and jurisdiction | City, district and controlling administration when the project starts |
| Payer | Which resource pool reserves or consumes points and funds |
| Contributor | Named researcher or team, actual assignment and opportunity cost if shown |
| Owner and beneficiary | Who retains the unlock, where it applies and who can use it |

Compare one faction project with an available family technology view. An automatic order may lack a named researcher. A hosting city need not own the unlock. The Other panel's Research dash supplies no score. Use project eligibility, actual contribution or the selection preview instead.

**Agency example.** A Viceroy starts research just before a ruler's restriction takes effect. If present in existing evidence, distinguish initiation rights, continuing authority, the time the restriction became known and any actual cancellation. Check whether the same resources or officer were needed for urgent domestic work. Keep this hypothetical if the transition never occurs.

### I8 — Follow project progress and transitions

Track one reachable project from available or already underway to its next meaningful transition. Separate prerequisites, queued work, active progress, cancellation, completion and availability of the resulting benefit. Observe one consumer of the unlock where practical.

- Compare quoted cost with actual debit and any refund. A confirmation dialog establishes an option only. Prefer existing interruption evidence over cancelling valued work.
- If a contributor leaves, a Viceroy is replaced or a city changes hands, check project continuity, reassignment, progress and ownership independently.
- The help describes Family Technology affecting private troops and carrying into a newly established faction. Use an existing transition or retain this as a text-only claim. Do not found a faction solely for this test.
- Record individual learning only when attributable. A faction unlock can occur with no observable personal advancement.

## 7. What can a hero know and learn?

### I9 — Build three short accounts of one event

Choose the clearest episode above. Write what the executor, a superior and a third officer could know. Include the event date, when each learned it and the source. An uninformed third officer is a useful control.

For example, Xun Yu recommends a candidate. Cao Cao approves service. A colleague sees the new officer arrive but misses the recommendation. Only the first two have direct evidence of sponsorship in this example. The colleague can update their knowledge of the roster while remaining uncertain about who arranged the hire.

Record possible future decisions such as seeking a mentor, trusting a recruiter or asking for more responsibility. Label these as AI interpretations. Preserve alternative motives. A documented event can support a memory without changing native stats or automatically generating gratitude, resentment or ambition.

For each account mark the four moments below. Two heroes may hear the same report and draw different conclusions. Distinguish what reached the player from what would justify interrupting them.

```mermaid
flowchart LR
    E["World change"] --> K["Viewer receives evidence"]
    K --> R["Recognition if evidenced"]
    R --> D["Response if observed"]
    W["Opportunity closes"] -.->|May precede any response| D
```

Where the evidence permits, describe the personal concern, the people affected and the institutional constraint together. Give one plausible alternative interpretation. No action, an unseen action and deliberate restraint are distinct. A private thought creates no public report.

### I10 — Establish what survives capture and restore

For each primary case compare available UI evidence, bridge observations, accepted sync and server interpretation. Start with [HeroInterop](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs) and [metadata capture](../../../../src/Hvtk.Bridge.Plugin/Capture/GameMetadataReader.cs). Follow existing activity evidence if present. Mark each concept direct, inferred from an interval, UI only, unavailable or conflicting. Record the smallest missing observation that would change a decision.

- Distinguish unobserved, absent in a confirmed complete list, empty list, measured zero and literal dash. Keep unavailable optional wire observations unknown.
- Check that repeated reads of a roster, award or completion cannot create another hire, reward or memory. Two independent reports may refer to one event.
- Where an earlier checkpoint exists, compare a direct load with a restore after the outcome. Check pending intent, assignment, known result, ability to act and who had heard the news. Revalidate pending commands. A later report about an old event must disappear if it had not yet arrived.
- Preserve timing uncertainty. A session rewind alone cannot demonstrate restoration of data the bridge never transported. Record unimplemented behavior as a Phase 0B requirement.

## 8. Evidence sheet and completion

Keep a single short record for each linked activity. Add participant or observation rows only when the source, time or viewer changes.

```text
activity / attempt / event / branch / day or interval / source reference
principal / requester / authority / executor / contributor / target / beneficiary
posting / present location / available actions / restrictions / competing duty
native rating or preview / relevant active effect / cost / payer
before / observed transition / after / actual outcome / attribution confidence
viewer / occurrence / learned when / recognized when / response time / deadline
source / visibility / known facts / confidence / private or public / player relevance
prior commitment / other participants and replies / feasible alternatives / expired options
native growth / career credit / possible AI interpretation / alternative explanation
bridge coverage / missing observation / restore status / next decision affected
```

Publish `phase-0a-4-internal-affairs-findings.md` beside this plan and link it from the [roadmap](README.md). Lead with what changes the model. Use references to earlier evidence instead of copying native traces.

- [ ] One domestic episode, one recruitment attempt and one technology project each have a participant map and a timeline, or a documented blocker with the corresponding claim left open.
- [ ] A failed, interrupted or unavailable action illustrates the difference between intention, execution and outcome. Include an example of conflicting demands on one officer.
- [ ] The report separates household and faction membership, recruitment and sponsorship, host and owner, work and credit, native learning and personal interpretation.
- [ ] For each case identify the trigger or missing evidence, opportunity window and competing commitments. On the best case distinguish event, receipt, recognition and response, including unknowns. Check that later knowledge and dependent intentions cannot survive an earlier restore.
- [ ] Three viewer accounts distinguish public facts from private experience. The capture table identifies unsupported conclusions and duplicate or rewind risks.
- [ ] For each open question explain what decision would change. Carry sponsor visibility into 0A.5, command and availability into 0A.6, and shared vocabulary, evidence limits and development opportunities into 0B.

**Ready to hand off** when the architecture can represent the three cases and their uncertainty without inventing actors, effects or memories. Unmeasured formulas alone do not block progress.
