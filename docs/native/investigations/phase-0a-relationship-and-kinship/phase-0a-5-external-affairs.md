# Phase 0A.5 — External affairs

[Roadmap](README.md) · [Relationships](phase-0a-relationship-findings.md) · [Governance](phase-0a-3-governance-and-authority-findings.md) · [Internal affairs](phase-0a-4-internal-affairs-findings.md)

**Status — planned.** Reference Steam build `27142855`, release `1.1.1`. Older diagrams call this `0A.2c`. The examples below are questions for investigation. No new gameplay results are claimed.

**Central question.** If Cao Cao sends Xun Yu to seek a ceasefire while another officer tries to rescue a captive, what can each person commit to, what changes for the factions, and who has grounds to credit or blame whom afterward?

## 1. Decisions for Phase 0B

| Decision | Observation that would change the design |
|---|---|
| What belongs to a faction? | A standing has an owner and direction. An agreement can expire while standing and personal ties persist. |
| Who can bind whom? | An envoy can deliver a request while another official controls acceptance or ratification. |
| How long does a mission last? | Dispatch, arrival, reply, effect and return can occur on different days. A recall may free the agent while terms remain active. |
| What counts as one outcome? | A city-wide scheme can affect several people differently. Multiple reports can describe one action. |
| Who can learn from it? | A witness may identify the agent and lack evidence about the sponsor. Personal experience, public credit and native progression may differ. |
| What survives a restore? | A treaty may already be active at the restored date while a later report about it has yet to arrive. |

**Stop rule.** Continue only when competing explanations change authority, participation, timing, rights, attribution, knowledge or learning. Defer success formulas, balance, exhaustive combinations and implementation. A documented unknown is sufficient when it protects the decision from an unsupported assumption.

Use the sibling `hero-ai-contract` checkout. Read `docs/architecture/relationships/faction-and-service.md` §0A.5, `docs/architecture/activities/README.md`, its `outcomes-and-attribution.md` companion and `docs/vision/information-and-beliefs.md`. Apply `openspec/specs/hero-agency/spec.md` throughout and `campaign-continuity` and `native-social-observations` in E10.

### Eight questions for each primary episode

| Ask from the hero’s perspective | Record |
|---|---|
| Why reconsider now? | Order, routine duty, threatened ally, captive, approaching expiry or personal concern. Label hypothetical motives. |
| What clue existed? | Message, audience, observed injury or roster change, with source and age. |
| Who could receive it? | Office, participant, witness or later recipient. Record confirmed receipt separately. |
| What could help interpretation? | Experience, relevant skill, local knowledge or trust. A high rating alone cannot establish recognition. |
| When was action possible? | Earliest and latest opportunity, travel, response deadline and uncertain intervals. |
| What competed for attention? | Current posting, resources, promises, household ties or another request for the same officer. |
| What choices remained? | Propose, accept, refuse, counter, delegate, wait, recall or continue where available. |
| Who experienced consequences? | Parties, agent, targets and informed observers. Separate measured growth from possible learning. |

## 2. Smallest useful investigation

