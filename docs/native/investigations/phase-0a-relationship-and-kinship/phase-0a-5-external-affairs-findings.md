# Phase 0A.5 — External affairs findings (offline audit)

[Roadmap](README.md) · [Plan](phase-0a-5-external-affairs.md) · [Relationships](phase-0a-relationship-findings.md) · [Governance](phase-0a-3-governance-and-authority-findings.md) · [Internal affairs](phase-0a-4-internal-affairs-findings.md)

**Status — offline audit complete (`0a5/run1` live checks pending).** Reference Steam build `27142855`, release `1.1.1`. Existing saves, mods, and player profile were preserved; no separate worktree, Workset, or test profile was created.

This draft executes checks `E1–E10` from the [0A.5 plan](phase-0a-5-external-affairs.md) against:
- installed catalogues and `Language/English.json` (vocabulary and described rules — **not** proof of execution in a specific save);
- minimal `ilspycmd` UI field-signature checks (no `cpp2il` dump, honoring the stop rule);
- reused `0a4/run1/Test2` observations (`Man Chong` → `Zou Shi` `WJ10275`);
- current `game-bridge` and `hero-ai-server` source code.

## 1. Key decisions and findings for Phase 0B

1. **The two diplomacy card groups (`cardType 14` vs `15`) separate standing improvement from treaty negotiation.**
   - `cardType 14` (**10 rows**, `Goodwill` / `亲善`): tracks `当前内政任务完成率[0-100]` to raise faction relationship/support (`Diplomatic Favor`).
   - `cardType 15` (**12 rows**, `Negotiation` / `交涉`): tracks `当前内政任务交涉值` (`0–1000`) culminating in `Final Talks` (`1012405`) or `Persuade SN1MING` (`1013605`).
2. **Treaty types and practical rights are explicit — a Ceasefire denies passage.** `Language/English.json` defines `Goodwill`, `Military Access` (8 months), `Ceasefire` (6-month truce), `1-Year Alliance`, `3-Year Alliance`, `Return Captives`, `Breach Agreement`, and `Anti-ANAME Alliance` / `Horizontal Alliance`. Two truce strings explicitly state: *"Truce with ANAME. Passage denied"* and *"unable to seize or pass through their Pass."* Keep Ceasefire distinct from Military Access.
3. **Breach Agreement carries immediate cost and cross-faction reputational spillover.** `English.json` states tearing up an agreement takes immediate effect (no travel; ordinary officers pay `20 Influence`), cannot be repeated, and produces distinct target vs third-party accusations (*"breached your diplomatic agreement with us"* vs *"breached diplomatic agreements with other factions"*).
4. **The three schemes split cleanly by target scope and prerequisites (`IACard.json` + `IAMissionBranch.json`).**
   - **Rescue (`cardType 9`, 5 rows):** `Prison Break`, `Ambush Convoy`, `Infiltrate to Rescue`, `Covert Rescue` — `GG101010` explicitly allows rescuing captives **of other factions too**.
   - **Assassination (`cardType 10`, 6 rows):** `Assassination Decree`, `Infiltrate and Assassinate`, `Street Assassination`, `Covert Assassination`, `Hire Scouts` (`cond=8/特性/18/>=/1`). Distinguishes **Poisoned** (`101–600` Light / `601–750` Moderate / `751–900` Heavy / `901+` Extreme; possible death) from **Wound** and Key Officer Protection.
   - **Subversion (`cardType 11`, 3 rows):** **`Spread Rumors` (`1014805`)** targets **all officers in a city** (lowers loyalty via low Order), while **`Alienate SN1MING` (`1014905`)** targets **one non-retainer officer** (`cond=4/家将/1/2/0//1` — cannot target retainers).
5. **Scheme return lags expiry.** `English.json` confirms: *"When Days Remaining reaches 0, the Officer will prepare to conclude the Scheme. They will return only after the final operation is completed."*
6. **External notifications consistently name the agent, not a separate sponsor.** Across Rescue, Poison, Assassination, Secret Talk, and Recruitment templates in `English.json`, `ANAME` names the **acting officer/envoy**. Sponsor visibility to targets and third-party officers remains **unverified live** (`E8`).
7. **No shared OpenSpec or architecture rewrite is justified yet.** Existing accepted specs (`hero-agency`, `campaign-continuity`, `native-social-observations`) and `faction-and-service.md` §0A.5 align with these catalogue rules.

