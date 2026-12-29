# Devtools IPC — Command Playground probe

Developer-only loopback IPC between the `game-companion` desktop app and the
bridge plugin, built to verify the four native player-metric setters
(Favor / Respect / Gratitude / Approval) directly instead of inferring their
effects from gameplay events.

## Boundary rules

- The endpoint exists only in dev builds: build the plugin with
  `-p:DevTools=true` (defines `HVTK_DEVTOOLS`). Production builds compile the
  whole `DevTools/` folder, the coordinator drain, and the plugin startup
  hook out.
- It binds `127.0.0.1` only (default port 18421, override with
  `HVTK_DEVTOOLS_PORT` in `hvtk.env` or the environment).
- Mutations never execute on the HTTP thread. Requests queue onto
  `DevToolsQueue` (Core, pure C#) and the world lifecycle coordinator applies
  them inside its game-frame hook, reading counters before and after.
- Both production metric commands and devtools probes invoke only the
  requested non-zero native setters directly via `HeroInterop.ApplyDirect`
  (no `residualFavor` compensation). Production commands pass `adjust=true`
  so native scaling and stage checks run; devtools probes let the caller
  choose `adjust=false` or `adjust=true` explicitly to compare behavior.
- Timed-out probes (`504`) mark their queued request cancelled so the game
  thread skips it instead of applying a late mutation on a later frame.
- The wire shapes live in `Hvtk.Bridge.Core/Wire/DevToolsWire.cs`, outside the
  gameplay contract (`hero-ai-contract`) on purpose: this is tooling
  protocol, not gameplay protocol.

## Endpoints

| Route | Purpose |
|---|---|
| `GET /api/devtools/health` | `{ bridgeOnline, worldReady, playerId }` |
| `GET /api/devtools/heroes` | Roster snapshot from the social session (`409` until a world is loaded) |
| `POST /api/devtools/metrics` | `{ heroId, delta, adjust }` → before/after counters, stage, displayed level/type, and profile limits (`400` zero delta or player target, `404` unknown hero, `409` world not ready, `504` timeout) |

## Try it

1. Build [Social UI and its dependencies](../../AGENTS.md#3-build-and-verification) with `-p:DevTools=true`. Keep development binaries out of release packages.
2. Use the existing install and profile. Before a mutation, back up the relevant save and use an unused slot. Preserve the original and restore the normal binaries afterward. Confirm `Social Bridge devtools listening on 127.0.0.1:18421.` in the BepInEx log.
3. Launch the [companion desktop tool](https://github.com/hvtk-lab/game-companion/blob/main/README.md#developer-tools-desktop) with `--devtools`. Match the port with `--bridge-port <port>` if overridden.
4. Pick an NPC, a metric, a delta and the adjust flag. Apply and compare
   before/after per metric. Repeat with the opposite flag on the same
   baseline to isolate the flag's effect.

## Verification status

Unit tests cover the queue hand-off, cancellation on timeout, wire
round-trip, and port resolution (`DevToolsQueueTests`,
`SidecarEnvironmentTests`). End-to-end in-game verification against Steam
build 27142855 (`Lu Jun` and `Ma Midi`, both `adjust=false` and
`adjust=true`, plus save/reload persistence) is recorded in
[metric-setter-adjust-flag.md](investigations/metric-setter-adjust-flag.md).
