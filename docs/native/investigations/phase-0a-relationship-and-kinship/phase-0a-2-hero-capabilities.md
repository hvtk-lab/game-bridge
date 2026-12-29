# Phase 0A.2 — Hero capabilities and native effectiveness

[Roadmap](README.md) · [Previous · Household findings](phase-0a-1-household-and-kinship-findings.md) · [Next · Governance audit](phase-0a-3-governance-and-authority-findings.md)

**Status — investigation plan.** Shared foundation for [0A.3 governance](phase-0a-3-governance-and-authority.md), 0A.4 internal affairs, 0A.5 external affairs and 0A.6 military service. Reference build `27142855`, release `1.1.1`. The catalogue examples below were checked against the installed files. Gameplay tests remain open.

**Decision to support.** When Cao Cao considers Xun Yu for a district, what can Xun Yu do today, what could he learn, what would the appointment activate, and which benefits already appear in the displayed scores? Keep capability, legal authority, personal relationships, motivation and availability separate. A strong candidate can be ineligible, unavailable or unwilling.

## 1. Execution order and safeguards

1. Start with C1 and the Xun Yu baseline below. Resolve C2, C4, C5, C6, C8 and C11 first for the specific actions used in G1–G10. Collect C3, C7, C9 and C10 baselines during the same visits. Apply C12 throughout.
2. Reuse [0A.1 household controls](phase-0a-1-household-and-kinship-findings.md) and the [0A.3 offline audit](phase-0a-3-governance-and-authority-findings.md). Run appointment, payroll and duty comparisons once, referencing the same event IDs in both reports. Continue independent governance checks while a modifier remains unresolved. Qualify only the affected conclusions.
3. Use the **current checkout, existing Steam installation and existing player profile**. No separate worktree, duplicate install or test profile. Preserve settings, mods and existing slots. Record autosave behavior, back up relevant saves before gameplay and use confirmed empty slots. Do not overwrite earlier evidence.
4. Record build, catalogue hashes, scenario, language, difficulty, player, active plugins, bridge and sidecar versions, repair/sync state, pending commands, day and save hash. Keep private material in `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a2-0\<run>\`. Use disposable SQLite databases for replay. Keep live data out of replay tools.
5. Prefer catalogue reads, existing evidence and ordinary UI actions. Follow the [inspection rules](../../../../AGENTS.md#4-native-inspection--decompile-tools) for unresolved readers and writers. Wrapper signatures establish shape only. Keep dumps outside git and retain curated build-specific observations. No production patches, wire changes or AI scoring in this phase.

## 2. Baselines and comparison design

Use Guandu `S10102`. Compare scenario initialization with the supplied Xun Yu Abilities, Talent, Epithet, Strategy and Other panels as separate observations. The screenshots show a later Regular, sworn, Fourth Rank Secretary General at Xuchang. The scenario starts him in Luoyang. Do not assume the captures share a timestamp with any archived save.

| Control | Purpose |
|---|---|
| Xun Yu `WJ10082` | Primary subject. Compare Regular, appointed, removed and reassigned states at fixed title and rank where reachable. |
| Cao Cao `WJ10001` | Ruler, possible household head and administrative beneficiary. Record his own active strategies before attributing a faction change. |
| Xu Shu `WJ10111` | Free-to-serving transition and household control. Verify his own epithet before testing any service gate. |
| Guo Jia `WJ10009` or comparable eligible officer | Replacement in the same office. Match effective skill and list remaining differences. |
| Officer without the strategy, second holder, generated or custom hero | Negative, duplicate-source and missing-catalogue controls. Record unavailable cases. |

**Matched branches.** Save B0 paused before the change. B1 advances without it. B2 changes one reachable factor. B3 reverses it or replaces the holder. Compare equal dates, identical duty, city, budget, workload and starting resources. Record changing weather, technology, policy, AI orders and random events where relevant. Use `(B2 after − B2 before) − (B1 after − B1 before)` for measured quantities. A bundled appointment and strategy change establishes only their joint effect unless a separate reader or control distinguishes them.

## 3. Hero identity, attributes and learning

### C1 — Source ownership and classification

- Join `Hero.json` by hero ID and `GameStoryHero.json` by scenario plus hero ID. Audit duplicates, blanks, overrides, generated IDs and missing rows. Compare initial load, first controllable world and current save. Record the source actually selected for each field.
- Distinguish officer type (Scholar), personality, age, gender, health, personal badge (Sworn), role (Regular), formal title, rank, epithet, strategy and temporary task. Check whether each is intrinsic, scenario-defined, granted, equipped or calculated.
- Build a field inventory with catalogue key, runtime receiver, getter, writer, save path, UI panel, unit, owner, affected target, update trigger and bridge consumer. Keep numeric IDs scoped to the catalogue and build. Verify localization separately.

### C2 — Six attributes and effective values

| UI | Hero field | Xun Yu displayed | Talent field | Talent |
|---|---|---:|---|---:|
| LEA | `rule` | 62 | `ruleTalent` | 6 |
| STR | `force` | 24 | `forceTalent` | 1 |
| INT | `wise` | 95 | `wiseTalent` | 15 |
| POL | `politics` | 99 | `politicsTalent` | 17 |
| CHA | `charm` | 94 | `charmTalent` | 14 |
| DET | `will` | 91 | `willTalent` | 14 |

These six values match both installed hero rows for Xun Yu. The talent values match `Hero.json`. Compare more than one hero, including one with a scenario override. Capture base, trained, bonus, current UI and action-consumed values separately. Compare an equipment or condition change and reversal against an unchanged officer. Check clamping, rounding and the source of caps. Do not infer the meaning of `attribute2` from its six entries.

### C3 — Talent, experience and growth

The Talent tooltip describes growth speed. For one repeatable duty record each attribute's EXP, talent and value before assignment, on completion and after any level gain. Test equal work with different talents at comparable starting levels. Prefer a within-hero change where possible. Compare training, ordinary work and no action. Check overflow, cap behavior, permanent gains and temporary bonuses. If only a bar is visible retain its screenshot without inventing numeric EXP.

Trace whether equipment, events, epithets or training can change talent itself. Compare a generated child or custom hero against a historical hero if available. Keep potential distinct from present effectiveness. Leave inheritance and mentorship rules open without direct evidence.

### C4 — Proficiency categories and progression

Xun Yu has 24 `professions` positions. Map each index to the UI using distinct rows, panel binding and a single change where possible. Preserve each raw slot even if blank. Candidate panel order:

| Row | Visible disciplines |
|---|---|
| 1 | Blade, Spearman, Cavalry, Archer |
| 2 | Siege, Navy, Strategy, Commerce |
| 3 | Agriculture, Construction, Conscript, Drill |
| 4 | Order, Inspection, Fortification, Explore |
| 5 | Diplomacy, Eloquence, Stealth, Research |
| 6 | Medicine, Drinking, Travel, Taming |

Compare icon counts, internal levels, unlocks, experience, prerequisites and caps. Repeat a duty with equal core attributes and different proficiency where feasible. Check whether proficiency changes eligibility, duration, result, resource cost or success chance. Keep Strategy proficiency separate from named strategies and Strategy Points.

## 4. Epithets, strategies and mastery

### C5 — Epithet ownership and grants

For Xun Yu, `strategy=1002108` matches King's Advisor (王佐之才) in `HeroTitle.json`. His scenario `title=39` refers to Secretary General in `OfficialTitle.json`. Trace both lookups. The epithet stores level 3 and displays 4. Verify indexing on other levels before generalizing.

1. Enumerate available and active epithets, maximum simultaneous holders per hero, acquisition method, upgrade, replacement, removal and persistence. Record the grant source for each effect.
2. Compare Free and serving states with the same epithet where reachable. Check whether the default strategy is granted, selected, activated or suppressed on entry, departure and re-entry. Separate household dismissal from leaving the faction.
3. Match the tooltip's “Talent of a King's Aide” and “Talent Selection [Mod]” to effect references `1000108` and `1000209`. Verify runtime IDs against the strategy list. Keep translated aliases, native variants and installed mod provenance distinct.
4. Trace the stated capture reduction and +12% debate defense to their consumers. Test whether a duplicated grant survives losing one source. Record whether a strategy is revoked, retained or merely deactivated. Defer capture outcomes to 0A.6.

### C6 — Strategy ownership, activation and scope

The first four IDs below occur in `strategy2` in both Xun Yu rows. The last two occur in the epithet effect data. All six appear in the supplied list. Raw and displayed levels below are observations. Effects are tooltip descriptions pending verification.

| Strategy and ID | Raw → UI | Probe |
|---|---|---|
| Agriculture Focus III `1002205` | 2 → 3 | Compare district agriculture growth against the described +20%. |
| Commerce Focus III `1001505` | 2 → 3 | Compare commerce growth +20% with the separate efficiency effect below. |
| Care for People III `1000805` | 2 → 3 | Sample city popularity around monthly processing for the described +25. Include a city below its cap. |
| Promote Frugality III `1009701` | 2 → 3 | Check the described −30% against the displayed salary, city debit, title income and recipient credit independently. |
| Kingmaker Talent `1000108` | 3 → 4 | Test commerce efficiency and Strategy Point gain +5% separately from supply consumption and conscription cost −5%. |
| Talent Selection+ `1000209` | 3 → 4 | Compare with Talent Selection `1000109`. Record proposal, cost, dispatch, choice, recruitment and cooldown separately. |

For each catalogue row inspect `typeNo`, `instant`, `duration`, `coolTime`, costs, refresh, permissions, character restrictions, default/AI restrictions and effect parameters. Verify units and actual readers. Track known, owned, granted, default, selected, active, suppressed, expired and cooling down as separate observations where supported.

**Role and territory matrix.** Compare Free, serving Regular, Magistrate, Governor, Viceroy and ruler. Vary household membership independently. Sample the holder, assigned city, another city in the district, a same-faction city outside it, direct ruler territory and a foreign control. Compare appointment, travel, removal, vacancy and replacement. Identify the activator, beneficiary, payer and effective interval. A list entry alone does not establish activation.

**Recruitment handoff.** The enhanced row has `instant=1` while its description mentions one month. Determine what happens immediately and what happens later. Record the population source, candidate IDs before and after, existing versus generated hero, sponsor, approver, faction, household and directed personal ties. Check cancellation and a change of office mid-action. Carry full recruitment testing to 0A.4.

### C7 — Mastery and spirit levels

Map `warSoul`, `battleSoul`, `debateSoul` and their point fields to `HeroWarSoul.json`, `HeroBattleSoul.json` and `HeroDebateSoul.json`. Compare Defense Command (Realm 4), Endless Ploys (Realm 6) and Glib Tongue (Realm 6). Verify selected versus learned disciplines and independent progression. Map `weaponMaster` positions against Long Pierce, Long Slash, Short Pierce, Short Slash, Ranged, Scholar, Art and Shield. Verify Scholar 92 as weapon proficiency independently of Scholar officer type. Observe equipment switching, point changes and persistence.

## 5. Displayed scores and actual outcomes

### C8 — Governance effectiveness

| Duty group | Xun Yu's Other panel |
|---|---|
| Civil administration | Commerce 142, Agriculture 170, Construction 135, Order 37, Inspection 138, Explore 133 |
| Military administration | Conscript 86, Drill 73, Fortification 37 |
| Internal affairs | Recruit 112, Research `—` |
| External affairs | Diplomacy 123, Subvert 112, Assassinate 96, Rescue 96 |

1. Trace each panel value to its getter and compare with assignment preview, eligibility check, execution calculation and actual outcome. Record unit and direction. A rating may control speed, chance or magnitude. Retain differences between sorting keys and measured values.
2. Prioritize Agriculture 170, Commerce 142 and Recruit 112. Compare the same officer across postings and two officers at one site. Record input stats, proficiency, active strategies, costs, output, elapsed time and gross Merit before sharing. Hand off complete operation formulas to 0A.4–0A.6.
3. **Research control.** The Abilities panel shows proficiency while Other shows a dash. Compare before technology selection, with a selected technology, while eligible, assigned, unavailable and after completion. Compare a second researcher. Trace the display guard and action reader. Preserve literal dash, absent key, numeric zero, ineligible, unavailable, uncalculated and unknown independently.

### C9 — Equipment and temporary modifiers

Start with Scholar's Bamboo Slip, Advisor's Robe and Silk Turban. Confirm the artifact, horse and shield slots separately. Resolve instance and definition IDs, equipment requirements, granted abilities and temporary effects against `Equipment.json`. Compare one permissible swap and reversal while holding duty and strategy constant. Capture health, injury, buffs, duration, stacking source, expiry and observed changes to base values, effective values and previews. Compare the first tick after expiry with reload. Keep missing slots distinct from an empty slot.

### C10 — Combat, debate and prowess

Use the screenshots as expected panel readings for this specific snapshot only.

| Panel | Baseline |
|---|---|
| Prowess | Battle 2,260, Duel 1,589, Debate 7,220 |
| Combat | Attack 147, Defense 36, Speed 24, HP 4,395, Qi 7,290, AP 6/12, Evasion/Crit/Counter 2% each, Cards Drawn 3 |
| Debate | Attack 95, Defense 106, Speed 95, AP 6/12, Cards Drawn 4 |

Trace separate receivers and current versus maximum values. Check whether AP pools are shared across screens. Compare debate defense before and after an applicable modifier, including rounding and the epithet's stated +12%. Compare actual resolution with preview and aggregate prowess. Defer full damage, card, debate and capture formulas to the phase using them.

### C11 — Modifier order, overlap and double counting

Trace one chain from source to effective attribute, displayed rating, preview, committed outcome, Merit and EXP. Record each point where a modifier is consumed. Check both the executing officer and the administrator. Test appointment alone, strategy alone where possible, both and neither. Repeat with a second holder, overlapping grant sources and reversed activation order.

| Test | Discriminating observation |
|---|---|
| Commerce Focus and Kingmaker | First establish whether growth and efficiency share a base. On a common base of 100, 125 suggests addition, 126 multiplication and 120 strongest-only. Verify with a second baseline and rounding order. |
| Agriculture Focus | Compare Agriculture 170, projected output and actual growth across activation. Locate any bonus already reflected in the rating. |
| Frugality | Reconcile nominal rank salary, displayed amount, treasury debit and actual receipt including title income. Separate household expenses. |
| Multiple recipients | Compare which cities benefit and whose Merit changes. Attribute changes in gross duty output separately from changes in sharing percentages. |

If controls cannot isolate an effect, preserve the competing explanations. Phase 0B should use verified native values once and leave uncovered modifiers unresolved.

### C12 — Persistence, rewind and capture coverage

Capture paused pre-action, immediate result, panel refresh, next tick, next day, relevant settlement, same-save reload twice and earlier-save restore. Compare with a direct earlier load. Verify restored equipment, EXP, grants, cooldowns, assignments and district effects. Check for stale modifiers, lost ownership and repeated credits after the next tick.

Audit [GameMetadataReader](../../../../src/Hvtk.Bridge.Plugin/Capture/GameMetadataReader.cs) and [HeroInterop](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs). The current snapshot prefers baseline Stats and falls back to native Leadership when missing. Compare the actual wire with the live panel after growth and on a generated hero. Identify fallback defaults, omitted fields and server consumers. For transported fields replay later → earlier versus fresh earlier with and without pending commands, retaining exact minimal inputs. Mark native-only observations outside replay coverage.

## 6. Evidence and exit criteria

Use one row per source, actor, target and boundary. Link all rows from one action by event ID.

```text
run / branch / parent save / event / day / tick / panel / evidence reference
hero / viewer / player / office / household / faction / location / duty / beneficiary
catalogue + ID / grant source / raw level / UI level / activation / scope / expiry
base / talent / EXP / proficiency / gear / temporary modifiers / effective value
preview / actual outcome / unit / cost / gross Merit / net credit / control delta
reader / writer / persisted value / bridge projection / confidence / next check
```

Grade each claim as catalogue, tooltip, static trace, observed, matched comparison, conflicting or untested. Preserve `?` for unobserved, `absent` for a confirmed missing key, `empty` for a present empty collection and `0` for measured zero.

- [ ] Publish `phase-0a-2-hero-capabilities-findings.md` beside this plan with C1–C12 coverage, build, sources, reproducible comparisons and unresolved controls.
- [ ] Deliver the field inventory, strategy activation matrix, score-to-outcome comparisons and modifier order for sampled duties. Include the Research dash and payroll discrepancies.
- [ ] For each affected G experiment, identify active modifiers or flag an attribution limit. Share the same evidence IDs across reports. Preserve saves, profile and mod configuration.
- [ ] Give Phase 0B a capture recommendation per field. Consider versioned catalogues for definitions, runtime IDs and levels for ownership, changes for talent/EXP and gear, contextual reads for effectiveness and combat, and events for actual outcomes. Avoid repeating descriptions or full stats on every tick.
- [ ] Pass internal duties, research and recruitment to 0A.4, diplomacy and the three schemes to 0A.5, military command and captivity to 0A.6. Keep candidate ranking, trust, political cost, officer development and opportunity-cost decisions for later AI design.