## 2. Reference catalogue provenance (build `27142855`)

| File (under `ThreeKingdom_Data/StreamingAssets/`) | Type / Rows | SHA-256 |
|---|---:|---|
| `Json/IACard.json` | list / 174 | `e84bd5481a2596f8600db38eec495d136bccd794be76e7cb27495be229066ac3` |
| `Json/IACardEvent.json` | list / 781 | `2f5bf06d88a011c6cff586df1780ef0f8a227ef43a5ea98a32ebcd05d998ee32` |
| `Json/IAMissionBranch.json` | list / 106 | `e734da270180ca8889df3c372103c5d3e530d505f2a2d0b7208a8024d789c476` |
| `Json/InteractOption.json` | list / 594 | `812a3eb06669515593fecce0226485159576999072957f10f48eb49767e349ec` |
| `Json/Mission.json` | list / 343 | `f3c9d9f94e2857a152f7cd375d9e0db551ffda2022ecee68e7e967caeb49d508` |
| `Json/Strategy.json` | list / 174 | `a6e1e9f653ee21f5b1efa894ca98ab5600dc0b448b31808042629f8578c7f0c0` |
| `Json/GamePower.json` | list / 135 | `abcf536070ac7ef18a1d484badca865332e9f82d5e0522be2006ac08f7e39b6b` |
| `Json/GameValue.json` | list / 1 | `bc132a9accae672929b45a45cc86a13105f32af83b82311381c360252bb82032` |
| `Json/GameGuideInfo.json` | list / 401 | `897620b9ba025ba49c25dea4058bd90cd71e2c97873587699101178a066e04c6` |
| `Json/OperationTipsInfo.json` | list / 105 | `19fc43450006c414e1cfa5fcba6454bcc8ee86547dcbc74d3d4733067310e43b` |
| `Json/GameTips.json` | list / 38 | `eb9307cf30e98aabe2c82a91500365b8dfd50bdd3808fed2fcf41ac2fd5b48a3` |
| `Language/English.json` | list / 5,790 | `d42ed7e3b3ea54e9ba895ad471cfb107aaeb30c5a76f8bf3d4f9a4921a05d278` |

`IACard.json`, `IAMissionBranch.json`, `InteractOption.json`, `Mission.json`, `Strategy.json`, `GameGuideInfo.json`, `OperationTipsInfo.json`, `GameTips.json`, and `English.json` match the Phase 0A.4 hashes byte-for-byte.

**Starting inventory check (`IACard.json` `cardType` as strings):**
- `cardType = '9'` (**Rescue**): **5** rows (verified)
- `cardType = '10'` (**Assassination**): **6** rows (verified)
- `cardType = '11'` (**Subversion**): **3** rows (verified)
- `cardType = '14'` (**Goodwill / Relations**): **10** rows (verified)
- `cardType = '15'` (**Negotiation**): **12** rows (verified)

Note: keyword scanning `IACardEvent.json` English text returned `0` hits; diplomacy/scheme outcome strings live in `Language/English.json` and `GameEvent.json` (not dumped due to 141 MB size and stop rule).

## 3. Diplomacy (`E1–E4`) — catalogue & UI audit

### E1 — Faction standing

| Evidence source | Observed label / field | Open question for `0a5/run1` |
|---|---|---|
| `English.json` | `外交亲善值` → **`Diplomatic Favor`**, `外交交涉支持度` → **`Diplomatic Support`** | Are both directional (A→B vs B→A) or shared per faction pair? |
| `UI_DiplomacyTargetInfoUI` | `m_sliderRelationship`, `m_imageRelationship`, `m_powerID`, `m_cityID` | Single-view slider only confirms the player faction's reading. |
| `Strategy.json` (`1001115`/`1001815`/`1002515`) | `Sow Discord` lowers *"Relationship Score between the selected Faction and all other Factions"* by `5%/7%/9%` | Does it reduce both directions equally? |
| `Strategy.json` (`1001515`/`1002215`/`1002915`) | `Diplomacy Bonus` (`+30%/+40%/+50%`) boosts Goodwill toward the selected faction | Active modifier to record in B0 before any Goodwill test. |

**Unresolved (needs live check):** Whether faction standing is symmetric or directional, and whether having no active treaty implies neutrality vs hostility.

### E2 — Mission and authority

