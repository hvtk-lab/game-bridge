# Phase 0A.1 household and kinship findings

Steam build 27142855, release 1.1.1, Unity 2021.3.43f1c1. The installed binary matched the release pin. This report follows the [investigation plan](phase-0a-1-household-and-kinship.md). A → B denotes owner A toward target B. A stage on an NPC record refers to the active player.

The proposed model is in the [semantics handoff](phase-0a-1-household-and-kinship-semantics.md).

## Evidence and scope

| Run | Source | Scope |
|---|---|---|
| K1 | Installed scenario and gentry catalogues | 1,294 hero definitions and 150 gentry definitions. Catalogue dates and memberships were evaluated as written. |
| K2 | Installed event tables and native ISIL | Followed invitation, acceptance, dismissal and household salary branches. Offset observations apply to this build. |
| K3 | Isolated copy of the Cao Ren checkpoint | English, Battle of Red Cliffs, `S10302`, 208-05-01. Read 527 shown NPCs against the active player plus directed controls. |
| K4 | Isolated copy of the Lu Su checkpoint | English, Warlords Divide the Land, `S10202`, 196-01-20. Read 561 shown NPCs against the active player plus directed controls. |
| K5 | Fresh 190 Cao Cao campaign started through the game UI | Coalition Against Dong Zhuo, 190-03-01, Standard difficulty and lifespan. Read the first initialized world during the opening scene. The interactive session stopped before an invitation. |
| K6 | Pinned server regression suite | Server `bd02a44` and contract `f687d06`. Re-ran 18 tests covering timeline, role reconciliation, native social rules and the Phase 0A synthetic stage replay. |
| K7 | Captured checkpoint replay with production baseline DAO | Same server and contract pins as K6. Replayed later and earlier Phase 0A captures with `nativeOutgoingBaselineDao` injected into both services. |
| K8 | Fresh 190 Cao Cao campaign, continued through the UI | Advanced past the opening to controllable Chenliu on 190-03-01. Compared the initial retainer field reads to the native Retainer Info panel on the same date. |
| K9 | Saved Cao Cao checkpoint and first visit to Xun Yu | Saved in isolated slot 3 on 190-03-01. Traveled to Ye, met Xun Yu on March 5, and compared the personal visit and historical clan screens through March 8. |
| K10 | User-started Steam campaign, Battle of Guandu (`S10102`) | Cao Cao, 200-03-01 to 200-03-05, Hard difficulty and Extended lifespan. TKUIKit 1.1.0, HVTK Hero Social Bridge 1.4.1 with live sidecar 1.3.0, and Swift Bonds 1.5. |
| K11 | Isolated UI restore and gameplay on copies of K10 saves | Observer only, bridge repair and sync absent; dismissal, re-entry, same-save reload and earlier-save restore. See detailed limitations below. |
| K12 | Restored K10 baseline, observer only | March 4 same-faction invitation disabled at level 4, with two social-will icons against a displayed cost of three. |
| K13 | K12 Guandu branch continued through summer | Native invitation response at displayed level 4 and four lit social-will icons. Oath proposal cancelled before confirmation. |
| K14 | Captured checkpoint rewind with synthetic pending state (`Phase0APendingRewindTest`) | Same server/contract pins as K6–K7 with `nativeOutgoingBaselineDao` on both services, plus synthetic `early-pending`, `future-pending`, `early-applied-late` commands and `early`, `future`, `backdated-future` memories across `201-08-02` → `201-06-17`. |
| K15 | Native ISIL + IL2CPP metadata verification (`COAEICEFHJA`, `CNEEFPNMABM`, `FDJBDOAONLG`, `NOEGKGAGHIA`, `ICOAFCDEMMP`) | Verified exact field offsets and branches for pair kind `AEGOGDEFHJD`, condition dispatcher `IIJNIENKJOF`/`CJMJIJJBFGA`, and static player household manager `FDJBDOAONLG` on build 27142855. |
| K16 | Real Steam Guandu (`S10102`) Test 1 — unrelated retainer control (`Xu Shu`) | Invited unrelated free officer `Xu Shu` into Cao Cao's household (`gameDay=74464`); verified Profile, Officer List, Family → Reassign roster, and live bridge `social_display` log. |
| K17 | Real Steam Guandu (`S10102`) Test 2 — stock `Cao Cao ↔ Xun Yu` oath-first | Confirmed stock **Swear Brotherhood** (without Swift Bonds) on `gameDay=74467`, verified automatic addition to Cao Cao's personal retainer roster, Profile/Connections/Visit labels, and 4-day tick persistence (`74467 → 74471`). |
| K18 | Real Steam Guandu (`S10102`) Test 3 — Three monthly processing boundaries (`gameDay=74463 → 74559`) | Compared in-household retainers (`Xu Shu`, `WJ10764`, `WJ10104`, `WJ10200`) against dismissed `Xun Yu` (`Sworn(5)`) and non-retainers (`WJ10002`, `WJ10009`, `WJ10012`) across March → June (`monthIndex 2403 → 2405`). |
| K19 | Cao Cao and Zheng Hun, 2026-12-30 | Ten screenshots around a refused invitation and an oath sequence involving a Family Head. Scenario and exact execution route unverified. |

K3–K5 used the separate Unity profile from Phase 0A, with a temporary observation plugin and bridge repair and live sync inactive. The attempted Yuan Shao checkpoint read returned failure after deserialization and supplied no new world observations. The [Phase 0A report](phase-0a-relationship-findings.md) supplies the earlier spouse, repair and rewind controls.

## Source ownership and conditions

