# Phase 0A.6 — Military service and transitions findings (offline audit)

[Roadmap](README.md) · [Plan](phase-0a-6-military-service-and-transitions.md) · [Households](phase-0a-1-household-and-kinship-findings.md) · [Capabilities](phase-0a-2-hero-capabilities-findings.md) · [Governance](phase-0a-3-governance-and-authority-findings.md) · [Internal affairs](phase-0a-4-internal-affairs-findings.md) · [External affairs](phase-0a-5-external-affairs-findings.md)

**Status — offline audit complete (`0a6/run1` live checks pending).** Reference Steam build `27142855`, release `1.1.1`. Existing saves, mods, and player profile were preserved; no separate worktree, Workset, or test profile was created.

This draft executes checks `M1–M10` from the [0A.6 plan](phase-0a-6-military-service-and-transitions.md) against:
- installed catalogues and `Language/English.json` (vocabulary and described rules — **not** proof of execution in a specific save);
- minimal `ilspycmd` UI field-signature checks (no `cpp2il` dump, honoring the stop rule);
- reused `0a2-0`–`0a5` observations (including `0a5/run1/Test2` `Zhen Mi` departure caveat);
- current `game-bridge` and `hero-ai-server` source code (`BattleEventCapturer.cs`, `BattleInterop.cs`, `HeroInterop.cs`, `WorldLifecycleCoordinator.cs`, `BattleBondProcessor.kt`, `EventIngestionService.kt`, `SessionService.kt`).

## 1. Key decisions and findings for Phase 0B

1. **Faction campaign commitment is hard-locked and blocks unrelated actions (`English.json`).** Strings confirm `"Once committed to a faction campaign, participation cannot be canceled"`, plus lockouts for auto-move, controlling the campaign legion, camping, visiting landmarks, lodging, disbanding outside the city, and rebelling while campaign legions are active (`"Campaign legion(s) active. Disband troops first."`).
2. **Execution vs Exile have asymmetric loyalty effects (`English.json`).** **Executing** your own officer reduces Loyalty **across the entire faction** (greater loss for high-Honor officers). **Exiling** your own officer **does not** reduce faction Loyalty. **Releasing** a captive grants a small amount of Gratitude (`Release (Free)` / `Release (Half Price)` / `Agree` / `Refuse`).
3. **Private Troops, Mercenary Contracts, and Faction Legions are distinct ownership layers.** `GG100108` confirms Private Troops are personally funded (`Private Barracks`, 2 units per plot). `InteractOption` `1002919` (`Mercenary Agreement`) lets a Free player lend Private Troops to another faction for Funds/Provisions/Private Troops Tech Points. `English.json` separately tracks `ANAME Legion (Private)` vs `ANAME Legion` vs `assembly legion`.
4. **Resignation, Defection, Rebellion, and Delegation follow separate transition paths (`InteractOption.json` + `English.json`).**
   - `Resign` (`1012605`): becomes Free, deducts `20%` Merit (max `1,000`), **preserves** assets, private troops, and retainers.
   - `Defect` (`1001809`): Ruler merges entire faction; non-ruler defects with no Merit loss but loses Renown and Morality and worsens relations with former faction.
   - `Instigate Rebellion` (`1004619`): Governor/Corps Commander revolts in Home City (`not on campaign`, once/quarter).
   - `Delegation` (`English.json`): Ruler temporarily entrusts rule to another and leaves as Free, able to resume rule on return.
5. **City abandonment, battle defeat, and disbanding specify captive destinations (`English.json`).**
   - Abandonment/dissolution: *"Officers of ANAME will relocate to BNAME. Troops will disband on site, and Captives in the city will be released."*
   - Battle outcome: *"Rescue captured Officers upon victory"* / *"Opponents will reclaim captives upon defeat."*
   - Disbanding a legion carrying captives: *"The ANAME Legion (Private) has disbanded; captives have been sent to BNAME."*