`GG101110` and `UI_DiplomacyUI` / `UI_IAMissionDiplomacyUI` / `UI_ConfirmDiplomacyUI` establish the envoy workflow:
- **Envoy dispatch (`UI_DiplomacyUI`):** Player selects target faction (`m_imageTargetPower`), drags an officer from `m_heroParentTransform` into the envoy slot (`m_imageDiplomat`, `m_buttonCancelDiplomat`), and assigns **Diplomatic Parlance** (`外交辞令`) cards from `m_cardParentTransform`.
- **Two parlance tracks:**
  - **`cardType 14` — Goodwill (`亲善`, 10 rows):** `Diplomatic Mission` (`1013005`), `Goodwill` (`1013105`), `Stir Public Opinion` (`1013205`, Diplomacy Lv 1, weather-affected), `Host a Banquet` (`1013305`), `Goodwill Decree` (`1013405`, Lv 3, decree token — *note: English text says "Negotiation" while condition checks completion rate*), `Diplomatic Finesse` (`1000109`, Lv 5), `Spread Renown` (`1013505`), plus three challenge events (`1002205`, `1008805`, `1008905`).
  - **`cardType 15` — Negotiation (`交涉`, 12 rows):** `Diplomatic Mission` (`1012205`), `Exchange Views` (`1012305`), `Final Talks` (`1012405`), `Covert Cajolery` (`1012505`, Lv 1), `Host a Banquet` (`1012605`), three challenge events (`1014405`, `1014705`, `1015005`), `Negotiation Initiative` (`1012705`, Lv 3), `Guide Public Opinion` (`1012805`, Lv 4), `Appeal to Righteousness` (`1012905`, Lv 5), and `Persuade SN1MING` (`1013605`, blank `descEn`).
- **Auto-repeat & gifts (`GG101110`):** Three action buttons repeat Goodwill until canceled / Negotiate until successful, send **Treasury** items as a gift, or cancel the order.
- **Proposal vs direct order:** `English.json` contains `Diplomacy (Proposal)` / `Propose a Diplomatic Action` and `UI_ConfirmDiplomacyUI`, plus `UI_IAMissionDiplomacyUI.m_textSpeakingPower` (Influence cost/gate).
- **Hard lockout (`English.json`):** `Diplomacy unavailable during the <Anti-ANAME Alliance> (AVALUE days remaining)`.
- **Mercenary escort (`GG100408`):** Some mercenaries can accompany the player in diplomatic Goodwill/Negotiation Debates (`GG100710` confirms opposing faction interest drives starting Momentum).
- **Separate vassal/suzerain ruler-to-ruler path (`InteractOption.json`):** `Demand Vassalage` (`1001218`, once/season, National Power ≥ 2× target), `Cancel Vassalage` (`1001418`), and `Cancel Suzerainty` (`1001618`).

**Unresolved (needs live check):** Who holds final ratification authority (ruler vs envoy), exact days for dispatch/arrival/reply/return, and whether canceling an envoy frees them immediately.

### E3 — Agreement and practical rights

| Agreement / action | Source | Stated duration / effect | Practical right or consequence |
|---|---|---|---|
| **Military Access** (`军事通行`) | `English.json`, `GG101110` | **8 months** | Separate from Ceasefire; grants passage |
| **Ceasefire / Truce** (`停战`) | `English.json` | **6 months** | **Passage denied** (*"unable to seize or pass through their Pass"*) |
| **1-Year / 3-Year Alliance** (`结盟一年` / `三年`) | `English.json` | 1 year / 3 years | Progressively higher relationship threshold (`GG101110`) |
| **Anti-X Coalition / Horizontal Alliance** (`反ANAME联盟` / `连横同盟`) | `English.json` | Timed (`AVALUE days`) | Locks out diplomacy with target during coalition |
| **Return Captives** (`归还俘虏`) | `English.json`, `UI_ReturnCaptiveConfirmUI`, `UI_RedeemCaptiveConfirmUI` | Immediate / offer | Distinct return vs redeem confirmation UIs |
| **Suzerain–Vassal** | `InteractOption` `1001218`/`1001418`/`1001618` | Ongoing until canceled | Canceling lowers relations and blocks re-proposing |
| **Breach Agreement** (`毁约`) | `English.json` | Immediate, no travel; `20 Influence` (ordinary officers) | Cannot repeat; triggers target **and** third-party breach complaints |

### E4 — Personal consequences

