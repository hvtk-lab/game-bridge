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

1. **Deploying a civil `Governor` preserves office and clears domestic duty — without auto-resuming (`0a6/run1/Test1`).** `Dong Zhao` remained `Governor` of `Hongnong` throughout mobilization, marching, camping, siege, and return, while his prior `Economy` task became `Returns to the city in 3 days.` → **`-`** (did **not** auto-resume `Economy`).
2. **Releasing a captive produces a clean, exact `+38` Gratitude spike and immediate return transit (`0a6/run1/Test2`).** `Yuan Shao` (`WJ10060`) releasing `Cao Cao`'s captive `Xu Ju` flipped `Role: Captives → Regular`, shifted `Affiliation: Henei → Xuchang`, `Present: World Map`, `Task: Move`, kept `Faction: Cao Cao` and `Loyalty: 85`, left `Connections` empty, and raised **`Gratitude: 0 → 38`** (`Total 8 → 46`, other components unchanged).
3. **Detention city vs home city is encoded inline in the `Officer List` (`0a6/run1/Test2`).** `055939.png` shows `Tufa Pigu` (`Yunzhong`, `Affiliation: Jinyang(Ye)`) and `Li Yi` / `Sima Fang` (`Cao Cao`, `Affiliation: Henei(Ye)`) — distinguishing home affiliation from detention location.
4. **Faction campaign commitment is hard-locked (`English.json`).** Strings confirm `"Once committed to a faction campaign, participation cannot be canceled"`, plus lockouts for auto-move, controlling the campaign legion, camping, visiting landmarks, lodging, disbanding outside the city, and rebelling while campaign legions are active.
5. **Private Troops, Mercenary Contracts, and Faction Legions are distinct ownership layers.** `GG100108` confirms Private Troops are personally funded (`Private Barracks`, 2 units/plot); `1002919` (`Mercenary Agreement`) lends Private Troops to a faction; `English.json` tracks `ANAME Legion (Private)` separately from `ANAME Legion` and `assembly legion`.
6. **Execution vs Exile and service transitions have asymmetric consequences (`English.json` + `InteractOption.json`).** Executing own officer drops faction-wide Loyalty (worse for high-Honor); Exiling does not. `Resign` (`1012605`) deducts `20%` Merit (max `1,000`) while preserving assets, private troops, and retainers. `Defect` (`1001809`), `Instigate Rebellion` (`1004619`), and `Delegation` are separate paths.
7. **Three concrete `M10` code caveats identified:**
   - **Pooled-pointer suppression (`BattleEventCapturer.cs:45` + `BattleInterop.cs:47-48`):** deduplicates strictly by `(battle.Pointer, date)` while `NativeBattle` is object-pooled — two same-day battles reusing one pointer silently drop the second.
   - **Zero-combat suppression (`BattleEventCapturer.cs:42`):** drops bloodless withdrawals when both troop counts are non-null and equal.
   - **Random deltas (`BattleBondProcessor.kt:112-122`):** meets all `battle-consequences` invariants, **but** uses `random.nextInt(...)` — prime candidate for deterministic/reasoned calculation in Phase 0B+.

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
| **B4 Returned** | `055222.png` | `Abilities`: **`Governor`** **KEPT**, `Present: Hongnong`, `Affiliation: Hongnong`, **`Location: Officer's Quarters`**, **`Task: -` (`Economy` did NOT auto-resume!)**, `Loyalty: 108`, `Merit: 8671`, `Quarterly Merit: 473`, `Renown: 16911`. |

**Honest battle-log caveat (`M4` / `M10`):** No `BattleEnded` event line appeared in `0a6/run1/LogOutput.log` for the `Dong Zhao` vs `Zhang Lu` map siege (`055110`/`055114`), and no `UI_BattleEndUI` screenshot was captured — so **whether that siege ended before a `BattleEnded` hook or bypassed it remains unverified** (do not infer hook failure without a completed `UI_BattleEndUI` capture). Notice also `Dong Zhao`'s `Merit/Quarterly/Renown` stayed flat (`8671 / 473 / 16911`).

### M3 — Availability across competing duties (cross-phase table)