6. **Three concrete `M10` capture/server caveats identified in code:**
   - **Pooled-pointer suppression (`BattleEventCapturer.cs:45` + `BattleInterop.cs:47-48`):** `BattleEventCapturer` deduplicates strictly by `(battle.Pointer, date)`, while `BattleInterop` explicitly notes `NativeBattle` instances are object-pooled. Two distinct battles on the same day that reuse a pooled pointer silently drop the second event.
   - **Zero-combat suppression (`BattleEventCapturer.cs:42`):** When both `InitialTroops` and `RemainingTroops` are non-null and unchanged, no `BattleEnded` event is emitted (so bloodless withdrawals / `Empty Fort Stratagem` retreats are invisible).
   - **Random deltas in `BattleBondProcessor.kt:112-122`:** Accepted `battle-consequences` invariants are satisfied (`< 2` unique skipped, one shared memory, same-side comrade pairs only, no player notification on NPC-only defeat), **but** comrade metric deltas use `random.nextInt(...)` — a clean candidate for deterministic/reasoned calculation in Phase 0B+.

## 2. Reference catalogue provenance (build `27142855`)

| File (under `ThreeKingdom_Data/StreamingAssets/`) | Type / Rows | SHA-256 |
|---|---:|---|
| `Json/ArmyKind.json` | list / 32 | `213d9d926490b4d78007a277c124e69fe9a0f53ec62a309afa8eac56314d2624` |
| `Json/ArmyWeapon.json` | list / 5 | `3646043126b354ffdc9a51068ab6dcd965ff225bc3b4d9351b29426fafe260d6` |
| `Json/BattleInfo.json` | list / 543 | `8f6b14c3109dbbe4d6bc1c9f5006ba5cdf9b8d60ff7384ef739207be1480472d` |
| `Json/BigMapArmy.json` | list / 23 | `6eeb6893a399762b0d19d91919c8120cba847861ecb612a063f0755d87f17ae6` |
| `Json/MercenaryNPC.json` | list / 50 | `a20d7689999c831d7c55c7135a41946732c8426184312776afc9d5b8280e9ca4` |

`InteractOption.json`, `Strategy.json`, `GameGuideInfo.json`, `OperationTipsInfo.json`, `GameTips.json`, and `Language/English.json` match the Phase 0A.4/0A.5 hashes byte-for-byte.

## 3. Military authority, availability & consequences (`M1–M4`)

### M1 — Unit ownership and command

| Force type | Owner / payer | Deployment / scope | Source |
|---|---|---|---|
| **Faction legion** | Faction / city troops | Deployed by Ruler/Governor/Viceroy (`March` proposal `1012505` costs `100 Influence` in Government) | `InteractOption.json`, `English.json` |
| **Assembly legion** | Faction (multi-city rally) | Assembles at `BNAME` before marching to `CNAME`; blocked if another faction blocks path | `English.json` |
| **Private Troops** | Household / protagonist personally | Requires residential plot + `Private Barracks` (2 units/barracks); all upkeep borne personally | `GG100108`, `UI_PrivateArmyUI` |
| **Mercenary (contracted Private Troops)** | Free protagonist lent to faction | Once/season proposal (`1002919`); earns Funds, Private Troops Provisions, Private Troops Tech Points, Mercenary Credibility; inactive while not Free | `InteractOption.json`, `English.json` |
| **Hired board Mercenaries** | Player party (max 5 total incl. party officers) | Slows World Map movement; cannot swap between buildings and party on World Map | `GG102510`, `GameTips.json`, `English.json` |

**Unresolved (needs live check):** Whether a unit's temporary field commander gains authority over attached officers outside deployment, and exact deputy display in `UI_DeployTeamArmyRowUI` (`m_textLeaderTag`, `m_hero`, `m_imageArmy`).

### M2 — Deployment and civil office

- **Fact (`English.json`):** A campaign legion cannot station in other factions' cities or cities without control authority, and `"Cannot disband troops while you are personally conducting Military tasks for them"`.
- **Reused cross-check (`0a4/run1/Test3`):** Replacing an officer's `Task` (e.g., `Dong Zhao` `Economy → Research`) **preserved his `Governor` office**. Whether mobilizing a `Governor` onto a faction campaign likewise preserves his civil title, jurisdiction, and income needs 1 live check (`0a6/run1` Case A).

### M3 — Availability across competing duties

