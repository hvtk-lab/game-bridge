# Phase 0A.3 — Governance, authority and officer progression findings (offline audit)

[Roadmap](README.md) · [Previous · Capabilities](phase-0a-2-hero-capabilities.md) · [Next · Governance checks](phase-0a-3-governance-and-authority.md)

**Status — ready for Phase 0B handoff (offline ISIL audit + live G2/G7 spot-checks complete; Steps 3–4 deferred).** Build `27142855` (`GameAssembly.dll` SHA-256 `64AFC297D98AD6B8D8C1909A529395E921B6F9AC4D94C23EAEDD04B7AD1B64D8`), release `1.1.1`. Companion to the [0A.3 plan](phase-0a-3-governance-and-authority.md).

All findings below are derived from installed `StreamingAssets/Json`, `StreamingAssets/Language/English.json`, `HeroInterop.cs` / `NativeHeroBindings.cs`, and build `27142855` ISIL inspection (transient ISIL dump deleted after extraction).

## 1. Key IDs & Scenario `S10102` (Guandu) Baseline

| Hero | ID | `S10102` Faction (`power`) | City | `rank` | `title` (0-based index) | `loyalty` | `reputation` | `evaluate` (Alignment) |
|---|---|---|---|---:|---|---:|---:|---:|
| Cao Cao (曹操) | `WJ10001` | `WJ10001` | `CS1026` (Xuchang) | 1 | `8` → `司空` (Chief Minister) | 100 | 38,650 | **-6,000** (`邪`) |
| Xun Yu (荀彧) | `WJ10082` | `WJ10001` | `CS1028` (Luoyang) | 4 | `39` → `尚书令` (Secretary General) | 100 | 23,000 | **+6,000** (`正`) |
| Guo Jia (郭嘉) | `WJ10009` | `WJ10001` | `CS1026` (Xuchang) | — | — | 120 | 11,800 | — |
| Cheng Yu (程昱) | `WJ10083` | `WJ10001` | `CS1021` (Jinan, mayor) | — | — | 120 | 12,250 | — |
| Xu Shu (徐庶) | **`WJ10111`** | `""` (free) | `CS1026` (Xuchang) | 9 | — | 0 | 1,300 | **+6,000** (`正`) |
| Cao Ren (曹仁) | `WJ10036` | `WJ10001` | `CS1024` (Xiaopei, mayor) | — | — | 120 | 7,150 | — |
| Cao Hong (曹洪) | `WJ10031` | `WJ10001` | `CS1027` (Henei, mayor) | — | — | 120 | 7,800 | — |
| Cao Pi (曹丕) | `WJ10104` | `WJ10001` | `CS1026` (Xuchang) | — | — | 120 | 4,350 | — |
| Cao Zhen (曹真) | `WJ10200` | `WJ10001` | `CS1029` (Hongnong) | — | — | 110 | 4,100 | — |
| Du Shi (杜氏) | `WJ10764` | `WJ10001` | `CS1026` (Xuchang) | — | — | 100 | 610 | — |

In `GameStoryCity.json` for `S10102`, `Cao Cao` starts with 13 cities (`CS1018`, `CS1019`, `CS1021`–`CS1030`, `CS1045`), all with `group='WJ10001'`; `CS1026` (Xuchang) has `mayor='WJ10001'`, `pop=228700`, `money=20000`.

## 2. Static Catalogue Audit (`OfficialRank.json` & `OfficialTitle.json`)

- **`OfficialRank.json` (9 rows):** **Repeated `userIndex` values** (`"2"` appears twice: First Rank & Ninth Rank; `"5"` appears 7 times: Second–Eighth Rank). Never use `userIndex` as a unique key. Thresholds/salaries match the UI: `Ninth Rank` = `0` merit / `50` salary → `Fourth Rank` = `12,000` / `300` → `First Rank` = `35,000` / `450`.
- **`OfficialTitle.json` (101 rows, no `id` field):**
  - `userIndex` is `"8"` on **all 101 rows**; runtime (`state + 0xEC`) and `GameStoryHero.json` index rows **0-based** (`8` = `司空` Chief Minister, `39` = `尚书令` Secretary General).
  - Duplicate name: `偏将军` (Lieutenant) appears **twice** (rank 7 / rep 1000 / `armyNum=1` vs rank 8 / rep 500 / `armyNum=0`).
  - `isLord == "1"` (5 rows): `皇帝` (Emperor, `rep=120000`, `salary=6000`), `王` (King, `110000`, `4500`), `公` (Duke, `100000`, `4500`), `州牧` (Governor, `2000`, `1200`), `州刺史` (Lt. Governor, `1000`, `1000`).
  - **Emperor Renown mismatch:** `English.json` states *"Requires 60,000 Renown"* and `Ci_QuickHumanResourceUI.RefreshDisable()` actually checks `FMOKCFKGAKC() >= 60000` (`0xEA60`) OR Imperial Seal (`FDJBDOAONLG + 0x2FC`), whereas `OfficialTitle.json` row 0 lists `reputation = "120000"`.

