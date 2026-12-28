# Phase 0A.1 progress and evidence ledger

Last updated: 2026-12-29. Status: **in progress**; do not treat unchecked controls as completed. The authoritative scope is [the investigation plan](phase-0a-1-household-and-kinship.md); prior K1–K10 observations and qualifications are in [findings](phase-0a-1-household-and-kinship-findings.md).

## Resume point

- The Steam game was last observed at the K10 post-oath Retainer Info screen. The separate isolated K13 branch was last observed at the June 19 pre-oath visit at Luoyang; Computer Use was stopped by the user before a new pre-oath save. Do not resume game input unless the user authorizes Computer Use again. The Steam session was not advanced in these runs.
- Steam `Save3.dat` and `Save4.dat` are the existing K10 baseline and post-oath checkpoints, copied under `%TEMP%/hvtk-phase0a1-27142855/` with hashes in the findings. The running Steam session has bridge/load hooks active; it is not the native-only baseline. Do not advance or overwrite its saves for a controlled branch.
- Separate Unity profile `HvtkTest` holds copies in `Save2003.dat` and `Save2004.dat`. Normal UI loads of those copied checkpoints succeeded in K11, although earlier direct deserialization probes returned failure. Slots 3 and 4 in the isolated profile were replaced with copies after their earlier contents were backed up; slot 5 is the new post-re-entry save. Do not overwrite original Steam saves or production configuration.
- Existing scratch probe and logs: `%TEMP%/hvtk-phase0a1-27142855/`. Raw data stays outside source control. Repository head at resumption: `4e698af`.

## Coverage and next actions

| Control | Attempt / evidence | Still required or concrete limitation |
|---|---|---|
| H1 | K3–K4 compare sibling, sworn, spouse, clan and outsider signals; K8 spouse/child retainer rows. | Unrelated retainer-only positive control and before/after raw reads absent. |
| H2 | K9 free officer initially ineligible; K12 same-faction level 4 invitation disabled with low social will; K13 dispatched a same-faction refusal with four lit icons. | A matched level-5 outcome, evaluated native predicate trace and eligible free officer remain absent. |
| H3 | K4 spouse field and K8 spouse roster overlap. | Actual invitation/marriage transitions and unmarried romance service control absent. |
| H4 | K3 bidirectional Cao Ren/Cao Chun and Zhang He/Zhang Xiong reads. | Before/after service, step-relative, switched UI viewers incomplete. |
| H5 | K1 full catalogue audit and K3 Cao clan pair; K9 clan UI. | Mixed-surname/multiple-membership live comparisons and household-event effects absent. |
| H6 | K8 multiple personal retainers; K9 separate clan directory. | Pairwise fellow-retainer, other personal household and temporary-assignment observations absent. |
| H7 | K2 dismissal writer traced. | Transfer, captivity, head death and succession transitions not observed. |
| H8 | Metadata dependency inspected. | Generated child/custom hero with paired runtime reads unavailable so far. |
| H9 | K2 native unpaid-salary branch traced; K10 score changed with source. | Matched service/control dates and individual salary/residence/standing factors absent. |
| H10 | K9/K12 disabled invitation, K11 dismissal/re-entry, K13 dispatched refusal and cancelled oath proposal. | Invitation cancellation, post-refusal raw/roster state, next-tick persistence and exact runtime event route remain unobserved. |

A1–A10 each have partial evidence and explicit gaps in findings. Primary oath-first: K10 shows mod-assisted oath and service overlap, but separate invitation, T0–T1 raw service write, tick, repair-off reload and rewind remain open. Service-first untested. No inferred completion from UI descriptions or synthetic replay. Current wire omits household identity; server cannot replay that missing source. K7 replay covered real personal-bond captures and baseline DAO on both services, with empty pending state; broader requested matrix remains open.

## Work log

- Resumed by reading plan, worksheet protocol, repository instructions, computer-use skill and existing reports. Verified the running game window and existing scratch artifacts. The native-only profile and live Steam session are distinct. No game mutation or production code change made in this resumption.

- K11: successfully loaded the copied Guandu post-oath save through the isolated UI with observer only; no bridge sync/repair plugin. At March 5 and March 8, Xun Yu had field 1, stage 7, outgoing 4 and oath 700; visible roster included him. On March 8, Proposal action yielded no-longer-Associate notification and field 0; a second action yielded become-Associate and field 1; stage 7 and oath 700 persisted in sampled Xun Yu → Cao Cao state. Re-entry roster displayed him once. See K11 in findings for limitations and exact scratch trace. The action labels were obscured; no claim of ordinary first invitation or exact route. Next: save a new isolated checkpoint and test reload/rewind, then check a household-only control and remaining matrix. The isolated game is currently on Family → Reassign after re-entry.

- K11 continued: isolated slot 5 saved the March 8 re-entry (`8c457c48d4c60db27eb984317548fa1f356195aa7889c3686d5226f9c50d56da`); UI reload retained Xun Yu in Reassign. Restored the copied March 1 pre-oath checkpoint in isolated slot 3; sampled Xun Yu field 0, stage 5, outgoing 4, oath absent and visible roster omitted him. No bridge/server sync, next tick or full journal audit. Steam slots 3 and 4 still match K10 hashes. Prior isolated slot 3 backed up under `%TEMP%/hvtk-phase0a1-27142855/isolated-slot3-before-guandu.dat`. Current isolated UI is the March 1 Reassign screen. See K11 findings.

- K12: restored baseline, traveled to Luoyang and visited Xun Yu on March 4. Same-faction Magistrate, Best Friend (4), score 902; Invite to Family was dim and a click only opened help. Two lit social-will icons versus displayed cost 3 confound the level gate. No dispatched refusal or service-first transition. Current isolated UI remains in this visit with the invitation help open.

- Durable private evidence copy: `%LOCALAPPDATA%/HVTKLab/phase0a1-evidence-27142855/`. `k11-k12-interactive.jsonl` SHA-256 `1263747727014165fcf7b1123e013d39839f9a76ec6483bc2cc777b4144d2774`; `k11-post-reentry.dat` matches the slot 5 hash above. The live scratch trace may grow beyond this copied snapshot.

- K13: continued the isolated K12 branch to June 19. Four lit social-will icons with Best Friend (4); Invite to Family dispatched a same-faction refusal. Returning UI still showed score 903 and the three measured counters unchanged, but no independently timed post-response storage or roster read. The oath proposal reached a confirmation; Never Mind cancelled it. Computer Use was stopped by the user before a new pre-oath save. See K13 findings and private trace copy `k13-interactive-through-june19.jsonl` (SHA-256 `68f060b84d2371d3bf9b20c9104537c01ed4496246d95ad0403521b8c577ea08`).