- **Catalogue note:** `Host a Banquet` (`1013305` / `1012605`) and challenge cards (`Combat` / `Debate` / `Battle` of Champions/Scholars/Heroes) explicitly raise **personal relationship / support level** with city officers (`IACard.json`).
- **Diplomacy Proficiency:** `English.json` states Diplomacy training grants `CHA` and `INT` EXP and each level adds `+6 Diplomacy`, unlocking `Lv 1` (`Covert Cajolery` / `Stir Public Opinion`), `Lv 3` (`Negotiation Initiative` / `Goodwill Decree`), and `Lv 5` (`Covert Assassination` / `Covert Rescue`).
- **Unresolved (needs live check):** Whether completing a Goodwill or Treaty mission changes directional personal scores between envoy and counterpart, awards Merit, or leaves `Connections` empty (as seen in `0a4/run1/Test2` recruitment).

## 4. Three schemes (`E5–E7`) — catalogue & UI audit

`UI_SchemeUI` confirms one unified dispatch screen covering all three schemes (`m_textSpyInfoStatic`, `m_textRescueInfoStatic`, `m_textMurderInfoStatic`, `m_captureParentTransform`, `m_textSchemeBudgetDynamic`). `UI_IAMissionSchemeUI` exposes the per-city task view (`m_cityID`, `m_captureParentTransform`, `m_buttonScheme`, `m_textExecute`). `GameTips.json` confirms officers executing a Scheme **cannot be visited in the city**.

| Scheme | `cardType` / `IAMissionBranch` | Action cards (`IACard.json`) | Target scope & gate | Described outcome (`English.json` / `GG101010`) |
|---|---|---|---|---|
| **E5 Rescue (解救)** | `9` · branches `1003105`, `1005405`, `1005505` (`instType=1`) | `Seek Opportunity` (`1000105`, 15d), `Prison Break` (`1001105`), `Ambush Convoy` (`1014505`), `Infiltrate to Rescue` (`1014605`), `Covert Rescue` (`1001205`, 5d, double stamina) | Captive in target city (**including captives of other factions**, `GG101010`) | `"ANAME has been rescued by BNAME and is now heading to CNAME"`; `"Gratitude toward you increased"`. Distinct from battle-victory rescue and `Return`/`Redeem Captive`. |
| **E6 Assassination (谋害)** | `10` · branches `1000104`, `1006005`, `1000108` (`instType=2`) | `Seek Opportunity` (`1000104`, 15d), `Assassination Decree` (`1011505`, 10d), `Infiltrate and Assassinate` (`1000204`), `Street Assassination` (`1015105`), `Covert Assassination` (`1011605`, 5d), `Hire Scouts` (`1002701`, 15d, 30d cd, `cond=8/特性/18/>=/1`) | Different-faction officer (`4/不同势力武将/1/2/0//0`) | `"ANAME assassinated BNAME, inflicting a Wound"` or `"ANAME poisoned BNAME. Poison +AVALUE"`. Poison tiers: `101–600` Light, `601–750` Moderate, `751–900` Heavy, `901+` Extreme (possible death; Key Officer Protection blocks death). |
| **E7 Subversion / Secret Talk (密谈)** | `11` · branches `1005705` (`unique=1`, `instType=0`), `1005805` (`instType=3`) | `Seek Opportunity` (`1002801`, 10d), **`Spread Rumors`** (`1014805`), **`Alienate SN1MING`** (`1014905`, 5d) | **`Spread Rumors`:** city-wide (low Order lowers loyalty of **all officers in the city**). **`Alienate`:** single **non-retainer** (`4/家将/1/2/0//1`). | Individual: `"Due to ANAME’s secret talk, BNAME’s Loyalty decreased by AVALUE and is now BVALUE."` Group: `"Due to ANAME’s secret talk, all officers in BNAME have lost Loyalty."` Low loyalty + low Honor risks defection. |

**Note on `cardType 10` (`Hire Scouts` `1002701`):** Requires trait/proficiency ID `18 ≥ 1` (distinct from Diplomacy ID `16`).
**Note on `Subversion` vs `Strategy.json` `Spread Rumors` (`1001215`/`1001915`/`1002615`):** Do not conflate the `IACard` city-loyalty scheme (`1014805`) with the faction `Strategy` of the same English name (which reduces unit **Morale** in adjacent cities by `15%/20%/25%`).

## 5. E8 — Sponsor visibility and external referral

