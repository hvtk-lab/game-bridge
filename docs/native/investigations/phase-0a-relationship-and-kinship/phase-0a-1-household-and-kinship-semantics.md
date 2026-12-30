# Phase 0A.1 relationship semantics for Phase 0B

This is a proposed model. See the [investigation plan](phase-0a-1-household-and-kinship.md) for experiments and the [findings](phase-0a-1-household-and-kinship-findings.md) for observations and limits.

| Fact | Representation | Evidence and limit |
|---|---|---|
| Direct kinship | Preserve a typed parent edge and derive the inverse child label for the other viewer. Preserve documented sibling evidence and the source of each label. | K1, K3 and K15. Live runtime family fields on `COAEICEFHJA` (`GFLAPCGOHMM`, `PPGAGIAPNOE`, `DLPNFPNPEHG`, `FBEGOHJCMHH`) are independent of `Hero.json`, though 2-arg `AEGOGDEFHJD` shows a possible mother-only guard omission in the recorded trace. Keep specific roles unknown when a generated hero only supplies a generic blood stage. |
| Extended kinship | Derive through dated parent and marriage paths. Preserve deceased intermediaries for historical paths. | K1. Active step and in-law labels depend on dated marriage and product policy. |
| Gentry membership | Preserve all catalogue memberships with their declared dates. Store surname separately. | K1 and K9. The named clan and the player household can have different heads and rosters. |
| Household service | Preserve the roster, its scope and the observed member. | K2, K8, K9 and K15 identify player-specific evidence. Validate explicit target resolution for each condition before using false as evidence of absence. The wire omits household identity and service dates. NPC household succession remains open. |
| Personal commitments | Store marriage and oath evidence independently of service and retain each direction. | K16 shows Xu Shu displayed as Good Friend after joining. K17 shows immediate household entry with Xun Yu's oath in this case. K2 describes conditional entry. K11 and K18 show the oath can survive dismissal. K14 requires revalidation of restored pending commands before reconciliation. |
| Attitudes and display | Preserve directed counters, outgoing levels, player-facing stage and display separately. | K17 includes a Relative stage with Friendship kind and no special role. K18 shows +38 Friendship for Xu Shu and +42 Love for WJ10764 with live sync. Only Xu Shu and Xun Yu have paired loyalty readings. K2 traces a missed-payment penalty. Avoid synthetic household gains without matched evidence. |

Project display labels from the underlying facts. A Family label, clan Retainers row, same faction or player-circle membership alone cannot establish typed blood kinship or a specific personal household. Preserve absent, empty, zero and unknown states through capture and replay. A disagreement between the two viewer labels should retain provenance until the source of the conflict is established.

The Phase 0B model can represent concurrent evidence now. Leave automatic repair, household succession, service-derived progression and household rewind behavior open pending matched transition and server persistence tests; K11 verifies one native-only rewind of the player-context field and visible roster. The handoff to phases 0A.3–0A.6 covers formal recruitment, faction, title, political loyalty and assignments.

## When a Family Head enters player service

[K19](phase-0a-1-household-and-kinship-findings.md#k19--zheng-hun-and-the-zheng-clan-of-xingyang) distinguishes one person's admission from borrowing and collective annexation. K9 shows separate historical and player rows even with shared Family terminology. Preserve the source and scope of each roster, leadership claim, affiliation and service episode. Resolve their identities before combining them. A profile can hide a label while the original institution's status remains unknown. Check office, location, faction and each metric on their own evidence. Defer further measurements to the feature that needs them.