| Source | Receiver and target | Scope |
|---|---|---|
| Scenario parents, children and sibling roles | Owner's `Hero.json` fields name the target. Bridge sibling labels use the target's gender. | Initial typed evidence. Generated heroes can lack this source. Keep `brother` as scenario oath input and `couple` as scenario marriage input. [Metadata reader](../../../../src/Hvtk.Bridge.Plugin/Capture/GameMetadataReader.cs) |
| Historical gentry | `GentryInfo.json` row ID, member IDs and start/end years | Many-to-many catalogue membership. Surname is a separate hero field. |
| Player household | `FDJBDOAONLG.PKAEHJJMFNG` writes a candidate ID into player-context collections and sets the candidate's hero field at `0x21c` to 1. `JOCFNJPGFMC` updates the collections, clears that field and writes the separate byte at `0x2d9`. | The player paths have roster and per-hero state. A general NPC-to-household key, successor, service kind and membership interval are unresolved. |
| Condition `家将` | `CNEEFPNMABM.CJMJIJJBFGA` tests the resolved hero's byte at `0x21c` (`+540`), inverting polarity only if `parts.Length > 6 && parts[6] == "1"`. | **K15 root cause:** `CNEEFPNMABM.IIJNIENKJOF` forwards the explicit `heroId` parameter only when `ICOAFCDEMMP == Hero (9)`. `HeroInterop.Condition` passes `ICOAFCDEMMP.Other (100)` with `"4/家将/3/0/0/"`, causing selector `3` to look up empty `parts[5]` (`""`) in `FDJBDOAONLG` and pass `""` to `CJMJIJJBFGA`, so `LFADKEFAPMN("")` always fails (`false`). |
| Condition `配偶之外的亲属` | Same type-4 dispatcher as `家将`. | K15 suggests failed target resolution for Cao Chun. Repeat with known positive and negative controls before interpreting false as absence. |
| Native pair relation kind | `COAEICEFHJA.AEGOGDEFHJD(targetId, ref score)` on the observed hero | K15 reports runtime family fields and no read of the household byte. See the overload caveat below. This result alone cannot identify a biological relationship. |
| Bridge player circle | Same faction, a normalized special role toward the player, retainer condition, or non-spouse relative condition | Any true input is sufficient. The wire has no household key, head or service interval. A lookup cannot recover household membership from this projection. [Capture code](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs) |

### Family signals in the sampled checkpoints

| Control | Direct role or raw bond | Retainer field / bridge-form retainer condition | Non-spouse-relative condition | Native kind and stage |
|---|---|---|---|---|
| K3 Cao Chun → Cao Ren | Biological sibling metadata | 0 / false | false | Family, stage 15 |
| K3 Cao Ren → Cao Chun | Biological sibling metadata | 0 / false | false | Family, raw player record stage 0 |
| K3 Zhang He → Zhang Xiong | Typed child evidence, no sworn or romance key | 0 / false | false | Family, score 100. The owner stage slot answers a different player-directed question. |
| K4 Cao Cao ↔ Xun Yu | Sworn dictionary 100 in both directions, no outgoing or romance key | 0 / false for both | false for both | Brothership, score 100 each way |
| K4 Wu Guotai → Lu Su | Romance 700 and spouse-list membership | 1 / false | false | Love, stage 11 |
| K4 Wu Yi → Lu Su | Romance 488, no spouse-list membership | 0 / false | false | Love, stage 10 |
| K3 Cao Cao → Cao Ren | Shared gentry and surname, same faction, no direct family role | 0 / false | false | Friendship, stage 3 |
| K5 ordinary household-only | No suitable transition or independent positive control captured | ? | ? | ? |

The K4 Wu Guotai observation establishes overlap between list-backed marriage and the field used by the household writer. Household roster membership and the causal order were unmeasured. Treat the competing condition and raw-field results as separate evidence. K16 later supplies a household-only UI control. A paired raw resolver reading for that officer remains unavailable. Stage 15–17 also requires an independent typed source before assigning a specific family role. [Prior role and stage findings](phase-0a-relationship-findings.md)

### K8 retainer roster and Officer List labels

At the 190-03-01 Chenliu start, open **Family → Retainer Info → Relations** from Cao Cao's city view. The Family button opens the Reassign screen. Its Retainer Info button opens an Officer List filtered to four people. Cpp2IL's `UI_PrivateHeroMoveUI` contains the localized `家将信息` button label. The opening world probe read all four hero records before the panel was opened.

| Retainer Info row | Hero ID | Initial raw field / stage | Relations tab label / level | Advanced column |
|---|---|---|---|---|
| Bian Shi | `WJ10134` | 1 / 11 | Spouse / Spouse (5) | Romance 906 |
| Ding Zhu | `WJ1027915` | 1 / 11 | Spouse / Spouse (5) | Romance 981 |
| Cao Ang | `WJ10136` | 1 / 15 | Children / Relative (5) | Kinship 759 |
| Cao Qiongyu | `WJ1024815` | 1 / 15 | Children / Relative (5) | Kinship 899 |

The two romance totals match the initial NPC-to-player romance entries. The two children name Cao Cao in their scenario father fields. This establishes that these existing retainer roster rows can display spouse and child labels simultaneously with service. Their joining order, reverse viewer labels and post-panel raw values were unmeasured. A retainer-only row is still needed to test whether service alone can produce a Family label.

## Gentry and dated kinship audit

Split semicolon-delimited `member` cells, trim IDs, and index the unique `(gentry ID, hero ID)` edges in both directions. Compare nonblank base-language surnames separately. Counts below span the catalogue without a campaign-date filter.

| Measure | Result |
|---|---:|
| Gentry groups and membership edges | 150 groups, 636 edges |
| Referenced heroes, missing IDs, duplicate group members | 620 heroes, 0 missing IDs, 0 duplicates |
| Multiple memberships | 16 heroes, all with two entries. Fifteen have overlapping declared year ranges. |
| Mixed known surnames, groups with a blank surname, singleton groups | 24 mixed, 8 with a blank, 6 singleton |
| Membership edges with blank surname | 25 |
| Distinct pairs sharing any gentry | 2,380 |
| Shared-gentry pairs with matching / different / unavailable surnames | 2,145 / 102 / 133 |
| Same nonblank surname across the entire hero catalogue | 11,269 pairs |

Cao Cao and Cao Ren share Cao of Pei (`GI100715`) and surname 曹. Their rows lack a direct typed link. Xun Yu belongs to Xun of Yingchuan (`GI101515`). Meng Huo and Zhu Rong share Meng of Nanzhong (`GI114015`) with surnames 孟 and 祝. Zhuge Liang belongs to Zhuge of Langya (`GI103115`, 180–999) and Zhuge of Nanyang (`GI113515`, 207–263), so selecting just one group loses catalogue evidence even at a single date.

K1 counted 393 father references, 60 mother references, 453 child references and 760 directed sibling entries. All referenced heroes exist in the catalogue. Every typed parent reference has a matching child reference, and every sibling entry has a reciprocal entry. These counts cover scenario records and leave generated or later changed ties open.