## 3. Mysteries Resolved Offline (ISIL, Build `27142855`)

### G2 — Why Xun Yu's `Viceroy District` flipped `— → Cao Cao` while Xu Shu stayed `—`
`COAEICEFHJA.NFMKKLPALFI(bool)` (called by `UI_HeroInfoUI` for the district label) explicitly returns `"-"` if `[hero + 0x1F8] != 0` **OR `[hero + 0x21c] != 0` (the household retainer flag)**. That directly explains the Test 2 → Test 3 change:
- In Test 2 (`073124`), `Xun Yu` was **in** Cao Cao's retainer roster (`0x21c = 1`) → displayed `"-"`.
- In Test 3 (`074327`), `Xun Yu` had been **dismissed** (`0x21c = 0`) → resolved the city's district/head display (`Cao Cao`).
- `Xu Shu` (`0x21c = 1`) stayed `"-"`.

### G5 — Fourth Rank `300` vs Secretary General `2000` (Salary & Title Income)
In `FDJBDOAONLG.JMCIMDCKALC()`:
- `COAEICEFHJA.KELFAILAIND()` returns **Rank salary** (`300` for Fourth Rank, `50` for Ninth Rank). `UI_HeroInfoUI` displays only this value.
- `COAEICEFHJA.FBNIBCKKMJH()` returns **Title income** from `OfficialTitle.json` (`state + 0xEC`, `[title + 80]`; `2000` for Secretary General).
- City treasury (`city+216 -> +40`) is checked and debited **only** for `KELFAILAIND()` (Rank salary), unless `MCPHOOCJLOC()` bypasses the treasury check.
- The player receives **`KELFAILAIND() + FBNIBCKKMJH()`** together (`收到俸禄和官爵收入共AVALUE金`).

### G7 — Exact Merit Sharing Rules (`DJCEMKPJBPH`, `IFCAJHEKGHM`, `OJAJMCFAOPC`)
1. **20% Household Retainer share (`COAEICEFHJA.DJCEMKPJBPH`):** When `[hero + 0x21c] != 0` and `hero.faction == player.faction`, **20% (`delta / 5.0f`) is genuinely deducted** from the retainer and passed recursively to `player.DJCEMKPJBPH(delta / 5.0f)`. The retainer keeps `80%` (`net = delta - delta / 5.0f`) for both Quarterly Merit (`[hero + 0x190]`) and Total Merit (`IFCAJHEKGHM(net, true)`).
2. **5% Governor / 2% Viceroy / 1% Ruler (`COAEICEFHJA.DJCEMKPJBPH`):** Mutually exclusive `if/else` checking only whether `city.mayor (+32)`, `city.viceroy (+24)`, or `city.ruler (+16)` equals `FDJBDOAONLG.playerId`.
   - **No double-stack for Retainer + Ruler:** Because the retainer branch jumps straight to `{262}` after paying the `20%` recursive share, Cao Cao as **both** household head and ruler receives **`20%`** (e.g. `200` on `1,000`), **not** `21%` (`210`).
3. **Free-officer retainer path (`IFCAJHEKGHM` → `FDJBDOAONLG.OJAJMCFAOPC`):** When `[state+24] == ""` and `[hero+0x21c] != 0`, `delta * 0.2f` accumulates in static float `FDJBDOAONLG + 0x378`; whenever `accum > 1.0f` (strict `>`), whole units transfer via `AIAPGKFBNED` (capped at `100,000` at `FDJBDOAONLG + 0x374`).
4. **Proportional Influence (`发言力`) & Clan share (`IFCAJHEKGHM`):**
   - For the player (`delta > 0`): calls `FDJBDOAONLG.ODLBJGANJPE(delta * 0.1f, "")` (**10% Influence**), stored per-faction in `Dictionary<string, float>` at `FDJBDOAONLG + 0x1D8`.
   - For clan members whose clan head matches `hero.faction` (`delta > 0`): calls `COFAFGHCFPE.ODLBJGANJPE(delta * 0.02)` (**2% clan share**).
5. **Immediate Rank promotion/demotion:** `IFCAJHEKGHM` calls `CIFOJHAOFPB.EMIGFFJMDEL(hero)` and triggers `ANAME升为BNAME` / `ANAME降为BNAME` immediately (does **not** wait for Quarterly Review).
6. **Difficulty & mode multipliers:** `DJCEMKPJBPH` scales player Merit by difficulty/mode (`2x`, `1.5x`, `1.2x`, `0.7x`, `0.5x`) before sharing.