| State | Observed / documented lockouts | Resumes prior task? |
|---|---|---|
| **On Campaign (`Test1`)** | Hard-locked (`cannot be canceled`, blocks auto-move/camp/exile/rebel); keeps `Governor` office; `Location: On Campaign` even when `Present: Hongnong` | **No** (`Economy → Returns in 3 days → -`) |
| **Research (`0a4/run1/Test3`)** | Blocks ordinary domestics; keeps `Governor` office; haltable (refunds uncompleted Funds, `-25%` progress, keeps Tech Points spent) | **No** (task replaced) |
| **Diplomacy (`0a5/run1/Test1`)** | Cannot be visited; `Present: World Map`; auto-returns after result (`9+30+9 = 48d`) | **No** (`Task: Diplomacy → -`) |
| **Scheme (`0a5/run1/Test2`)** | Cannot be visited; finishes final operation after `Days Remaining` hits `0` before returning | Unknown |

## 4. Captivity, allegiance & continuity (`M5–M8`)

### Live `0a6/run1/Test2` — Case B: Captive release (`Yuan Shao` `WJ10060` → `Xu Ju`, `M5`)

| Boundary | Screenshot | Observed state |
|---|---|---|
| **B0 Captive roster (`General`)** | `055939.png` | `Select Officer to Exile/Release Captives` (`Total 86`): **`Xu Ju`** (`Faction: Cao Cao`, **`Affiliation: Henei`**, **`Role: Captives`**, `Loyalty: 85`, `Salary: 210`, `Total: 337`). Other captives show inline **`Home(Detention)`** format: `Tufa Pigu` (`Jinyang(Ye)`), `Li Yi` / `Sima Fang` (`Henei(Ye)`). |
| **B0 Relations** | `055944.png` | **`Yuan Shao → Xu Ju`**: `Acquainted(1)`, **`Total: 8`** (`Friendship: 0`, `Approval: 8`, `Respect: 0`, **`Gratitude: 0`**). |
| **B1 Confirm** | `055957.png` | **`"Release Xu Ju?"`** (`Confirm` / `Cancel` / `Do not show again`). |
| **B4 After release** | `060018.png` | `Profile`: **`Role: Regular`** (exited `Captives`), **`Faction: Cao Cao`** (kept), `Viceroy District: Cao Cao`, **`Present: World Map`**, **`Affiliation: Xuchang`** (returning to `Cao Cao` capital), `Location: Officer's Quarters`, **`Task: Move`**, `Loyalty: 85` (unchanged). **`Total Relationship Score: 46` (`+38` exact!)**: `Friendship 0/600`, `Respect 0/200`, **`Gratitude 38/200` (`0 → +38` exact!)**, `Approval 8/200`, `Connections: (empty)`. |

### M5–M8 catalogue summary (full rules)
- **M5 Custody paths (`English.json`):** Capture (`imprisoned in BNAME`), Rescue scheme (`E5`), Battle victory rescue/reclaim, Ransom (`UI_RedeemCaptiveConfirmUI`), Diplomatic return / Free / Half-price release, Execute (own officer drops **faction-wide Loyalty**, worse for high Honor), Exile (own officer **no** faction Loyalty drop).
- **M6 Captive recruitment (`1000309`) & returning service:** Retainer/command/service intervals must be stored separately; releasing `Xu Ju` kept his faction and triggered `Move → Xuchang` without creating any `Connection` entry.
- **M7 Transitions:** `Resign` (`1012605`, `-20%` Merit max `1,000`, preserves assets/private troops/retainers), `Defect` (`1001809`), `Instigate Rebellion` (`1004619`). **`Zhen Mi` control (`0a5/run1/Test2`):** missing roster row alone cannot distinguish transfer, withdrawal, defection, or death.
- **M8 Death, succession, dissolution:** `HeroInterop.cs:114-128` reads explicit native `DODGGDOMKIB.Death` (`null` on error). `English.json` confirms `Officer Permadeath`, `Key Officer Protection`, `Delegation`, child-heir succession dialogue, and dissolution releasing city captives.

## 5. M9 — Three accounts (`0a6/run1/Test2` — `Yuan Shao` releases `Xu Ju`) & decision ownership