| Derived connection | Dated evidence path | Scope |
|---|---|---|
| Grandparent and grandchild | Lu Xun (b. 183) → Lu Jun → Lu Yu | Two dated parent edges. Lu Yu's recorded death in 190 does not erase the path. |
| Great-grandparent and descendant | Cao Rui (b. 205) → Cao Pi → Cao Cao → Cao Song (d. 193) | Three typed parent edges including an ancestor who died before the descendant's birth. |
| Shared one recorded parent | Sun Quan and Sun Shangxiang → Sun Jian, with different recorded mothers | Shared father supports a half-sibling derivation. Retain the catalogue's independent sibling labels. |
| Uncle and nephew, then first cousins | Cao Pi → Cao Cao and Cao Anmin → Cao De. Cao Cao and Cao De share Cao Song. | Cao De is Cao Pi's uncle. Cao Pi and Cao Anmin share a grandparent through separate parents. Cao Anmin's recorded death is 197. |
| Step-parent candidate | Sun Ce → father Sun Jian → recorded spouse Wu Guotai. Sun Ce's mother field names Wu Yi. | Sun Jian's catalogue death is 192. The marriage edge lacks a live interval here. Whether a step-relationship remains active after death is a policy decision. |
| Parent-in-law candidate | Bian Shi → recorded spouse Cao Cao → father Cao Song (d. 193) | Requires dated marriage evidence for an active label. Catalogue evidence alone leaves the start and end dates open. |

None of these paths measures an extended-kin label in the native UI. Keep active, deceased, divorced, superseded and reverted marriage evidence separate before deriving step-family or in-law labels. Preserve deceased intermediaries for historical paths.

## Cao Cao and Xun Yu timeline

| Run and perspective | Oath evidence | Service, faction and progression |
|---|---|---|
| K5, Cao Cao active player at 190-03-01 | Xun Yu's key toward Cao Cao absent in the UI-session probe | Xun Yu is shown, faction empty, city `CS1013`, raw retainer field 0 and NPC stage 0. Cao Cao's faction is `WJ10001` and city is `CS1023`. The initial heroes are in separate cities. The probe did not read Cao Cao's reverse key toward Xun Yu in this run. |
| K4, Cao Cao → Xun Yu at 196-01-20, both NPCs | Sworn 100, kind Brothership | Retainer field 0, no outgoing entry or romance entry. No pair-specific stage or four-counter source established. |
| K4, Xun Yu → Cao Cao at 196-01-20, both NPCs | Sworn 100, kind Brothership | Retainer field 0, no outgoing entry or romance entry. |
| K3, Cao Cao ↔ Xun Yu at 208-05-01, both NPCs | Both sworn keys absent, Friendship resolver both ways | Same faction `WJ10001`, raw flags 0. Cao Cao → Xun Yu has outgoing −1 and the reverse has 3. Their native type and directed levels coexist. Separate campaigns leave the oath's lifecycle unresolved. |

K9 preserved the isolated slot 3 save before travel (`Save3.dat`, SHA-256 `36becd7dced19f0a041e747046fa01ea8035b79a5566db81cc626d8cca23220d`). From the world map, choose Travel to City → Ye → Depart. The March 5 Visit Officer list showed Xun Yu at the inn as Free, Unacquainted (0), score 0. The introduction displayed a +9 notification and ended at Acquainted (1), score 10. At this boundary the Proposal menu disabled both Swear Brotherhood and Invite to Family. Clicking the disabled invitation exposed help text without dispatching a conversation. Deep Talk advanced three days and raised the displayed score from 10 to 65, still Acquainted (1). The March 8 probe still found stage 0, no outgoing level key toward Cao Cao, no oath key, and a personal retainer field of 0. The visit UI can therefore show level 1 despite those raw observations. The March 8 resume point is isolated slot 4 (`Save4.dat`, SHA-256 `530cf118b369b802f2608b2c90e214d9ea2534d21cf0ad45e6feca0a4b9b8601`).

The invitation tooltip describes automatic family entry for spouses or sworn siblings, a conditional ordinary invitation, and faction entry on acceptance. Treat these as UI descriptions. `InteractOption` routes Swear Brotherhood via event `1915905` to conversation `10148705` and lists level ≥4 and social interest >2 among its enable conditions. An oath that inserts a personal retainer immediately would change the fork: confirm the write at the oath boundary and distinguish it from a later invitation attempt. K9 reached a disabled option. It leaves refusal after dispatch, the eligible B0 fork and T0–T7 open.

### K9 historical clan screen and personal household

**General Info → All Families** lists Cao Cao's personal row with Cao Cao as head and four retainers, matching K8. The separate Cao clan of Pei row has Cao Song as head, 12 retainers in the list and 16 in Family Details, where some portraits are marked Not Appeared. The Xun clan of Yingchuan detail shows Xun Shuang as head and includes Xun Yu under Retainers even though he is a free officer and his player retainer field is 0. The clan screen's faction is Dong Zhuo and Xun Yu has no faction. These observations distinguish the displayed clan head, the head's faction, the hero's faction and personal service to the active player.

Cpp2IL identifies the directory and details as `UI_GentryListInfoUI` and `UI_GentryInfoUI`. The list's player row uses `FDJBDOAONLG.OBOCPJLFONF` and the active hero. The historical detail calls `COFAFGHCFPE.CPPFNJGMEGM(true)` to populate portraits. The method enumerates the gentry instance's member set at `0x30`, resolves hero records and filters inclusion. A separate native branch can also enumerate the player-context collection when the relevant ID is present in that gentry member set. The clan panel count and its scope should therefore be traced independently of the personal household count. These reads leave succession and a general service interval unresolved.

### K10 Guandu oath comparison with Swift Bonds

The Steam test campaign began in Xuchang. The March 1 baseline is Steam slot 3 (`89b139403bbd36eecb152fbb3648a5b45f81bdfbd04a64b9ab5b62e706e011d`). Cao Cao reached Luoyang on March 5. Xun Yu was already in Cao Cao's faction and the Visit Officer list showed Magistrate, Best Friend (4), total 902. The visit panel showed Friendship 594, Respect 103, Gratitude 78 and Approval 127. This is a same-faction comparison with the free-officer opening from 190.

Swift Bonds → Quick Sworn Brotherhood dispatched the ceremony. The installed Swift Bonds conversation group `900005qk7mr` references native events `1612805`, `1916305` and `1920205` in that order. No separate invitation or dev-tools adjustment was used. The ceremony announced Xun Yu as an Associate and confirmed the oath. On the same date, Family → Retainer Info showed him among 11 personal retainers. The row showed Sworn, Sworn (5), total 1008, Sworn Bond 700, Respect 103, Gratitude 78 and Approval 127. The General tab still showed Cao Cao's faction and now showed Xuchang affiliation, Regular role, loyalty 200 and salary 300. The effective score rose by 106 while the advanced column switched from Friendship to Sworn Bond. The base friendship counter after the oath was unmeasured at this boundary.

