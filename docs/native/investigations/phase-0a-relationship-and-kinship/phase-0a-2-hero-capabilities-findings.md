# Phase 0A.2 — Hero capabilities and native effectiveness findings

[Roadmap](README.md) · [Capabilities plan](phase-0a-2-hero-capabilities.md) · [Next · Governance audit](phase-0a-3-governance-and-authority-findings.md)

**Status — architecture handoff with open measurements.** Build `27142855` (`GameAssembly.dll` SHA-256 `64AFC297D98AD6B8D8C1909A529395E921B6F9AC4D94C23EAEDD04B7AD1B64D8`), release `1.1.1`. Companion to [phase-0a-2-hero-capabilities.md](phase-0a-2-hero-capabilities.md) (`C1–C12`).

Sources include the installed catalogues, bridge code, prior ISIL inspection and the Steam observations below. The transient ISIL was removed. Treat method-body claims as build-specific static findings. Live panels show values and labels. Only matched controls can isolate the cause of a change.

## 1. Reference Catalogue Hashes

| Catalogue | Rows | SHA-256 |
|---|---:|---|
| `Hero.json` | 1,294 | `8037c8937945dcf0de1d7b3a133a2daeacf2b09a3c3ec44ab26df0810b8ce42d` |
| `GameStoryHero.json` | 29,762 | `8d2bc5bddb2df41b94ba49ef8b23106dd106926c7735883cb8bd5c97e60eb1c8` |
| `HeroTitle.json` | 303 | `f0b9668b52faf7b4717350bcef5200009457f4393a8f8d93e67f36259bfb56d5` |
| `OfficialTitle.json` | 101 | `a14952dbf8e21fec506a4337d49c2555452274fd4fb6aa596837737c7c23e96b` |
| `OfficialRank.json` | 9 | `d81f9eb8f32b94cb23e785601622e7d70dcc00ca7a4e1fcfaa838ee1bdb20489` |
| `Strategy.json` | 174 | `a6e1e9f653ee21f5b1efa894ca98ab5600dc0b448b31808042629f8578c7f0c0` |
| `HeroWarSoul.json` | 76 | `94845a3b2532eb9fbc84f0cc99e425490c5f4315be2b89028e67de7b50515819` |
| `HeroBattleSoul.json` | 306 | `0b741ddff736c80cbc4d0b9a4873cf99363197d300a3692457bd4f3798e07ed1` |
| `HeroDebateSoul.json` | 107 | `4d0ad4dc9c65b499c296a9d027b991cb9bb955f933ed33b2b52ef31b81923d0e` |
| `SoulLevel.json` | 11 | `f36af8a6df623038aa7a28194480952565338265e794774280cdfb67f0665756` |
| `Equipment.json` | 646 | `9bec806ecd326d26e3a795bb3f2d6dd52c279c45af56a4dc859425d3f7896d06` |
| `Technology.json` | 62 | `8494294541de597e25ca80ffe3d862abd1c3e3728ff4a654d0675141571e400c` |
| `Ci_City.json` | 76 | `e4ff38ee02b2d5fc4d299b87c5483a1e17238cdc444229befdfd667764097508` |
| `GameStoryCity.json` | 1,748 | `d2917ee31e7a91c2fecb42758f9b83b874706f28a46563d2e9fb5c972aebaac0` |
| `GentryInfo.json` | 150 | `7b5713131586871a548e9fa1fc3b8bcc18bf5f3ae193349b9f89b6b3c5426b55` |

## 2. C1 — Source Ownership & `S10102` (Guandu) Join Audit