| Viewer | Occurrence → Access → Receipt → Recognition → Response | Fact vs AI interpretation |
|---|---|---|
| **Affected officer (`Xu Ju`, captive)** | Held captive in `Henei` (`Role: Captives`) → released by `Yuan Shao` (`204-01-17+`) → exited custody immediately (`Role: Regular`), began `Task: Move` on `World Map` toward `Xuchang` → **native `Gratitude` jumped `0 → 38`** (`Connections` remained empty). | **Fact:** Direct Gratitude recorded on player↔`Xu Ju`. **Alternative:** Gratitude reflects release from detention alone — does not prove willingness to defect or betray `Cao Cao` (`Loyalty: 85` unchanged). |
| **Captor / authority (`Yuan Shao`, `WJ10060`)** | Opened `Select Officer to Exile/Release Captives` → confirmed `"Release Xu Ju?"` → lost captive `Xu Ju`; gained player-facing `Total 8 → 46`. | **Fact:** Release was an explicit unilateral choice. **No NPC-side record** of how Yuan Shao's advisors reacted. |
| **Absent authority / colleague (e.g., `Cao Cao` in `Xuchang`)** | Same event (`Xu Ju` heading to `Xuchang`) → **no confirmed receipt** in `Xuchang` before `Xu Ju` arrives. | **Fact:** Unknown when `Cao Cao` learned of the release. **Mod rule:** Delay knowledge until arrival or report; do **not** assume gratitude toward `Yuan Shao` automatically transfers from `Xu Ju` to `Cao Cao`. |

**Decision-ownership assessment (`BattleBondProcessor` comrade bond adjustment):**

| Question | Current assessment |
|---|---|
| **Who decides today?** | Native resolves the battle & troops; **our server** (`BattleBondProcessor.kt`) owns NPC↔NPC comrade bond deltas (currently using `random.nextInt(...)`). |
| **What could explain the choice?** | Same-side participation, victory/defeat (`won`), and troop counts when present. |
| **What could the mod own?** | Replace `random.nextInt` with deterministic, reasoned calculation grounded in command role, survival, casualties, and prior ties. |
| **What prevents a conflicting order?** | Server emits `AdjustRelationMetricsCommand` only for **player-involved** pairs; NPC↔NPC pairs stay server-owned. |
| **How would we explain the outcome?** | Record side, participants, outcome, and exact contributing factors instead of a random roll. |

## 6. M10 — Capture, replay and rewind audit

Audited directly against [BattleEventCapturer.cs](../../../../src/Hvtk.Bridge.Plugin/Capture/BattleEventCapturer.cs), [BattleInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/World/BattleInterop.cs), [HeroInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs), [WorldLifecycleCoordinator.cs](../../../../src/Hvtk.Bridge.Plugin/Lifecycle/WorldLifecycleCoordinator.cs), [EventWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/EventWire.cs), [HeroWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/HeroWire.cs), [BattleBondProcessor.kt](../../../../../hero-ai-server/src/main/kotlin/io/github/hvtklab/heroai/server/domain/social/feature/battle/BattleBondProcessor.kt), and [EventIngestionService.kt](../../../../../hero-ai-server/src/main/kotlin/io/github/hvtklab/heroai/server/service/EventIngestionService.kt).

| Guarantee / concept | Observed code behavior | Classification | Risk / Phase 0B action |
|---|---|---|---|
| Shared two-sided battle memory & same-side comrade pairs | `BattleBondProcessor.kt:33-63` builds one memory across all distinct participants; `computeComradePairs` runs per side only | **Verified (source + `BattleBondProcessorTest`)** | Aligns with `battle-consequences` spec. |
| Fewer than 2 distinct participants skipped | `BattleEventCapturer.cs:37-39` and `BattleBondProcessor.kt:41-43` | **Verified** | Solo/repeated single officer produces no battle memory or delta. |
| NPC-only defeat skips player notification | `BattleBondProcessor.kt:123,134` guards both `AdjustRelationMetricsCommand` and `ShowNotificationCommand` on `playerHeroId` | **Verified** | Aligns with `battle-consequences` spec. |
| **Same-day pooled `NativeBattle` pointer dedup** | `BattleEventCapturer.cs:45` keys `reportedBattles` by **`(battle.Pointer, date)`**; `BattleInterop.cs:47-48` states **`NativeBattle` is object-pooled** | **Risk confirmed** | **Two distinct battles on the same day reusing the same pooled pointer silently drop the second event.** |
| Zero-combat withdrawal filter | `BattleEventCapturer.cs:42,57-69` drops battles where both `InitialTroops` and `RemainingTroops` are non-null and equal | **Verified (design trade-off)** | Bloodless retreats / `Empty Fort` produce no `BattleEnded`; `null` troop counts bypass filter. |
| `DeceasedHeroIds` | `HeroInterop.cs:114-128` reads native `DODGGDOMKIB.Death` (`null` on error, caught at `WorldLifecycleCoordinator.cs:244-251`) | **Direct** | Distinguishes confirmed death from mere absence/relocation (`heroes 552 → 546`). |
| Deployment, commander/deputy, captive custody/detention city, release, resignation, defection, rebellion | Not on wire | **Unavailable** | Cannot distinguish military campaign overlap, `Henei(Ye)` detention, or why `Zhen Mi` left `Ye`. |
| **Duplicate battle across separate batches** | `EventIngestionService.kt:147-170` checks `batchSequence` only | **Partial** | Retries safe; two distinct batches reporting one battle are not deduplicated by battle ID. |
| **Rewind / restore** | `SessionService.syncSession` (`:137-163`) reverts shipped social state & reopens commands/choices/relations after `cutoffGameDay` | **Shipped social state only** | Custody, deployment, and replacement orders are not yet transported, so Day 11 vs Day 9 restore tests apply once those fields ship in 0B+. |

