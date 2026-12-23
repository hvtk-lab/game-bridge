# Native Binding Map (Bonds)

Index of where the bridge binds native relationship types and members.
**The code is the source of truth** — this map points at the alias and
accessor files; traced semantics (what the storage means) live in
[native social research](https://github.com/hvtk-lab/hero-ai-contract/blob/main/docs/research/native-social/README.md). Symbols are from the
surveyed build (Unity `2021.3.43f1c1`, metadata v31) and must be
re-verified on every new game build. If this map and the code disagree,
the code wins and this file gets fixed in the same PR.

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
| `HeroRecord.RelationStageProperty()` | property `EIFHBOLCBLH` | Stage enum property, set by name in `BondInterop.SetStageCategory` |
| `HeroRecord.Respect/Gratitude/Approval()` | fields `CKPOBNJJCOL`, `FFNKNEOPCEI`, `LEGJPLMMDKJ` | Player metrics |
| `AddRespect/AddGratitude/AddApproval/AddFavor` | `DMKBMLDFPNF`, `DIDALFKPLKP`, `BNFCIGPNOKO`, `NNFFLLGBNGB(0f, delta, false)` | Native mutators |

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

Bond writes that matter for verification: `NormalizeSworn` (dict write
both directions, `SetSwornTier` stamps tier slot 1 to definition 6 /
score floor of 8000, level promotion only when the player is involved),
`ClearSworn` (Spouse > Lover > Sworn cleanup), and
[SwornBondSaveInterop](../../src/Hvtk.Bridge.Plugin/Interop/Bonds/SwornBondSaveInterop.cs) postfixes (`RelationsBuilt`, `RelationLookup`)
which also write — `PromoteLevel`/`ClearLevel` — after load and at
panel-build time. The 2026-12-21 duplicate-display bug lived in those
postfixes; see [relationship verification](relationship-verification.md).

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