| State | Known lockouts (`English.json` / `GameTips.json`) | Comparison with 0A.4 / 0A.5 |
|---|---|---|
| **On Campaign** | Cannot cancel faction campaign participation; cannot auto-move, control legion, camp, visit landmarks, lodge, exile, or rebel | Stronger lock than `Economy` (`I2`), which can be replaced by `Research`/`Recruit` |
| **Research (`I8`)** | Blocks ordinary domestics; keeps civil office (`Governor`) | Haltable (refunds uncompleted Funds, loses `25%` progress, keeps Tech Points spent) |
| **Diplomacy (`E2`)** | Cannot be visited; `Present: World Map` while traveling; auto-returns after result | `Depart + Work + Return` (`9 + 30 + 9 = 48d` observed in `0a5/run1/Test1`) |
| **Scheme (`E7`)** | Cannot be visited; finishes final operation after `Days Remaining` hits `0` before returning | Return lags expiry |
| **Away / Event in progress** | Blocks deployment, exile, execution, and visiting | Hard gate |

### M4 — Participation, outcomes and development

- **Catalogue & UI:** `UI_ConfirmBattleUI` (`m_textAuto`, `m_textManual`, `m_textEscape`) and `UI_BattleEndUI` (`m_textResult`, `m_textWin`, `m_textAdditionTarget`, `m_textAdditionReward`) distinguish battle resolution mode, winner, and bonus target/reward.
- **Breach/siege log (`English.json`):** Names commander, breached city, own casualties, enemy casualties, and number of captives taken (*"In ASEASON AVALUE, ANAME led their forces to breach BNAME..."*).
- **Unresolved (needs live check):** Matching one live deployment's UI battle summary (`UI_BattleEndUI`) and post-battle officer `Merit`/`Renown`/`Loyalty` delta against `BattleEnded` on the wire.

## 4. Captivity, allegiance & continuity (`M5–M8`)

### M5 — Custody and release

| Path | Text-verified rule / message (`English.json` / `InteractOption.json`) | Social / gratitude clue |
|---|---|---|
| **Capture** | `"ANAME has been captured and is imprisoned in BNAME."` / `"We captured CNAME of BNAME in ANAME."` | Custody site recorded separately from home faction |
| **Rescue (Scheme, `E5`)** | `"ANAME has been rescued by BNAME and is now heading to CNAME."` | `"Gratitude toward you increased"` (player-facing notice) |
| **Rescue (Battle victory)** | `"Rescue captured Officers upon victory"` / `"Opponents will reclaim captives upon defeat."` | Coupled to battle winner |
| **Ransom** | `"Spend AVALUE Funds (TIPS) to ransom BNAME from ANAME’s faction?"` / `"ANAME has been ransomed and is returning"` | Separate `UI_RedeemCaptiveConfirmUI` |
| **Diplomatic return / free release** | `"Release (Free)"`, `"Release (Half Price)"`, `"Agree to Release"`, `"Refuse to Release"`, `"Through ANAME’s efforts, BNAME has released CNAME without compensation."` | `"Releasing captives grants a small amount of Gratitude."` |
| **Execute** | `"Execute a captive or one of your officers."` | Executing own officer drops **faction-wide Loyalty** (worse for high-Honor officers) |
| **Exile** | `"Release captives or exile your officers."` | Exiling own officer **does not** drop faction Loyalty |

### M6 — Recruitment and returning service

- **Captive recruitment (`InteractOption` `1000309`, 0A.4 `I4`):** Requires captive in our city, non-ruler, not already targeted by another faction recruiter; ends current assignment.
- **Returning officer:** Distinct from `Resign` (`1012605`) and `Defect` (`1001809`); Phase 0B must retain prior service intervals instead of overwriting employment history.
- **Unresolved (needs live check):** Captive-to-service timeline (refusal/acceptance → exit custody → travel → first assignment) when a captive exists naturally.

### M7 — Withdrawal, defection and territorial change

- **`Resign` (`1012605`):** Becomes Free, loses `20%` Merit (max `1,000`), **keeps** assets, private troops, and retainers.
- **`Defect` (`1001809`):** Ruler merges faction; non-ruler defects (no Merit loss; loses Renown & Morality; worsens former faction relations).
- **`Instigate Rebellion` (`1004619`):** Governor/Corps Commander revolts in Home City (`not on campaign`, once/quarter). `GameTips.json` adds: good-relation subordinates may follow; others may leave.
- **`Zhen Mi` control (`0a5/run1/Test2`):** Disappearing from `Ye`'s `Officer List` between two snapshots **cannot** distinguish reassignment, withdrawal, defection, or death. Resolving cause requires capturing the B3 notification or an explicit transition event.