## 7. Phase 0A → 0B handoff summary

**Cross-phase decisions established across 0A / 0A.1–0A.6 (ready for Phase 0B design):**
1. **Native tracks Player↔NPC progress only** (`0A.5` player confirmation + `0A.4` `Zou Shi` + `0A.5` `Liu Bei` + `0A.6` `Xu Ju`). The mod owns **NPC↔NPC relationship progression, beliefs, and memories** by observing native actions.
2. **Keep memberships and roles orthogonal:** Kinship/gentry, household retainer, faction allegiance, civil office (`Governor`/`Viceroy`), `Task` (`Economy`/`Research`/`Diplomacy`/`Scheme`), temporary military command (`Commander`), and custody (`Captives` + `Home(Detention)`) all change independently (`0A.1`, `0A.3`, `0A.4`, `0A.6`).
3. **Never infer cause or sponsor from roster diffs alone:** Notifications name the **acting agent (`ANAME`)**, not the sponsor (`0A.5` `E8`); `Zhen Mi` leaving `Ye` (`0A.5` `Test2`) and `heroes 552 → 546` (`0A.6` `Test1`) prove we need explicit transition/event IDs on the wire.
4. **Hardwire rewind & deduplication invariants before shipping new activity events:** Stable event/activity IDs (not pooled `(Pointer, date)` or transport `batchSequence`), and strict cutoff reversion of received reports and dependent intents (`0A.4`–`0A.6`).
5. **Known gaps carried into 0B+ (low risk to start architecture design):**
   - `BattleEnded` live verification on a completed `UI_BattleEndUI` skirmish/siege (`0A.6` `Test1` stopped without a battle-end capture).
   - Generated-hero 6-stat capture (`C12` fallback gap confirmed by `Tao Teng` in `0A.4`).
   - Rescue/Assassination/Subversion B3 popup attribution and reverse faction-standing symmetry (`0A.5`).
   - Live pooled-pointer battle collision test and replacing `BattleBondProcessor`'s `random.nextInt(...)`.

## 8. Completion checklist

- [x] `M1–M4` verified: ownership layers + live `0a6/run1/Test1` (`Dong Zhao` `Governor`/`Economy` → `Commander Dong Zhao` with `Liang Xi` → `On Campaign` → `Returns in 3 days` → `Task: -`, `Governor` kept).
- [x] `M5–M8` verified: custody paths, transitions, `DODGGDOMKIB.Death` + live `0a6/run1/Test2` (`Yuan Shao` releasing `Cao Cao`'s captive `Xu Ju`: `Role: Captives → Regular`, `Affiliation: Henei → Xuchang`, `Gratitude 0 → +38`, inline `Home(Detention)` format).
- [x] `M9` completed with three-viewer table (`Xu Ju` / `Yuan Shao` / absent `Cao Cao`) and decision-ownership assessment (`BattleBondProcessor`).
- [x] `M10` full source audit complete (flagging pooled-pointer dedup, zero-combat filter, `random.nextInt`, and `batchSequence`-only dedup).
- [x] Roadmap updated to **Design handoff ready (`0a6/run1`)** with concise **Phase 0A → 0B handoff summary** (§7).