The post-oath checkpoint is Steam slot 4 (`f576484381feeae4fed60a1f0ff1865a9fe11a27427542d43635f597997354e9`). This confirms same-boundary overlap in the mod-assisted Steam run. A repair-disabled probe of a copy of slot 3 captured both hero records at deserialization. Both sworn dictionaries were empty and both outgoing values were 4. Xun Yu’s player stage was 5. A second repair-disabled read of the post-oath slot 4 copy captured sworn dictionary entries of 700 in both directions. Both outgoing map entries remained 4, and Xun Yu’s player-directed stage changed from 5 to 7. Both isolated loads returned failure after deserialization, so these reads supply no restored world roster or raw retainer field. The Steam game then successfully reloaded slot 4 with the bridge and its load hooks active. On March 5, Family → Retainer Info again listed Xun Yu among 11 retainers with Sworn (5), total 1008, sworn bond 700, Respect 103, Gratitude 78 and Approval 127. His affiliation, role, loyalty and salary matched the post-ceremony panel. This verifies the visible overlap after one same-save reload with repair enabled. The pre-action personal roster was not opened before the ceremony. Exact raw write order, stock proposal behavior, dismissal and re-entry require their own observations.

## Invitation routes, lifecycle and metrics

- Option `1000504` dispatches `1002105` to conversation `10001405`. The option's conditions reference age, relationship level, ruler status, officer status, captivity, recruitment, temporary departure, and social interest. Record the evaluated native branches before treating the catalogue as a threshold table.
- The dispatcher tests spouse and sworn branches before the relative and ordinary routes. `1048105` selects spouse group `10015305`, `1048405` selects sworn group `10006005`, and `1048205` selects relative group `10015805`. Ordinary acceptance, same-faction restriction and loyalty refusals have separate routes. The acceptance groups inspected converge on event type 200, option 8. Departure and re-entry start at `1002205` and `1015519`. The separate faction-entry group `10008809` uses type 200, option 4.
- Native event handling calls the household join routine from multiple contexts, including branches that also record an oath or marriage. Each call still depends on the join routine's acceptance conditions. The oath-first design therefore needs an immediate service read after the oath. Starting an invitation later cannot establish when service first began.
- The join routine updates both player-context lists and candidate state. It calls the NPC-to-player displayed level getter and invokes `BFFIJBAPLOP` below level 3 on the traced path. The counter or stage effect of that helper remains unmeasured. The path also contains calls involving location and faction context. Phase 0A.3 should trace their independent effects on faction, title and assignment.
- The unpaid household salary path `FDJBDOAONLG.IKMOJPFLANJ` enumerates its retainer list, reads the NPC-to-player no-argument displayed level and calls the native favor mutator with delta −5 and adjustment disabled for members below level 5. The branch skips 5 and above. This confirms that the game already requests a personal favor decrease on a missed-payment path. Actual before/after counters, salary timing, comfort, household standing and separate political loyalty still require a matched trial.

## Server evidence and regression cases