### Sponsor visibility (revisiting `0a4/run1/Test2`)
- **Fact (`0a4/run1/Test2`):** `Man Chong` recruited `Zou Shi` (`WJ10275`) for `Cao Cao`. Post-hire `Zou Shi` showed `Unacquainted(0)`, `Total Relationship Score: 0`, and `Connections: (empty)`. `LogOutput.log` contains no recruitment event lines (only `native_social_*` and `session_*` logs).
- **Fact (`English.json`):** All five outcome templates (`Rescue`, `Poison`, `Assassination`, `Secret Talk` individual/group, and `Recruit`) name **the acting officer (`ANAME`)** and target (`BNAME`), **not** a separate ordering authority/sponsor (`Cao Cao`).
- **Open:** Whether any in-game victim log, rumor, or third-party report ever exposes the **sponsor** separately from the agent — check live during `0a5/run1`.

### External referral (`GameTips.json` `Serve` vs `InteractOption` `1000904` / `1012805`)
- **Fact (`InteractOption.json` `1000904` `Serve`, ev `1219208`):** Free officer petitions a Ruler (once/season, rel `≥ -1`). Description lists *"good relations with their Ruler, high Renown, **a letter of recommendation**, or high Mercenary Credibility"* as fast-track acceptance paths.
- **Fact (`GameTips.json` `Serve`):** Mentions finding *"the **Minister of Election** at their **Recruitment Office** for an introduction"* if the Ruler refuses an audience.
- **Fact (`English.json`):** Only confirms building name `招贤阁` → **`Recruitment Office`** (also translated `Service Hall`: *"As a free officer, you may visit the Service Hall to join this faction"*). **Zero hits** across `InteractOption.json` and `English.json` for a standalone `"letter of recommendation"` item or `"Minister of Election"` officer option.
- **Conclusion (Fact + Inference):** External referral remains **unconfirmed (tip/description text only)**. Keep it strictly separate from **`Recommend Officer` (`1012805`)**, which is an internal Governor/Viceroy → Ruler transfer of an existing subordinate for Influence.

## 6. E9 — Three accounts framework (ready for `0a5/run1`)

No live diplomacy or scheme episode has been captured yet, so `E9` stays **template-ready** and will be filled with real dates/screenshots after `0a5/run1`. When recording the best episode (preferring a Goodwill/Negotiation mission and one available scheme):
- Separate **occurrence → access → receipt → recognition → response** for: (1) **Acting officer** (envoy/agent), (2) **Counterpart or affected person** (receiving lord / captive / target officer), and (3) **Absent colleague** (control in another city).
- Keep a separate column for **what the player UI disclosed** vs what any NPC could observe.
- Keep **native outcome / Merit** distinct from **hypothetical AI interpretation** and list one plausible alternative explanation (e.g., silence = delay/ignorance vs deliberate restraint).

## 7. E10 — Capture, transport and rewind audit

Audited directly against [HeroInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs), [GameMetadataReader.cs](../../../../src/Hvtk.Bridge.Plugin/Capture/GameMetadataReader.cs), [HeroWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/HeroWire.cs), [EventWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/EventWire.cs), [EventIngestionService.kt](../../../../../hero-ai-server/src/main/kotlin/io/github/hvtklab/heroai/server/service/EventIngestionService.kt), and [SessionService.kt](../../../../../hero-ai-server/src/main/kotlin/io/github/hvtklab/heroai/server/service/SessionService.kt).

| Concept | Current bridge / wire status | Classification | Missing observation / Phase 0B risk |
|---|---|---|---|
| Faction standings (`Diplomatic Favor`, `Diplomatic Support`) | Not on wire | **Unavailable** | Server cannot tell whether two factions are friendly, neutral, or hostile. |
| Active treaties, expiry, coalition locks, suzerain–vassal, breach history | Not on wire | **Unavailable** | Server cannot enforce passage/diplomacy restrictions or track reputational spillover. |
| Diplomatic & scheme missions (envoy/agent, target city/officer, deadline, status) | Not on wire | **Unavailable** | No mission lifecycle, sponsor vs agent distinction, or `cannot be visited` availability state. |
| Captive custody, wound, poison tier, officer loyalty | Not on wire (`DeceasedHeroIds` exists on `DayTick` only) | **Unavailable** | Cannot distinguish capture, release, injury, or subversion from a roster snapshot alone. |
| `HeroSnapshot.FactionId` / `CityId` | Present on `DayTick` | **Direct** (collapsed) | A `FactionId` or `CityId` flip can indicate recruitment, defection, capture, or relocation — **never** the scheme, sponsor, or witness. |
| Batch retry dedup | `sessionEpoch` + `batchSequence` (`EventIngestionService.kt:147-170`) | **Transport only** | Protects retried batches. **Does not** deduplicate two separate reports/batches describing one underlying rescue, breach, or scheme. |
| Save rewind | `SessionService.syncSession` (`:137-163`) reverts `memory`, `relationship`, `pendingCommand`, `pendingChoice`, `specialRelation`, `nativeOutgoingBaseline` and reopens commands/choices/relations after `cutoffGameDay` | **Shipped social state only** | **Cannot restore** treaties, standings, schemes, wounds, poison, or loyalty never sent on the wire. Retains `K14` `pendingBondPairs` caveat. |