1. **Audit offline first.** Reuse prior relationship directionality checks, G-series authority evidence and I1, I4–I5, I9–I10. Under `ThreeKingdom_Data/StreamingAssets/` trace `Json/IACard.json` through available identifiers in `IACardEvent`, `IAMissionBranch`, `InteractOption`, `Mission` and `Strategy`. Compare guide, operation tips, game tips and `Language/English.json`. Record file, build, row ID, label and any missing link. A card or string establishes vocabulary until execution is evidenced.
2. **Check the starting inventory.** I1 reports `cardType` 14/15 (10/12 diplomacy rows), 9 (5 Rescue), 10 (6 Assassination) and 11 (3 Subversion). Verify counts and meanings on the installed build. Resolve the two diplomatic groups from their labels and targets before assigning roles to them.
3. **Prepare `0a5/run1` only for material gaps.** Use the existing checkout, Steam installation, profile, settings and mods. Back up relevant saves, account for autosaves and use only confirmed empty manual slots. No additional worktree, Workset or profile. Prefer Guandu `S10102` as Cao Cao `WJ10001`. Recheck available factions, deals, captives, offices, tasks and eligible agents before choosing cases.
4. **Record provenance once.** Keep build, date, language, difficulty, scenario, player, starting day, save hash, parent run, mods, sync status, session epoch and timestamped screenshots/logs under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a5\run1\`. Identify reload branches separately. Keep private evidence, raw catalogues and dumps outside git.
5. **Observe one negotiation and one available scheme.** Prefer a time-limited proposal and a rescue with a known captive. Otherwise use a naturally available Secret Talk or existing incident. Capture one refusal, blocked option or interruption if available. Reuse these episodes for E8–E10. Avoid forcing injury, war, betrayal or a ruler transition to fill a row. Record the exact gate if blocked and proceed with independent checks.
6. **Escalate only a consequential ambiguity.** Follow [native inspection rules](../../../../AGENTS.md#4-native-inspection--decompile-tools). Use `ilspycmd` for signatures first. If the answer still changes a decision, inspect the smallest relevant reader, writer or permission check with `cpp2il` outside the repo. Preserve unresolved alternatives if evidence runs out.

## 3. Shared activity record

Give each episode a local reference. Link every observation to a boundary, game day or interval, source, viewer and confidence. Branches can end early. Mark skipped or unobserved boundaries explicitly.

| Boundary | Record at the first available observation |
|---|---|
| B0 Before | Parties, authority, current duties, eligible actors, targets, existing terms, rights, standings and relevant personal ties in each visible direction. |
| B1 Decision | Proposer, sponsor, authorizer, executor, request, quoted cost, actual commitment, refusal or block. |
| B2 Underway | Travel, availability, current task, progress, competing orders, changed authority and any recall. |
| B3 Response | Who answered or intervened, exact result, named participants, receipt time and separate player notification. |
| B4 Consequences | Verify effective terms, location, custody, health, loyalty, service, task release, awards and personal effects independently. Follow return or expiry only where useful. |
| B5 Restore if useful | Compare the same checkpoint or an earlier save with its original evidence. Identify retained world facts, lost reports and pending decisions. |

## 4. Diplomacy

### E1 — Faction standing

For the same pair of factions, record favor, support, conflict and any other displayed measures before and after the mission. Identify the owner, subject, scale and reverse view where accessible. Test whether apparent symmetry comes from a shared record or a single UI perspective. Leave an unseen reverse unknown. Record the absence of an agreement independently of hostility.

### E2 — Mission and authority

Trace one request from selection through reply. Identify sponsor, authorizing office, envoy, receiving official and final decision maker. Distinguish delivery, negotiation and power to commit. Record the unavailable option or exact refusal if present. If recall, reassignment or succession intervenes, check authority again at reply time and record when the envoy becomes available.

### E3 — Agreement and practical rights

Compare the proposal with the active agreement screen. Record parties, type, terms, effective date, expiry, overlap and any renewal. Verify one practical consequence such as passage through a route preview or explicit permission change, keeping other access conditions fixed. Leave rights unknown if the UI is ambiguous. For a breach, identify the act, actor, affected parties and date. A vanished entry alone supports only an interval of change.

### E4 — Personal consequences

Use the [relationship worksheet](../../relationship-verification.md) for envoy and counterpart in both observable directions. Compare personal scores, named promises, connections, praise, Merit and proficiency with faction changes. Identify who earned credit and who heard about it. A successful negotiation alone establishes neither friendship nor skill growth. Record one alternative explanation for any unlinked change.

## 5. Three schemes

For each scheme record the ordering authority, agent, target city, intended people, actual affected people, timing and source. Distinguish eligibility, attempted action, result and discovery. Use the strongest available evidence for each row, including text-only or unavailable cases.

### E5 — Rescue (解救)

Identify captor, captive, sponsor, rescuer and intended destination. Compare custody, release, travel, confirmed arrival and resumed service separately. Check gratitude toward rescuer and sponsor independently, including who the captive could identify. A missing captive may also have been released by another route. Hand custody and subsequent service history to 0A.6.

### E6 — Assassination (谋害)

Use existing incidents or described outcomes first. Distinguish attempt, failure, wound, recovery and death. For each report, record whether the victim or witnesses could identify the attacker, the sponsor, both or neither. Preserve an accusation as a claim. Require a named link before attributing later hostility or retaliation to the incident.

### E7 — Subversion / Secret Talk (密谈)

Establish whether selection targets one officer or a city group. For a group, compare the eligible roster with affected individuals and one unchanged officer when visible. Record each loyalty value, its authority and measurement interval. Track withdrawal, recruitment approach, acceptance and confirmed new allegiance as separate possibilities. Check competing explanations such as another appointment or a ruler change.

### E8 — Sponsor visibility and external referral

Revisit I5 (`0a4/run1/Test2`, Man Chong and Zou Shi). For each report list the sender, recipient and exact names or roles disclosed. Check whether a third officer learned who commissioned the approach. An empty Connections panel and player-facing scores leave recruiter-specific gratitude unresolved.

Trace the `GameTips.json` letter of recommendation and Minister of Election wording against `Serve` (`InteractOption` `1000904`). Look for a named referrer, recipient, candidate and decision. Compare with `Recommend Officer` (`1012805`), the internal transfer of an existing subordinate. If only the tip survives, keep external referral unconfirmed.

## 6. E9 — Three accounts of one episode

Choose the best documented mission or scheme. Record the underlying event once. Complete these three accounts from evidence available at the time. Keep a separate note of exactly what the player UI disclosed.

| Viewer | Evidence to seek | Question for interpretation |
|---|---|---|
| Acting officer | Order received, participation, result observed, subsequent task | Could the officer learn from the attempt before receiving credit? |
| Counterpart or affected person | Audience, release, injury, report or direct identification | Can this person identify the actor and independently identify the sponsor? |
| Absent colleague | Public notice, delayed report, rumor, correction or no evidenced receipt | What could this person reasonably know at each date? |

For each viewer record **occurrence → access → receipt → recognition → response** with times or bounds, source and unknowns. Separate observed conduct from hypothetical AI interpretation and give one plausible alternative. Distinguish immediate relief, lasting judgment and measurable development. Silence alone cannot distinguish ignorance, delay and deliberate restraint.

## 7. E10 — Capture, transport and rewind

Compare the UI evidence for both primary episodes with [hero capture](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs), [metadata capture](../../../../src/Hvtk.Bridge.Plugin/Capture/GameMetadataReader.cs), event and snapshot payloads, accepted sync and server interpretation. Follow the actual path where present.

- Classify each participant, term, state change, report, recipient and timestamp as directly transported, inferred within an interval, UI only, unavailable or conflicting. Record the smallest missing observation that would resolve a consequential ambiguity.
- Preserve unobserved, absent from a complete list, empty list, measured zero and literal dash. A roster change alone cannot identify a scheme, sponsor or informed witness.
- Compare a retry, a reread and two independent reports of one event. Check whether each recipient can learn once without repeating the event, award or injury. Distinguish transport deduplication from repeated observations in different batches.
- **Worked restore test.** Suppose release occurs on day 10 and an absent colleague receives a report on day 13. Restoring day 11 should preserve release while removing the colleague’s later knowledge and dependent intent. Restoring day 9 should remove both. A correction on day 14 in continued play should preserve the earlier history of belief. Recheck authority, target and availability before any resumed action.
- Use disposable SQLite only for already transported evidence. Label source inspection, replay and design expectations separately. Where no corresponding data travels, record the gap and leave runtime behavior unverified.

## 8. Evidence sheet and completion

Publish `phase-0a-5-external-affairs-findings.md` beside this plan and link it from the roadmap. For each check give the decision, strongest evidence reference, confidence, competing explanation and smallest useful follow-up. Keep native evidence in `game-bridge`. Revisit shared architecture or OpenSpec only if findings change a model or guarantee.

- [ ] E1–E4 separate directional standing, mission authority, agreement terms, practical rights and personal effects.
- [ ] E5–E7 cover all three schemes with evidence grades. One negotiation and one scheme have B0–B5 records or a documented blocker and the best available substitute.
- [ ] Both primary cases address the eight agency questions, including competing commitments and a failed, unavailable or interrupted path where evidenced.
- [ ] E8 resolves or explicitly bounds sponsor visibility and external referral. E9 distinguishes three viewers and the player.
- [ ] E10 identifies capture gaps, duplicate risks and restore limits. Unsupported behavior remains unknown.
- [ ] Each consequential unknown names the decision it affects. Pass military availability, captivity and service transitions to 0A.6, and authority, attribution, belief and learning distinctions to 0B.
