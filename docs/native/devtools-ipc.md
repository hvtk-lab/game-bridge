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
- Production metric commands are untouched: they keep passing `adjust=false`
  to the native setters with production Favor compensation. Devtools probes
  call only the requested non-zero native setters directly (no Favor
  compensation) so cross-metric side effects of Respect/Gratitude/Approval
  and `adjust=true` can be measured cleanly.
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

1. Build the plugin with `-p:DevTools=true`, install the DLLs over a
   throwaway save if you plan to mutate metrics.
2. Start the game and load the save; confirm
   `Social Bridge devtools listening on 127.0.0.1:18421.` in the BepInEx log.
3. In `game-companion`, run the desktop app with `--devtools`
   (add `--bridge-port <port>` if you overrode the bridge port).
4. Pick an NPC, a metric, a delta and the adjust flag; apply and compare
   before/after per metric. Repeat with the opposite flag on the same
   baseline to isolate the flag's effect.

## Verification status

Unit tests cover the queue hand-off, wire round-trip and port resolution
(`DevToolsQueueTests`, `SidecarEnvironmentTests`). The HTTP server itself was
exercised over real loopback HTTP with a simulated game-thread drain
(health/roster/metrics plus the 400/404 paths). The remaining reality check
is in-game: native setter effects, caps, and any stage progression side
effects can only be observed against the running game.