### M8 — Death, succession and dissolution

- **Explicit death state (`HeroInterop.cs:114-128`):** `DeceasedHeroIds()` reads the native roster flag **`DODGGDOMKIB.Death`** directly (returns `null` on read error; caught in `WorldLifecycleCoordinator.cs:244-251`).
- **Permadeath gate (`English.json`):** Optional `Officer Permadeath` setting enables battlefield death; `Key Officer Protection` blocks scripted/condition death.
- **Succession & Delegation (`English.json`):** `"You have inherited ANAME's position. All hail the new Ruler!"`; `"Temporarily entrust the Ruler position to another and leave as Free to undergo Delegation"`; child-heir dialogue `"I am ANAME, son/daughter of BNAME..."`.
- **Dissolution:** `"ANAME has been dissolved"`; `"Officers of ANAME will relocate to BNAME. Troops will disband on site, and Captives in the city will be released."`

## 5. M9 — Three accounts & decision-ownership template

Pending `0a6/run1` live Case A/B. One decision already ready to assess from **`M10` / `BattleBondProcessor.kt`**:

| Question | Current assessment (`BattleBondProcessor` comrade bond adjustment) |
|---|---|
| **Who decides today?** | Native resolves the battle & troops; **our server** (`BattleBondProcessor.kt`) already owns NPC↔NPC comrade bond deltas (using `random.nextInt(...)`). |
| **What could explain the choice?** | Same-side participation, victory vs defeat (`won`), and troop counts when present (`initialTroops`/`remainingTroops`). |
| **What could the mod own?** | Replace `random.nextInt` with deterministic, reasoned calculation grounded in command role, survival, casualties, and prior ties. |
| **What prevents a conflicting order?** | Server only emits `AdjustRelationMetricsCommand` for **player-involved** pairs; NPC↔NPC pairs stay strictly server-owned. |
| **How would we explain the outcome?** | Record the side, participants, outcome, and exact contributing factors rather than a random roll. |

## 6. M10 — Capture, replay and rewind audit

Audited directly against [BattleEventCapturer.cs](../../../../src/Hvtk.Bridge.Plugin/Capture/BattleEventCapturer.cs), [BattleInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/World/BattleInterop.cs), [HeroInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs), [WorldLifecycleCoordinator.cs](../../../../src/Hvtk.Bridge.Plugin/Lifecycle/WorldLifecycleCoordinator.cs), [EventWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/EventWire.cs), [HeroWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/HeroWire.cs), [BattleBondProcessor.kt](../../../../../hero-ai-server/src/main/kotlin/io/github/hvtklab/heroai/server/domain/social/feature/battle/BattleBondProcessor.kt), and [EventIngestionService.kt](../../../../../hero-ai-server/src/main/kotlin/io/github/hvtklab/heroai/server/service/EventIngestionService.kt).

