# Phase 0A.6 — Military service and transitions findings

[Roadmap](README.md) · [Plan](phase-0a-6-military-service-and-transitions.md) · [Households](phase-0a-1-household-and-kinship-findings.md) · [Capabilities](phase-0a-2-hero-capabilities-findings.md) · [Governance](phase-0a-3-governance-and-authority-findings.md) · [Internal affairs](phase-0a-4-internal-affairs-findings.md) · [External affairs](phase-0a-5-external-affairs-findings.md)

**Status — design handoff ready (offline audit + live Steam `0a6/run1`).** Reference Steam build `27142855`, release `1.1.1`. Existing saves, mods, and player profile were preserved; no separate worktree, Workset, or test profile was created. This completes the native investigation series before **Phase 0B**.

This report executes checks `M1–M10` from the [0A.6 plan](phase-0a-6-military-service-and-transitions.md) against:
- installed catalogues and `Language/English.json` (vocabulary and described rules — **not** proof of execution in a specific save);
- minimal `ilspycmd` UI field-signature checks (no `cpp2il` dump, honoring the stop rule);
- reused `0a2-0`–`0a5` observations (including `0a5/run1/Test2` `Zhen Mi` departure caveat);
- **new live Steam observations `0a6/run1`** (13 screenshots + `LogOutput.log`, archived privately outside git under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a6\run1\`);
- current `game-bridge` and `hero-ai-server` source code (`BattleEventCapturer.cs`, `BattleInterop.cs`, `HeroInterop.cs`, `WorldLifecycleCoordinator.cs`, `BattleBondProcessor.kt`, `EventIngestionService.kt`, `SessionService.kt`).

## 1. Key decisions and findings for Phase 0B

1. **Civil office and task have separate timelines (Test1).** Dong Zhao was Governor before deployment, while returning and after arrival. His task changed from `Economy` to a return countdown and then `-`. The first profile after arrival shows no resumed duty. Continued jurisdiction during battle and later reassignment remain unknown.
2. **Xu Ju’s Gratitude toward Yuan Shao rose by 38 across release (Test2).** The player was Yuan Shao. Xu Ju changed from `Captives` to `Regular`, with `Present: World Map`, `Affiliation: Xuchang` and `Task: Move`. His faction remained Cao Cao and Loyalty stayed at 85. His displayed total rose from 8 to 46. This single interval establishes neither a fixed reward nor a reverse change.
3. **The captive roster sometimes displays two place names.** `055939.png` shows `Jinyang(Ye)` and `Henei(Ye)` under Affiliation. Home and detention are a possible interpretation. A named custody record or independent location view is needed to assign either meaning.
4. **Campaign restrictions come from game text.** `English.json` describes limits on cancellation, movement, camping, visits, disbanding and rebellion. Test1 does not establish which restrictions applied to the player, commander or deployed unit at each stage.
5. **Private Troops, Mercenary Contracts, and Faction Legions are distinct ownership layers.** `GG100108` confirms Private Troops are personally funded (`Private Barracks`, 2 units/plot); `1002919` (`Mercenary Agreement`) lends Private Troops to a faction; `English.json` tracks `ANAME Legion (Private)` separately from `ANAME Legion` and `assembly legion`.
6. **Execution vs Exile and service transitions have asymmetric consequences (`English.json` + `InteractOption.json`).** Executing own officer drops faction-wide Loyalty (worse for high-Honor); Exiling does not. `Resign` (`1012605`) deducts `20%` Merit (max `1,000`) while preserving assets, private troops, and retainers. `Defect` (`1001809`), `Instigate Rebellion` (`1004619`), and `Delegation` are separate paths.
7. **Three concrete `M10` code caveats identified:**
   - **Possible event loss.** If a pooled pointer and date recur before the capture cache clears, the second battle can be suppressed. No collision was demonstrated in this run.
   - **Zero-combat suppression (`BattleEventCapturer.cs:42`):** drops bloodless withdrawals when both troop counts are non-null and equal.
   - **Comrade effects.** The server samples relationship changes within outcome-specific ranges. Phase 0B can evaluate which inputs should explain a decision and where uncertainty is useful.

## 2. Reference catalogue & live provenance (build `27142855`)

| File (under `ThreeKingdom_Data/StreamingAssets/`) | Type / Rows | SHA-256 |
|---|---:|---|
| `Json/ArmyKind.json` | list / 32 | `213d9d926490b4d78007a277c124e69fe9a0f53ec62a309afa8eac56314d2624` |
| `Json/ArmyWeapon.json` | list / 5 | `3646043126b354ffdc9a51068ab6dcd965ff225bc3b4d9351b29426fafe260d6` |
| `Json/BattleInfo.json` | list / 543 | `8f6b14c3109dbbe4d6bc1c9f5006ba5cdf9b8d60ff7384ef739207be1480472d` |
| `Json/BigMapArmy.json` | list / 23 | `6eeb6893a399762b0d19d91919c8120cba847861ecb612a063f0755d87f17ae6` |
| `Json/MercenaryNPC.json` | list / 50 | `a20d7689999c831d7c55c7135a41946732c8426184312776afc9d5b8280e9ca4` |

`InteractOption.json`, `Strategy.json`, `GameGuideInfo.json`, `OperationTipsInfo.json`, `GameTips.json`, and `Language/English.json` match Phase 0A.4/0A.5 hashes byte-for-byte.

**Live run provenance (`0a6/run1`):**
- **Test 1 (Case A):** Guandu `S10102`, `Cao Cao` (`WJ10001`), `200 June 22 → Sept 21+`, `sessionEpoch = 1798584309424`, `gameDay 74666 → 74814`. Note `heroes=552 → 546` across the 148-day interval (unattributed world changes).
- **Test 2 (Case B):** Guandu `S10102`, **`Yuan Shao` (`WJ10060`)**, `204-01-17`, `sessionEpoch = 1798585147568`, `gameDay 75905 → 75915` (`heroes=559 → 558`). `WJ10060` verified in `Hero.json` as `绍 Shao Yuan`.

## 3. Military authority, availability & consequences (`M1–M4`)

### M1 — Unit ownership and command

| Force type | Owner / payer | Deployment / scope | Source |
|---|---|---|---|
| **Faction legion** | Faction / city troops | Deployed by Ruler/Governor/Viceroy (`March` `1012505`: `100 Influence`). Live `054646.png` shows `Commander Dong Zhao` leading 2 own units (`Saber Infantry`, `Spearman`) + `Liang Xi` (`Cavalry`) | `InteractOption.json`, `054646.png` |
| **Assembly legion** | Faction (multi-city rally) | Assembles at `BNAME` before marching to `CNAME`; blocked if another faction blocks path | `English.json` |
| **Private Troops** | Household / protagonist personally | Requires residential plot + `Private Barracks` (2 units/barracks); all upkeep borne personally | `GG100108`, `UI_PrivateArmyUI` |
| **Mercenary (contracted Private Troops)** | Free protagonist lent to faction | Once/season (`1002919`); earns Funds, Provisions, Private Troops Tech Points; inactive while not Free | `InteractOption.json`, `English.json` |
| **Hired board Mercenaries** | Player party (max 5 total) | Slows World Map movement; cannot swap between buildings and party on World Map | `GG102510`, `GameTips.json` |

### Live `0a6/run1/Test1` — Case A: `Dong Zhao` (`Governor`, `Hongnong`) → Campaign → Return (`M2–M4`)

| Boundary | Screenshot | Observed state |
|---|---|---|
| **B0 Before** | `054615.png` | **`Dong Zhao`**: `Governor`, `Faction: Cao Cao`, `Viceroy District: Cao Cao`, `Present/Affiliation: Hongnong`, `Location: Officer's Quarters`, **`Task: Economy`**, `Loyalty: 104`, `Merit: 8671`, `Quarterly Merit: 473`, `Renown: 16911`, `Rank: Fifth Rank`, `Title: -`. |
| **B1 March / Deploy** | `054646.png` | `Assemble: Hongnong`, `Target: Anding` (`Ma Teng`, **`Alliance(257Day)`**!). `Campaign Legion`: **`Commander Dong Zhao`** (`15,000` troops, `Combat Power 13,280`, `Units: 3`, `Assemble: 0Day`, `Supplies per Day: 101Day`, `Arrives in 33 days`). Units: `Dong Zhao` `Saber Infantry 5000` (`Siege Ladder`), `Dong Zhao` `Spearman 5000`, **`Liang Xi`** `Cavalry 5000` (`Battering Ram`, pulled from `Order`). `Dong Xi` (`Order`) stayed behind. |
| **B2 Marching** | `054711.png` (`200 June 22`) | Token `Dong Zhao` (`15000`, `Marching`) on map heading toward `Anding` with `Dong Zhao`, `Liang Xi`, `Supplies: 97Day`. Note `054835.png`: `Diplomacy` screen shows `Ma Teng` `Friendly 201`, **`Alliance(222)`**, and `Performing Of...` portrait slot. |
| **B2 Camping / Siege** | `054841.png`, `055110.png`, `055114.png` | Camped outside `Anding` (`200 July 19`); later siege battle near `Mt. Dingjun` vs **`Zhang Lu`** (`200 Sept 19–21`, `Dong Zhao 13,722` losing `-1278` / `-1119` vs `Zhang Lu 55,897` `-44/-166`, `-53/-183`). |
| **B3 Returning** | `055201.png` | `Profile`: **`Governor`** **KEPT**, `Present: Hongnong`, `Affiliation: Hongnong`, **`Location: On Campaign`**, **`Task: Returns to the city in 3 days.`**, `Loyalty: 108` (`+4`), `Merit: 8671` (`0`), `Quarterly Merit: 473` (`0`), `Renown: 16911` (`0`), `Total Relationship Score: 1` (`Acquainted(1)`), `Connections: (empty)`. |
| **B4 Returned** | `055222.png` | `Abilities`: **`Governor`** **KEPT**, `Present: Hongnong`, `Affiliation: Hongnong`, **`Location: Officer's Quarters`**, **`Task: -` (first observed post-return task)**, `Loyalty: 108`, `Merit: 8671`, `Quarterly Merit: 473`, `Renown: 16911`. |

**Battle capture remains unresolved.** The map screenshots show combat. There is no captured end screen or matched event payload. [MapBattleEndPrefix](../../../../src/Hvtk.Bridge.Plugin/Interop/World/GameVersionInterop.cs) conditionally forwards the native result. [WorldLifecycleCoordinator](../../../../src/Hvtk.Bridge.Plugin/Lifecycle/WorldLifecycleCoordinator.cs) logs enqueue failure but does not log each successful enqueue. Silence in `LogOutput.log` cannot distinguish success, filtering or a missed hook. Next time, match a completed encounter to an accepted `BattleEnded` payload by day, place and participants. The unchanged Merit and Renown readings do not resolve delivery.

### M3 — Availability across competing duties (cross-phase table)

| State | Observed / documented lockouts | Resumes prior task? |
|---|---|---|
| **On Campaign (Test1)** | The returning profile shows `Governor`, `Present: Hongnong` and `Location: On Campaign` together. Cancellation and camping restrictions are text-only. | `Task: -` at the first post-return observation. Later resumption unknown. |
| **Research (`0a4/run1/Test3`)** | Research displaced Economy while Dong Zhao kept office. Halting refunded some Funds and reduced progress by 25%. | Unknown. The halt screen showed project state without a follow-up officer task. |
| **Diplomacy (`0a5/run1/Test1`)** | Liu Bei travelled and returned. The itinerary quoted 48 days. | `Task: -` on return. The prior task and later resumption are unknown. |
| **Scheme (`0a5/run1/Test2`)** | Cannot be visited; finishes final operation after `Days Remaining` hits `0` before returning | Unknown |

## 4. Captivity, allegiance & continuity (`M5–M8`)

### Live `0a6/run1/Test2` — Case B: Captive release (`Yuan Shao` `WJ10060` → `Xu Ju`, `M5`)

| Boundary | Screenshot | Observed state |
|---|---|---|
| **B0 Captive roster** | `055939.png` | Xu Ju shows `Faction: Cao Cao`, `Affiliation: Henei`, `Role: Captives`, `Loyalty: 85`, `Salary: 210`, `Total: 337`. Tufa Pigu shows `Jinyang(Ye)`. Li Yi and Sima Fang show `Henei(Ye)`. Xu Ju has no parenthetical location. His detention site is unverified. |
| **B0 Relations** | `055944.png` | **Xu Ju → Yuan Shao (active player)**. `Acquainted(1)`, total 8, Friendship 0, Approval 8, Respect 0, Gratitude 0. See [relationship direction](phase-0a-relationship-findings.md) and [the NPC metric reader](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs). |
| **B1 Confirm** | `055957.png` | **`"Release Xu Ju?"`** (`Confirm` / `Cancel` / `Do not show again`). |
| **B4 After release** | `060018.png` | Xu Ju shows `Regular`, `Faction: Cao Cao`, `Loyalty: 85`, `Present: World Map`, `Affiliation: Xuchang` and `Task: Move`. Total 46, Friendship 0, Respect 0, Gratitude 38, Approval 8. Connections appears empty here. No baseline Connections panel, explicit route or arrival was captured. |

### M5–M8 — Described paths and evidence limits
- **M5 Custody paths (`English.json`):** Capture (`imprisoned in BNAME`), Rescue scheme (`E5`), Battle victory rescue/reclaim, Ransom (`UI_RedeemCaptiveConfirmUI`), Diplomatic return / Free / Half-price release, Execute (own officer drops **faction-wide Loyalty**, worse for high Honor), Exile (own officer **no** faction Loyalty drop).
- **M6 Captive recruitment (`1000309`) and returning service.** Test2 observed release and movement with unchanged faction. No recruitment, arrival, reinstatement or new appointment was observed. Keep custody, household, service and command intervals separate.
- **M7 Transitions:** `Resign` (`1012605`, `-20%` Merit max `1,000`, preserves assets/private troops/retainers), `Defect` (`1001809`), `Instigate Rebellion` (`1004619`). **`Zhen Mi` control (`0a5/run1/Test2`):** missing roster row alone cannot distinguish transfer, withdrawal, defection, or death.
- **M8 Death, succession, dissolution:** `HeroInterop.cs:114-128` reads explicit native `DODGGDOMKIB.Death` (`null` on error). `English.json` confirms `Officer Permadeath`, `Key Officer Protection`, `Delegation`, child-heir succession dialogue, and dissolution releasing city captives.

## 5. M9 — Three accounts (`0a6/run1/Test2` — `Yuan Shao` releases `Xu Ju`) & decision ownership

| Viewer | Occurrence → Access → Receipt → Recognition → Response | Fact vs AI interpretation |
|---|---|---|
| **Xu Ju** | His status changed from captive to regular. Movement is visible. Recognition time and subsequent choices are unknown. | His Gratitude toward Yuan Shao rose from 0 to 38. Loyalty to Cao Cao stayed at 85. The change gives no evidence of intent to defect. |
| **Yuan Shao (player)** | The player selected Xu Ju and saw the release prompt. The next profile shows the result. | The player could inspect Xu Ju’s metrics. Yuan Shao’s own attitude and any advice received are unmeasured. |
| **Cao Cao (absent authority)** | No captured notification establishes receipt, recognition or response. | A later report could inform him. Xu Ju’s Gratitude supplies no evidence of Cao Cao’s attitude. |

**Decision ownership — should Yuan Shao release Xu Ju?**

The player had a release prompt with Confirm and Cancel. Cancel would leave the decision open. The roster showed current allegiance and Loyalty. The +38 change was visible only afterward. Neither the player’s motive nor a native AI policy was observed.

For a future NPC ruler, compare the value of retaining a captive with reasons to release them, using only known obligations, alternatives and prior dealings. Record why the ruler chose, what remained uncertain and what actually happened. Before an automated order, recheck custody, authority and any competing release or recruitment. Keep one decision maker and defer to native control unless duplicate execution can be prevented and the result confirmed.

**Separate server decision — comrade relationship changes**

| Question | Current assessment |
|---|---|
| **Who decides today?** | Native resolves the battle & troops; **our server** (`BattleBondProcessor.kt`) owns NPC↔NPC comrade bond deltas (currently using `random.nextInt(...)`). |
| **What affects the result today?** | Same-side membership determines eligible pairs. Victory or defeat selects random metric ranges and a fixed compatibility change. Troop counts appear in the summary and do not weight those deltas. |
| **What could change?** | Evaluate prior ties, command responsibility and observed hardship as possible inputs. Preserve bounded uncertainty where justified. No replacement formula was selected. |
| **What prevents a conflicting order?** | Server emits `AdjustRelationMetricsCommand` only for **player-involved** pairs; NPC↔NPC pairs stay server-owned. |
| **How would we explain the outcome?** | Distinguish eligibility, observed inputs, any random contribution and the resulting change. |

## 6. M10 — Capture, replay and rewind audit

Audited directly against [BattleEventCapturer.cs](../../../../src/Hvtk.Bridge.Plugin/Capture/BattleEventCapturer.cs), [BattleInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/World/BattleInterop.cs), [HeroInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs), [WorldLifecycleCoordinator.cs](../../../../src/Hvtk.Bridge.Plugin/Lifecycle/WorldLifecycleCoordinator.cs), [EventWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/EventWire.cs), [HeroWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/HeroWire.cs), [BattleBondProcessor.kt](https://github.com/hvtk-lab/hero-ai-server/blob/1530614b2b7b3131c3ab8b0ac9557fb25c9ad601/src/main/kotlin/io/github/hvtklab/heroai/server/domain/social/feature/battle/BattleBondProcessor.kt), and [EventIngestionService.kt](https://github.com/hvtk-lab/hero-ai-server/blob/1530614b2b7b3131c3ab8b0ac9557fb25c9ad601/src/main/kotlin/io/github/hvtklab/heroai/server/service/EventIngestionService.kt).

| Guarantee / concept | Observed code behavior | Classification | Risk / Phase 0B action |
|---|---|---|---|
| Shared two-sided battle memory & same-side comrade pairs | `BattleBondProcessor.kt:33-63` builds one memory across all distinct participants; `computeComradePairs` runs per side only | **Source and existing test inspection** | Aligns with `battle-consequences` spec. |
| Fewer than 2 distinct participants skipped | `BattleEventCapturer.cs:37-39` and `BattleBondProcessor.kt:41-43` | **Verified** | Solo/repeated single officer produces no battle memory or delta. |
| NPC-only defeat skips player notification | `BattleBondProcessor.kt:123,134` guards both `AdjustRelationMetricsCommand` and `ShowNotificationCommand` on `playerHeroId` | **Verified** | Aligns with `battle-consequences` spec. |
| Pooled pointer reuse | `BattleEventCapturer` caches `(battle.Pointer, date)`. `BattleInterop` documents pooling. | **Conditional source risk** | Same-key reuse within the cache lifetime would suppress a distinct encounter. Live frequency unknown. |
| Zero-combat withdrawal filter | `BattleEventCapturer.cs:42,57-69` drops battles where both `InitialTroops` and `RemainingTroops` are non-null and equal | **Verified (design trade-off)** | Bloodless retreats / `Empty Fort` produce no `BattleEnded`; `null` troop counts bypass filter. |
| `DeceasedHeroIds` | `HeroInterop.cs:114-128` reads native `DODGGDOMKIB.Death` (`null` on error, caught at `WorldLifecycleCoordinator.cs:244-251`) | **Direct** | Distinguishes confirmed death from mere absence/relocation (`heroes 552 → 546`). |
| Deployment, command, custody, release and service transitions | No dedicated event for these transitions in the inspected wire types | **Unavailable directly** | A roster change alone cannot establish the detention site, cause of departure or transfer of authority. |
| Duplicate battle across batches | `EventIngestionService` tracks session epoch and batch sequence. | **Transport only** | Distinct batches can describe the same battle. No independent battle ID links them here. |
| **Rewind / restore** | `SessionService.syncSession` (`:137-163`) reverts shipped social state & reopens commands/choices/relations after `cutoffGameDay` | **Shipped social state only** | Custody, deployment, and replacement orders are not yet transported, so Day 11 vs Day 9 restore tests apply once those fields ship in 0B+. |

## 7. Phase 0A → 0B handoff summary

**Decisions and evidence limits for Phase 0B**
1. **Product direction.** Let the mod develop NPC-to-NPC relationships, beliefs and memories from observed actions while preserving native directional levels and special roles. The [relationship findings](phase-0a-relationship-findings.md) and [E4](phase-0a-5-external-affairs-findings.md) leave comparable autonomous NPC-pair progression unresolved. Xu Ju’s player-facing change cannot settle that question.
2. **Model distinct roles and dates.** Track kinship, household, faction, office, task, field command and custody separately. Dong Zhao’s office coexisted with a return task. Xu Ju left custody while retaining allegiance. Keep location labels separate until their meanings are confirmed.
3. **Separate actor, sponsor and recipient.** The four sampled E8 log entries omit a separate sponsor. Placeholder roles vary by template. In the rescue example `ANAME` is the captive and `BNAME` the rescuer. Neither Zhen Mi’s departure nor a falling roster count identifies a cause.
4. **Hardwire rewind & deduplication invariants before shipping new activity events:** Stable event/activity IDs (not pooled `(Pointer, date)` or transport `batchSequence`), and strict cutoff reversion of received reports and dependent intents (`0A.4`–`0A.6`).
5. **Known gaps carried into 0B+ (low risk to start architecture design):**
   - Match a completed battle to accepted transport and verify duplicate handling across next tick, reload and rewind. These replay comparisons were not performed in this investigation.
   - Verify Tao Teng’s identity against the catalogue and compare six live attributes with the transmitted snapshot. Generation and actual loss of attributes remain unconfirmed.
   - Rescue/Assassination/Subversion B3 popup attribution and reverse faction-standing symmetry (`0A.5`).
   - Assess pooled-pointer reuse and the evidence needed to explain comrade adjustments. Keep decision ownership separate from outcome randomness.

## 8. Completion checklist

- [x] M1–M4 distinguish observed deployment and return from described restrictions. Battle delivery and later task resumption remain open.
- [x] M5–M8 distinguish the observed release and Xu Ju’s +38 Gratitude toward Yuan Shao from catalogue-only transitions and unverified custody locations.
- [x] M9 separates three perspectives, the release decision and the server’s comrade adjustment.
- [x] M10 records source and test coverage, capture limits and outstanding replay checks.
- [x] Roadmap updated to **Design handoff ready (`0a6/run1`)** with concise **Phase 0A → 0B handoff summary** (§7).
