# Native Binding Map (Bonds)

Index of where the bridge binds native relationship types and members.
**The code is the source of truth** — this map points at the alias and
accessor files; traced semantics (what the storage means) live in
[native social research](https://github.com/hvtk-lab/hero-ai-contract/blob/main/docs/research/native-social/README.md). Symbols are from the
surveyed build (Unity `2021.3.43f1c1`, metadata v31) and must be
re-verified on every new game build. If this map and the code disagree,
the code wins and this file gets fixed in the same PR.

## Startup compatibility

If the mod appears in F10 but neither Open nor Alt+U responds in a campaign, inspect `BepInEx\LogOutput.log`. The warning `The installed game interop version has no verified Social Bridge bindings` means the bridge declined startup. The [UI entry point](../../src/Hvtk.Social.UI/Plugin.cs) checks bridge startup before loading the host. A manager listing alone cannot verify the hooks.

1. Identify the installed mod version, Steam build, BepInEx and TKUIKit versions. Compare with that package's release manifest. A game version string alone cannot establish compatibility.
2. In the [current check](../../src/Hvtk.Bridge.Plugin/Interop/Runtime/GameVersionCheck.cs), a matching `BepInEx\interop\assembly-hash.txt` suffices. If absent or different, the bridge also accepts a verified `GameAssembly.dll` SHA-256. See [warning and fallback messages](../../src/Hvtk.Bridge.Plugin/Interop/World/GameVersionInterop.cs) and [tests](../../tests/Hvtk.Bridge.Tests/Interop/GameVersionCheckTests.cs). Older packages can differ.
3. Record the observed fingerprint or its absence and the relevant redacted startup lines. Do not edit the fingerprint or distribute game files. Without the warning, inspect dependency loading, session readiness and shortcut settings separately. The symptom alone cannot establish a load-order conflict.

## BondState direct accessors

[NativeHeroBindings.cs](../../src/Hvtk.Bridge.Plugin/Interop/World/NativeHeroBindings.cs) — `HeroRecord = COAEICEFHJA`,
`BondState = DCPAPDEEPKC`, `NativeRelationKind = NOEGKGAGHIA`.

| Bridge accessor | Native member | Notes |
|---|---|---|
| `HeroRecord.NativeId()` | field `GNBJMIDPNMF` | Hero ID, also conversation/event ID field name |
| `HeroRecord.State()` | field `AMPFPDCFKML` | Returns the hero's `BondState` |
| `BondState.SwornBonds()` | dict `CBNFNNLDMML` | Sworn dictionary |
| `BondState.SpouseBonds()` | dict `MMLDBKMOPMP` | Spouse/lover dictionary |
| `BondState.RelationLevels()` | dict `CDGIJNJECOF` | Directional level dictionary |
| `BondState.RelationTierDefinitions()` | array `BGJEFHOKDCC` | Tier definition index per slot |
| `BondState.RelationTierScores()` | array `ILJFHKOMGJA` | Tier score per slot |
| `BondState.IsShown()` / `StatusName()` | field `PAEABACMIMN` | Compared to `DODGGDOMKIB.Show` |
| `HeroRecord.Favor(other)` | method `AEGOGDEFHJD(otherId)` | Score overload |
| `HeroRecord.RelationKind(other, ref score)` | method `AEGOGDEFHJD(otherId, ref score)` | Same native name, ref-score overload |
| `HeroRecord.RelationStageProperty()` | property `EIFHBOLCBLH` | Read the native player progression stage |
| `HeroRecord.Respect/Gratitude/Approval()` | fields `CKPOBNJJCOL`, `FFNKNEOPCEI`, `LEGJPLMMDKJ` | Player metrics |
| `AddRespect/AddGratitude/AddApproval/AddFavor` | `DMKBMLDFPNF`, `DIDALFKPLKP`, `BNFCIGPNOKO`, `NNFFLLGBNGB(0f, delta, adjust)` | Native mutators (`HeroInterop.Apply` passes `adjust: true`; default overload stays `false`) |
| `RespectCap/GratitudeCap/ApprovalCap` | `CPFAOBKGLLE`, `CPHPMAMKDME`, `CLOKFCKEGLD` | Positive profile limits from the three native getters |
| `SocialEffectsPercent` | `EGEGPBDFLEL` | UI percentage, independent of the signed adjustment method |
| `HasFavorCapBonus` | `NDCPPOJGCEL` | Profile branch checks flag at offset 0x21c |
| `SameGenderAs` | `IEPIBONNOID` | Compares both records at offset 0x4c |
| `IsSincere/LikesFriends/CautiousWithFriends` | `LNKGAFJKMJI` | Active trait checks for enum values 41, 39 and 40 |
| `SocialPlayerStat/CompatibilityDistanceTo` | `DPBOMEKBFCD`, `MLEKKGKJLCM(player.ONLJOKLLFDP)` | Inputs to the signed adjustment branch, recorded for diagnostics only |
| `BondState.SpouseList()` | list `DNHEHPOACFA` | Spouse IDs for native-social capture |
| `HeroRecord.RelationStageCode()` | property `EIFHBOLCBLH` (stage enum `NICEEFBKNMH`, codes 0–17) | Player-pair stage read; unmapped codes preserved as unknown |
| `HeroRecord.PlayerRelationLevel()` | method `DDJGFAPIKFN()` (no-arg overload) | Displayed level toward the player; Officer List renders it parenthesized next to the type text, resolved from the representative score |
| `HeroRecord.RepresentativeScore(other)` | method `KKOJJNOMPCC(otherId)` | Representative score toward a hero (level entry + special memberships through a fixed value table; negative for hostile pairs). Displayed directly by the Officer List as the row total; not the sum of the four counters |
| `HeroRecord.DisplayedRelationType()` | method `DDADPOEFEJI()` | Localized progression label (diagnostics only; contract type is resolved numerically from representative score, stage code, metrics and normalized family roles). |

See [player profile trace](investigations/player-profile.md) for the call sites and verification limits.

## Runtime-discovered bond bindings

[BondInterop.cs](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/BondInterop.cs) does **not** hardcode the sworn/spouse/
level state properties used for capture. `Discover()` finds them at
runtime with `RuntimeFieldMatcher` against metadata samples (with
fallback samples and, for spouse, non-spouse negatives), and reports
`BondBindingHealth` per binding. Consequences for debugging:

- A capture failure may be a discovery failure, not missing native
  data. Check the `BondInterop.Discover(...)` log line and health
  mode before suspecting storage.
- The direct accessors above and the discovered bindings must agree;
  when they diverge, the discovered binding is the one capture uses.

Player ceremonies preserve both native sworn values when present.
During reload, [SwornBondSaveInterop](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/SwornBondSaveInterop.cs)
restores missing world entries only when the save contains both directions
and the pair passes the spouse/lover guard. Neither reload nor the read-only
`RelationsBuilt` and `RelationLookup` postfixes promote player levels or
force the Brother stage. See the [progression regression](investigations/sworn-progression-reload.md).

Explicit NPC settlement uses `NormalizeNpcSworn` to equalize the two values,
apply the existing slot 1 tier workaround (definition 6, score floor 8000)
and clear duplicate level entries. Applying an NPC–NPC romantic bond
(`SPOUSE`/`BELOVED`/`LOVER`) in `WorldInterop.SetRelation` similarly calls
`BondInterop.ClearSworn` and `BondInterop.ClearRelationLevels` (`CDGIJNJECOF`).
The load sweep (`SwornBondSaveInterop.SweepStaleBonds`) handles stale NPC
level entries on both `SwornBonds` and `SpouseBonds`, plus conflicting sworn
entries. See [relationship verification](relationship-verification.md) and
[duplicate bond rows](investigations/sworn-bond-duplicates.md).

## Native-social capture

`BondInterop.CaptureSocial` fills `HeroSnapshot.NativeSocial` per hero with
the three contract fields, each read completely or omitted (null on the
wire) without suppressing the others:

- `outgoingLevels` from the `CDGIJNJECOF` dictionary — one
  `NativeRelationLevel` wrapper per partner (level −6…5 mapped in
  `NativeRelationCodes`, unmapped codes preserved as `unknownCode`).
  Native numeric mapping lives in Interop
  ([NativeRelationCodes.cs](../../src/Hvtk.Bridge.Plugin/Interop/World/NativeRelationCodes.cs));
  Core/Wire carries only the shared models.
- `specialRelations` — one normalized role per directed partner from
  [SpecialRelationsNormalizer.cs](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/SpecialRelationsNormalizer.cs):
  family roles from scenario metadata (`GameMetadataReader`), sworn keys
  `CBNFNNLDMML`, romantic keys `MMLDBKMOPMP`, spouse list `DNHEHPOACFA`.
  A spouse present in both romance sources resolves to one `SPOUSE`; a
  romance entry is `BELOVED` when `SpecialRelationsNormalizer.Inputs.BelovedPartners`
  confirms unmarried courtship (`GIRLFRIEND` stage 10), or `LOVER` otherwise
  only when absent from the spouse list; stale sworn membership beside a
  confirmed beloved, lover, or spouse yields to the romantic role (PR #55
  policy, applied logically — capture never writes). If any
  input is unavailable or a conflict stays unresolved (e.g. `FATHER` and
  `BROTHER` for one partner), the diagnostic is logged and the owner's
  whole `specialRelations` map is omitted for that tick. Family input is
  scenario metadata (`Hero.json`), not runtime truth: malformed fields are
  logged, a missing baseline (generated/custom heroes) makes the whole map
  unavailable, and in-save family changes are not reflected.
- `playerRelationship` — the atomic read (stage property, displayed level,
  four counters, representative score read inside the same try block).
  The contract type is resolved numerically in `NativeRelationCodes`
  (locale-independent, matching `COAEICEFHJA.DDADPOEFEJI()` precedence:
  `representativeScore < -50` → `HOSTILE`, then stage code 0–17; kinship
  stages 15–17 require an exact family role in `specialRelations`), never
  from localized display text or the legacy derived relation. The display
  label is captured best-effort for diagnostics only. Omitted on the
  player row, when any numeric part fails, or when the stage/kinship is
  unresolved; stage/level travel as `NativeRelationStage` /
  `NativeRelationLevel` wrappers with exactly one representation each.
  A failing hero is skipped by `SnapshotCapturer` with a diagnostic and
  never stalls the roster; legacy snapshot fields reuse the verified read
  when present.

Capture is read-only and does not extend the existing load-time
auto-sweep (`SwornBondSaveInterop.SweepStaleBonds`).
`HeroInterop.DeceasedHeroIds()` separately reports heroes whose `PAEABACMIMN`
status is `DODGGDOMKIB.Death` (`UnShow`, `UnFound`, `Show`, `Death`), keeping
unborn/inactive heroes distinct from confirmed deaths.
Capture uses the direct accessors above; the runtime-discovered bindings
below remain the write/read path for `BondInterop.Read`/`Apply`, and the
two must agree.

## TKManager (F10) UI notes

Observed in `TKManager.dll` (`1.x`) / `TKUIKit.dll` (`1.1.0`) on 2026-12-26:

- `Mod.Entries()` enumerates `((BasePlugin)plugin.Instance).Config.Keys`; only
  `KeyCode`, `int`, and `bool` are editable in F10 (other enums render as
  `"Edit in file"`). Entries without the `"live"` tag display `"After restart"`.
- Every `KeyCode` entry is automatically moved into a virtual `\u0001keys`
  (**Hotkeys**) tab, so naming a config section `"Hotkeys"` duplicates the tab.
  `SocialConfig` uses `Simulation` (6 numeric items = 1 full page), `Proposals`
  (2 toggles), `Interface` (`SocialModifier` `0..3` + milestone banners,
  auto-translated by `TKManager`), and `Hotkeys` (`SocialHotkey`).
- `TKManager.Split` splits each description at the first `:`, `：`, `.`, or `。`
  into the card title and subtitle.
- Known `TKManager` bug: **Reset all** never resets because `PageMod` sets
  `confirmReset = true` and calls `Open(current)`, which calls `Window.Open` →
  `CloseAll()` before reassigning `mine`, firing the old window's `OnClose` and
  clearing `confirmReset` back to `false`. Per-entry **Default** works normally.

## Clan and player household bindings (`#67`)

[NativeOrganizationBindings.cs](../../src/Hvtk.Bridge.Plugin/Interop/World/NativeOrganizationBindings.cs) — `ClanRecord = COFAFGHCFPE`, `PlayerContext = FDJBDOAONLG` (verified against Steam build `27142855` ISIL):

| Bridge accessor | Native member | Notes |
|---|---|---|
| `NativeOrganizationBindings.CaptureLiveClans()` | `FDJBDOAONLG.MFOHPLAPPMK` (`List<COFAFGHCFPE>`, static `+0x430`) | All live runtime clans (`PDDBBNKKEHG` at `+0x438` holds the same instances keyed by ID). |
| Clan stable ID | `COFAFGHCFPE.GNBJMIDPNMF` (`+0x10`, `string`) | Matches `GentryInfo.json` row ID (e.g. `GI100715`, `GI101415`). |
| Clan head & members | `COFAFGHCFPE.FHOEIEHGOGH` (`+0x30`, `List<string>`) | Ordered member hero IDs; `FHOEIEHGOGH[0]` is the Clan Head (`INLCPLFCBPP`, `JHOOMKLBEOC`, `JBJFDGLIKDF`). |
| `NativeOrganizationBindings.CapturePlayerHousehold()` | `FDJBDOAONLG.BJKBMIBJOOD` (`List<string>`, static `+0x38`) | Active player personal retainer IDs. |
| Temporary borrowed retainers | `FDJBDOAONLG.OJGMGOJBPGK` (`Dictionary<string, int>`, static `+0x448`) | Read independently (`null` on error without affecting `BJKBMIBJOOD`); positive values mark active borrowed retainers. |

- **Limits (`Q1 = A`, `Q2 = A`, `Q3 = A`):** Native runtime has no separate per-NPC private household store; `UI_GentryListInfoUI` renders `COFAFGHCFPE` clans plus one player row (`FDJBDOAONLG.OBOCPJLFONF`). Permanent admission (`PKAEHJJMFNG` when `HBIABCELCFK != "BorrowHero"`) removes the hero from `COFAFGHCFPE.FHOEIEHGOGH` via `JBJFDGLIKDF`, while `"BorrowHero"` skips removal so borrowed retainers concurrently appear in both rosters. Same-day transitions between day ticks are not separately sequenced.

## Bond entries and ceremonies

| File | Native aliases | Role |
|---|---|---|
| [NativeBondEntryBindings.cs](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/NativeBondEntryBindings.cs) | `BondEntry = BLMMJJOKCIG` | Partner ID field `GNBJMIDPNMF`, score field `CCEPLGKOGKF`; `CreateBondEntry(partnerId, score)` |
| [NativeConversationBindings.cs](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/NativeConversationBindings.cs) | `NativeEventDispatcher = PHGCCAEHCHB`, `NativeEvent = KGBFGEDMIEI`, `NativeConversation = GPMDEKDINCE`, `NativeParticipantResolver = JGPEBEJLCDM` | `DispatchSwornEvent` → `GINGEDNDBLF`; `WriteInteractionRelation` → `GFHCLLNLBGK`; participant resolution `LCBAGHMAJOM`; conversation fields `GNBJMIDPNMF` (ID), `LOCMDBKDNG` (kind), `AJHILBJPAIA` (source), `DLMCNMFMEKC` (participants) |
| [NativeBondEventBindings.cs](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/NativeBondEventBindings.cs) | `NativeGameData = OOAOLFDEOIM`, `NativeOption = BGDONOEJHKH`, `NativeWorldScene = JCCFMNEPIHL` | Dispatcher queues/flags (`EDAMAMOHNIH`, `DLINFOHJKMH`, `AABCMOBBGAL`, `OGIOBCKDKHO`), event/option tables (`MKFFCDOAEEK`, `IFGKANPKFAN`), option fields `FIBHPKALEOA`/`DLMCNMFMEKC` |
| [PlayerSwornBondInterop.cs](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/PlayerSwornBondInterop.cs), [PlayerRomanceBondInterop.cs](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/PlayerRomanceBondInterop.cs), [PlayerBondEventCatalog.cs](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/PlayerBondEventCatalog.cs) | (bridge-side catalog) | Ceremony event/mission/conversation IDs and participant binding/verification around the native dispatchers above |

## Investigation records

- [Surveyed native layout and stage codes](investigations/native-layout.md)
- [Duplicate sworn rows after panel navigation](investigations/sworn-bond-duplicates.md)
- [Confession and marriage target resolution](investigations/romance-target-resolution.md)

## Updating this map on a new game build

1. Re-dump/decompile and diff the alias files above first; most symbol
   churn lands there or in [NativeHeroBindings.cs](../../src/Hvtk.Bridge.Plugin/Interop/World/NativeHeroBindings.cs).
2. Re-run the worksheet in [relationship verification](relationship-verification.md) for a native
   control pair before trusting any renamed field.
3. Update this file in the same PR as the alias changes; never leave
   the map describing the previous build.