- **`Hero.json`:** 1,294 unique rows, **0 duplicates**, **0 blank names**, all IDs prefixed `WJ`. Array lengths are uniform across all 1,294 rows when split on `/`: `professions` = `24`, `weaponMaster` = `8`, `attribute2` = `6`.
- **`GameStoryHero.json` join key is `storyID`** (not `storyId`). `S10102` has **1,294 rows, 0 duplicates, 0 IDs missing from `Hero.json`**.
- **Changed nonempty `S10102` values vs `Hero.json`:** `reputation` (855), `city` (509), `rank` (403), `state` (377), `loyalty` (351), `power` (317), `debateSoulPoint` (141), `warSoulPoint` (126), `battleSoulPoint` (81), `strategy2` (40), `weaponMaster` (29), `evaluate` (17), `professions` (13), `title` (11). Core attributes are rarely overridden (`rule` 1, `force` 3, `wise` 1, `politics` 3, `charm` 3, `will` 2); `attribute2`, `strategy`, `battleSoul`, `debateSoul`, and `injury` have **0** changed nonempty values.
- **Target hero `S10102` overrides:**
  - `荀彧 (Xun Yu)` (`WJ10082`): `title '' → 39` (`尚书令` Secretary General), `rank 9 → 4`, `power '' → WJ10001`, `city CS1013 → CS1028` (Luoyang), `loyalty 0 → 100`, `reputation 15250 → 23000`.
  - `曹操 (Cao Cao)` (`WJ10001`): `title '' → 8` (`司空` Chief Minister), `rank 5 → 1`, `city CS1023 → CS1026` (Xuchang), `horse WP29004 → WP29005`, `reputation 6400 → 38650`.
  - `徐庶 (Xu Shu)` (`WJ10111`): `state 0 → 2`, `reputation 1550 → 1300` (remains free, `power=''`, `city=CS1026`).
  - `郭嘉 (Guo Jia)` (`WJ10009`): `rank 9 → 5`, `city CS1023 → CS1026`, `loyalty 0 → 120`, `reputation 2750 → 11800`.
  - `程昱 (Cheng Yu)` (`WJ10083`): `rank 9 → 5`, `power '' → WJ10001`, `city CS1023 → CS1021`, `loyalty 0 → 120`, `reputation 5350 → 12250`.

### Empty scenario values

Join by hero ID within `S10102` and compare raw strings before applying any fallback. The counts above exclude changes to empty strings. A blank could clear a value or trigger inheritance. Verify initialization per field before selecting a default.

| Field | Changed to nonempty | Changed to empty | All differences |
|---|---:|---:|---:|
| power | 317 | 161 | 478 |
| strategy2 | 40 | 10 | 50 |
| title | 11 | 40 | 51 |
| strategy | 0 | 1 | 1 |
| battleSoul | 0 | 2 | 2 |
| debateSoul | 0 | 3 | 3 |

For example, `WJ1049015` has epithet `1001715` in the hero catalogue and an empty scenario entry. Keep the provenance of both until the initialized hero is observed.

## 3. C2 — Six Effective Attribute Getters (ISIL, Build `27142855`)

All 6 getters live on `COAEICEFHJA` and share the exact same pipeline (inspected in `UI_HeroInfoUI.DLGGJOOJJLC` / `HBPEBPCDDGI` / `EFCGNGNIEOH`):

| UI | `Hero.json` | Array idx | `COAEICEFHJA` getter | State offset | Note |
|---|---|---:|---|---|---|
| LEA | `rule` | 0 | `OELHLPGOJDB()` | `[state+0x48][0]` | Wrapped as `Leadership()` in `NativeHeroBindings.cs` |
| STR | `force` | 1 | `EIPKAPIIAPA()` | `[state+0x48][1]` | Not wrapped |
| INT | `wise` | 2 | `HHGJLBJJKJD()` | `[state+0x48][2]` | Not wrapped |
| POL | `politics` | 3 | `FEELPLMDOPP()` | `[state+0x48][3]` | Not wrapped |
| CHA | `charm` | 4 | `DPBOMEKBFCD()` | `[state+0x48][4]` | Wrapped as `SocialPlayerStat()` in `NativeHeroBindings.cs` |
| DET | `will` | 5 | `GIPOLOGDFCP()` | `[state+0x48][5]` | Not wrapped |

