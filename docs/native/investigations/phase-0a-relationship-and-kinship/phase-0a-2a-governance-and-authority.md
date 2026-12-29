# Phase 0A.2a — Governance, official titles and political loyalty

**Status — investigation planned.** Start with the [0A.1 findings](phase-0a-1-household-and-kinship-findings.md) and the [faction and service diagram](https://github.com/hvtk-lab/hero-ai-contract/blob/f073522/docs/architecture/relationships/faction-and-service.md#0a2a-governance-and-authority). Reference build 27142855, release 1.1.1, English UI. Confirm the build before comparing runs.

**Primary question.** Cao Cao rules the faction. If Xun Yu becomes Viceroy, can he appoint a Governor, direct a county Magistrate or assign an ordinary officer in every city in the district? Which actions remain possible when he loses the office but keeps his title, rank and oath?

Produce a source map and a permission table for Phase 0B. Distinguish who holds an office, which territory it covers, and who can actually issue each order. This phase does not implement permissions, scoring, repair or a wire change.

## 1. Start with the two Guandu controls

Use Battle of Guandu (`S10102`), Cao Cao (`WJ10001`) where available. The archived screenshots are observations from different moments. Verify the live checkpoint independently. Do not assume it reproduces the screenshots.

| Control | Recorded evidence | First question |
|---|---|---|
| Xun Yu (`WJ10082`) | Test2 `073124` and Test3 `074327` show Regular, Secretary General, Fourth Rank, salary 300, loyalty 200 and Xuchang for both Present and Affiliation. Viceroy District changes from a dash to Cao Cao. His oath survives household dismissal. | Does the district field identify an administrator, membership, a direct domain or a fallback display? |
| Xu Shu | Test1 `072253` and Test3 `074343` show Regular, Ninth Rank, salary 50, loyalty 120 and Xuchang. Title and district display dashes. He joined as a free officer and remained a retainer. | Can two officers with the same affiliation have different district assignments? Resolve his runtime ID before joining records. |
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

## 3. Prepare the run and inspect sources

1. Use the **current checkout, installed Steam game and existing player profile**. Preserve mods and settings. Record commit, game build, scenario, player, date, difficulty, language, loaded plugins, bridge/sidecar versions, repair state and pending commands. Note autosave behavior. Back up relevant saves before gameplay. Use verified empty manual slots for the baseline and later branches. Preserve existing slots and the private archive.
2. Store new evidence under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a2a\<run>\`. Keep a manifest with run ID, parent, save hashes, slot, timestamp, game day, batch, screenshot names and input filenames. Keep saves, logs, binaries and dumps out of git. Use throwaway SQLite files for replay and leave the live database untouched by replay tools.
3. Read `ThreeKingdom_Data/StreamingAssets/Json/OfficialRank.json`, `OfficialTitle.json` and `Language/English.json`. Record localized labels and actual runtime lookup keys. Check repeated `userIndex` values before using any catalogue field as an ID. Match scenario placement against the initialized world.
4. Trace Profile, Officer List, administration screens, title selection and order confirmation from displayed value to getter, underlying record, writer and save/load path. Follow the [native inspection rules](../../../../AGENTS.md#4-native-inspection--decompile-tools). Use wrapper signatures for discovery and recovered bodies or runtime observations for behavior. Keep only curated build-specific notes. Prefer normal UI actions and read-only observations.
5. Audit [HeroInterop](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs). Capture `StateFactionId`, `PrimaryFactionId` and `SecondaryFactionId` separately before the first nonempty fallback. Compare `CurrentCityId` and `StateCityId` with Present and Affiliation. Province mapping cannot establish a district. Compare roster size against filtering, including unavailable officers. Verify resolved IDs for condition-based gates as described in K15.
6. For each field write down receiver, key, raw value, representation, UI label, update trigger, serialization, bridge output and server consumer. Mark unavailable observations explicitly. Use the [relationship worksheet](../../relationship-verification.md) for the two directions of each personal control before interpreting a display discrepancy.

## 4. Execute the governance experiments

### G1 — Map one administration

Choose district D with cities A and B, county K in A and, if possible, a same-faction city C outside D. Identify a second county, a directly governed city and a foreign city for controls. Record which are missing. Capture both the territory's incumbent and the officer's appointment. Check the view immediately after loading and again after opening each panel.

Use Xun Yu as candidate Viceroy (都督), Guo Jia as Governor (太守), Cheng Yu as county Magistrate (县令) and Xu Shu as ordinary officer if eligible. Record substitutes and the actual gate when a named candidate is unavailable. Save baseline S0 before changing anything. Reuse S0 for an equal-time no-action branch.

### G2 — Explain the Xuchang district display first

1. Read Xun Yu and Xu Shu back-to-back on the same paused date. Record district ID and name, district head, city membership, home posting, physical location, household roster and current duty. Compare with the ordinary control. Record an on-screen dash literally until the backing value is known.
2. From S0 change only the city's district if allowed. Compare every officer in the city with a stationary officer outside it. Restore S0 and change only the district head. Check whether the label follows the city, individual posting, head name or a stored district name.
3. Separately transfer one officer and compare with travel without reassignment. If available, repeat household dismissal without a district change and compare with the no-action branch. Capture automatic moves, AI orders and elapsed days. If changes always occur together, retain competing explanations.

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

## 5. Separate title, rank, pay and loyalty

### G5 — Title and rank controls

Catalogue values are inputs to investigate. Record `isLord`, `needRank`, `needAchieve`, reputation, salary, army capacity and civil or military modifiers. Verify display and effective values separately.

| Comparison | Trial |
|---|---|
| Fourth Rank vs Secretary General (尚书令) | Fourth Rank lists salary 300 at merit 12000. The title lists 2000. Xun Yu displayed 300. Compare the same officer with and without the title at fixed rank and office. Inspect treasury debit and recipient credit at settlement. Check whether the title value is a cost, benefit or unused. |
| Ninth Rank | Xu Shu displayed 50, matching the rank table. Observe an untitled promotion if reachable. Check whether rank changes automatically at the merit boundary. |
| Marshal (车骑将军) vs Chancellor (光禄勋) | Both list required rank 2. Attempt a grant at ranks 3 and 2. Compare benefits and authority at equal rank, first without an office and then with the same office. |
| Minister (大都督) vs Viceroy (都督) | Compare title alone, appointment alone, both and neither. Check district orders in each case. |
| Prime Minister (丞相) and ruler titles | Compare rank-1 eligibility with Chancellor. Check `isLord` restrictions for Emperor, King and Duke separately. |

Attempt duplicate grants to different officers, replacement, revocation and an appointment while titled. Capture any automatic changes to the previous holder. If rank, merit and title move together, report the combined transition. Do not add salary columns together without a verified payment path.

### G6 — Political loyalty

Trace the Loyalty display to storage and at least one writer. Check whether the record names a faction, ruler, supervisor or just the officer. Compare a lower-loyalty officer with Xun Yu at 200 to detect possible clamping. Verify bounds before interpreting a flat reading.

Branch from the same save for no action, appointment, removal, title grant, reassignment and an available reward. Compare the next payment boundary against the same date in the control. Keep household pay and K2's missed-payment favor path separate from faction salary. Record personal favor, respect, gratitude, approval, role, level and stage alongside loyalty, merit and balances. For each measured value calculate `(trial after − trial before) − (control after − control before)`. Leave the result unknown if any input is missing.

If an existing checkpoint supplies succession or faction transfer, compare stable IDs, loyalty and obligations across it. Otherwise defer the target question to 0A.2d. A change after promotion alone cannot identify whom loyalty targets.

## 6. Timing, persistence and evidence sheet

| Boundary | Required observation |
|---|---|
| S0 | Paused baseline, sources before opening panels, both personal directions and control roster |
| S1 | Action selected, eligible list, tooltip, cancellation or confirmation, issuer and immediate writes |
| S2 | Refresh panels, then advance one tick and one day. Separate UI refresh from simulation. |
| S3 | First relevant pay or monthly boundary and equal-time control. Check quarterly merit when relevant. |
| S4 | Save the changed world and reload twice. Compare first available state, load repairs, first capture and accepted sync. |
| S5 | Restore S0 after S4. Compare with a direct S0 load and check the next tick for stale authority, duplicate payments or later appointments. |

For fields transported today compare a later → earlier replay against fresh earlier ingestion. Retain minimal reproducible inputs and record both baseline DAO bindings. Run with and without pending commands. K14 showed that restored pending commands can suppress reconciliation. Compare pending IDs, acknowledgments, reverted history and current rows before and after ingestion. Keep native-only fields explicitly outside replay coverage. Do not manufacture authority records to fill transport gaps.

Copy one row per source, actor, action and boundary. Use `?` for unobserved, `absent` for a confirmed missing key, `empty` for a present empty collection and `0` for a measured zero.

```text
run / parent / save hash / day / tick / boundary / viewer / evidence file
principal / player / issuer / approver / executor / target / beneficiary
faction / ruler / district / city / county / incumbent / previous holder
office / title / rank / merit / posting / present / location / duty
action / scope / prerequisites / UI state / native decision / committed effect
loyalty owner and target / pay source / amount / treasury / household
personal owner -> target / role / kind / outgoing level / player stage / counters
raw source / displayed value / wire / server row / competing cause / confidence
```

## 7. Completion and handoff

- [ ] Publish `phase-0a-2a-governance-and-authority-findings.md` beside this plan with build, run IDs, source map, before/after rows and unresolved conflicts. Link it from the [index](README.md).
- [ ] Account for the district discrepancy, the rank/title salary discrepancy and the scope of loyalty. Identify the next discriminating observation for each unresolved case.
- [ ] Publish a permission table by issuer, action and territory. Include negative controls, delegation, vacancies and replacement. Label each result observed, static only, inferred, contradicted or untested.
- [ ] Compare reload and rewind for at least one changed appointment and one title where reachable. Record missing coverage and retain replay inputs. Verify the original saves and mod configuration remain intact.
- [ ] Hand Phase 0B only supported facts, their direction, identifiers, provenance and observed time bounds. Require evidence of a real authorization decision and scope before deriving a permission. Unknowns cannot authorize an order or trigger automatic repair.

**Next investigations.** Pass issuer and executor distinctions to 0A.2b for domestic work, recruitment and technology research. Pass mandate and attribution to 0A.2c for diplomacy, Rescue, Assassination and Subversion. Pass temporary command, captivity, defection, succession and control transfers to 0A.2d. Keep behavior and scoring decisions for the combined Phase 0B review.
