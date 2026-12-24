# Sworn progression across reload

On 2026-12-25 Lu Meng (P, WJ10023) and Lu Su (N, WJ10028) completed
the native ceremony and a separate Quick Sworn run from the same 1340
baseline. The latter progressed to Kindred. Compare that run immediately
before and after reloading on game day 72700. A dash means absent, and
? means unmeasured. Stage and displayed level describe N toward P only.

| Observation | Native ceremony | Quick Sworn before reload | After reload with repair |
|---|---|---|---|
| Sworn P → N | 740 | 925 | 925 |
| Sworn N → P | 740 | 925 | 925 |
| Level entry P → N | — | — | 5 |
| Level entry N → P | — | — | 5 |
| Special role P → N / N → P | sworn / sworn | sworn / sworn | sworn / sworn |
| Display, stage, level | Sworn, 7, 5 | Kindred, 8, 6 | Sworn, 7, 5 |
| Favor, respect, gratitude, approval | 740, 300, 300, 100 | 925, 300, 300, 100 | 925, 300, 300, 100 |
| Representative score | 1440 | 1625 | 1625 |
| Lu Meng in Lu Su's connections | one sworn row | one sworn row | one sworn row |
| Tier slots, relation lists, spouse storage, Officer List (both directions) | ? | ? | ? |

Both world keys existed before repair. Stage before repair during load was
unmeasured. Test whether removing progression writes preserves Kindred.
Reload the unchanged save, inspect the first snapshot before opening the UI,
navigate both profiles twice, advance two days, save separately and reload.
Expect stage 8, displayed level 6, score 1625 and no new level entries.
If the first snapshot already shows Sworn, capture stage during deserialization
and world entry before attributing the downgrade to another writer.

For NPC pairs repeat the [duplicate row control](sworn-bond-duplicates.md).
Check both NPCs' stages toward the player as well. The need for NPC tier
stamping remains unverified and should be tested separately.

## Verification on 2026-12-25

The same Kindred save deserialized at stage 8 and stayed there through
lookup, seven panel builds across both directions and day 72704. The
server audit recorded one player level with unknown code 6.

At day 72705 the profile displayed Lifebound (7), described as the
highest sworn tier. Both directions held 1831 with no level entry. The
representative score was 2531 and the stage was 9. Reloading at day
72708 preserved stage 9 through deserialization and lookup. The state
remained unchanged through day 72710. The profile showed one sworn row.

The test build omitted the Lifebound player observation because the label
was unmapped. With the beta02 packages, check for SWORN_BOND,
BEST_BROTHER and LIFEBOUND on the player observation. The previous
unknown code 7 remains valid on older payloads. Do not infer a directional
level entry from the player observation.