- **Child scaling (`[hero+0x8C] <= 1 && [state+0x30] == 0`):** calls `COAEICEFHJA.EAGGGBAHFIF(base)` which scales down by age (`1–4`, `5–9`, `10–15`, clamped to min `1`; full value at age `>= 16`).
- **Adult / serving path:** reads base `[state+0x48][idx]`, sums `item.attribute[idx]` (`[item+0x60]`) across equipped items in `[state+0x108]` (`OOAOLFDEOIM+0x40`), then if `COAEICEFHJA.GIFLKIBFENB(false) < 0.99f` (`0x18546DC78`), multiplies by that health/injury factor and truncates (`cvttss2si`).

### C3 — Talent and learning

Xun Yu's six catalogue talent fields (`ruleTalent`, `forceTalent`, `wiseTalent`, `politicsTalent`, `charmTalent`, `willTalent`) match the profile values 6, 1, 15, 17, 14 and 14. The Talent tooltip describes growth speed. Current attributes, trained gains, effective values, talent and EXP answer different questions. A visible bar supplies no precise EXP value. These runs did not establish training rates, caps, mutability or inheritance. Observe development alongside future duties when it informs assignment or learning.

### C4 — Proficiency

The 24 `professions` positions correspond in count to the Abilities grid. The UI distinguishes discipline proficiency from weapon mastery, named strategies and action ratings. Xun Yu shows Research proficiency while Other displays a dash. Slot identity, level encoding, unlocks and growth need independent confirmation before mapping a raw position to a named skill. Record a change only when comparable observations bracket it. A successful duty can support a memory even when no proficiency change is known.

## 4. C5 — Epithets (`HeroTitle.json`) & Activation Predicates