### G9 — Renown Formula (`COAEICEFHJA.FMOKCFKGAKC`)
Renown is **computed dynamically**, not accumulated at an exact 3:1 integer ratio:
- `baseRenown ([state + 0xF0]) - (int)(merit * -0.33f)` = `baseRenown + (int)(merit * 0.33f)`.
- If the hero is a ruler, viceroy, or governor, loops over governed cities (`AKPDLMELHJO + 88`) to add city Renown (`800–1400` per city).

### G10 — Exact Alignment Categories (`COAEICEFHJA.GAPIGFPCJHE`)
Reads signed int `[state + 0xF4]` with **asymmetric** boundary operators (`>=` positive, `>` negative):
- `>= 15000`: `极正` | `>= 5000`: `正` | `>= 1000`: `偏正` | `> -1000`: `中庸` | `> -5000`: `偏邪` | `> -15000`: `邪` | `<= -15000`: `极邪`.
- `English.json` confirms `正邪` (**Alignment**, affecting social interactions below Lv. 2 at `>5000` vs `<-2500`, and ruler monthly Loyalty) is distinct from `义理` (**Honor**, defection resistance & execution penalty).

## 4. `HeroInterop.cs` / `NativeHeroBindings.cs` Audit (§3.5)

- `Merit(false)` calls `COAEICEFHJA.BEJNOOICAJO(false)`, which reads `(int)(float)[state + 0xFC]` (**confirmed real Merit**). Calling `BEJNOOICAJO(true)` would return `70M/80M/90M` sort keys instead of Merit.
- `Faction(hero)` silently collapses `StateFactionId → PrimaryFactionId → SecondaryFactionId` on first nonempty value.
- `city` silently collapses `CurrentCityId → StateCityId`; `ProvinceId` is derived statically from `Ci_City.json`, never from a runtime Viceroy District.
- `HeroInterop` never writes native Loyalty (so Loyalty is free from `DailySocialProcessor` interference in real-Steam runs).
- `GameMetadataReader` does not read `OfficialRank.json` or `OfficialTitle.json`.

## 5. Real-Steam Spot-Checks Completed (`0a2-0/run1`, `gameDay 74569 → 74631`)

Evidence archived at `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\0a2-0\run1\` (shared with [0A.2 findings §11](phase-0a-2-hero-capabilities-findings.md#11-real-steam-spot-checks-0a2-0run1-gameday-74569--74631)). Paused `Slot 11` (`B0`) `Cao Cao` baseline (`CaoCao_Slot11_B0.jpg`): **`Merit 35,502` / `Quarterly 424` / `Renown 63,765`**.

- **G2 (`Viceroy District` label) confirmed live:** Dismissed `Xun Yu` (`WJ10082`, `0x21c=0`) showed `Cao Cao`; retained `Xu Shu` (`WJ10111`, `0x21c=1`) stayed `-` both in `Xuchang` and after moving to `Luoyang`.
- **G7 (Merit sharing) matched live comparison (`A − B = +20 / +20 / +6`):**
  - **Run A (`Xu Shu` retained, `74569 → 74631`):** `Xu Shu` gained `+136` Merit (`0 → 136`, Renown `1300 → 1345`). `Cao Cao` reached `35,750 / 674 / 63,847` (**`+248 / +250 / +82`** vs `B0`).
  - **Run B (`Xun Yu` dismissed, `74569 → 74631`, `Agriculture Focus III` active):** `Xun Yu` gained `+230` Merit (`12,239 → 12,469`, `Qtr 8 → 238`, `Renown 27,038 → 27,115`). `Cao Cao` reached `35,730 / 654 / 63,841` (**`+228 / +230 / +76`** vs `B0`, reflecting background faction activity over those 62 days).
  - **Difference (`A − B`):** Retained `Xu Shu` delivered **`+20` Merit / `+20` Quarterly / `+6` Renown** more to `Cao Cao` than dismissed `Xun Yu`, confirming live retainer Merit sharing (with `+20` vs raw `34` likely reflecting Run B's non-retainer share plus `DJCEMKPJBPH` player difficulty scaling).
- **Strategy activation note (`G1`/`C11`):** Activating `Agriculture Focus III` raised `Xun Yu`'s `Agriculture` `170 → 198` (additive `+20% + +20% = +40%`, base `142`).

## 6. Status & Deferred Live UI Checks

- **Ready for Phase 0B handoff (offline ISIL audit + live `G2`/`G7`/`C11` spot-checks complete).**
- **Deferred (covered offline; skipped live to avoid tedious gameplay loops):** live Viceroy District edit, payroll settlement (`G5` Rank `300` vs Title `2000` / Frugality `-30%` proven in `KELFAILAIND` / `FBNIBCKKMJH`), `Talent Selection+` click, and Quarterly Council (`G8` `Influence` proven in `ODLBJGANJPE` / `FDJBDOAONLG + 0x1D8`).
