# Phase 0A.1 relationship semantics for Phase 0B

This is a proposed model. See the [investigation plan](phase-0a-1-household-and-kinship.md) for experiments and the [findings](phase-0a-1-household-and-kinship-findings.md) for observations and limits.

| Fact | Representation | Evidence and limit |
|---|---|---|
| Direct kinship | Preserve a typed parent edge and derive the inverse child label for the other viewer. Preserve documented sibling evidence and the source of each label. | K1 and K3. Keep specific roles unknown when a generated hero only supplies a generic blood stage. |
| Extended kinship | Derive through dated parent and marriage paths. Preserve deceased intermediaries for historical paths. | K1. Active step and in-law labels depend on dated marriage and product policy. |
| Gentry membership | Preserve all catalogue memberships with their declared dates. Store surname separately. | K1 and K9. The named clan and the player household can have different heads and rosters. |
| Household service | Keep a service observation attached to the scope that produced it. A player-retainer read establishes player context. A clan roster establishes presence in that specific clan view. | K2, K8 and K9. The current wire omits household identity and interval. Stable organization identity, succession and reverse affiliation remain unresolved. |
| Personal commitments | Store marriage and oath evidence independently of service and keep each direction available for reconciliation. | K3–K4 and K8 establish separate signals and existing overlap. K10–K11 observe mod-assisted oath and service, followed by dismissal and re-entry while the sampled oath survives. Stock oath-first and service-first transitions still need paired observations. |
| Attitudes and display | Preserve directed counters, outgoing levels, the player-facing stage and the derived display as separate values. | K2, K6–K7 and K9. The native salary path already adjusts favor. A display may show a level when the outgoing key is absent. |

Project display labels from the underlying facts. A Family label, clan Retainers row, same faction or player-circle membership alone cannot establish typed blood kinship or a specific personal household. Preserve absent, empty, zero and unknown states through capture and replay. A disagreement between the two viewer labels should retain provenance until the source of the conflict is established.

The Phase 0B model can represent concurrent evidence now. Leave automatic repair, household succession, service-derived progression and household rewind behavior open pending matched transition and server persistence tests; K11 verifies one native-only rewind of the player-context field and visible roster. The Phase 0A.2 handoff covers formal recruitment, faction, title, political loyalty and assignments.