**Worked restore invariant (design requirement for Phase 0B):**
- Event on Day 10 (e.g., captive rescued / treaty signed); report reaches absent colleague on Day 13; correction arrives Day 14.
- Restore **Day 11** → keep Day 10 world fact, **drop** Day 13 knowledge and dependent intent.
- Restore **Day 9** → drop **both**.
- Continue to **Day 14** → update belief while preserving the earlier history of acting on incomplete information; always recheck authority, target, and availability before dispatching any queued action.

## 8. Smallest live checks needed (`0a5/run1`)

No forced war, death, betrayal, or ruler change. Use existing `Slot 11` (`S10102` Guandu, `Cao Cao` `WJ10001`) in a **single short session** — save to a confirmed empty manual slot before starting, keep screenshots + `LogOutput.log` under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a5\run1\`.

| Test | Checks | Smallest live evidence to capture |
|---|---|---|
| **Test 1 — Diplomacy UI & standing snapshot** | `E1`, `E2`, `E3` | Open **Diplomacy** screen for 1 reachable faction: record `Diplomatic Favor`, `Diplomatic Support`, active treaties/expiry, available parlance cards, and any Influence/Treasury cost. If cheap and reversible, send 1 envoy on **Goodwill** (or **Ceasefire / Military Access**) and capture B0 → B1 (dispatch) → B2 (in transit) → B3 (result/reply) → B4 (envoy return + counterpart personal score/Connections). |
| **Test 2 — Scheme screen & 1 available scheme** | `E5` / `E6` / `E7`, `E8` | Open **Scheme** screen on 1 neighboring enemy city: confirm which of **Rescue**, **Assassination**, and **Subversion** are enabled vs blocked (exact tooltip/reason). If a target is available, run **1 safe scheme** (prefer **Subversion** — `Spread Rumors` vs `Alienate` — or **Rescue** if a captive exists) and capture B0 (target loyalty/status + 1 unchanged officer in same city if group) → B1 (dispatch & budget) → B3 (exact notification wording: agent vs sponsor?) → B4 (after-state + agent return). |
| **Test 3 — Optional quick checks** | `E3`, `E8` | Only if naturally visible: (a) hover a route/Pass during an existing truce to verify passage denial; (b) note any `Recruitment Office` / `Serve` menu wording if encountered. |

## 9. Handoff & completion checklist (offline draft)

- [x] `IACard.json` counts (`9:5`, `10:6`, `11:3`, `14:10`, `15:12`) and `cardType 14` (Goodwill) vs `15` (Negotiation) verified on build `27142855`.
- [x] Offline catalogue & UI audit covers `E1–E4` (standing, parlance, treaties, truce passage denial, breach spillover, diplomacy proficiency).
- [x] Offline catalogue & UI audit covers `E5–E7` (Rescue incl. other-faction captives, Assassination wound/poison tiers, Subversion city-wide `Spread Rumors` vs non-retainer `Alienate`).
- [x] `E8` bounds sponsor visibility (agent-only notification templates; `0a4/run1/Test2` empty `Connections`) and external referral (`Serve` tip/description only; no standalone item/option).
- [x] `E10` audits `HeroInterop.cs`, `GameMetadataReader.cs`, `HeroWire.cs`, `EventWire.cs`, `EventIngestionService.kt`, and `SessionService.kt`.
- [ ] Live `0a5/run1` B0–B5 records for 1 diplomacy mission (`E1–E4`) and 1 scheme (`E5–E7`, `E8`), plus filled `E9` three-viewer table.
- [ ] Finalize roadmap status to **Design handoff ready (`0a5/run1`)** and pass captivity/availability transitions to `0A.6` and authority/attribution/belief/rewind requirements to `0B`.
