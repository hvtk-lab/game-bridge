# Native social layout survey

Steam app 3020510, Unity 2021.3.43f1c1, metadata v31. The exact game build ID
was not recorded. These are historical dump and decompile observations from
the [December 2026 survey](https://github.com/hvtk-lab/hero-ai-contract/pull/28).
Use the [binding map](../binding-map.md) for maintained accessors. On another
build, verify declaring types, signatures, overloads and callers before reuse.

## BondState storage (`BondState`, surveyed build)

| Field | Offset | Role |
|---|---|---|
| `CBNFNNLDMML` | 0x110 | Sworn relationship dictionary |
| `MMLDBKMOPMP` | 0x118 | Spouse/lover dictionary |
| `DNHEHPOACFA` | 0x120 | Spouse list |
| `CDGIJNJECOF` | 0x128 | Directional relationship level dictionary |
| `ILJFHKOMGJA` | 0x50 | Tier score table |
| `BGJEFHOKDCC` | 0x58 | Tier definition index table |
| `KKDFAIDKLIL` | 0x48 | Tier/group table (role unknown) |
| `MMHFNHBINCL` | 0x60 | Tier/group table (role unknown) |
| `GCPLEILGACG` | 0x70 | Tier/group table (role unknown) |
| `GACLFBJHNHH` | 0x100 | Relation-entry list |
| `PAEABACMIMN` | 0x30 | Flag (role unknown) |

Panel display (traced): `UI_HeroInfoUI.AAOJHBLJKMA` (rows via
`CJMJNKBEDLK` / `EJEPMGAMGLI` / `KHFGEOOGGBH`) calls BondState getters
`JKIJFFOBHFE` / `IIFJKLAGMNK` / `PPBIOLGPCLK` with kinds {0,1,2,4,7,8}. The
getters resolve the per-hero tier tables into registry `BFJLNLIMPPN`
(11 definitions, thresholds 0/500/1000/2000/4000/6000/8000/11000/14000/
17000/20000) and return a definition index; the panel groups rows by
definition. Kinds 4/8 diagnostic calls threw at sync time; relevance unknown.

Other traced symbols: `BGCOHOCHGPD` resolves relation type,
`DDJGFAPIKFN` resolves relationship level (multiple overloads — identify
which overload each UI calls and the participant order), `EIFHBOLCBLH` is
relationship stage, `CMPHILOMNMC` handles stage transitions, `KKOJJNOMPCC`
computes a total/representative score, `HKMNCMHPBLP` initializes historical
relationships at scenario start.

## Stage codes in the surveyed enum

| Native codes in progression order | Contract path |
|---|---|
| 0 | NONE |
| 1, 3, 5 | FRIENDSHIP |
| 2, 4, 6 | OPPOSITE_SEX_FRIENDSHIP |
| 7, 8, 9 | SWORN_BROTHERHOOD |
| 10, 11, 12, 13 and the separate Lover stage 14 | ROMANCE |
| 15, 16, 17 | BLOOD_RELATION |

The values describe the surveyed native build. Serialize the contract enum
name for recognized codes. For an unknown number follow the
[wire design](https://github.com/hvtk-lab/hero-ai-contract/blob/main/docs/engineering/technical-designs/0002-native-social-snapshots.md).
