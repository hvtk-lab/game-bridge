# Phase 0A.5 — External affairs findings

[Roadmap](README.md) · [Plan](phase-0a-5-external-affairs.md) · [Relationships](phase-0a-relationship-findings.md) · [Governance](phase-0a-3-governance-and-authority-findings.md) · [Internal affairs](phase-0a-4-internal-affairs-findings.md)

**Status — design handoff ready (offline audit + live Steam `0a5/run1`).** Reference Steam build `27142855`, release `1.1.1`. Existing saves, mods, and player profile were preserved; no separate worktree, Workset, or test profile was created.

This report executes checks `E1–E10` from the [0A.5 plan](phase-0a-5-external-affairs.md) against:
- installed catalogues and `Language/English.json` (vocabulary and described rules — **not** proof of execution in a specific save);
- minimal `ilspycmd` UI field-signature checks (no `cpp2il` dump, honoring the stop rule);
- reused `0a4/run1/Test2` observations (`Man Chong` → `Zou Shi` `WJ10275`);
- **new live Steam observations `0a5/run1`** (`Test1` Diplomacy Goodwill + `Test2` Subvert scheme + `LogOutput.log`, `sessionEpoch=1798581472808`, `gameDay 74611 → 74712`, archived privately outside git under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a5\run1\`);
- current `game-bridge` and `hero-ai-server` source code.

## 1. Key decisions and product direction for Phase 0B

1. **Product boundary confirmed (Player direction):** The native game **does not manage relationship progress between NPCs** — only between the **Player and NPCs**. Our mod's role is to observe native actions (diplomacy, schemes, recruitment, domestic work, battles) and own **NPC-to-NPC relationship progression, beliefs, and memories**. Longer term, selected random/automated native actions may be replaced by internal calculations so every outcome has an explicit, inspectable reason.
2. **The two diplomacy card groups (`cardType 14` vs `15`) separate standing improvement from treaty negotiation.**
   - `cardType 14` (**10 rows**, `Goodwill` / `亲善`): tracks `当前内政任务完成率[0-100]` to raise faction relationship/support (`Diplomatic Favor`).
   - `cardType 15` (**12 rows**, `Negotiation` / `交涉`): tracks `当前内政任务交涉值` (`0–1000`) culminating in `Final Talks` (`1012405`) or `Persuade SN1MING` (`1013605`).
   - Live `Test1` (`045902.png`) revealed **one additional parlance option** on the Diplomacy screen: **`Request Support` (`0Gold`, `1Day`)** — *"Receive military support from the designated city"*.
3. **Treaty types and practical rights are explicit — a Ceasefire denies passage.** `Language/English.json` defines `Goodwill`, `Military Access` (8 months), `Ceasefire` (6-month truce), `1-Year Alliance`, `3-Year Alliance`, `Return Captives`, `Breach Agreement`, and `Anti-ANAME Alliance` / `Horizontal Alliance`. Two truce strings explicitly state: *"Truce with ANAME. Passage denied"* and *"unable to seize or pass through their Pass."* Keep Ceasefire distinct from Military Access.
4. **Breach Agreement carries immediate cost and cross-faction reputational spillover.** `English.json` states tearing up an agreement takes immediate effect (no travel; ordinary officers pay `20 Influence`), cannot be repeated, and produces distinct target vs third-party accusations (*"breached your diplomatic agreement with us"* vs *"breached diplomatic agreements with other factions"*).
5. **The three schemes split cleanly by target scope and prerequisites (`IACard.json` + `IAMissionBranch.json` + live `Test2`).**
   - **Rescue (`cardType 9`, 5 rows):** `Prison Break`, `Ambush Convoy`, `Infiltrate to Rescue`, `Covert Rescue` — `GG101010` explicitly allows rescuing captives **of other factions too**. Live `Test2` confirmed `Rescue` is **blocked** with a prohibited icon when `Captives: 0`.
   - **Assassination (`cardType 10`, 6 rows):** `Assassination Decree`, `Infiltrate and Assassinate`, `Street Assassination`, `Covert Assassination`, `Hire Scouts` (`cond=8/特性/18/>=/1`). Distinguishes **Poisoned** (`101–600` Light / `601–750` Moderate / `751–900` Heavy / `901+` Extreme; possible death) from **Wound** and Key Officer Protection. Live `Test2` showed `Assassinate` **blocked** with grey label **`Performing Officers`**.
   - **Subversion (`cardType 11`, 3 rows):** **`Spread Rumors` (`1014805`)** targets **all officers in a city** (lowers loyalty via low Order), while **`Alienate SN1MING` (`1014905`)** targets **one non-retainer officer** (`cond=4/家将/1/2/0//1` — cannot target retainers). Live `Test2` confirmed `Subvert` also supports selecting a **`Priority`** officer (`Zhen Mi`), which adjusts quoted `Success` (`87% → 82%`).
6. **Scheme return lags expiry.** `English.json` confirms: *"When Days Remaining reaches 0, the Officer will prepare to conclude the Scheme. They will return only after the final operation is completed."*
7. **Live notifications consistently name the agent, not a separate sponsor.** Verified live in `0a5/run1/Test1` across **4 distinct log entries** (`Liu Bei` Goodwill + `Tuoba Liwei`, `Xi Zhen`, `Xiao Qiao` AI recruitments) and matching Rescue/Poison/Assassination/Secret Talk templates in `English.json`.
8. **No shared OpenSpec or architecture rewrite is justified yet.** Existing accepted specs (`hero-agency`, `campaign-continuity`, `native-social-observations`) and `faction-and-service.md` §0A.5 align with these rules.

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

**Live run provenance (`0a5/run1`):** `sessionEpoch = 1798581472808`, `gameDay 74611 → 74712` (`200 June 19 → 200 July 25+`), `campaignKey` matching Guandu `S10102` (`Cao Cao` `WJ10001`). `LogOutput.log` records `heroes=552 → 551` at `gameDay=74668` (`batchSequence=22`, unrelated/unattributed death or removal — do not assume identity without a hero-diff).

## 3. Diplomacy (`E1–E4`) — catalogue & live `0a5/run1/Test1`

### E1 — Faction standing

| Evidence source | Observed label / value | Note |
|---|---|---|
| `English.json` | `外交亲善值` → **`Diplomatic Favor`**, `外交交涉支持度` → **`Diplomatic Support`** | Two named metrics in vocabulary |
| `045902.png` (map tooltips, `0a5/run1/Test1`) | `Liu Biao`: `Relations -57`, `Neutral`, `Favor 0`, `Power 1692`, `Domain 5`, `Terms -`; `Zhang Yan`: `Neutral 114`, `Terms -`; `Zhang Lu`: `Neutral 19`, `Terms -`; `Yuan Shao`: `Hostile -480`, `Terms -`; `Sun Ce`: `Hostile -308` | **No active treaty (`-`) coexists with both Neutral and Hostile standings** — absence of agreement ≠ hostility |
| `045902.png` / `050026.png` | Active treaty countdowns visible on map: **`Alliance(257)`** (top-left), **`Alliance(240)`** (bottom-center, `Friendly 299`) | Treaties carry explicit remaining-day counters |
| `UI_DiplomacyTargetInfoUI` | `m_sliderRelationship`, `m_imageRelationship`, `m_powerID`, `m_cityID` | Single-view slider reflects player faction's reading only |
| `Strategy.json` (`1001115`/`1001815`/`1002515`; `1001515`/`1002215`/`1002915`) | `Sow Discord` (`-5%/-7%/-9%` vs all others); `Diplomacy Bonus` (`+30%/+40%/+50%` Goodwill) | Active modifiers to record in B0 |

**Still open (low priority):** Whether another faction's reverse reading (`Liu Biao → Cao Cao`) equals `-57` identically or is stored asymmetrically.

### E2 — Mission, authority & live `Test1` (`Cao Cao` → `Liu Biao`, Envoy: `Liu Bei`)

`GG101110` and `UI_DiplomacyUI` / `UI_IAMissionDiplomacyUI` / `UI_ConfirmDiplomacyUI` establish the envoy workflow (`cardType 14` Goodwill, `cardType 15` Negotiation, `Demand Vassalage` `1001218` ruler-to-ruler path, `Anti-ANAME Alliance` lockout, and mercenary escort `GG100408`).

**Live `0a5/run1/Test1` (`Goodwill`, `200 June 19 → 200 July 25`):**

| Boundary | Screenshot | Observed state |
|---|---|---|
| **B0 / B1 Assigned** | `045902.png` | Target: `Liu Biao` (`Relations -57`, `Neutral`, `Favor 0`, `Power 1692`, `Domain 5`). Treasury: `36718`. Envoy: **`Liu Bei`** (`Diplomacy 131`, `Affiliation: Xuchang`, `Estimated: 48Day`, `Budget: 1800Gold`). Itinerary: `Depart 0/9Day` → `Goodwill 0/30Day 1800Gold` (repeat toggled **on**) → `Return 0/9Day` (`9 + 30 + 9 = 48Day` exact). |
| **B2 In transit** | `045944.png`, `045949.png` | `Liu Bei` `Present: World Map`, `Affiliation: Xuchang`, `Location: Officer's Quarters`, `Task: Diplomacy`, `Loyalty 99`, `Merit 5056`, `Quarterly Merit 0`, `Renown 12718`, `Diplomacy` 4/5 stars. Visible token moving south on World Map toward `Liu Biao`. |
| **B2 Mid-mission** | `050026.png` | `Depart` cleared after arrival; `Goodwill 7/30Day` (`1800Gold`, repeat **off**); `Return 0/9Day`; `Estimated: 39Day` (`23 + 9` work/return + buffer). Treasury: `36366` (`-352`, unrelated mixed income/outgo). `Liu Biao` still `Relations -57`, `Favor 0`, `Power 1722`. |
| **B3 Result** | `050135.png` (`200 July 25`) | World log (exact): **`"200 July 24 Through Liu Bei's efforts, Relations with Liu Biao increased by 11."`** and **`"200 July 24 Liu Bei has concluded the Diplomacy mission and set out to return to Xuchang."`** *(Names envoy and target faction, not sponsor `Cao Cao`; post-value `-46` is inferred `-57 + 11`, not directly reopened on Diplomacy screen.)* |
| **B4 Returned** | `050216.png` | `Liu Bei` back in `Present: Xuchang`, `Affiliation: Xuchang`, `Task: -`, **`Merit: 5176` (`+120` exact)**, **`Quarterly Merit: 120` (`+120` exact)**, **`Renown: 12758` (`+40` exact)**, **`Loyalty: 105` (`+6` exact)**. Player-facing `Relations`: `Good Friend(3)`, `Total 756` (`567 / 70 / 69 / 50`). `Connections` lists 12+ personal ties (`Spouse`, `Sworn Bond`, `Children`, `Friend`, `Best Friend`) — **`Liu Biao` is NOT listed**. |

**Available Diplomatic Parlance observed live (`045902.png`):**
- `Goodwill` (`1800Gold`, `30Day`) — *"Offer Funds and Gifts to improve Relationship"*
- `Military Access` (`1800Gold`, `30Day`) — *"Gain 8 months of Military Access"*
- `1-Year Alliance` (`1800Gold`, `30Day`) — *"Alliance (1 Year)"*
- `3-Year Alliance` (`1800Gold`, `30Day`) — *"Alliance (3 Years)"*
- `Return Captives` (`1800Gold`, `30Day`) — *"Return our captives"*
- **`Request Support` (`0Gold`, `1Day`)** — *"Receive military support from the designated city"* *(live UI option beyond `IACard.json`)*

### E3 — Agreement and practical rights

| Agreement / action | Source | Stated duration / effect | Practical right or consequence |
|---|---|---|---|
| **Military Access** (`军事通行`) | `English.json`, `045902.png` | **8 months** | Separate from Ceasefire; grants passage |
| **Ceasefire / Truce** (`停战`) | `English.json` | **6 months** | **Passage denied** (*"unable to seize or pass through their Pass"*) |
| **1-Year / 3-Year Alliance** (`结盟一年` / `三年`) | `English.json`, `045902.png` | 1 year / 3 years; live map shows `Alliance(257)` / `Alliance(240)` | Progressively higher relationship threshold (`GG101110`) |
| **Anti-X Coalition / Horizontal Alliance** | `English.json` | Timed (`AVALUE days`) | Locks out diplomacy with target during coalition |
| **Return Captives** (`归还俘虏`) | `English.json`, `045902.png`, `UI_ReturnCaptiveConfirmUI`, `UI_RedeemCaptiveConfirmUI` | `1800Gold`, `30Day` envoy option; separate confirm UIs | Distinct return vs redeem confirmation UIs |
| **Request Support** | `045902.png` | `0Gold`, `1Day` | Requests military support from designated city |
| **Suzerain–Vassal** | `InteractOption` `1001218`/`1001418`/`1001618` | Ongoing until canceled | Canceling lowers relations and blocks re-proposing |
| **Breach Agreement** (`毁约`) | `English.json` | Immediate, no travel; `20 Influence` (ordinary officers) | Cannot repeat; triggers target **and** third-party breach complaints |

### E4 — Personal consequences

- **Fact (`0a5/run1/Test1`):** Completing `Goodwill` gave envoy `Liu Bei` clear **career/loyalty gains** (`Merit +120`, `Quarterly Merit +120`, `Renown +40`, `Loyalty +6`).
- **Caveat:** Because no B0 `Profile` tab was captured before `045944.png`, player-facing `Friendship / Respect / Gratitude / Approval` delta (`Total 756` in `050216.png`) is **unmeasured** (cannot claim `0` or `+`).
- **Fact + product boundary:** `Liu Biao` does not appear in `Liu Bei`'s `Connections`, consistent with the user's confirmed product insight that **native does not manage NPC-to-NPC relationship progress** (only Player↔NPC). Personal relationship consequences between envoys and counterparts are therefore **mod-owned simulation state**, grounded in observed native missions rather than native `Connections`.

## 4. Three schemes (`E5–E7`) — catalogue & live `0a5/run1/Test2`

`UI_SchemeUI` confirms one unified dispatch screen covering all three schemes (`m_textSpyInfoStatic`, `m_textRescueInfoStatic`, `m_textMurderInfoStatic`, `m_captureParentTransform`, `m_textSchemeBudgetDynamic`). `GameTips.json` confirms officers executing a Scheme **cannot be visited in the city**.

| Scheme | `cardType` / `IAMissionBranch` | Action cards (`IACard.json`) | Target scope & gate | Described outcome (`English.json` / `GG101010`) |
|---|---|---|---|---|
| **E5 Rescue (解救)** | `9` · branches `1003105`, `1005405`, `1005505` (`instType=1`) | `Seek Opportunity` (`1000105`, 15d), `Prison Break` (`1001105`), `Ambush Convoy` (`1014505`), `Infiltrate to Rescue` (`1014605`), `Covert Rescue` (`1001205`, 5d, double stamina) | Captive in target city (**including captives of other factions**, `GG101010`). Live `Test2`: **blocked** when `Captives: 0`. | `"ANAME has been rescued by BNAME and is now heading to CNAME"`; `"Gratitude toward you increased"`. Distinct from battle-victory rescue and `Return`/`Redeem Captive`. |
| **E6 Assassination (谋害)** | `10` · branches `1000104`, `1006005`, `1000108` (`instType=2`) | `Seek Opportunity` (`1000104`, 15d), `Assassination Decree` (`1011505`, 10d), `Infiltrate and Assassinate` (`1000204`), `Street Assassination` (`1015105`), `Covert Assassination` (`1011605`, 5d), `Hire Scouts` (`1002701`, 15d, 30d cd, `cond=8/特性/18/>=/1`) | Different-faction officer (`4/不同势力武将/1/2/0//0`). Live `Test2`: **blocked** (`Performing Officers`). | `"ANAME assassinated BNAME, inflicting a Wound"` or `"ANAME poisoned BNAME. Poison +AVALUE"`. Poison tiers: `101–600` Light, `601–750` Moderate, `751–900` Heavy, `901+` Extreme (possible death; Key Officer Protection blocks death). |
| **E7 Subversion / Secret Talk (密谈)** | `11` · branches `1005705` (`unique=1`, `instType=0`), `1005805` (`instType=3`) | `Seek Opportunity` (`1002801`, 10d), **`Spread Rumors`** (`1014805`), **`Alienate SN1MING`** (`1014905`, 5d) | **`Spread Rumors`:** city-wide (low Order lowers loyalty of **all officers in the city**). **`Alienate`:** single **non-retainer** (`4/家将/1/2/0//1`). | Individual: `"Due to ANAME’s secret talk, BNAME’s Loyalty decreased by AVALUE and is now BVALUE."` Group: `"Due to ANAME’s secret talk, all officers in BNAME have lost Loyalty."` |

**Note on `Subversion` vs `Strategy.json` `Spread Rumors` (`1001215`/`1001915`/`1002615`):** Do not conflate the `IACard` city-loyalty scheme (`1014805`) with the faction `Strategy` of the same English name (which reduces unit **Morale** in adjacent cities by `15%/20%/25%`).

### Live `0a5/run1/Test2` — `Subvert` on `Ye` (`Yuan Shao`, Agent: `Guo Jia`, Priority: `Zhen Mi`)

| Boundary | Screenshot | Observed state |
|---|---|---|
| **B0 Scheme UI** | `050326.png` | City `Ye` (`Yuan Shao`): `Order 985`, `Popularity 780`, `Officer 8`, `Loyalty 104`, `Captives 0`. Cao Cao `Funds 93755`, `Officer 125`. **`Subvert` enabled** (`Guo Jia`: `Abilities 122`, `Success 87%`, `Captured 2%`, `Monthly Budget 900`, `Days Remaining 180Day`, `Priority -`). **`Rescue` blocked** (prohibited icon, `Captives 0`). **`Assassinate` blocked** (`Performing Officers`). |
| **B1 Priority set** | `050347.png` | Setting **`Priority: Zhen Mi`** lowered quoted `Success` from **`87% → 82%`** (`Captured 2%`, `Monthly Budget 900`, `Days Remaining 180Day`). |
| **B0 Target roster (`Ye`, all 8)** | `050427.png` | `Total 8 (Male 7, Female 1)`: `Jian Yong` (`83`, Sal `100`), **`Zhen Mi`** (`100`, Sal `100`), `Guo Yuan` (`107`, Sal `150`), `Chen Wei` (`107`, Sal `100`), `Ju Hu` (`107`, Sal `150`), `Chunyu Qiong` (`110`, Sal `300`), `Zhang Fei` (`110`, Sal `50`), `Zhang He` (`110`, Sal `300`). |
| **B2 Day +17** | `050728.png` | `Days Remaining: 163Day` (`-17` elapsed). **`Success 95%`** (up from `82%`), **`Captured 4%`** (up from `2%`). `Ye`: `Order 792` (`-193`), `Popularity 930` (`+150`), `Officer 8`, `Loyalty 110`, `Captives 0`. Cao Cao `Funds 78784`, `Officer 127` (`+2`). `Priority` still displays **`Zhen Mi`**. |
| **B4 Target roster (`Ye`, all 8)** | `050733.png` | `Total 8 (Male 8, Female 0)` — **`Zhen Mi` is no longer in `Ye`**, and **`Guo Tu`** (`Loyalty 130`, Sal `175`) is now present. Across the 7 overlapping officers: `Jian Yong` `83→86` (`+3`), `Guo Yuan` `107→110` (`+3`), `Chen Wei` `107→108` (`+1`), `Ju Hu` `107→110` (`+3`), `Chunyu Qiong` `110→116` (`+6`), `Zhang Fei` `110→110` (`0`), `Zhang He` `110→110` (`0`). **All salaries dropped** (e.g., `Zhang He 300→210`, `Jian Yong 100→70`). |

**Critical attribution caveat (Fact — exemplifies `E10`):** No B3 scheme outcome notification was captured between `050427.png` and `050733.png`. Therefore **`Zhen Mi`'s departure from `Ye` is NOT attributed to `Guo Jia`'s `Subvert` mission** — competing explanations include Yuan Shao reassignment, withdrawal, defection, or death. Even the concurrent salary drops and `Order 985 → 792` shift show city/faction activity unrelated to `Zhen Mi`'s loyalty cannot be isolated from two roster snapshots alone.

## 5. E8 — Sponsor visibility and external referral

### Sponsor visibility (verified live in `0a4/run1/Test2` + `0a5/run1/Test1`)
- **Fact (`0a5/run1/Test1` `050135.png`):** Goodwill log reads `"Through Liu Bei's efforts, Relations with Liu Biao increased by 11."` — names **envoy (`Liu Bei`)** and **target faction (`Liu Biao`)**, **not** sponsor `Cao Cao`.
- **Fact (`0a5/run1/Test1` `045949.png`):** Three AI recruitment logs on the same screen all follow the same agent-only shape:
  - `"200 June 16 Tuoba Liwei has recruited Yuwen Puhui."`
  - `"200 June 19 Xi Zhen has recruited Shi A."`
  - `"200 June 19 Xiao Qiao has recruited Lu Ji."`
- **Fact (`0a4/run1/Test2`):** `Man Chong` recruited `Zou Shi` (`WJ10275`); post-hire `Zou Shi` showed `Unacquainted(0)`, `Total 0`, `Connections: (empty)`.
- **Fact (`English.json`):** Rescue, Poison, Assassination, Secret Talk (individual & group), and Recruit templates all place the **acting officer** in `ANAME`, never a separate ordering ruler/sponsor.
- **Takeaway for Phase 0B:** Native UI notifications do **not** expose sponsor identity separately from the agent; any "who commissioned this?" belief must be tracked by the mod's own activity/report model.

### External referral (`GameTips.json` `Serve` vs `InteractOption` `1000904` / `1012805`)
- **Fact (`InteractOption.json` `1000904` `Serve`, ev `1219208`):** Mentions *"a letter of recommendation"* among fast-track acceptance paths. `GameTips.json` mentions *"the Minister of Election at their Recruitment Office for an introduction."*
- **Fact (`English.json`):** Confirms only building `招贤阁` → **`Recruitment Office`** (`Service Hall`). **Zero hits** across `InteractOption.json` and `English.json` for a standalone letter item or Minister of Election option.
- **Conclusion:** External referral remains **unconfirmed (tip/description text only)** and strictly distinct from **`Recommend Officer` (`1012805`)**, the internal Governor/Viceroy → Ruler transfer.

## 6. E9 — Three accounts of one episode (`0a5/run1/Test1` — `Liu Bei` Goodwill to `Liu Biao`)

| Viewer | Occurrence → Access → Receipt → Recognition → Response | Native fact vs AI interpretation |
|---|---|---|
| **Acting officer (`Liu Bei`, envoy)** | Dispatched `200 June 19` (`48d` plan) → traveled on World Map (`Task: Diplomacy`) → completed Goodwill `200 July 24` (`+11` faction relations) → set out to return to `Xuchang` → received `Merit +120`, `Quarterly +120`, `Renown +40`, `Loyalty +6` (`050216.png`). | **Fact:** Mission effort & native career/loyalty gain confirmed. **AI interpretation *(hypothetical)*:** Could recall negotiating with Liu Biao's court and build a mod-tracked personal rapport/confidence delta even though native `Connections` omits `Liu Biao`. |
| **Counterpart (`Liu Biao`, target lord)** | Received Cao Cao's envoy `Liu Bei` between `June 28` and `July 24` → faction `Relations` shifted by `+11` (`-57 → -46` inferred) → **no native NPC↔NPC `Connection` or personal response observed**. | **Fact:** Faction-level shift attributed to `Liu Bei`. **Alternative:** Standing rose from `Goodwill` gifts/funds without guaranteeing trust in `Cao Cao` or liking for `Liu Bei`. |
| **Absent colleague (control, e.g., `Xun Yu` in `Luoyang`)** | Same world event (`June 19 – July 24`) → **no confirmed receipt** in `Luoyang` (player UI showed the bottom-left log; no native colleague delivery mechanism exists). | **Fact:** Unknown whether `Xun Yu` knew. **Mod rule:** Must **not** form opinion, envy, or credit toward `Liu Bei` without a delivered report or observation. |

**Player UI vs NPC access:** The player (`Cao Cao`) saw the exact log line (`"Through Liu Bei's efforts..."`), exact `1800Gold` budget, `48Day` estimate, and `Liu Bei`'s `+120 Merit` — none of which automatically reaches absent NPCs.

## 7. E10 — Capture, transport and rewind audit

Audited directly against [HeroInterop.cs](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs), [GameMetadataReader.cs](../../../../src/Hvtk.Bridge.Plugin/Capture/GameMetadataReader.cs), [HeroWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/HeroWire.cs), [EventWire.cs](../../../../src/Hvtk.Bridge.Core/Wire/EventWire.cs), [EventIngestionService.kt](../../../../../hero-ai-server/src/main/kotlin/io/github/hvtklab/heroai/server/service/EventIngestionService.kt), and [SessionService.kt](../../../../../hero-ai-server/src/main/kotlin/io/github/hvtklab/heroai/server/service/SessionService.kt).

| Concept | Current bridge / wire status | Classification | Missing observation / Phase 0B risk |
|---|---|---|---|
| Faction standings (`Diplomatic Favor`, `Diplomatic Support`, `Relations`) | Not on wire | **Unavailable** | Server cannot tell whether two factions are friendly, neutral, or hostile. |
| Active treaties, expiry (`Alliance(257)`), coalition locks, suzerain–vassal, breach history | Not on wire | **Unavailable** | Server cannot enforce passage/diplomacy restrictions or track reputational spillover. |
| Diplomatic & scheme missions (envoy/agent, `Priority` target, deadline, `Captured %`, status) | Not on wire | **Unavailable** | No mission lifecycle, sponsor vs agent distinction, or `cannot be visited` availability state. |
| Captive custody, wound, poison tier, officer loyalty | Not on wire (`DeceasedHeroIds` exists on `DayTick` only) | **Unavailable** | Cannot distinguish capture, release, injury, or subversion from a roster snapshot alone. |
| `HeroSnapshot.FactionId` / `CityId` | Present on `DayTick` | **Direct** (collapsed) | Directly proven by `Test2` (`Zhen Mi` gone from `Ye`): a roster flip **cannot** identify whether a scheme, transfer, withdrawal, or death caused it. |
| Batch retry dedup | `sessionEpoch` + `batchSequence` (`EventIngestionService.kt:147-170`) | **Transport only** | Protects retried batches. **Does not** deduplicate two separate reports/batches describing one underlying rescue, breach, or scheme. |
| Save rewind | `SessionService.syncSession` (`:137-163`) reverts `memory`, `relationship`, `pendingCommand`, `pendingChoice`, `specialRelation`, `nativeOutgoingBaseline` and reopens commands/choices/relations after `cutoffGameDay` | **Shipped social state only** | **Cannot restore** treaties, standings, schemes, wounds, poison, or loyalty never sent on the wire. Retains `K14` `pendingBondPairs` caveat. |

**Worked restore invariant (design requirement for Phase 0B):**
- Event on Day 10 (e.g., captive rescued / treaty signed); report reaches absent colleague on Day 13; correction arrives Day 14.
- Restore **Day 11** → keep Day 10 world fact, **drop** Day 13 knowledge and dependent intent.
- Restore **Day 9** → drop **both**.
- Continue to **Day 14** → update belief while preserving the earlier history of acting on incomplete information; always recheck authority, target, and availability before dispatching any queued action.

## 8. Open questions carried forward

| Open question | Decision it would change | Next owner |
|---|---|---|
| Exact B3 notification/effect of **Rescue**, **Assassination** (Wound vs Poison tier), and **Subversion** (individual `Alienate` vs `Spread Rumors`) when triggered | Direct attribution link for scheme outcomes (avoiding `Test2`-style unattributed roster diffs) | **0A.6** / future natural play |
| Reverse faction standing symmetry (`Liu Biao → Cao Cao` vs `Cao Cao → Liu Biao`) and final treaty ratification authority | Shared pair standing vs directed standing; envoy mandate | Phase 0B / future play |
| Live passage-denied tooltip during a truce/ceasefire & whether canceling an envoy frees them immediately | Practical-right enforcement & cancellation availability | **0A.6** |
| What caused `Zhen Mi`'s departure from `Ye` and `heroes 552 → 551` in `0a5/run1` | Requires capturing the B3 popup + city-transfer/death event | **0A.6** (bridge event capture) |
| External referral (`letter of recommendation` / `Minister of Election`) beyond tip text | Whether free-officer intake needs a referrer field | Low-priority future play |
| How the mod replaces selected random/automated native actions with internal calculations | Long-term architecture boundary (observe-first → selective override) | **0B+** (user product roadmap) |

## 9. Completion checklist

- [x] `E1–E4` separate directional/pair faction standing, envoy mission lifecycle (`0a5/run1/Test1` `Liu Bei` → `Liu Biao`, `48d`, `+11` relations, `Merit +120`, `Renown +40`, `Loyalty +6`), active treaties (`Alliance(257)` / `(240)`), truce passage denial, breach spillover, and `Request Support`.
- [x] `E5–E7` cover all three schemes (`IACard`, `IAMissionBranch`, `English.json` + live `0a5/run1/Test2` `Subvert` on `Ye` with `Priority: Zhen Mi`, `Rescue` blocked `Captives: 0`, `Assassinate` blocked `Performing Officers`).
- [x] `E8` verifies agent-only notification wording across **4 live log lines** (`Test1` + 3 AI recruitments) plus `0a4/run1/Test2`; bounds external referral to tip/description text.
- [x] `E9` completes the three-viewer account (`Liu Bei` / `Liu Biao` / absent `Xun Yu`) and records the player-confirmed **native Player↔NPC vs mod-owned NPC↔NPC** boundary.
- [x] `E10` audits `HeroInterop.cs`, `GameMetadataReader.cs`, `HeroWire.cs`, `EventWire.cs`, `EventIngestionService.kt`, and `SessionService.kt` with the worked restore invariant and `Test2` unattributed-roster caveat.
- [x] Roadmap updated to **Design handoff ready (`0a5/run1`)**; open custody/availability transitions passed to `0A.6` and authority/attribution/belief/simulation-boundary requirements passed to `0B`.