| Guarantee / concept | Observed code behavior | Classification | Risk / Phase 0B action |
|---|---|---|---|
| Shared two-sided battle memory & same-side comrade pairs | `BattleBondProcessor.kt:33-63` builds one memory across all distinct participants; `computeComradePairs` runs per side only | **Verified (source + `BattleBondProcessorTest`)** | Aligns with `battle-consequences` spec. |
| Fewer than 2 distinct participants skipped | `BattleEventCapturer.cs:37-39` and `BattleBondProcessor.kt:41-43` | **Verified** | Solo/repeated single officer produces no battle memory or delta. |
| NPC-only defeat skips player notification | `BattleBondProcessor.kt:123,134` guards both `AdjustRelationMetricsCommand` and `ShowNotificationCommand` on `playerHeroId` | **Verified** | Aligns with `battle-consequences` spec. |
| **Same-day pooled `NativeBattle` pointer dedup** | `BattleEventCapturer.cs:45` keys `reportedBattles` by **`(battle.Pointer, date)`**; `BattleInterop.cs:47-48` states **`NativeBattle` is object-pooled** | **Risk confirmed** | **Two distinct battles on the same day reusing the same pooled pointer will silently drop the second event.** |
| Zero-combat withdrawal filter | `BattleEventCapturer.cs:42,57-69` drops battles where both `InitialTroops` and `RemainingTroops` are non-null and equal | **Verified (design trade-off)** | Bloodless retreats / `Empty Fort` produce no `BattleEnded`; `null` troop counts bypass the filter. |
| `DeceasedHeroIds` | `HeroInterop.cs:114-128` reads native `DODGGDOMKIB.Death` (`null` on error, caught at `WorldLifecycleCoordinator.cs:244-251`) | **Direct** | Distinguishes confirmed death from mere absence/relocation (`heroes 552 → 551`). |
| Deployment, commander/deputy, captive custody, release, resignation, defection, rebellion | Not on wire | **Unavailable** | Cannot distinguish military campaign overlap, captivity, or why `Zhen Mi` left `Ye`. |
| **Duplicate battle across separate batches** | `EventIngestionService.kt:147-170` checks `batchSequence` only | **Partial** | Retries are safe; two distinct batches reporting the same battle are not deduplicated by battle identity. |
| **Rewind / restore** | `SessionService.syncSession` (`:137-163`) reverts shipped social state & reopens commands/choices/relations after `cutoffGameDay` | **Shipped social state only** | Custody, deployment, and replacement orders are not yet transported, so Day 11 vs Day 9 restore tests apply once those fields ship in 0B+. |

## 7. Smallest live checks needed (`0a6/run1`)

No forced defeat, death, betrayal, or lost city. Use existing `Slot 11` (`S10102` Guandu, `Cao Cao`) — save to a confirmed empty manual slot first, archive screenshots + `LogOutput.log` under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a6\run1\`.

| Test | Checks | Smallest live evidence to capture |
|---|---|---|
| **Test 1 — Case A: Civil Governor → Campaign Deployment** | `M1`, `M2`, `M3`, `M4` | Pick **1 Governor** currently doing `Economy` (e.g., `Dong Zhao` in `Hongnong` or any Governor). Screenshot **B0** (`Abilities`/`Profile`: Office, Task, Merit, Renown, Loyalty). Open **March / Deploy**, put him in a legion (with 1 other officer if possible), screenshot **B1** (commander vs deputy/member, displaced task, blocked options). Let him depart and screenshot **B2** (`Task`, `Present`, whether `Governor` office & `Economy` remain or clear). If you resolve a quick skirmish/battle or recall/disband, screenshot **B3/B4** (battle end screen + post-return `Profile` + `LogOutput.log` `BattleEnded` check). |
| **Test 2 — Case B: Custody / Army Ownership Screen** | `M1`, `M5`, `M6` | Open **Private Troops** (or **Captives / Exile / Release** screen if any captive exists in `Slot 11`). Screenshot what is available vs blocked (exact labels/buttons). If a captive exists naturally, capture **B0** (custody city, captor, `Relations`) and do one safe preview (hover `Release` / `Ransom` / `Recruit` without needing to execute destructive choices). |

## 8. Completion checklist (offline draft)

- [x] `M1–M4` offline catalogue, UI field, and lockout audit (faction legion, assembly legion, Private Troops, Mercenary Agreement, board mercenaries, campaign lockouts).
- [x] `M5–M8` offline audit (capture, rescue, ransom, diplomatic return, execute vs exile Loyalty asymmetry, resign/defect/rebel/delegation, `DODGGDOMKIB.Death`).
- [x] `M10` full source audit (`BattleEventCapturer.cs`, `BattleInterop.cs`, `HeroInterop.cs`, `WorldLifecycleCoordinator.cs`, `BattleBondProcessor.kt`, `EventIngestionService.kt`), flagging pooled-pointer suppression, zero-combat filtering, and `random.nextInt`.
- [ ] Live `0a6/run1` Case A (`Governor → Deployment → B2/B4`) and Case B (`Private Troops` / `Captives` availability), plus completed `M9` three-viewer table.
- [ ] Final **Phase 0A → 0B synthesis** summarizing cross-phase decisions, unresolved conflicts, and next observation triggers.