- `Hero.json` `strategy` stores **epithet IDs** (`;`-delimited; 646 blank, 79 multi-epithet in `Hero.json`), whereas `title` stores the **0-based `OfficialTitle.json` index**. `HeroTitle.json` `level` values in the catalogue are `1..4` (Xun Yu's `1002108` `王佐之才` / King's Advisor has raw `level='3'`).
- **Catalogue controls.** Effect descriptions below are candidate grants or modifiers. A reference alone cannot establish ownership or activation.
  - `荀彧 (Xun Yu)` (`1002108` `王佐之才` / King's Advisor): `effect = '1/1/1000108/20;7/1/1003505/80;52/0//12;1/0/1000209/0'`. The two type-1 references match Kingmaker Talent and Talent Selection+ in `101140`. The tooltip describes +12% debate defense and reduced capture chance. Type 7 references `1003505`, but Prodigious Aide is absent from the six displayed strategies. Its consumer remains unresolved.
  - `徐庶 (Xu Shu)` (`1010515` `忠孝缄谋` / Loyal and Filial, Silent Counsel): `effect = '1/1/1004801/2;51/0//12;45/0//12;21/0//10'` — grants `1004801` (`求贤若渴[大]` / Seek Talents III, +45% recruitment & free-officer join chance), `+12%` debate attack, `+12%` squad move speed, `+10%` Order. **Control warning:** Xu Shu has a built-in `+10%` Order and recruitment bonus when not Free.
  - `郭嘉 (Guo Jia)` (`1001105` `奇佐之才` / Brilliant Strategist): `effect = '1/1/1003505/20;7/1/1003505/80;53/0//15;45/0//20'` — both type 1 and type 7 reference Prodigious Aide. Only the type-1 occurrence supplies a candidate grant here. Preserve reference, grant, ownership, availability and activation separately.
  - `曹操 (Cao Cao)` (`1000102` `超世之杰` / Peerless Hero + `1002601` `青州兵统领` / Qing Province Infantry Commander): active faction-wide ruler buffs (`effect` includes `2/2//10`, `3/2//10`, `7/2//100`, etc.) **plus** `strategy2` `1000901` (`Debase Currency`), `1003315` (`Empty Fort Stratagem`), `1000105` (`Profitable Ways III`), `1010701` (`Forced March III`), `1002515` (`Sow Discord [Supreme]`).
- **Reported activation rules (`COAEICEFHJA.HHCPIGPKMLJ` → `DPHJADNEOCI.NNBMLLMCJDL`):**
  Iterates `[state+0x78]` (`epithet` list), looks up `OOAOLFDEOIM+0x1A8` (`HeroTitle` table), and keeps each effect entry where `[effect+0x14]` satisfies:
  - `0` → always active
  - `1` → `hero.faction != ""` (not Free)
  - `2` → `hero.faction == hero.rulerId` (is ruler)
  - `3` → `hero.faction != "" && hero.faction != hero.rulerId` (serving non-ruler)
  - `4` → `COAEICEFHJA.OGPNCGEKHCC()` (`ruler || MJIEKDJFMLI() || CCDLLALKHMC()`)
- **Note on `[Mod]` alias:** `1000209` (`人才选拔[改]` / `Talent Selection+`) is a **vanilla** row in `Strategy.json` (not an external mod); `English.json` / `HeroTitle.json` `descriptionEn` translates `[改]` ("revised/enhanced") as `[Mod]`.

## 5. C6 — Probe Strategies & `S10102` Other-Holder Conflicts (controls for 0A.3)

| Strategy | ID | Raw `level` | `instant` | `coolTime` | `start/durCost` | `perm` | `effect` | Other holders in **Cao Cao's `S10102` faction (`WJ10001`)** |
|---|---|---:|---:|---:|---:|---:|---|---|
| Agriculture Focus III (`强化农业[大]`) | `1002205` | 2 | 0 | 0 | 20 / 20 | 1 | `3/0/1/20//` | **6 others:** `夏侯惇 (Xiahou Dun)`, `王朗 (Wang Lang)`, `董昭 (Dong Zhao)`, `陈矫 (Chen Jiao)`, `赵俨 (Zhao Yan)`, `羊秘 (Yang Mi)` |
| Commerce Focus III (`强化商业[大]`) | `1001505` | 2 | 0 | 0 | 20 / 20 | 1 | `2/0/1/20//` | **4 others:** `曹璇 (Cao Xuan)`, `荀翎 (Xun Ling)`, `曹彪 (Cao Biao)`, `卫兹 (Wei Zi)` |
| Care for People III (`体恤民情[大]`) | `1000805` | 2 | 0 | 0 | 20 / 20 | 1 | `29/0/0/25//` | **1 other:** `卞氏 (Bian Shi)` (`CS1026`) |
| Promote Frugality III (`崇尚节俭[大]`) | `1009701` | 2 | 0 | 0 | 20 / 20 | 0 | `27/0/1/-30//` | **1 other:** `夏侯惇 (Xiahou Dun)` (`CS1028`) |
| Kingmaker Talent (`王佐之才`) | `1000108` | 3 | 0 | 0 | 10 / 10 | 0 | `2/0/1/5//;12/0/1/5//;19/0/1/-5//;22/0/1/-5//` | **0 others** (only `Xun Yu` via ep `1002108`) |
| Talent Selection+ (`人才选拔[改]`) | `1000209` | 3 | 1 | 180 | 200 / 0 | 0 | `42/0/1/30//` | **3 others:** `刘备 (Liu Bei)` ep `1000601`, `毛玠 (Mao Jie)` ep `1007015`, `陈群 (Chen Qun)` `s2` |
| Talent Selection (`人才选拔`) | `1000109` | 2 | 1 | 360 | 300 / 0 | 0 | `42/0/1/30//` | **3 others:** `荀攸 (Xun You)`, `董昭 (Dong Zhao)`, `刘晔 (Liu Ye)` (all via epithets) |
| Prodigious Aide (`奇佐之才`) | `1003505` | 3 | — | — | — | — | `5/0/1/5//;0/0/1/5//;23/0/1/5//;19/0/1/-5//;22/0/1/-5//` | **1 candidate type-1 source:** `郭嘉 (Guo Jia)` ep `1001105` |

- **Takeaway for 0A.3:** Removing or dismissing `Xun Yu` does **not** guarantee `Agriculture Focus III`, `Commerce Focus III`, `Care for People III`, `Promote Frugality III`, or `Talent Selection+` are absent from Cao Cao's faction. Record active strategies on the Strategy screen before attributing any G2/G5/G7 delta.
- `Talent Selection+` (`1000209`) and `Talent Selection` (`1000109`) are the **only** two `Strategy.json` rows with effect type `42/` (`instant=1`, differing in `coolTime` 180 vs 360 and `startCost` 200 vs 300).

## 6. C7 & C9 — Souls, Mastery & Equipment Baseline

- **`SoulLevel.json` (11 rows, `index` 0..10):**
  - `index=4` (`soulExp=4000`): `battleDrawNum=2`, `battleAPRecovery=4`, `debateDrawNum=3`, `debateAPRecovery=4` — matches `Xun Yu`'s `warSoulPoint=4000` (Defense Command `S1000705`, Realm 4).
  - `index=6` (`soulExp=8000`): `battleDrawNum=3`, `battleAPRecovery=6`, `debateDrawNum=4`, `debateAPRecovery=6` — **exact match** to the screenshot baseline (`Cards Drawn 3` / `4`, `AP 6/12`). Note `Hero.json` starts Xun Yu at `battleSoulPoint=3000` (`1001805` Endless Ploys) and `debateSoulPoint=9000` (`debateSoul=''`), while the later screenshot shows Realm 6 and `1001905` (`三寸不烂` / Glib Tongue). The timing and cause of these differences are unknown.
- **Xun Yu's baseline equipment (`Equipment.json`):**
  - Weapon `WP1007402` (`学者竹简` / Scholar's Bamboo Slip, `equipType=0`, `detailType=5`): `atk=6, hp=320, mp=480`, `attribute=0/0/0/0/0/0`, `aryEffectStr=""`.
  - Armor `WP1016905` (`谋侍长衣` / Advisor's Robe, `equipType=1`, `detailType=0`): `def=7, mp=1250`, `attribute=0/0/0/0/0/0`, `aryEffectStr=""`.
  - Helmet `WP1025605` (`纶巾` / Silk Turban, `equipType=4`, `detailType=2`): `def=5, mp=800`, `attribute=0/0/0/0/0/0`, `aryEffectStr=""`.
  - **Combat Defense reconciliation:** base `force` (`24`) + armor `def` (`7`) + helmet `def` (`5`) = **`36`** (exact match to screenshot Combat Defense `36`).
  - Across `Hero.json`: all 1,294 rows have `weapon` & `armor`; `helmet=1259`, `horse=223`, `shield=53`, `treasure=6`.

## 7. C8 — `Other` Panel Getters & **Why `Research` Shows `—`**

`UI_HeroInfoUI.BEGKECGNMEI()` (and variants `BHKOMBMEMOC` / `GFOONMBNHPF`) renders the `Other` panel:

- **Research display in the traced method.** Slot `14` (`[rbx+928][14]`) in `UI_HeroInfoUI.BEGKECGNMEI()` unconditionally assigns the literal string **`"-"`** — there is no technology-selection check, proficiency check, or getter call behind that cell.
- **Reported getter mapping:** `ICJGKAFMGGF` (Commerce), `GDFDCMJLFKA` (Agriculture), `BOCDLLNEMKB` (Construction), `HPCMNOCDPJN` / `OJIPFJBPDIM` (Order), `IFLLGHIKLCI` (Inspection), `LENBPJEACGJ` (Explore), `CCJJEAPCIJC` (Conscript), `FDIHFMIKMHB` (Drill), `MPMDPIDHDFA` (Fortification), `BJBNMAJKGGG` (Recruit), `PKONJNOCFPN` (Diplomacy), `HCBEJENCMGL(0/2/1)` / `DAOFPHDHCMB` (the three schemes: Subvert / Assassinate / Rescue — verify exact enum order if needed).
- **Important:** `ICJGKAFMGGF` (Commerce) and `GDFDCMJLFKA` (Agriculture) **already apply** active epithet bonuses, `OfficialTitle` flat bonus (`[title+0x38]`), faction strategy multiplier (`GCABJCKPBLL.IKFCIHIDICJ`), and player strategy multiplier (`FDJBDOAONLG.IKFCIHIDICJ`). Do **not** reapply those bonuses on top of the displayed `Other` score.

## 8. C11 — Reported Modifier Pipeline & `Promote Frugality III` Salary Scope

1. **Epithet layer (`COAEICEFHJA.AFBCCKPGMJE`):** sums all matching active epithet percentages (`[effect+0x10] == code`) **additively**, then computes `value = (int)(value * (100 + sum) * 0.01f)` (`0x18546DC48 = 0.01f`, truncated).
2. **`OfficialTitle` flat bonus:** added before strategy multipliers (`[title+0x38]`, e.g. in `ICJGKAFMGGF` / `GDFDCMJLFKA`).
3. **Faction strategy layer (`GCABJCKPBLL.IKFCIHIDICJ`):** computes `value = (int)(value * (1.0f + JIPNKFNDGJD(code, city)))` (`0x18546DB98 = 1.0f`).
4. **Player strategy layer (`FDJBDOAONLG.IKFCIHIDICJ`):** skipped if `player.MCPHOOCJLOC()` returns true; otherwise computes `value = (int)(value * (1.0f + FDJBDOAONLG.JIPNKFNDGJD(code, city)))`.
   - **Verified additive within bucket (`FDJBDOAONLG.JIPNKFNDGJD`, all 26 cases):** starts from `global_bucket[offset]` (`FDJBDOAONLG + 0x408`); if `city != null && city.id == player.currentCityId`, **adds** `city_bucket[offset]` (`FDJBDOAONLG + 0x410`).
   - Across layers (`epithet → faction strategy → player strategy`), multipliers chain **multiplicatively with `cvttss2si` truncation at each step**.
5. **Salary (`COAEICEFHJA.KELFAILAIND`) vs Title Income (`COAEICEFHJA.FBNIBCKKMJH`) — G5 refined:**
   - `KELFAILAIND()` (Rank salary, shown on Profile) has a reported service guard. Verify its polarity for free and captive heroes before relying on a zero. Reads `OfficialRank.json[rank - 1]` (or ruler override `LAOCCPECILG+0xA4`). **Applies `Promote Frugality III` (code `27`)** via **both** `GCABJCKPBLL.IKFCIHIDICJ` and `FDJBDOAONLG.IKFCIHIDICJ`.
   - `FBNIBCKKMJH()` (Title income, e.g., `2000` for Secretary General) reads `OfficialTitle.json[title]` (`[title+0x50]`) and **never calls `IKFCIHIDICJ(..., 27)`** — `Promote Frugality III` (`-30%`) does **not** reduce Title income.
   - **Both** `KELFAILAIND()` and `FBNIBCKKMJH()` apply player-faction difficulty scaling: **`0.75×` on difficulty 3** (`0x1854714F8`) and **`0.5×` on difficulty 4** (`0x18546DC88`).

## 9. C12 — Bridge Capture Audit (`GameMetadataReader.cs`, `HeroInterop.cs`, `NativeHeroBindings.cs`)

- **Six attributes:** `GameMetadataReader.ParseHero` reads static `Hero.json` baseline (`rule`/`force`/`wise`/`politics`/`charm`/`will`, defaulting to `50` on missing/invalid values). It never reads `GameStoryHero.json` overrides, equipment bonuses, age scaling, injury penalties, or trained growth. `HeroInterop.Snapshot` prefers `baseline?.Stats` and falls back to `new HeroStats(Leadership: hero.Leadership())` only when absent (generated/custom heroes) — losing STR/INT/POL/CHA/DET on generated heroes.
- **Misleading wrapper name:** `NativeHeroBindings.SocialPlayerStat()` wraps `DPBOMEKBFCD()`, which is actually the **effective `charm` (CHA) getter**.
- **Not captured at all:** `professions`, `weaponMaster`, `strategy` (epithets), `strategy2`, `warSoul`/`battleSoul`/`debateSoul` (+ points), `equipment` slots, `OfficialTitle`/`OfficialRank`, `evaluate` (Alignment), `reputation` (Renown), and all `Other`/Combat/Debate panel ratings.
- **Captured live:** `Merit` (`BEJNOOICAJO(false)` — verified real Merit), `Age` (`OEGMGBBFGDB(false)`), `Traits`, `FactionId`, `CityId`, `DeceasedHeroIds`.

## 10. Phase 0B Capture Recommendation

- **Versioned static catalogues (do not resend per tick):** `Hero.json`, `GameStoryHero.json`, `HeroTitle.json`, `Strategy.json`, `OfficialRank.json`, `OfficialTitle.json`, `Equipment.json`, `Hero*Soul.json`, `SoulLevel.json`, `Technology.json`.
- **Delta/event-driven runtime state:** base and trained values where distinguishable, talent, attribute EXP, proficiency progress and six effective attributes (when changed or on generated heroes), `professions`, equipped item IDs, active epithet/strategy IDs + cooldowns, `OfficialRank`/`OfficialTitle` indices, `soul` selections & points.
- **Contextual / on-demand reads (for planner prompts):** `Other`-tab duty ratings (Commerce and Agriculture have traced modifiers. Check each other rating separately and avoid duplicate bonuses) and Combat/Debate ratings.
- **Outcome events:** actual duty output, gross Merit before sharing, net credits, EXP gains, and payroll debit/receipt.

## 11. Real-Steam Spot-Checks (`0a2-0/run1`, `gameDay 74569 → 74631`)

Evidence archived outside git at `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a2-0\run1\` (`Test1/`, `Test2/`, `LogOutput.log`). Both runs reloaded `Slot 11` (`gameDay=74569`, `S10102` Guandu) and advanced 62 days to `gameDay=74631`.

### Check 1 — Baselines, Epithet/Strategy Display Levels & `Debate` Modifiers (`C5/C6/C10`)
- **Active faction strategies in the earlier reference (`Test1 101007`):** Only `Peerless Hero` (`Default`) was ongoing; `Effect Preview` listed `Conscription Effect+20%`, **`Agriculture Management Effect+20%`**, and `Supply Income+10%`. Strategy Points: `874 (+151/Mo)`.
- **`Talent Selection+` (`1000209`) UI (`Test1 101007`):** Confirmed `Timing: Instant`, `Activation Cost: 200Point`, `Cooldown: 180Day`, description `"Spend 1 month to recruit..."`.
- **Displayed level equals raw + 1 in these examples (`Test1 101115`, `101140`):** `King's Advisor` (`HeroTitle 1002108`, raw `level='3'`) displays **Level `4`**. `Strategy` list displays raw `2 → 3` (`Agriculture Focus III`, `Commerce Focus III`, `Care for People III`, `Promote Frugality III`) and raw `3 → 4` (`Kingmaker Talent`, `Talent Selection+`).
- **Debate readings consistent with the described bonuses (`Test1 101126`, `101314`):**
  - `荀彧 (Xun Yu)`: `INT 95 × 1.12 = 106.4` → **`Debate Defense 106`** (exact).
  - `徐庶 (Xu Shu)`: `INT 93 × 1.12 = 104.16` → **`Debate Attack 104`** (exact).
- **`Research` cell:** Confirmed **`-`** on both `Xun Yu` and `Xu Shu` (`Test1 101126`, `101314`).
- **`Viceroy District`:** `Xun Yu` (dismissed) displayed `Cao Cao`; `Xu Shu` (retained) displayed `-` (`Test1 101124`, `101250`).

### Check 2 — Agriculture ratings and career totals (`C8/C11`)
Paused `Slot 11` (`B0`, `gameDay=74569`) baseline for `曹操 (Cao Cao)` (`CaoCao_Slot11_B0.jpg`): **`Merit 35,502` / `Quarterly 424` / `Renown 63,765`**.

| Run | `sessionEpoch` | `gameDay` | Hero | Retainer? | Ongoing Strategies | `Agriculture` Rating | Earner `Merit` / `Qtr` / `Renown` Δ | `Cao Cao` `Merit` / `Qtr` / `Renown` (vs `B0`) |
|---|---|---|---|---|---|---:|---|---|
| Run A | `1798514297584` | `74569 → 74631` | `徐庶 (Xu Shu)` | Yes (`-`) | `Peerless Hero` (`+20%`) | `120 → 120` | `+136` (`0→136`) / `+136` / `+45` | `35750` / `674` / `63847` (**`+248` / `+250` / `+82`**) |
| Run B | `1798514666443` | `74569 → 74631` | `荀彧 (Xun Yu)` | No (`Cao Cao`) | `Peerless Hero` (`+20%`) + `Agriculture Focus III` (`+20%`) | **`170 → 198`** (`+28`) | `+230` (`12239→12469`) / `+230` / `+77` | `35730` / `654` / `63841` (**`+228` / `+230` / `+76`**) |
| **A − B** | — | — | Retainer vs dismissed | — | — | — | — | **`+20` / `+20` / `+6`** |

**Timing and attribution.** Test1 screenshots at 10:10–10:13 precede the first logged day 74569 observation at 10:16:36. The first Agriculture readings in the table are earlier references. The Cao Cao portrait is the recorded Slot 11 baseline. The log confirms both 62-day windows and an intervening short reload. A common start day does not hold other world activity fixed.

- **C11.** Test2 `102442` shows Peerless Hero and Agriculture Focus III with two +20% entries, 854 Strategy Points and +132/month. Test1 `101126` shows Agriculture 170 while Xun Yu was moving on the World Map. Test2 `102705` shows 198 in Luoyang on Economy duty. At an assumed base of 142, truncating 1.20× and 1.40× yields 170 and 198. The panel's Commerce 142 does not establish that base for Agriculture. These readings agree with the additive explanation. The duty, location and time also changed. Actual agricultural output was not measured.
- **G7.** Cao Cao gained 20 more Merit, 20 more Quarterly Merit and 6 more Renown in A. The earner, strategy and duty rating differed. If 136 were entirely the retained 80% of one award, gross Merit would be 170 and 34 would transfer before further scaling. The difference between 34 and 20 remains unexplained. Neither a household deduction nor a difficulty adjustment can be isolated from these totals.


## 12. Handoff limits

**C7, C9 and C10.** The samples support distinguishing mastery, equipment, current condition, debate, combat and aggregate prowess. Matching arithmetic at one snapshot cannot isolate a bonus, establish the cause of a realm change or show that action point pools are shared. Keep native ratings with their context and preserve unavailable values.


The architecture can distinguish observed capabilities, grants, active effects and outcomes now. Talent Selection+ execution, payroll, district edits and council outcomes remain unobserved in this series. Leave detailed rates and formulas to the native game unless a decision depends on them.

**C12 persistence.** The log shows restores from days 74583, 74631 and 74574 to 74569. Session rewind is observed. No matched reload establishes restored EXP, proficiency, gear, grants, strategy activation, cooldowns or derived scores. Compare changed state after restoration with a direct earlier load when those fields enter capture. Server replay cannot verify fields absent from the wire.