The current wire loses the household field, roster identity and interval at capture. K6 passed all 18 tests. The Phase 0A synthetic stage replay exercises omitted and complete maps at fixed progression and demonstrates an ended sworn row can be recreated by stale stage data. The prior real-wire replay reproduces the conflict from fresh and rewound states. These cases exercise personal bonds. The current protocol supplies no service record to replay. [Phase 0A replay results](phase-0a-relationship-findings.md#earlier-checkpoint-rewind-and-lookup)

Retain fixtures for a retainer-only hero with no kinship or special role, a spouse with a positive retainer field and false bridge-form predicate, and a sworn NPC pair with missing outgoing keys. The rewind fixture should use the production `nativeOutgoingBaselineDao` in both session and ingestion services, then compare current and reverted baselines, roles, pending commands and journals. Missing-reverse lookup comparisons and replay of household service remain open.

K7 reused the Phase 0A Yuan Shao captures. Start a disposable database at 201-08-02 with epoch 1 and ingest batch 1. Restore 201-06-17 in epoch 2, inspect active rows before ingesting, then ingest the earlier capture as batch 1. Compare against a fresh database initialized from that earlier capture. The later state had 12 active outgoing baselines. The restore exposed zero active rows in that table before ingestion. After ingesting the earlier capture, both databases had the same 14 active baseline rows, the same spouse and sworn roles in opposite directions for the sampled pair, and identical pair metrics. The sampled pair itself had no outgoing baseline in either capture. Memory and unacknowledged command counts stayed zero, so this fixture leaves nonempty pending state and reverted history untested. The scratch assertion run passed with `gradlew.bat test --tests "*Phase0ASaveRewindTest"`.

## A1–A10 coverage and Phase 0B handoff

| Decision | Evidence and remaining gap |
|---|---|
| A1 Direct family | K1, K3 and earlier live-wire controls support a shared typed parent link with owner-relative labels. Runtime changes to the baseline remain open. |
| A2 Extended kin | K1 supports reproducible paths for descendants, half-siblings, uncle and cousin, and candidate step/in-law links. Native labels and effective dates remain open. |
| A3 Gentry | K1 establishes many-to-many membership and independent surnames. Membership changes from live household events remain unmeasured. |
| A4 Household | K2 and K15 confirm `FDJBDOAONLG` is a `public static class` (player-context singleton with `MLPIBOOODNN` and static retainer collections) and `0x21c` is the hero flag. K9 distinguishes the personal household row from named gentry rows with their own heads. General NPC-to-NPC household identity, succession and service interval remain open. |
| A5 Concurrent bonds | K4 and K8 show spouse or child overlap with service. K10 shows mod-assisted oath and service. K17 shows immediate roster entry after the stock oath in this case and sworn stage persistence to day 74471. K2 traces a conditional join attempt. A matched repair comparison remains open. |
| A6 Lifecycle | K9, K12 and K13 distinguish ineligibility from refusal. K11 shows dismissal and re-entry. K16 records service and faction affiliation together after acceptance. K18 shows Xun Yu absent from the final roster while still sworn and in Cao Cao's faction. |
| A7 Metrics | K2 traces a missed-payment request for −5 favor below level 5. K18 spans three monthly processing boundaries with live sync. Only two officers have paired loyalty readings. The effect of household service alone remains unknown. |
| A8 Family classification | K15 reports no retainer read in the scored pair resolver. K16 shows an unrelated retainer displayed as Good Friend. K17 shows Relative with Friendship and no special role for WJ10200. Keep kind, stage, role and service independent. |
| A9 Generated heroes | K15 identifies runtime fields that can be inspected without scenario metadata. Population, direction and the mother-only case still need live controls. |
| A10 Persistence | K6–K7 and K14 cover personal-bond rewind, outgoing baselines, and nonempty pending commands/memories (`Phase0APendingRewindTest` exposed `rewound-after` vs `fresh-after` divergence when unacked `set_relation` commands suppress `SpecialRelationReconciler`). K10–K11 verify visible household/oath reload and native-only rewind. Matched repair-off vs repair-on reload and live household transport remain open. |

Phase 0B can preserve typed family links, historical gentry memberships, observed household service, personal commitments and attitudes as independent evidence. Confirmed household identity, reverse labels, service intervals and any eligibility or automatic repair based on unresolved sources remain open. Hand off faction transfer, title, office, political loyalty and temporary assignments to phases 0A.3–0A.6.

## K11 — isolated Guandu restore, dismissal and re-entry (2026-12-29)

The normal UI successfully loaded a disposable copy of K10's post-oath `Save4.dat` (SHA-256 `f576484381feeae4fed60a1f0ff1865a9fe11a27427542d43635f597997354e9`) in the separate `HvtkTest` Unity profile, using the scratch game copy and the read-only interactive observer. The scratch plugin directory contained only the observer; the bridge plugin and its `FinishLoad` hook were absent, so automatic bridge sync and bridge repair were inactive in this run. The game-side contents differ from the Steam modded run; this is not a controlled repair-only comparison. The previous direct deserializer returned false after reading records, whereas UI loading entered the world normally. This resolves playability of this checkpoint, not the cause of direct-load failure. The isolated slot 4's prior 190 save was backed up as `%TEMP%/hvtk-phase0a1-27142855/isolated-slot4-before-guandu.dat` before replacement; original Steam saves were not changed.

At the first sampled world state on March 5, before this run opened a household or profile panel, Xun Yu (`WJ10082`) had player-directed sworn dictionary value 700, stored outgoing level 4, stage 7 and field `0x21c` = 1; faction was `WJ10001`, city/affiliation `CS1026`. The probe samples every 120 frames; it does not capture the precise native write boundary or the reverse direction in this interactive mode. Family → Reassign listed Xun Yu once. On March 8 after travel from Luoyang to Xuchang and intervening events, the probe still reported the same values. This is persistence across several day ticks, not a matched no-service metric experiment.

At Xuchang, Visit Officer showed Xun Yu Sworn (5), total 1008. The visit displayed sworn bond 700, respect 103, gratitude 78, approval 127. The second Proposal submenu action was selected; Xun Yu replied “All right—I'll leave the arrangements to you.” After the dialogue completed, the game announced that Xun Yu was no longer an Associate. The observer sampled `0x21c` = 0, stage 7, outgoing 4, oath 700, same faction and city. The visit still displayed Sworn (5), total 1008 and the same three counters. The roster was not independently opened during this intermediate boundary, so the field and announcement, not a roster absence, establish this observation. A second selection of the corresponding Proposal action led to “Understood!”, the announcement that Xun Yu had become an Associate, and an Assign Associates panel. The observer sampled field 1, stage 7, outgoing 4 and oath 700. After leaving the visit, Family → Reassign again listed Xun Yu once. The world journal showed both March 8 announcements. The submenu tooltip obscured the exact action labels; do not equate this re-entry with a first ordinary invitation or claim a specific event ID without a runtime event trace. A scheduled sample cannot establish exact T0–T1 write order. At this boundary no next tick after dismissal or re-entry, reverse oath read, or raw list enumeration was captured; the subsequent save/reload is described below. Curated trace archived at `%LOCALAPPDATA%/HVTKLab/phase0a-evidence/traces/interactive-resume.jsonl` (private, outside source control).

K11 supports that in this particular mod-origin checkpoint, dismissal and same-visit re-entry can change the player-context field independently of the Xun Yu → Cao Cao oath entry and visible sworn label. It does not prove a stock oath created service, establish service interval identity, or resolve the separate first-invitation and sequence-reversal experiments.

### K11 save/reload and native rewind

The March 8 post-re-entry state was saved to isolated slot 5 (SHA-256 `8c457c48d4c60db27eb984317548fa1f356195aa7889c3686d5226f9c50d56da`). A normal UI reload of that slot returned to March 8 and Family → Reassign again showed Xun Yu once. The interactive observer deduplicates identical snapshots and therefore did not emit a distinct first-after-reload raw record; this is a roster observation, not an independently timed deserialization capture.

Then the isolated slot 3 was populated with the copied March 1 pre-oath K10 checkpoint (SHA-256 `89b139403bbd36eecb152fbb3648a5b45f81bdfbd04a64b9ab5b62e706e011d`), after backing up the prior isolated slot 3. Loading it through the UI returned to March 1. The observer sampled Xun Yu → Cao Cao: field 0, stage 5, outgoing level 4, oath key absent, faction `WJ10001`, city `CS1028`. The visible Reassign list contained ten entries and no Xun Yu. This native-only rewind did not exercise server ingestion, pending commands, the next day, or a comparison with a fresh database. The March 8 later journal was no longer shown in the restored world, but a full journal/history audit was not performed. Original Steam `Save3.dat` and `Save4.dat` still matched their original hashes after the test.

### K12 — same-faction level-four invitation attempt

From the restored March 1 K10 baseline in the observer-only isolated game, travel to Luoyang and visit Xun Yu on March 4. The Visit list identified him as Cao Cao-faction Magistrate, Best Friend (4), total 902. The visit panel showed Friendship 594, Respect 103, Gratitude 78 and Approval 127. Proposal displayed Invite to Family and Swear Brotherhood as dim entries; clicking Invite to Family opened its help text and did not dispatch a conversation. The tooltip describes a same-faction level-5 requirement, but the visit also showed only two lit social-will icons and the option tooltip displayed a cost of 3. Consequently this is a disabled-option observation with at least a possible social-will confounder, not an isolated proof of the level-5 gate or a dispatched refusal. The K11 March 1 raw sample had Xun Yu's outgoing level 4, stage 5, no oath and field 0. The service-first fork remains unestablished.


### K13 — dispatched same-faction level-four response and cancelled oath

Continue K12 in the isolated observer-only game. The March 12 and April 14 Visit lists still showed two lit social-will icons and Best Friend (4), score 902. The game help describes social-will recovery at the start of a quarter; on June 19, after the display changed to Summer, the Visit list showed four lit icons and Best Friend (4), score 903. These observations bracket recovery; they do not measure the exact recovery day or prove its cause. An attempted Give Gift on March 12 opened preliminary dialogue but no gift selection or completed gift was observed. Many unrelated recruitment and scenario events occurred while time passed, so this is not a matched elapsed-time or causal metric trial.

On June 19 the visit panel showed Friendship 595, Respect 103, Gratitude 78 and Approval 127. The previously dim Invite to Family option was selectable with four lit icons. Selecting it dispatched a conversation whose visible ruler-directed response began, “I already serve under your banner! Becoming a retainer would hardly be…” and returned to the visit menu. The installed `ConversationInfo.json` describes group `10016105` as the same-faction level-3/4 invitation path; `Conversation.json` contains matching English ruler-directed text. The exact event group was not captured at runtime, so this is corroborating catalogue evidence, not proof of the executed ID. Four lit icons and the same displayed score and counters were visible on return. No separate roster or fresh raw sample was captured after the response. The last observer sample on June 19 recorded Xun Yu → Cao Cao: field 0, stage 5, outgoing level 4, oath absent, faction `WJ10001`, city `CS1028`; the sampler deduplicates unchanged states and this sample cannot establish the exact order relative to the dialogue. Thus refusal is visually supported, but post-response storage and roster absence remain unverified.

The subsequent Swear Brotherhood selection reached a choice between proceeding and Never Mind. Never Mind returned to the visit; no ceremony was confirmed and no separate post-cancellation raw sample was captured. This is cancellation of an oath proposal, not an invitation cancellation or a completed oath. The stock oath-first and service-first forks remain open. Computer Use was then stopped by the user before a new pre-oath save was written. A private snapshot of the interactive trace through June 19 is archived at `%LOCALAPPDATA%/HVTKLab/phase0a-evidence/traces/k13-interactive-through-june19.jsonl`, SHA-256 `68f060b84d2371d3bf9b20c9104537c01ed4496246d95ad0403521b8c577ea08`. Original Steam slots 3 and 4 still matched their K10 hashes when checked after the stop.

## K14 — Rewind with nonempty pending commands and memories (2026-12-29)

`Phase0APendingRewindTest` (archived at `%LOCALAPPDATA%/HVTKLab/phase0a-evidence/tests/Phase0APendingRewindTest.kt` with JUnit XML) replayed the K7 Yuan Shao (`WJ10060`) ↔ spouse (`WJ10290`) captures (`201-08-02` → `201-06-17`) using `nativeOutgoingBaselineDao` on both `SessionService` and `EventIngestionService`, after inserting three synthetic commands (`early-pending`, `future-pending`, and `early-applied-late` acked at `laterDate`) and three memories (`early`, `future`, and `backdated-future` with `recordedGameDay = laterDate`).

- **Rollback accuracy:** On rewind (`rewound-before` and `rewound-after`), `future` and `backdated-future` memories rolled back cleanly (only `early` remained), `future-pending` rolled back, `early-applied-late` returned to unacked alongside `early-pending`, and active outgoing baselines matched (`0` before ingest, `14` after ingest).
- **Reconciler divergence (`fresh-vs-rewound equal=false`):** Because the unacked `set_relation` commands for `WJ10060 ↔ WJ10290` remained pending after rewind, `EventIngestionService`'s `pendingBondPairs` guard suppressed `SpecialRelationReconciler` for that pair on `rewound-after`. Consequently `rewound-after` had `0` active `special_relation` rows (both viewers fell back to `relationship.specialRole = SPOUSE`), whereas `fresh-after` had `2` active rows (`WJ10060>WJ10290:SPOUSE` and `WJ10290>WJ10060:SWORN_BOND`, so `WJ10060` saw `SPOUSE` while `WJ10290` saw `SWORN_BOND`). Phase 0B rewind handling must account for pending-command suppression versus native reconciliation.

**K14 reproducibility.** The archived JUnit XML records 12 later and 14 restored baselines and `fresh-vs-rewound equal=false`. The test injects the production baseline DAO into both services. Its default `projected-native-1715.jsonl` and `projected-native-1714.jsonl` contain only the pair. The archive includes `later-1725.jsonl` but lacks the corresponding full `compare-native-1715.jsonl`. The recorded counts cannot be reproduced from those defaults. Preserve the XML as historical evidence. For regression coverage use a compact fixture with explicit inputs and assert both pending and no-pending outcomes. Revalidate restored commands against the restored timeline before applying them.

## K15 — Native ISIL verification of `AEGOGDEFHJD`, `CNEEFPNMABM`, and `FDJBDOAONLG` (2026-12-29)

K15 records an inspection of build `27142855` ISIL and metadata. The private archive retains the report's supporting gameplay traces but no ISIL dump. Treat the branches below as prior static findings. Regenerate the relevant bodies on the matching build before relying on them for a code change.

1. **`NOEGKGAGHIA.Family` (`AEGOGDEFHJD`) uses runtime family fields and the traced overload does not read retainer flag `0x21c`.** `COAEICEFHJA.AEGOGDEFHJD(string targetId, ref int score)` checks only `GFLAPCGOHMM` (`+0xF0`, father), `PPGAGIAPNOE` (`+0x100`, mother), `DLPNFPNPEHG` (`+0x110`, children dict) and `FBEGOHJCMHH` (`+0x118`, siblings/family dict) before returning `4` (`Family`). Otherwise it checks `AMPFPDCFKML` (`+0x120`) for `Brothership` (`2`) and `Love` (`3`), then falls back to `Friendship` (`1`, score `+0x298`). **Apparent guard omission:** the 2-arg overload's outer entry check compares `[rbx+0xF0]` twice instead of checking `[rbx+0x100]` (unlike 1-arg `int AEGOGDEFHJD(string)` and the inner branch), so a mother-only link absent from `DLPNFPNPEHG`/`FBEGOHJCMHH` can fall through to non-Family in the 2-arg overload.
2. **Root cause of K3/K4 `false` condition probes (`4/家将/3/0/0/` and `4/配偶之外的亲属/3/0/0/`).** `CNEEFPNMABM.IIJNIENKJOF` forwards the explicit `heroId` parameter directly to `CJMJIJJBFGA` only when `ICOAFCDEMMP == Hero (9)`. `HeroInterop.Condition` passes `ICOAFCDEMMP.Other (100)`, causing selector `parts[2] == 3` to resolve empty `parts[5]` (`""`) through `FDJBDOAONLG` (`+1088`) and pass `""` into `CJMJIJJBFGA`, where `OOAOLFDEOIM.LFADKEFAPMN("", out hero)` always returns `false`. Inside `CJMJIJJBFGA`, `"家将"` itself is a straightforward `[hero+0x21c] != 0` check (inverted only when `parts.Length > 6 && parts[6] == "1"`).
3. **Player context.** `FDJBDOAONLG` holds the active player and static collections. This identifies the traced roster's scope. Other household stores remain possible.

**Before changing the bridge**, compare `Other` and `Hero` with the same explicit ID for a known retainer, non-retainer, relative and unrelated control. Log the resolved target and result. Repeat for `正室`, `侧室`, `恋人` and `情人`. Audit the type-3 captive and gender expressions separately before changing the shared [condition helper](../../../../src/Hvtk.Bridge.Plugin/Interop/World/HeroInterop.cs). Compare both resolver overloads on a mother-only case and a father-only control.

## K16 — Real Steam Guandu Test 1: unrelated retainer control (`Xu Shu`) (2026-12-29)

In the real Steam Battle of Guandu (`S10102`) campaign with `TKUIKit 1.1.0`, `HVTK Hero Social Bridge 1.4.0` (sidecar `1.3.0`), and `TKManager 1.4.0`, the player (`Cao Cao`, `WJ10001`) invited unrelated, non-sworn, non-spouse free officer `Xu Shu` (`徐庶`) via **Proposal → Invite to Family** (`gameDay=74464`).

- **Personal household roster (`Family → Reassign`):** `Xu Shu` appeared at the bottom of Cao Cao's personal retainer roster (11 retainers total, alongside Cao family members and spouses).
- **UI labels (`Profile` and `Officer List → Visit`):** Displayed `Regular` / `Friend` badge and `Good Friend(3)`, Total Relationship Score `1048` (`Friendship 336/800`, `Respect 267/300`, `Gratitude 267/300`, `Approval 178/200`). **Connections** listed only `Sima Hui (Good Friend)`, `Cheng Yu (Friend)`, and `Huang Chengyan (Friend)`—no `Family` or `Relative` entry for Cao Cao.
- **Post-invitation profile** (Test1 `072253`) showed Cao Cao faction, Xuchang affiliation and presence, Regular, title and Viceroy District displayed as dashes, Ninth Rank, loyalty 120 and salary 50. This records the combined outcome. The archive lacks a paired pre-invitation profile and write order.
- **Aggregate display** in `k16-k17-steam-LogOutput.log` changed from 14 to 15 Good Friends with 14 Relatives at both samples. The profile and roster identify Xu Shu. Counts alone cannot identify an individual or rule out other paths to Relative.

## K17 — Real Steam Guandu Test 2: stock `Cao Cao ↔ Xun Yu` oath-first (2026-12-29)

In the same Steam Guandu session (`gameDay=74467`), the player confirmed the **stock** **Swear Brotherhood** ceremony with `Xun Yu` (`WJ10082`, without Swift Bonds) and advanced 4 days (`74467 → 74471`).

- **Household entry with oath.** The post-ceremony Reassign roster (Test2 `073137`) showed Xun Yu as the twelfth retainer below Xu Shu. No second invitation was needed in this run. K2 leaves the join conditional. Sample the roster before offering a later invitation.
- **UI labels (`Profile`, `Connections`, `Visit`):** Displayed `Regular` / `Sworn`, `Sworn(5)`, Total Relationship Score `1444` (`Sworn Bond 822/∞`, `Respect 295/300`, `Gratitude 200/200`, `Approval 127/200`), and `Cao Cao (Sworn Bond)` in Connections. Faction remained `Cao Cao` (`Secretary General`, `Fourth Rank`, `Xuchang`, `Loyalty 200`, `Salary 300`).
- **Live bridge log & tick persistence:** `social_player` recorded `owner=WJ10082 player=WJ10001 label='Sworn' stageKnown=True special=SWORN_BOND kind=Brothership kindScore=822 stage=7 level=5 repr=1444`; `mapped['Best Friend']` moved `6 → 5`, `mapped['Sworn']` moved `0 → 1`, and `mapped['Relative']` stayed `14`. `playerSwornStages=[BROTHER:1]` persisted cleanly through `gameDay=74468`, `74470`, and `74471`.
- **Bonus A8/A9 log observation:** On the same session load, `WJ10200` logged `label='Relative' special=absent kind=Friendship kindScore=400 stage=15 level=5 repr=684`, confirming in live data that player-facing `stage=15` (`Relative`) can occur without a `specialRole` or `NOEGKGAGHIA.Family` pair kind.
- **Private archive:** Screenshots and `k16-k17-steam-LogOutput.log` archived under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\screenshots\` and `traces\`.

## K18 — Guandu dismissal and three monthly processing boundaries (2026-12-29)

The combined session log spans days 74463–74559. Xu Shu joined on day 74464 and Xun Yu swore on 74467. The dismissal time is unresolved. Compare the first available relevant reading to the later sample for each hero. The rows have different exposure periods.

Test1 `072253` and Test3 `074343` provide Xu Shu's profile endpoints. Test2 `073124` and Test3 `074327` provide Xun Yu's. Test3 `074358` confirms Xu Shu's officer row. Other metrics come from sampled `social_player` lines in `traces/k18-steam-LogOutput.log`. Those lines omit loyalty. A question mark means unmeasured.

| Hero | Household status | Earlier value | Later value | Delta | Respect / Gratitude / Approval delta | Loyalty endpoints |
|---|---|---:|---:|---:|---|---|
| `Xu Shu` (`徐庶`) | **In household** (retainer) | 336 (Total 1048) | 374 (Total 1086) | **+38** | 0 / 0 / 0 | 120 → 120 |
| `WJ10764` (Spouse) | **In household** | 861 (Total 1157) | 903 (Total 1199) | **+42** | 0 / 0 / 0 | ? |
| `WJ10200` (Relative) | **In household** | 400 (Total 684) | 410 (Total 694) | **+10** | 0 / 0 / 0 | ? |
| `WJ10104` (`FATHER`) | **In household** | 825 (Total 1126) | 831 (Total 1132) | **+6** | 0 / 0 / 0 | ? |
| `Xun Yu` (`WJ10082`) | **Dismissed** (still `Sworn(5)`) | 822 (Total 1444) | 822 (Total 1444) | **+0** | 0 / 0 / 0 | 200 → 200 |
| `WJ10002` (`Good Friend(3)`) | Not in household | 493 (Total 719) | 494 (Total 720) | **+1** | 0 / 0 / 0 | ? |
| `WJ10009` (`Best Friend(4)`) | Not in household | 600 (Total 949) | 601 (Total 950) | **+1** | 0 / 0 / 0 | ? |
| `WJ10012` (`Best Friend(4)`) | Not in household | 600 (Total 933) | 601 (Total 934) | **+1** | 0 / 0 / 0 | ? |

- **Roster and office.** Test3 `074338` shows eleven retainers ending with Xu Shu and no Xun Yu. Xun Yu still shows Cao Cao in Connections as Sworn Bond, faction Cao Cao, Regular, Secretary General, Fourth Rank and salary 300. Xu Shu still has salary 50. These are endpoints, with no continuous roster trace.
- **Governance lead.** Xun Yu's Viceroy District changed from `–` to `Cao Cao` while Present and Affiliation both showed Xuchang. Xu Shu's district still displayed `–` at the later reading. Xun Yu's Social Effects changed from 179% to 128%. Neither the district label nor the cause of these changes is resolved. See the [0A.3 plan](phase-0a-3-governance-and-authority.md).
- **Attribution.** Bridge 1.4.0 and sidecar 1.3.0 were active. The monthly summaries for 2403, 2404 and 2405 report 29, 0 and 0 commands queued. They do not identify a cause for any individual delta. Avoid synthetic household gains in Phase 0B. A causal claim needs matched action and no-action runs with command effects accounted for.
- **Private archive:** Screenshots and `k18-steam-LogOutput.log` archived under `%LOCALAPPDATA%\HVTKLab\phase0a-evidence\screenshots\Test3\` and `traces\`.

## K19 — Zheng Hun and the Zheng clan of Xingyang

**Observed on 2026-12-30.** Installed Steam build 27142855. Cao Cao visits Zheng Hun. Times below identify local screenshots in the [private archive](phase-0a-1-progress-ledger.md), without establishing campaign dates or intervening writes. Hero Social Bridge 1.4.0 was loaded. The available log does not attribute the transition.

| Capture | What the screen establishes |
|---|---|
| 123631, 123634 | Profile shows The Zheng. Family Details names Zheng Hun as Family Head and Magistrate. Zheng Mao is the sole listed retainer, marked Not Appeared. Scale 47, Influence 491, private troops 0, family score 300. |
| 123712 | No Zheng Hun in either visible Reassign column. Xuchang shows ten officers and Luoyang shows Xu Shu. |
| 123744, 123748 | Invite to Family shows a cost of three social will. The reply cites existing service under Cao Cao and refuses the invitation. This corroborates K13. K12 reached a disabled option. |
| 123813, 123818 | Swear Brotherhood help and confirmation choice. The choice alone leaves the result open. |
| 123913 | Sworn is an available action. Best Friend (4), 1300 and the Zheng clan at 300 remain visible. Native option `1013805` matches the tooltip. Swift Bonds is also visible. Neither execution path is established. |
| 123942, 124005 | Reassign now lists Zheng Hun at Xuchang. Profile shows Sworn (5) with Cao Cao in Connections. The Zheng label is absent. The surrounding officer list differs from 123631. |

### Profile comparison

| Display | 123631 | 124005 |
|---|---|---|
| Role, district, task | Magistrate, Cao Cao, Economy | Regular, dash, dash |
| Faction, rank, salary | Cao Cao, First Rank, 450 | Cao Cao, First Rank, 450 |
| Present and Affiliation, Location | Both Luoyang, Market | Both Xuchang, Officer's Quarters |
| Loyalty, Social Effects | 95, 128% | 180, 179% |
| Total and primary metric | 1300, Friendship 600/800 | 1400, Sworn Bond 700/∞ |
| Respect, Gratitude, Approval | 200, 300, 200 | 200, 300, 200 |
| Renown, Merit, Quarterly Merit | 55928, 36146, 60 | 55932, 36158, 72 |
| Personality | Locked | Eight traits visible |

### Advertised rules and catalogue evidence

- **Invite to Family** (`1000504`) describes attempts from age 12 and level 3, excluding same-faction officers below level 5, other rulers and their relatives. Unrelated friends or partners need sufficiently low current faction loyalty. Spouses and sworn siblings join automatically according to the text. Some story rescues can also lead to admission. K2 found conditional join paths.
- Retainers can manage private troops or businesses, serve the faction and join the party without term limits. The player owes 50 gold monthly. Insufficient funds reduce relationship score and a total below zero ends service according to the tooltip. The advertised cap rises by 100. The oath advertises an uncapped score. The observed +100 total spans different metrics and cannot establish a cap effect.
- Admission advertises faction entry and following the player's later resignation. Compare [M7](phase-0a-6-military-service-and-transitions-findings.md#m5m8--described-paths-and-evidence-limits) on retaining private service through political resignation. Neither transition was tested here.
- **Borrow Retainers** (`1000561`) describes temporary service for half a year by a same-faction officer with sufficient family relations. **Family Marriage** (`1005019`) concerns an alliance. **Family Annexation** (`1005819`) concerns a whole family and requires separate eligibility, property and influence. The catalogue lists Zheng Tai, Zheng Hun (`WJ1027515`) and Zheng Mao under `GI101415` with `canMerge = 1`. This establishes neither current membership nor annexation.

### Interpretation and limits

K10 also shows a Magistrate later displayed as Regular with Xuchang affiliation. K17 establishes roster entry after a stock oath in another run. K19 lacks a successful direct invitation like K16. The oath, admission, reassignment, intervening events and mod effects cannot be separated here. No fixed loyalty gain follows from +85. Compare [G2 and G5](phase-0a-3-governance-and-authority-findings.md#k19--office-and-location) for display limits.

**Unknown.** The original clan's post-transition Family Details were never captured. Membership, suspension, leadership, succession and dissolution remain unresolved. When implementing a dependent feature, compare the original family and appointment records with the profile through the same route. A missing label alone cannot distinguish a changed record from display filtering. K11 and K18 support checking service and the oath independently after dismissal.
