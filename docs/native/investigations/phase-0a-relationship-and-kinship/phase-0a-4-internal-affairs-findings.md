# Phase 0A.4 — Internal affairs, recruitment and technology research findings

[Roadmap](README.md) · [Plan](phase-0a-4-internal-affairs.md) · [Capabilities](phase-0a-2-hero-capabilities-findings.md) · [Governance](phase-0a-3-governance-and-authority-findings.md)

**Status — design handoff complete (offline audit + live Steam `0a4/run1`).** Reference build `27142855`, release `1.1.1`. Existing saves and mods were preserved; no separate worktree or test profile was created.

This report executes checks `I1–I10` from the [0A.4 plan](phase-0a-4-internal-affairs.md) against:
- installed catalogues and English help text (vocabulary and described rules — **not** proof of execution in a specific save);
- reused Steam observations from `0a2-0/run1` and `K16–K18`, plus **new live Steam observations `0a4/run1`** (`Test1`–`Test3` + `LogOutput.log`, archived privately outside git under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a4\run1\`);
- minimal `ilspycmd` UI/data type-signature checks (no full `cpp2il` dump, to honor the stop rule);
- current `game-bridge`, `hero-ai-contract` and `hero-ai-server` source code.

## 1. Key corrections and decisions for Phase 0B

1. **`Economy` is a combined, continuous district posting — not two separate duties.** `GameGuideInfo.json` (`GG100410`) and `English.json` (`经济(商/农/建)`) establish that assigning an officer to a public district runs construction first when buildings are unfinished, then monthly Commerce or Agriculture development. Functional districts auto-release the officer when construction ends.
2. **`Recommend Officer` (`推荐武将`) is an internal upward transfer, not free-officer referral.** `InteractOption.json` (`1012805`, event `1408005`) lets a Governor or Viceroy recommend an existing subordinate to serve directly under the Ruler in exchange for Influence (`1/2` of `Summon Officer` cost). Do not conflate it with recruiting a free officer.
3. **`Retainer Selection` (`1000409`) is separate from `Talent Selection` / `Talent Selection+` (`1000109` / `1000209`).** `Strategy.json` defines effect `44/` (join **family**) separately from effect `42/` (join **faction**), with different costs and cooldowns.
4. **`Technology.json` and `CityTechnology.json` are two distinct systems.** `Technology.json` (62 rows) defines multi-tier research projects funded by Tech Points + central Treasury and staffed by `1–3` eligible officers (also reused by Personal/Family Tech via `UI_TechnologyUI.m_isPrivate`). `CityTechnology.json` (83 rows) defines passive city-level unlocks driven by buildings and district development (`minCityScale`, `activeCondition`).
5. **Dual-role domestic crossover exists.** `English.json` and `OT100608` describe free household retainers assigned as `Hire` workers in a contracted faction's city, earning commission and **Governance Mastery** (which later boosts retainer stats, Funds, Private Troops Tech Points, and Family Strategy Points).
6. **Live evidence baseline caveat confirmed.** In `Slot 11` (`gameDay=74569`), Xu Shu (`WJ10111`) is **already recruited**, a household retainer, and reassigned to `Economy` in Luoyang (`101312.png → 102125.png`). He is a valid domestic-duty subject there, not a free recruitment candidate.
7. **No shared OpenSpec or architecture rewrite is justified yet.** All accepted specs (`hero-agency`, `campaign-continuity`, `native-social-observations`) already accommodate these distinctions; Section 9 notes two small vocabulary refinements for Phase 0B.

## 2. Reference catalogue provenance (build `27142855`)

| File (under `ThreeKingdom_Data/StreamingAssets/`) | Rows | SHA-256 |
|---|---:|---|
| `Json/Technology.json` | 62 | `8494294541de597e25ca80ffe3d862abd1c3e3728ff4a654d0675141571e400c` |
| `Json/CityTechnology.json` | 83 | `3c87dc9550f8f178d50ed385cda2385386f28afc47a0bf233a7ae75d624b49ed` |
| `Json/IACard.json` | 174 | `e84bd5481a2596f8600db38eec495d136bccd794be76e7cb27495be229066ac3` |
| `Json/IAMissionBranch.json` | 106 | `e734da270180ca8889df3c372103c5d3e530d505f2a2d0b7208a8024d789c476` |
| `Json/Mission.json` | 343 | `f3c9d9f94e2857a152f7cd375d9e0db551ffda2022ecee68e7e967caeb49d508` |
| `Json/InteractOption.json` | 594 | `812a3eb06669515593fecce0226485159576999072957f10f48eb49767e349ec` |
| `Json/Strategy.json` | 174 | `a6e1e9f653ee21f5b1efa894ca98ab5600dc0b448b31808042629f8578c7f0c0` |
| `Json/GameGuideInfo.json` | 401 | `897620b9ba025ba49c25dea4058bd90cd71e2c97873587699101178a066e04c6` |
| `Json/OperationTipsInfo.json` | 105 | `19fc43450006c414e1cfa5fcba6454bcc8ee86547dcbc74d3d4733067310e43b` |
| `Json/GameTips.json` | 38 | `eb9307cf30e98aabe2c82a91500365b8dfd50bdd3808fed2fcf41ac2fd5b48a3` |
| `Language/English.json` | 5,790 | `d42ed7e3b3ea54e9ba895ad471cfb107aaeb30c5a76f8bf3d4f9a4921a05d278` |

`Technology.json` and `Strategy.json` match the Phase 0A.2 hashes byte-for-byte.

## 3. Plan review against latest architecture and accepted specs

| Reference | Alignment | Note / drift found |
|---|---|---|
| `hero-agency` spec (`openspec/specs/hero-agency/spec.md`) | Strong | The 8 agency questions (§1), B0–B5 record (§3), I9 viewer diagram and I10 restore check map directly onto all 5 requirements. |
| `campaign-continuity` spec | Strong | Session sync rewind, delayed observations and epoch replay match I10 directly. |
| `native-social-observations` spec | Strong | Absent vs empty vs zero vs literal dash rules match I10. |
| `docs/architecture/activities/` & `hero-development/` | Strong | `phase-0a-4-internal-affairs.md` does not explicitly link `hero-development/README.md`, though I3/I9 directly inform it. |
| Baseline & terminology drift in plan | Needs caveat | (a) Xu Shu is already recruited in `Slot 11`; (b) `Recommend Officer` is upward transfer, not free-officer referral; (c) `Retainer Selection`, mercenary `Hire` domestics, Quarterly Council task overrides (`OT101823`), and the 50%-Merit primary-task penalty (`English.json`) were omitted from the plan text. |

## 4. Domestic work (`I1–I3`)

### I1 — Native task inventory (`IACard.json` + `GG100410` + `English.json`)

The 174 rows of `IACard.json` partition cleanly into 16 `cardType` groups (`0–15`). Top-level city domestic categories listed in `English.json` are **Facility Construction, Military, Economy, Order, Fortification, Outreach, and Exploration** (plus **Recruit**, **Research**, **Diplomacy**, and the three **Schemes**).

| `cardType` | Count | Domain / task label | Nature & Phase owner |
|---:|---:|---|---|
| `0` | 15 | Conscription (`征兵`) | Military domestic task; reduces Popularity/Order (`English.json`) |
| `1` | 18 | Drill (`练兵`) | Military domestic task |
| `2` | 14 | Order / Patrol (`治安`) | City order task |
| `3` | 10 | Fortification (`筑城`) | Defense / wall task |
| `4` | 11 | Commerce (`商业`) | Sub-component of **Economy** posting (`GG100410`) |
| `5` | 9 | Agriculture (`农业`) | Sub-component of **Economy** posting (`GG100410`) |
| `6` | 10 | Construction (`城建`) | Prioritized inside **Economy** when buildings are unfinished (`GG100410`) |
| `7` | 11 | Outreach / Inspection (`巡访`) | Raises Popularity / counters high tax |
| `8` | 25 | Explore (`探索`) | Only domestic task with zero Funds cost (`GameTips.json`); may find officers, funds, or items sent to treasury |
| `12` | 10 | Research (`科研`) | Project-scoped; blocks ordinary domestics (`武将科研中，无法执行内政`) |
| `13` | 5 | Recruit (`登庸`) | Target-scoped; replaces current assignment (`InteractOption.json`) |
| `9–11` | 5 / 6 / 3 | Rescue / Assassinate / Subvert | Handed off to **0A.5** |
| `14–15` | 10 / 12 | Diplomacy | Handed off to **0A.5** |

**Authority and assignment rules (described by game text — live Viceroy check still open):**

| Action / perspective | Stated gate or cost | Status |
|---|---|---|
| Regular officer assigned at Quarterly Council (`OT101823`) | May **accept** or spend **Influence** to propose a different assignment (reduced/waived with good Ruler/Governor relation) | Text only |
| Ruler / Governor city management (`GG100410`, `OT101205`) | Assigns officers to districts, Military rows, Order, Fortification, Outreach, Explore; county delegation available | Text only |
| Viceroy (`OT101523`, `English.json`) | "Full authority" over grouped adjacent cities; separate toggle restricts automatic Viceroy tech research | Live check open |
| Officer starting `Recruit Officer` (`1000209` / `1000309`) | Ends current assignment; target must be in faction city; blocked if another faction officer already recruits them | Text only |
| Officer in `Research` or `Away` (`English.json`) | Blocked from domestic work (`Officer is conducting Research` / `Officer is away`) | Text only |
| Retainer in `Hire` status (`OT100608`) | Free retainer in a city with a Mercenary Contract assists faction domestics for commission and Governance Mastery | Text only |
| Task pause conditions (`English.json`) | City funds, personal funds, stamina, or mood depleted pause domestic work | Text only |

**One-active-task evidence (Fact, observed):** Both Xun Yu (`101124.png → 102703.png`) and Xu Shu (`101312.png → 102125.png`) show a **single `Task` field** (`Move → Economy` and `- → Economy`), consistent with mutually exclusive top-level task states. Whether an officer can queue a second task remains unverified live; `InteractOption.json` confirms starting `Recruit Officer` replaces the current assignment.

**Primary-task Merit rule (text only):** `English.json` states that if a city's primary task is below 100% completion, other work (including Order) yields **only 50% Merit**. That directly affects `I3` attribution if comparing Merit across officers or cities.

### I2 — Two reused domestic episodes (`0a2-0/run1`, `gameDay 74569 → 74631`)

Both episodes reload `Slot 11` (`S10102` Guandu, Cao Cao `WJ10001` baseline `Merit 35,502 / Quarterly 424 / Renown 63,765` in `CaoCao_Slot11_B0.jpg`) and span 62 days. Screenshots `Test1` (`101124.png`, `101312.png`) precede the first logged day-74569 line, so treat the start values as earlier references rather than locked B0 checkpoints.

| Field | Episode D1: Xun Yu (`WJ10082`) — `Run B` | Episode D2: Xu Shu (`WJ10111`) — `Run A` |
|---|---|---|
| Screenshots | `101124.png` → `102703.png` / `102705.png` | `101312.png` → `102125.png` |
| Household / Viceroy label | Dismissed (`Viceroy District: Cao Cao`) | Retainer (`Viceroy District: -`) |
| Ongoing faction strategies | `Peerless Hero` (`+20%`) + `Agriculture Focus III` (`+20%`, `102442.png`) | `Peerless Hero` (`+20%`) |
| `Affiliation` / `Present` | `Luoyang` / `World Map → Luoyang` | **`Xuchang → Luoyang`** / `Xuchang → Luoyang` |
| `Task` / `Location` | `Move → Economy` / `Officer's Quarters` | `- → Economy` / `Officer's Quarters` |
| `Agriculture` rating (`Other` tab) | `170 → 198` (context changed: moving → Economy) | `120 → 120` |
| Officer `Merit` / `Quarterly` / `Renown` | `12,239→12,469` (**`+230`**) / `8→238` (**`+230`**) / `27,038→27,115` (**`+77`**) | `0→136` (**`+136`**) / `0→136` (**`+136`**) / `1,300→1,345` (**`+45`**) |
| Cao Cao `Merit` / `Quarterly` / `Renown` | `35,730 / 654 / 63,841` (**`+228 / +230 / +76`**) | `35,750 / 674 / 63,847` (**`+248 / +250 / +82`**) |
| City output / individual contribution | **Unmeasured** | **Unmeasured** |
| Interruption / reassignment | Unknown | Reassigned `Xuchang → Luoyang` before/during run; exact day unknown |

**Key clarification (Fact):** Inspecting `101124.png` resolved the apparent discrepancy in Xun Yu's `Quarterly Merit`: he began at **`8`**, so `8 + 230 = 238` (`102703.png`) matches his total Merit gain (`+230`) exactly.

### I3 — Performance, career credit, learning and recognition

| Record | D1 Xun Yu (`101124 → 102703`) | D2 Xu Shu (`101312 → 102125`) | Safe Phase 0B rule |
|---|---|---|---|
| **Work (output)** | Unmeasured (no city grain/gold delta captured) | Unmeasured | Never infer harvest output from rating (`198` / `120`) or Merit. |
| **Career (credit)** | `Merit +230`, `Quarterly +230`, `Renown +77`; Cao Cao `+228/+230/+76` | `Merit +136`, `Quarterly +136`, `Renown +45`; Cao Cao `+248/+250/+82` | Keep earner net, ruler/head credit, and household status distinct. Do not attribute the `+20` Cao Cao delta to one cause (officer, retainer flag, strategy and rating all differed). |
| **Learning (native)** | Attributes `62/24/95/99/94/91` and all proficiency stars visually unchanged; EXP bars unquantified | Not re-captured on `Abilities` tab in `Run A` | Treat native growth as **unknown** unless numeric EXP or a stat/proficiency change is directly observed. Note `English.json` describes Governance Mastery growth for retainers and `Domestic Point EXP.` |
| **Recognition (social)** | No praise/review screenshot; `Sworn` unchanged | No praise/review screenshot; Cao Cao still absent from `Connections` (`101312.png`) despite household + faction service | Absence of a native relationship change does not rule out an AI memory; conversely, do not fabricate gratitude or jealousy. |

## 5. Recruitment and sponsorship (`I4–I6`)

### I4 — Routes into service (catalogue audit)

| Route | Source / ID | Distinct participants & gate |
|---|---|---|
| **Direct / dispatched `Recruit Officer`** | `InteractOption` `1000209` (free, ev `1000409`) / `1000309` (captive, ev `1000909`); `UI_RecruitUI` (`m_listAllHero`, `m_listHero`, `m_listCandidate`); `GG100208` | Faction sponsors; recruiter assigned to target in a faction city; replaces current task; **1 recruiter per target per faction**; `GG100208` states free-officer success rate depends mainly on affinity gap with the lord. |
| **Internal transfer `Recommend Officer`** | `InteractOption` `1012805` (ev `1408005`) | **Not a free-officer hire.** Governor/Viceroy transfers an existing subordinate to serve directly under the Ruler and gains Influence (`1/2` of `Summon Officer` `1012705` cost). |
| **Petition to `Serve`** | `InteractOption` `1000904` (ev `1219208`); `GameTips.json` | Free officer petitions Ruler once/season (rel `≥ -1`). Mentions *"a letter of recommendation"* and *"Minister of Election at their Recruitment Office"* — external referral may exist via that path (untested live). |
| **Household invitation / oath** | `K16–K17`; `InteractOption` `1000504` (`Invite to Family`), `1001609` (`Join Faction`), `1000561` (`Borrow Retainers`) | Household and faction stay independent. `K16` recorded Xu Shu entering both household and faction after invitation; `K17` recorded Xun Yu entering household with the stock oath. `Borrow Retainers` temporarily transfers a same-faction retainer for half a year. |
| **`Talent Selection` / `Talent Selection+`** | `Strategy.json` `1000109` (`300pt`, `360d`) / `1000209` (`200pt`, `180d`), effect `42/0/1/30//` | Faction-targeted instant strategy (`101007.png` shows Jia Xu presenting, Strategy Points `874 +151/Mo`). |
| **`Retainer Selection`** | `Strategy.json` `1000409` (`400pt`, `540d`), effect `44/0/1/30//` | Distinct **family-targeted** selection strategy (*"recruit a talented individual from the populace to join your family"*). |
| **Mercenary / Captive / Returning** | `OT102023`, `InteractOption` `1000309`, `0A.6` | Defer custody, defection and returning-service mechanics to **0A.6**. |

### I5 — Candidate lifecycle and live recruitment episode (`0a4/run1/Test2`)

Native notification strings in `English.json` separate every lifecycle boundary we must preserve in Phase 0B:

```mermaid
flowchart LR
    B0["Eligible free or captive"] --> D["Began / set out"]
    D --> R1["Failed: will try again"]
    R1 --> D
    D --> R2["Failed: returning"]
    D --> R3["Taken by other faction"]
    D --> R4["Target moved: terminated"]
    D --> A["Recruited (named)"]
    A --> C["Concluded: returning"]
```

**Live observation (`0a4/run1/Test2`, `Zou Shi` `WJ10275`, continuous session after `Test1`, `gameDay ~74619 → 74650`):**

| Boundary | Screenshot | Observed state |
|---|---|---|
| B0 Before | `042439.png` | `Recruit` screen: `Officer: 122`, `Captives: 0`, `Free: 30`. Toggle `Reject all unsolicited service from unknown officers` visible. |
| B1 Assigned | `042509.png` | **`Man Chong`** assigned to **`Zou Shi`** (Free, city `Wan`, `Success Rate: >100%`, `Attributes: 450`, progress **`0/30Day`**). `Tao Teng` from `Test1` is visible on the recruiter list (`Ninth Rank`, `Recruit 70`, `Task: -`). |
| B2 Underway | `042624.png` | Progress **`17/30Day`**, `Persuader: Man Chong`, `Relations: Stranger`. Header shows `Officer: 123`, `Free: 29`. |
| B4 Confirmed service | `042745.png`, `042748.png` | `Faction: Cao Cao`, **`Viceroy District: Cao Cao`** (not a household retainer), **relocated `Wan → Qiao`** (`Present: Qiao`, `Affiliation: Qiao`), **`Task: Inspection`**, `Rank: Ninth Rank`, `Title: -`, `Loyalty: 110`, `Salary: 50`, `Renown: 0`, `Merit: 0`, `Alignment: 2000 (Lean Good)`, clan badge `The Zhang`. |
| Native social result | `042745.png` | **`Unacquainted(0)`**, **`Total Relationship Score: 0`** (`Friendship 0/600`, `Respect 0/200`, `Gratitude 0/200`, `Approval 0/200`), **`Connections: (empty)`** — no `Man Chong` or `Cao Cao` link. |

**Key takeaway (Fact):** Successful faction recruitment created **no native Gratitude, Respect, Approval, or Connection** toward the ruler (`Cao Cao`) or recruiter (`Man Chong`), and **no household retainer membership**. Sponsorship is strictly an activity/memory fact unless later simulation adds one.

- **Note on `InteractOption` `1010805` (`Recruitment Order`):** Marked in-game as `*(Likely canceled, missing domestic point check)` with empty `event` — excluded as an inactive/debug entry.

### I6 — `Talent Selection+` (`1000209`) — live activation verified (`0a4/run1/Test1`)

**`0a4/run1/Test1`** (`S10102` Guandu, `sessionEpoch = 1798579260230`, `200-06-14` onward) resolves the hero-source and debit/cooldown ambiguity conclusively:

| Boundary | Screenshot / source | Observed fact |
|---|---|---|
| B0 Before | `042120.png` | `Talent Selection+`, `Strategy Points: 874 (+152/Mo)`, `Activation Cost: 200Point`, `Cooldown: 180Day`, presenter `Xun Yu`. |
| B1 Executed | `042133.png` | `"Talent Selection+ Activated"`, **`Strategy Points: 674 (+152/Mo)`** (`-200` immediate debit), button flips immediately to **`On Cooldown(180Day)`**, `Xun Yu`: `"Dispatch envoys far and wide immediately..."`. |
| B3 Emerged (~1 mo) | `042254.png`, `042310.png` | `"Following selection, a talent has emerged and is willing to join us."` Candidate **`Tao Teng`** offered with explicit **`Info` / `Accept` / `Decline`** prompt (`City: Xuchang`, `Age: 42`, `Faction: --`, `Father: --`, `Mother: --`, `Total: 385`, `LEA 73 / STR 64 / INT 63 / POL 46 / CHA 55 / DET 84`). Bio: `"A talented officer promoted from the ranks by Cao Cao.Has Excellent skill in DET."` |
| Catalogue check | `Hero.json` | **`0` matches** for `Tao Teng` / `陶腾` — **confirms a newly generated hero** (no `Hero.json` baseline, directly exposing the `HeroInterop.cs` `C12` fallback gap where `STR/INT/POL/CHA/DET` are lost). |
| B4 Accepted | `042333.png`, `042337.png` | `Faction: Cao Cao`, **`Viceroy District: Cao Cao`** (not a household retainer), `Present/Affiliation: Xuchang`, `Location: Officer's Quarters`, `Rank: Ninth Rank`, `Title: -`, `Loyalty: 120`, `Salary: 50`, `Renown: 0`, `Merit: 0`, `Alignment: 0 (Neutral)`, `Task: -`. **`Total Relationship Score: 1`** (`Acquainted(1)`, `Friendship 1/600`, `Respect 0/200`, `Gratitude 0/200`, `Approval 0/100`), **`Connections: (empty)`**. |

- **Still open (low priority):** Whether cooldown/pending completion persists if the activating officer leaves office mid-month. Do not spend scarce points solely to test this.

## 6. Technology research (`I7–I8`)

### I7 — Authority, host, payer, contributor and owner

`ilspycmd` confirms **`UI_TechnologyUI`** serves **both** faction and personal/family research via `static bool m_isPrivate` (plus `m_isIAMission`, `m_isPreview`).

| Role | Faction research (`Technology.json`, `m_isPrivate = false`) | Family / Personal tech (`m_isPrivate = true`) | City technology (`CityTechnology.json`) |
|---|---|---|---|
| **Initiator / approver** | Player selection; Viceroys auto-research unless `Restrict Viceroys from researching Technology` is enabled (`Viceroy ANAME has begun researching <BNAME>`) | Player / family head (`OT103505`) | Unlocked automatically via city buildings / scale (`GG100410`) |
| **Host** | Hosting city (`Research faction technology in ANAME`) | Personal / family context | The city itself (`minCityScale`, `isVillageTech`) |
| **Payer** | **Tech Points** (faction-wide, +5/Academy/mo) + **Central Treasury Funds** (`GG100310`, `GG101210`) | Private Troops Tech Points (e.g., `Enhance Private Troop Technology` `1000609` `+30/mo`, mercenary battles, Governance Mastery) | Building construction / city conditions |
| **Contributor** | `minHeroNum` (`1–3`) assigned officers meeting `needAbility` & `abilityValue`; `mainAttribute` sets speed (`GG101210`). Blocks ordinary domestics. | **"Only trusted associates"** (retainers) (`OT103505`) | None required directly |
| **Owner / beneficiary** | Faction (`Technology ANAME unlocked`) | Family's Private Troops; **transfers to Faction Tech when founding a faction** (`English.json`, `OT103505`) | City / controlling faction |

**Catalogue profile (Fact):**
- `Technology.json` (62 rows): `34` roots, `28` with `is3Layer=1`, `21` `special=1` (special troop expansions), `unlockSpecialType` `1` (53) / `2` (9). `minHeroNum` distribution is `1:12, 2:13, 3:37` (rising to `3:61` at tier 3).
- `CityTechnology.json` (83 rows): `type` `0:27 / 1:36 / 2:20`, `isVillageTech` `0:44 / 1:39`, `minCityScale` `0:71 / 1:12`.
- **`Other` tab `Research -` dash (reused from 0A.2 §7):** Literal hardcoded `"-"`; never use it as a skill score. Eligibility comes from `professions` / `Ability` and `mainAttribute` (`GG101210`).

### I8 — Project lifecycle and live start/halt episode (`0a4/run1/Test3`)

**Live observation (`0a4/run1/Test3`, `Trade Initiative Office`, `gameDay ~74650 → 74670`):**

| Boundary | Screenshot | Observed state |
|---|---|---|
| B0 Before | `042827.png`, `042850.png` | `Tech Points: 2564 (+214/Mo)`, `Treasury Funds: 59649`. **`Restrict Viceroys from researching Technology` is checked** in this save (left untouched). |
| B1 Team assigned | `042933.png`, `042939.png` | Project requires **`Personnel Required: 1`**, `Stat Requirement: Commerce`, `Primary Attribute: POL`, `Research Cost: 10000`, `Workload: 10000`, `Tech Points: 2564-500`. Player assigns a **cross-city team of 3**: **`Xun Yu`** (`Luoyang`, `POL 99`, idle), **`Dong Zhao`** (`Hongnong`, **`Governor`**, `POL 92`, was `Economy`), **`Zheng Hun`** (`Luoyang`, `POL 93`, was `Economy`). `Efficiency: 222`, `Research Time: 45Day`. |
| B2 Started | `042950.png`, `043011.png`, `043019.png` | **`Tech Points: 2064`** (`-500` exact), **`Treasury Funds: 49649`** (`-10000` exact), `Progress: 0/10000`, `Time Remaining: 45Day`. Both `Xun Yu` and `Dong Zhao` **stay in their own cities** (`Luoyang`, `Hongnong`, `Officer's Quarters`); `Task` becomes **`Research`**. `Dong Zhao` **retains `Governor` office**. |
| B2 Day +20 | `043125.png` | `Progress: 4440/10000` (`222 × 20 = 4440` exact), `Time Remaining: 25Day`, `Tech Points: 2064`, `Treasury Funds: 49788` (`+139` unrelated faction income). |
| B3 Halt prompt | `043131.png` | **`"Halting Research will refund 5560 Funds and reduce progress by 25%. Confirm?"`** (`10000 - 4440 = 5560` proportional refund of uncompleted workload). |
| B4 After halt | `043141.png` | **`Treasury Funds: 55348`** (`49788 + 5560 = 55348` exact), **`Progress: 3330/10000`** (`4440 × 0.75 = 3330`, exact `-25%`), **`Funds Required` to resume: `6670`** (`10000 - 3330` exact). **`Tech Points` stays `2064` (NOT refunded), and `Tech Points Required` still displays `500` to restart.** |

**Key Phase 0B findings (Fact):**
1. **Cross-city teams & retained office:** Researchers stay posted in their home cities (`Luoyang`, `Hongnong`), replace their active `Task` with `Research`, and retain civil offices (`Dong Zhao` remains `Governor`).
2. **Asymmetric halt cost:** Halting refunds Treasury Funds proportionally to uncompleted workload (`5560`), regresses progress by `25%` (`4440 → 3330`), and **does not refund Tech Points** (while keeping the `500` Tech Points requirement on restart).
3. **Still open (low priority):** Continuity if a contributor leaves, a Viceroy is replaced mid-project, or the hosting city changes hands; whether Family Tech carryover on faction founding preserves partial progress; and whether project completion emits measurable EXP/proficiency/Merit deltas.

## 7. Three viewer accounts of one episode (`I9`)

Using **Episode D1 (Xun Yu's `Economy` duty in Luoyang, `0a2-0/run1`, `gameDay 74569 → 74631`)** — grounded in observed facts, with **AI interpretations explicitly labeled** and **unknowns preserved**:

| Moment | Xun Yu (Executor, `WJ10082`) | Cao Cao (Ruler & Sworn, `WJ10001`) | Absent colleague (Control, e.g. Guo Jia in Xuchang) |
|---|---|---|---|
| **World change** | Arrived in Luoyang, performed `Economy` (`101124 → 102703`); `Agriculture Focus III` active (`102442.png`). | Same underlying duty; Cao Cao's total Merit rose `+228` in `Run B` (combined with other world activity). | Same underlying duty in Luoyang. |
| **Viewer receives evidence** | Direct participation (`Task: Economy`, `Officer's Quarters`); exact start day unlogged. | Sees Strategy activation (`102442.png`) and faction-wide Merit/Renown change; **no per-duty receipt** captured. | **Unobserved** — no notification or report establishes he learned of Xun Yu's Luoyang output. |
| **Recognition (if evidenced)** | **Unknown** (no dialogue or event logged). | **Unknown** (no review/praise screenshot). | **None evidenced.** |
| **Response (if observed)** | Continued `Economy` at day `74631`. | No reassignment or reward logged. | No response evidenced. |
| **AI interpretation *(hypothetical, not native fact)*** | May remember stabilizing Luoyang without needing a stat gain; might feel steady duty or desire greater authority if passed over. | Might revise confidence in Xun Yu **only** if able to separate his work from `Agriculture Focus III` and other officers. | Should **not** form envy, admiration, or blame from an unreceived report. |
| **Alternative explanation** | Routine posting with no strong personal feeling; `+230` Merit may reflect normal task ticks and active `+40%` buffs. | Cao Cao's `+228` gain cannot be attributed to Xun Yu alone because `Run B` did not isolate other cities or officers. | Silence may mean ignorance, indifference, or focus on Xuchang duties. |

**Cross-perspective note:** Notice `102442.png` exposes `Agriculture Focus III` to **the player** (`Cao Cao`) immediately, while `Xun Yu` speaks the confirmation line (`"By your command! I shall dispatch agricultural officials..."`). That links **executor + ruler** to the strategy order — still without proving any third officer knew.

## 8. Capture, wire and rewind audit (`I10`)

Audited directly against `HeroInterop.cs`, `GameMetadataReader.cs`, `SnapshotCapturer.cs`, `CommandExecutor.cs`, `HeroWire.cs`, `EventWire.cs`, `HeroSnapshot.kt`, `SessionService.kt` and `EventIngestionService.kt`.

| Concept | Current bridge / wire status | Classification | Risk / missing observation for Phase 0B |
|---|---|---|---|
| Hero identity, `FactionId`, `CityId`, `ProvinceId`, `Merit`, `Age`, `Traits` | Captured in `HeroSnapshot` | **Direct** (with `C12` collapse caveats) | `FactionId` collapses 3 native fields; `CityId` collapses present/affiliation (`Move` / `World Map` lost); `ProvinceId` is static `Ci_City.json`, not Viceroy District. |
| Six effective attributes, `professions`, `OfficialRank`/`Title`, `Renown`, `Alignment`, `Loyalty`, `Salary` | Static `Hero.json` fallback only (for stats); rest omitted | **Unavailable** on wire | Cannot detect `I3` training/EXP, `I7` research eligibility, or `I1` office authority. |
| Household retainer status / `Hire` status / `Borrow Retainers` | Not on wire (`IsInPlayerCircle` drops identity) | **Unavailable** on wire | Cannot distinguish retainer, faction officer, or hired mercenary on the server. |
| Current `Task`, target city, `Economy` district, `Recruit` target/mission, `Research` project | Not on wire | **Unavailable** on wire | No activity lifecycle, start/finish timestamps, interruption cause, or participant list. |
| `Strategy` active list, cooldowns, Tech Points, Treasury, City Techs | Not on wire | **Unavailable** on wire | Server cannot tell `Agriculture Focus III` or `Talent Selection+` was active. |
| `Other` tab `Research` cell | Hardcoded literal `"-"` (0A.2 §7) | **Literal dash** | Must stay `unknown` / unavailable, never `0`. |
| Duplicate observation risk | `DayTick` + `SessionEpoch` + `BatchSequence` protect **transport batch retries** (`EventIngestionService.kt:147-169`) | **Partial** | Once activity/award events enter the wire, repeated reads of a roster or completed award **need stable activity/event IDs** so they cannot create duplicate hires, rewards, or memories. |
| Rewind / restore behavior | `SessionService.syncSession` (`:137-163`) soft-reverts `memory`, `relationship`, `pendingCommand`, `pendingChoice`, `specialRelation`, `nativeOutgoingBaseline` and reopens commands/choices/relations ended after cutoff; resets `historicalSeeded = false` | **Verified for shipped social state only** | **Cannot restore** activity, task, research, strategy, EXP, or merit state never transported. Also retains the **K14** `pendingBondPairs` reconciler divergence caveat on rewound unacked `set_relation` commands. |

**Rewind invariant for Phase 0B:** An observation received after day `D` (e.g., recruitment completion notice or delayed warning) must be reverted when restoring to day `< D`, and any pending intent/command queued before the cutoff must **re-validate** native authority, target existence, and officer availability before dispatch.

## 9. Open questions carried forward

| Open question | Decision it would change | Next owner |
|---|---|---|
| Does `Talent Selection+` / `Retainer Selection` complete if the activating officer leaves office mid-month? | Cooldown & pending-effect ownership | Low-priority future observation |
| Refusal/retry causes on `Recruit Officer`, and whether third-party officers see the sponsor in any notification | Failure taxonomy & witness visibility | **0A.5** (sponsor visibility) & future play |
| Live Viceroy auto-research override (when unchecked), contributor departure, and city capture during active research | Authority matrix and cancellation/ownership transfer model | **0A.6** / future play |
| Does Family Tech carryover on founding a faction preserve partial progress or only unlocked technologies? | Ownership migration rule on faction founding | Natural transition only |
| Do repeated domestic/research completions emit distinguishable EXP/proficiency deltas and praise/review events? | Whether Phase 0B can record native learning directly vs episodic memory only | Phase 0B |
| External referral / "letter of recommendation" via Minister of Election (`GameTips.json` `Serve`) | Distinction between internal transfer (`Recommend Officer`) and external referral | **0A.5** |
| Task interruption under battle, capture, recall, and army deployment; returning-officer history | Unified availability state machine and service intervals | **0A.6** |

**Resolved in `0a4/run1` (closed):**
- `Talent Selection+` (`1000209`) **generates a brand-new hero** (`Tao Teng`, `0` matches in `Hero.json`), debits `200` points and starts the `180`-day cooldown immediately, presents an explicit `Accept`/`Decline` prompt after 1 month, and assigns **no** household membership and `0/0/0` Respect/Gratitude/Approval (`Connections` empty).
- `Recruit Officer` (`Zou Shi` `WJ10275`) tracks `0/30Day → 17/30Day → recruited`, relocates `Wan → Qiao`, starts `Task: Inspection`, assigns **no** household membership, and leaves `Respect/Gratitude/Approval = 0/0/0` and `Connections` empty.
- Faction `Research` (`Trade Initiative Office`) allows cross-city teams (`Luoyang` + `Hongnong`) while keeping civil offices (`Governor`), replaces `Task` with `Research`, debits `500` Tech Points + `10000` Treasury Funds immediately, refunds `5560` Funds (`10000 - 4440`) and cuts progress `25%` (`4440 → 3330`) on halt, and does **not** refund Tech Points.

**Suggested small Phase 0B / contract vocabulary refinements (no change made yet):**
- Rename/distinguish **internal subordination transfer** (`Recommend Officer`) from **external candidate referral** in future docs.
- Model **research projects** (`Technology.json`, faction or family-owned) separately from **passive city unlocks** (`CityTechnology.json`).
- Keep **task assignment** (`Economy` continuous district posting) separate from **sub-ratings** (`Commerce`, `Agriculture`, `Construction`) and **activity outcomes**.
- Prioritize capturing **all six effective attributes for generated heroes** (`C12` fallback gap confirmed live by `Tao Teng`).

## 10. Completion checklist

- [x] **Domestic** (`D1`/`D2` reused `0a2-0/run1`), **recruitment** (`Test1` `Tao Teng`, `Test2` `Zou Shi`), and **technology** (`Test3` `Trade Initiative Office`) each have a verified participant map and live timeline.
- [x] Failed/interrupted/unavailable actions and conflicting demands documented (`English.json` pauses/terminations, **live `Test3` Halt Research** refund & regression math, `InteractOption` single-recruiter & task replacement, Xu Shu reassignment `Xuchang → Luoyang`, `Dong Zhao` pulled off `Economy` while keeping `Governor`).
- [x] Separates household vs faction, recruitment vs sponsorship vs internal transfer, host vs owner, work vs credit, and native learning vs AI interpretation.
- [x] Trigger, opportunity window and competing commitments identified; best case (`D1`) separates event, receipt, recognition and response with unknowns preserved; rewind behavior audited in `SessionService.kt`.
- [x] Three viewer accounts distinguish public facts from private experience; capture/rewind table flags unsupported conclusions, duplicate risks and literal-dash semantics.
- [x] Open questions mapped to the exact Phase 0B decision they affect and handed off to `0A.5`, `0A.6` and `0B`.
