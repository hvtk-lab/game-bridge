# Phase 0A.3 — Governance, authority and officer progression

[Roadmap](README.md) · [Capabilities](phase-0a-2-hero-capabilities.md) · [Governance audit](phase-0a-3-governance-and-authority-findings.md)

**Status — [offline audit recorded](phase-0a-3-governance-and-authority-findings.md), capability-aware gameplay checks pending.** For background, see the [0A.1 findings](phase-0a-1-household-and-kinship-findings.md) and the [faction and service diagram](https://github.com/hvtk-lab/hero-ai-contract/blob/f073522/docs/architecture/relationships/faction-and-service.md#0a2a-governance-and-authority). Reference build 27142855, release 1.1.1, English UI. Confirm the build before comparing runs.

**Primary question.** Cao Cao rules the faction. If Xun Yu becomes Viceroy, can he appoint a Governor, direct a county Magistrate or assign an ordinary officer in every city in the district? Which actions remain possible when he loses the office but keeps his title, rank and oath?

Produce a source map and a permission table for Phase 0B. Distinguish who holds an office, which territory it covers, and who can actually issue each order. This phase does not implement permissions, scoring, repair or a wire change.

**Second question.** When Xun Yu earns Merit, how much reaches Cao Cao as household head and as ruler? Follow that single event through rank, Renown, Influence, quarterly review and monthly loyalty. Prioritize G7 after mapping the administration in G1–G4. Reuse the same checkpoints for G5–G10.

**Evidence boundary.** The four supplied Xun Yu Profile tooltips (Renown, Merit, Quarterly Merit and Alignment) and the installed `StreamingAssets/Language/English.json` establish the game's descriptions. The Chinese key for the 20% rule explicitly names 家将 earning 功绩 in faction service. **Associates means household retainers.** Use the [0A.1 roster evidence](phase-0a-1-household-and-kinship-findings.md) to identify membership. Test payment conditions, amounts and beneficiaries at runtime. Treat all rates and thresholds below as described rules until verified.

## Shared controls from Phase 0A.2

Use the [C1–C12 investigation plan](phase-0a-2-hero-capabilities.md) before attributing governance outcomes. Start with C1 identity, then C2, C4, C5, C6, C8 and C11 for the action under test. Collect C3, C7, C9 and C10 context when relevant and apply C12 across saves. Use the same event IDs and checkpoints in both investigations. Carry unknowns forward explicitly. No need to repeat the offline audit or wait for unrelated combat formulas.

| Governance test | Capability evidence | Comparison to add |
|---|---|---|
| G1 Administration | C1, C5, C6 | List the ruler's and each incumbent's owned and active effects alongside jurisdiction. Identify other holders of the same strategy. |
| G2 District | C6, C8, C11 | Compare actual district membership with the UI label and the cities receiving Agriculture, Commerce or Popularity changes. Record the household flag separately. |
| G3 Appointment | C5, C6, C12 | Sample activation before appointment, after appointment, on removal and after replacement. Check for effects that outlive an office. |
| G4 Permissions | C1, C6, C8 | Separate eligibility to order, ability to execute, strategy availability and Influence cost. Trace Talent Selection+ as a distinct recruitment route. |
| G5 Salary and rank | C5, C6, C9, C11 | Compare Promote Frugality III active versus inactive at fixed rank and title. Test personal pay, title income and treasury charges individually. |
| G6 Loyalty | C6, C9, C11 | Hold payroll, active city effects and personal conditions steady when measuring ruler modifiers. Sample city popularity and officer loyalty separately. |
| G7 Merit | C2–C4, C8, C11 | Compare identical duties and gross awards. Record EXP and proficiency changes, then trace each recipient's share before comparing net balances. |
| G8 Review | C3, C6, C12 | Record strategy activation dates, duty counts, learning and office changes during the quarter. Separate altered output from review adjustments. |
| G9 Renown | C1, C6, C11 | Distinguish holding an additional city from changing its growth rate or earning additional Merit. Preserve the pre-appointment base. |
| G10 Alignment | C2, C5, C7, C9, C10 | Match social modifiers, equipment and debate ability. Separate access to an encounter from debate or combat performance. |

**Evidence precedence.** The offline report describes build-specific branches. The experiments below include earlier tooltip hypotheses as controls. Where the two differ, compare the runtime path with the recorded branch and report the reason for any mismatch.

## 1. Start with the two Guandu controls

Use Battle of Guandu (`S10102`), Cao Cao (`WJ10001`) where available. The archived screenshots are observations from different moments. Verify the live checkpoint independently. Do not assume it reproduces the screenshots.

| Control | Recorded evidence | First question |
|---|---|---|
| Xun Yu (`WJ10082`) | Test2 `073124` and Test3 `074327` show Regular, Secretary General, Fourth Rank, salary 300, loyalty 200 and Xuchang for both Present and Affiliation. Viceroy District changes from a dash to Cao Cao. His oath survives household dismissal. | Does the district field identify an administrator, membership, a direct domain or a fallback display? |
| Xu Shu | Test1 `072253` and Test3 `074343` show Regular, Ninth Rank, salary 50, loyalty 120 and Xuchang. Title and district display dashes. He joined as a free officer and remained a retainer. | Can two officers with the same affiliation have different district assignments? Confirm scenario ID `WJ10111` against the live roster before joining records. |
| Matched ordinary officer | Select a third officer in Xuchang outside the household and without an oath, then a comparable officer in another city. | Which changes are shared by the city, faction or household? |

K12 showed a Magistrate label for Xun Yu on a different branch. Keep that observation separate. K18 had active sync and three monthly processing boundaries. Neither the timing of district assignment nor the cause of the Social Effects change is known.

## 2. Define the facts before tracing authority

| Fact | Source to establish | Counterexample to seek |
|---|---|---|
| Faction and ruler | Stable faction key, current ruler, officer roster and service start/end | A ruler ID used as a faction key, a vacancy or a change of ruler |
| Territory | Owner of each district, city and county, plus dated containment | A directly administered city or a city transferred without moving officers |
| Appointment | Incumbent, appointing actor, office, jurisdiction, effective boundary and replacement | A vacant office, multiple posts or automatic replacement |
| Rank and title | Earned rank, merit, grant, holder, title requirements, benefits and expiry | A titled Regular, an untitled Governor or two officers with equal rank |
| Posting and presence | Affiliation, district assignment, present city, location, destination and duty | An officer visiting another city or serving away from home |
| Authority | Principal, issuer, executor, target, action, scope, decision and effect | A ruler acting through a district screen or an officer who can propose but cannot confirm |
| Political loyalty | Raw owner, target if explicit, getters, writers, bounds and payment source | Loyalty surviving a change of supervisor or changing without a personal favor change |

An appointment can support inverse views such as “governs city A” and “city A has Governor G.” Keep one dated fact if both views resolve to the same record. Record a personal reporting line only when a source actually identifies a superior. Keep officer → ruler feelings, ruler → officer feelings and loyalty separate. Never infer a reverse attitude or reconstruct a stage from levels 5–7.

### Keep five kinds of evidence distinct

| Category | Record for this investigation |
|---|---|
| Personal relationships | Kinship, oath, marriage, friendship and hostility, with each observed direction |
| Institutional relationships | Household service, faction service, territorial appointment and temporary command |
| Individual attributes | Renown, Alignment, personality, abilities, proficiency and relevant modifiers |
| Political and career state | Loyalty, Merit, Quarterly Merit, Influence, rank, official title and salary |
| Events and consequences | Duty completion, credit to each recipient, promotion, review, recruitment, transfer and dismissal |

Link observations from the same action by event and time. Preserve the native result once. A Merit award alone establishes neither authority nor gratitude. Allow strong personal ties, opposing Alignment and low political loyalty to coexist when observed.

## 3. Prepare the run and inspect sources

1. Use the **current checkout, installed Steam game and existing player profile**. Create no separate worktree, game copy or test profile. Preserve mods and settings. Record commit, game build, scenario, player, date, difficulty, language, loaded plugins, bridge/sidecar versions, repair state and pending commands. Note autosave behavior. Back up relevant saves before gameplay. Use verified empty manual slots for the baseline and later branches. Preserve existing slots and the private archive.
2. Store new evidence under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a2a\<run>\`. Keep a manifest with run ID, parent, save hashes, slot, timestamp, game day, batch, screenshot names and input filenames. Keep saves, logs, binaries and dumps out of git. Use throwaway SQLite files for replay and leave the live database untouched by replay tools.
3. Read `ThreeKingdom_Data/StreamingAssets/Json/OfficialRank.json`, `OfficialTitle.json` and `Language/English.json`. Record localized labels and actual runtime lookup keys. Check repeated `userIndex` values before using any catalogue field as an ID. Match scenario placement against the initialized world.
4. Trace Profile, Officer List, administration screens, title selection and order confirmation from displayed value to getter, underlying record, writer and save/load path. Follow the [native inspection rules](../../../../AGENTS.md#4-native-inspection--decompile-tools). Use wrapper signatures for discovery and recovered bodies or runtime observations for behavior. Keep only curated build-specific notes. Prefer normal UI actions and read-only observations.
5. Audit [HeroInterop](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs). Capture `StateFactionId`, `PrimaryFactionId` and `SecondaryFactionId` separately before the first nonempty fallback. Compare `CurrentCityId` and `StateCityId` with Present and Affiliation. Province mapping cannot establish a district. Compare roster size against filtering, including unavailable officers. Verify resolved IDs for condition-based gates as described in K15.
6. For each field write down receiver, key, raw value, representation, UI label, update trigger, serialization, bridge output and server consumer. Mark unavailable observations explicitly. Use the [relationship worksheet](../../relationship-verification.md) for the two directions of each personal control before interpreting a display discrepancy.

## 4. Execute the governance experiments

### G1 — Map one administration

Choose district D with cities A and B, county K in A and, if possible, a same-faction city C outside D. Identify a second county, a directly governed city and a foreign city for controls. Record which are missing. Capture both the territory's incumbent and the officer's appointment. Check the view immediately after loading and again after opening each panel.

Use Xun Yu as candidate Viceroy (都督), Guo Jia as Governor (太守), Cheng Yu as county Magistrate (县令) and Xu Shu as ordinary officer if eligible. Record substitutes and the actual gate when a named candidate is unavailable. Save baseline S0 before changing anything. Reuse S0 for an equal-time no-action branch.

Draw the expected Merit recipients beside each jurisdiction. Include the assigned household head, any Magistrate, Governor, Viceroy and ruler. Record repeated hero IDs across offices. Keep a separate list of actual credits for G7.

### G2 — Explain the Xuchang district display first

The offline audit reports that the retainer flag can suppress the district label. Compare the backing district, office and actual strategy scope on either side of dismissal before inferring a transfer from a dash.

1. Read Xun Yu and Xu Shu back-to-back on the same paused date. Record district ID and name, district head, city membership, home posting, physical location, household roster and current duty. Compare with the ordinary control. Record an on-screen dash literally until the backing value is known.
2. From S0 change only the city's district if allowed. Compare every officer in the city with a stationary officer outside it. Restore S0 and change only the district head. Check whether the label follows the city, individual posting, head name or a stored district name.
3. Separately transfer one officer and compare with travel without reassignment. If available, repeat household dismissal without a district change and compare with the no-action branch. Capture automatic moves, AI orders and elapsed days. If changes always occur together, retain competing explanations.

Compare one identical duty at home and away. Record the administration of the posting, actual work site and destination at assignment and completion. G7 will test which location selects recipients.

### G3 — Appoint, replace and remove

Start from S0. After each successful action save or record a reproducible checkpoint. From the populated hierarchy branch independently for each removal or transfer.

| Step | Action | Compare before and after |
|---|---|---|
| D | Establish D or select an existing district. Appoint or replace its Viceroy. | District ID, administrator, included cities, direct ruler control, prior holder and delegated settings |
| A | Appoint a Governor in A. Leave B unchanged. | Governor's previous post, city roster, permissions in A and B, title and rank |
| K | Appoint a Magistrate in K. Leave the other county unchanged. | County ownership, parent city, local actions, Governor and ordinary officer access |
| O | Post a Regular in A and attempt a local assignment. | Posting, issuer, task owner, executor and actual location |
| V | Remove each incumbent independently. Compare vacancy with immediate replacement. | Which permissions disappear, who acts by default, which subordinate appointments and tasks remain |
| T | Move A outside D while keeping faction ownership if possible. | Scope of old and new administrators, county membership, retained appointments and pending orders |

Try to appoint one incumbent to a second jurisdiction and to a different office. Observe refusal, coexistence, transfer or automatic removal. Record whether the outgoing holder loses title, rank, pay or household service independently.

Where reachable, change one superior between duty assignment and settlement. Keep an unchanged branch to distinguish the original issuer from the incumbent when credit is paid. Repeat across a quarter boundary for G8.

### G4 — Test actual permissions

For each reachable issuer run one in-scope and one out-of-scope attempt of the same action with matched resources, date, officer availability and prerequisites. Compare the appointed and removed states. Start with the following probes and record the game's actual action names.

| Issuer under test | In-scope probe | Boundary control |
|---|---|---|
| Ruler | Appoint a Viceroy, change delegation or order work directly in A | Repeat in a directly held city and inspect foreign-city restrictions |
| Viceroy | Appoint or replace A's Governor and order work in A | Repeat in B, then C outside D |
| Governor | Appoint K's Magistrate and assign a Regular in A | Repeat for B's county and an officer posted in B |
| Magistrate | Direct county work or request an officer | Repeat in another county and at city level |
| Regular | Perform assigned work, propose work and try assigning a peer | Repeat after a title grant without appointment |

Distinguish hidden, disabled with reason, proposal submitted, confirmation refused, accepted, queued and executed. Check whose resources were charged and whose state changed. A ruler using a menu proves only ruler access. For NPC authority use a native permission branch, an attributable NPC order or an existing playable role in the same profile. Otherwise mark the issuer untested. Test explicit delegation on and off where available. Never fill a missing permission by transitivity.

For each successful order compare the authorized issuer with the G7 credit recipients. Record any Influence required to submit a proposal, who approves it and when spending occurs. Receiving credit cannot establish permission to issue the order.

## 5. Separate title, rank, pay and loyalty

### G5 — Title and rank controls

The offline player-payment trace separates rank salary (300), title income (2,000) and city debit (rank component). Use 2,300 as a provisional combined player receipt with no applicable modifiers. Xun Yu's NPC panel alone cannot establish that receipt. Check the treasury bypass, applicable Frugality holder, funding, rounding and actual payee before comparing totals.

Catalogue values are inputs to investigate. Record `isLord`, `needRank`, `needAchieve`, reputation, salary, army capacity and civil or military modifiers. Verify display and effective values separately.

| Comparison | Trial |
|---|---|
| Fourth Rank vs Secretary General (尚书令) | Fourth Rank lists salary 300 at merit 12000. The title lists 2000. Xun Yu displayed 300. Compare the same officer with and without the title at fixed rank and office. Inspect treasury debit and recipient credit at settlement. Compare the traced player income path with actual NPC settlement. |
| Ninth Rank | Xu Shu displayed 50, matching the rank table. Observe an untitled promotion if reachable. Check whether rank changes automatically at the merit boundary. |
| Marshal (车骑将军) vs Chancellor (光禄勋) | Both list required rank 2. Attempt a grant at ranks 3 and 2. Compare benefits and authority at equal rank, first without an office and then with the same office. |
| Minister (大都督) vs Viceroy (都督) | Compare title alone, appointment alone, both and neither. Check district orders in each case. |
| Prime Minister (丞相) and ruler titles | Compare rank-1 eligibility with Chancellor. Check `isLord` restrictions for Emperor, King and Duke separately. |

Attempt duplicate grants to different officers, replacement, revocation and an appointment while titled. Capture any automatic changes to the previous holder. If rank, merit and title move together, report the combined transition. Do not add salary columns together without a verified payment path.

Use Xun Yu to distinguish Regular (role), Secretary General (official title), Fourth Rank, King's Advisor (epithet), Agriculture Focus III (strategy), Scholar (type) and Sworn (personal bond). Trace an epithet or strategy only where it changes eligibility, duty output or credit. Compare Merit immediately below, at and above a reachable rank boundary, including after review losses. Determine whether personal earnings and distributed credit both count and whether promotion or demotion waits for review.

### G6 — Political loyalty

Trace the Loyalty display to storage and at least one writer. Check whether the record names a faction, ruler, supervisor or just the officer. Compare a lower-loyalty officer with Xun Yu at 200 to detect possible clamping. Verify bounds before interpreting a flat reading.

Branch from the same save for no action, appointment, removal, title grant, reassignment and an available reward. Compare the next payment boundary against the same date in the control. Keep household pay and K2's missed-payment favor path separate from faction salary. Record personal favor, respect, gratitude, approval, role, level and stage alongside loyalty, merit and balances. For each measured value calculate `(trial after − trial before) − (control after − control before)`. Leave the result unknown if any input is missing.

If an existing checkpoint supplies succession or faction transfer, compare stable IDs, loyalty and obligations across it. Otherwise defer the target question to 0A.6. A change after promotion alone cannot identify whom loyalty targets.

At the same monthly boundary compare ruler Renown and Alignment separately (G9–G10). Read the ruler's inputs and each officer's Loyalty before and after settlement. Control pay, posting, household membership, rank, personal ties and concurrent events. Compare a non-ruler's attribute change to test role specificity. Keep effects unresolved if only combined changes are observable.

## 6. Follow a duty through credit, review and social effects

### G7 — Merit generation and administrative credit

**Offline prediction.** The recorded same-faction retainer branch deducts 20% and skips the administrative branch. The latter checks the player as Governor, Viceroy or ruler in exclusive order. Record mode and difficulty scaling, recursive player credit, the separate free-retainer accumulator and any 2% clan credit. Check the reported immediate rank update. NPC superiors require independent evidence.

**Primary experiment.** Pick a repeatable duty with visible personal Merit. Record the actual award before any sharing if observable. Capture the earner, every candidate recipient and an unrelated same-faction officer on the same tick. Repeat without the duty for the same elapsed time. If the gross award is hidden, report net changes only.

| Candidate recipient | Tooltip share | Illustrative gain on 1,000 gross Merit | Question |
|---|---:|---:|---|
| Household head | 20% | 200 | Is this deducted from the retainer or added independently? |
| County Magistrate | Unspecified | ? | Does county work produce any credit here? |
| City Governor | 5% | 50 | Does eligibility follow the officer, duty site or reporting line? |
| District Viceroy | 2% | 20 | Which cities and officers qualify? |
| Faction ruler | 1% | 10 | Does credit include directly governed and delegated cities? |

The example assumes independent shares of one gross award. Each row is a prediction. The duty need not yield exactly 1,000 Merit.

1. **Administrative baseline.** Start with an unrelated non-retainer in a staffed district. Repeat with a vacant post, direct ruler administration, a different county and an officer working away. Compare G1–G4 appointments, permission checks and actual credits independently.
2. **Household overlap.** From a common sworn checkpoint compare Xun Yu retained versus dismissed while still serving Cao Cao. Confirm oath, posting, title and faction before each duty. Use Xu Shu as a non-sworn retainer control. If accessible, compare a household head who holds no relevant office. Flag any simultaneous role changes.
3. **One person, multiple roles.** For 1,000 entering the same-faction retainer branch, expect 800 retained and 200 passed to Cao Cao before any further player scaling. A 210 transfer would challenge the recorded branch. Compare a dismissed officer under the same administration and check which single office qualifies. Check deduplication, precedence, different calculation bases and self-credit. A single total cannot distinguish every explanation.
4. **Accounting.** Compare the earner's net balance with gross credit. Trace whether shared Merit itself creates further shares, Quarterly Merit, rank progress, Renown or Influence. Compare small awards around 5, 20, 50 and 100 where reachable. Compare repeated small awards with one equal total to detect minimums, caps, rounding and carried fractions.
5. **Timing.** Separate order issuance, completion, payment and review. Repeat after reassignment or removal between these points. Record whether the roster and office holders are resolved at issue or settlement. Recheck after reload for duplicate awards.

### G8 — Quarterly Merit, review and Influence

The audit reports a 10% proportional gain on positive player Merit stored by faction. Compare actual credit before any review bonus. The installed text calls Influence 发言力. It mentions the player specifically for quarterly performance. Distinguish officer-player, ruler-player and NPC evidence. Use existing gameplay opportunities in the same profile. Leave unavailable perspectives open.

| Trial | What to compare |
|---|---|
| Accumulation | Read total Merit, Quarterly Merit and Influence before and after direct and shared awards. Determine the proportional Influence grant, owner, faction scope and whether bonuses feed another calculation. |
| Review | Compare high, middle and low performance. Separate absolute thresholds from top-three and bottom-three placement. Record ties, participant count, eligibility, attendance and the described 50 Influence loss for absence. Check whether Quarterly Review and Quarterly Council refer to the same event. |
| Settlement | Sample before the meeting, after each result and at the first new-quarter tick. Record Merit and Influence gains or losses, reset or carryover, rank changes and eligibility after a mid-quarter appointment or transfer. |
| Spending and recovery | Trace an assignment-change proposal (one text lists 20 Influence), cancellation, refusal and acceptance. Compare ordinary proposals, officer recommendations and city cession where recorded. Check who pays and who approves. |
| Political risk | The text links very low Influence and weak ties to the ruler with possible exile or execution. Check the native condition around −501, −500 and −499, the closeness predicate and whose direction it reads. Prefer static inspection or existing events. Record eligibility separately from the actual outcome. |

Compare attendance and performance effects separately. Track continuity through ruler or employer changes where available. Do not assume a personal resource can transfer across factions.

### G9 — Renown sources and ruler effects

1. Test the reported dynamic calculation with total Merit 3 and 4 where possible. For nonnegative Merit, compare `base + trunc(Merit × 0.33f) + governed-city contributions` with exact integer thirds. Trace stored and displayed Renown. Compare awards of 2, 3 and 4 Merit or equivalent cumulative totals against the described 3:1 conversion. Check remainder handling, distributed Merit, review losses and whether recalculation differs from accumulation.
2. Compare governing cities of different sizes with stationing in them. The tooltip describes 800–1,400 Renown per governed city. Check assignment, loss, replacement and reload for permanent versus current holdings. Separate national tournament finalist bonuses when observed.
3. Compare matched social interactions at Relationship Levels 1 and 2 with Alignment held steady. Identify whose Renown and which relationship getter are read. Separate willingness, displayed Social Effects, costs and actual counter changes.
4. Trace the ruler's Renown through recruitment eligibility, displayed chance and monthly Loyalty. Compare ruler and recruiter when different. Give 0A.4 the observed inputs and timing. One acceptance or refusal cannot establish a probability.

### G10 — Alignment and relationship thresholds

1. Keep Alignment distinct from Honor. The audit reports a positive category boundary at ≥5,000. Check the separate interaction predicate at exactly 5,000. Map numeric Alignment to native moral categories and identify writers for good and immoral deeds. Compare a recorded action against elapsed time alone. Record source, target and each participant's change.
2. Test the described strict boundaries with 4,999 / 5,000 / 5,001 opposite −2,501 / −2,500 / −2,499. Check both actor directions and same-alignment controls. Use the native comparisons if exact live values are unavailable.
3. Cross those cases with Relationship Levels 1 and 2, then a strong oath or marriage where available. Determine whether opposing Alignment applies independently of the low-level rule. Record outgoing level, player-facing stage and actual getter separately. Compare a sworn pair with a comparable non-sworn pair before inferring an override.
4. Hold Renown steady while checking ruler Alignment in recruitment and monthly Loyalty. Record whose Alignment is compared and whether the effect changes sign or magnitude. Preserve conflicts between personal affection, morality and political service.
5. For 0A.6 record world-map encounter checks for opposing and matching Alignment, same and different factions, and low versus higher relationship. Distinguish permission, attempted attack and actual outcome. Test the described Alignment loss for attacking righteous officers and gain for attacking wicked officers against existing encounter evidence.

For G9–G10 use the same action, sender, target and date where possible. Capture Social Will, Social Effects, Awe, Obligation, Roused and Romantic alongside health, age, gender, personality and officer type when relevant. Document unmatched changes. A displayed modifier alone cannot explain the earlier 179% → 128% observation.

## 7. Timing, persistence and evidence sheet

| Boundary | Required observation |
|---|---|
| S0 | Paused baseline, sources before opening panels, both personal directions and control roster |
| S1 | Action selected, eligible list, tooltip, cancellation or confirmation, issuer and immediate writes |
| S2 | Refresh panels, then advance one tick and one day. Separate UI refresh from simulation. |
| S3 | First relevant pay or monthly boundary and equal-time control. Bracket quarterly review separately, including the last pre-review and first post-reset readings. |
| S4 | Save the changed world and reload twice. Compare first available state, load repairs, first capture and accepted sync. |
| S5 | Restore S0 after S4. Compare with a direct S0 load and check the next tick for stale authority, duplicate payments or later appointments. |

For fields transported today compare a later → earlier replay against fresh earlier ingestion. Retain minimal reproducible inputs and record both baseline DAO bindings. Run with and without pending commands. K14 showed that restored pending commands can suppress reconciliation. Compare pending IDs, acknowledgments, reverted history and current rows before and after ingestion. Keep native-only fields explicitly outside replay coverage. Do not manufacture authority records to fill transport gaps.

Copy one row per source, actor, action and boundary. Use `?` for unobserved, `absent` for a confirmed missing key, `empty` for a present empty collection and `0` for a measured zero.

```text
run / parent / save hash / day / tick / boundary / viewer / evidence file
principal / player / issuer / approver / executor / target / beneficiary
faction / ruler / district / city / county / incumbent / previous holder
office / title / rank / merit / posting / present / location / duty
C-run / epithet IDs / owned and active strategies / activator / effect scope / other holders
attributes / talent / EXP / proficiency / equipment / rating / preview / actual output
action / scope / prerequisites / UI state / native decision / committed effect
loyalty owner and target / pay source / amount / treasury / household
personal owner -> target / role / kind / outgoing level / player stage / counters
event ID / duty / gross award / recipient ID / qualifying roles / net credit / settlement time
Merit / Quarterly Merit / review placement / attendance / Influence / rank before and after
Renown / Alignment / moral category / social modifiers / ruler ID / control delta
raw source / displayed value / wire / server row / competing cause / confidence
```

## 8. Completion and handoff

- [ ] Separate strategy-driven changes from office, pay and Merit rules. Cross-reference C1–C12 event IDs and state remaining limits.
- [ ] Extend the [offline report](phase-0a-3-governance-and-authority-findings.md) with build, run IDs, source map, before/after rows and unresolved conflicts. Link it from the [index](README.md).
- [ ] Account for the district discrepancy, the rank/title salary discrepancy and the scope of loyalty. Identify the next discriminating observation for each unresolved case.
- [ ] Publish a permission table by issuer, action and territory. Include negative controls, delegation, vacancies and replacement. Label each result observed, static only, inferred, contradicted or untested.
- [ ] Compare reload and rewind for at least one changed appointment and one title where reachable. Record missing coverage and retain replay inputs. Verify the original saves and mod configuration remain intact.
- [ ] Produce a G7 ledger by event, earner and recipient. Include the Cao Cao overlap comparison, original earner balance, location, rounding and duplicate-credit checks.
- [ ] Report G8 review order, Influence sources and spending, and any ruler-closeness gate. Compare G9–G10 thresholds, role-specific effects and conflicting observations. Mark tooltip-only claims explicitly.
- [ ] Replay a duty settlement and review across S4–S5 where possible. Check for duplicated shares, bonuses, rank changes and stale Influence costs.
- [ ] Hand Phase 0B only supported facts, their direction, identifiers, provenance and observed time bounds. Require evidence of a real authorization decision and scope before deriving a permission. Unknowns cannot authorize an order or trigger automatic repair.

### Handoff by phase

Reuse the six-attribute baseline from C2. Trace individual inputs when an action reads them. Preserve base and effective values separately. The following proficiencies are candidates for investigation.

| Phase | Follow-up |
|---|---|
| 0A.4 | Domestic duties, recruitment and technology research. Check Agriculture, Commerce, Construction, Inspection, Order, Research, Strategy, Diplomacy and Eloquence. Carry forward the payer, recruiter, ruler modifiers and Merit recipients. |
| 0A.5 | Diplomacy, Rescue, Assassination and Subversion. Check mandate, attribution, Diplomacy, Eloquence, Stealth and Strategy. Identify the actor whose proficiency matters. |
| 0A.6 | Temporary command, captivity, defection, succession, control transfers and world-map hostility. Check command mastery, weapon and troop proficiency and battle prowess. |
| 0B | Preserve separate personal, institutional, individual, career and event evidence. Avoid duplicating native gains or inferring AI memories, political motives or permissions from an award. |
