# SEC-019 — dependency-safe chat anti-flood slice

Status: **READY for source implementation** (2026-12-28); full SEC-019 **IN_PROGRESS**, not complete. Required family includes chat/global/login/registration/events; this slice only handles the existing typed vSRO 1.188 client chat opcode `0x7025`. No native or authoritative game mutation is invented to bypass B-1/B-2/B-3.

## Per-side matrix and acceptance before code

| Side | Required here | Contract / reason / gate |
|---|---|---|
| DuckSoup packet edge | YES | Existing `IServerManager.RegisterClientHandler<CLIENT_CHAT_REQUEST>` at Agent server; `PacketResultType.Block/Disconnect` prevents forwarding in `FakeSession`; no parallel loader or new opcode. A prior terminal packet result must not be undone. |
| Product plugin | YES | `ChatFloodModule : FeatureModuleBase`, per-session GUID monotonic limiter with bounded tracked sessions, fixed-window total chat + stricter global budget; no unbounded content/IP history or packet-path DB I/O. |
| Filter DB | YES | Existing setting snapshots, installation-scoped startup hydration and honest owner acknowledgment; no new game tables/migration required. Live SQL B-2. |
| CMP | YES | Existing real generic module settings endpoint + display; CustomerAdmin + SEC-019 entitlement and exact expected revision required. No unauthenticated self-test route. |
| CAP | Entitlement only | Existing license/entitlement operations; no player mute/kick endpoint. |
| GS / SM | NOT_REQUIRED for chat edge | Blocking a client request before server delivery is a proxy operation; server authority remains for all gameplay. Login/registration/events/reward escalation remain separate unimplemented subpaths. |
| Native UI / assets | NOT_REQUIRED for edge policy | Existing client chat request/response; do not introduce a decorative in-game toggle, invented error payload, arbitrary URL or packet. Live client behavior still B-3. |
| Packaging | YES | Existing `plugins/ChatFloodModule/plugin.json` convention; deploy matching 0.2.0 product contracts. Commercial redistribution B-6. |

## Runtime policy design

Use a server-owned immutable policy and process-monotonic time. Per-session total count and per-session global count share one window; Global attempts consume both budgets, so cycling channels cannot evade total. All supported non-global chat types are rate-limited too; validate enum/message/PM receiver bounds first, reject unknown types, never infer GM exemptions from client-supplied `ChatType`. Character login/reconnect does not imply an IP/account-wide ban: per-session scope is explicitly a limitation.

Bound state and idle lifetime. When full, reclaim only expired idle entries at a bounded cadence; a new untracked session is rejected rather than evicting an active session/resetting its quota. Do not extend idle lifetime on blocked spam. Reconfiguration must not wipe counters or allow existing sessions to acquire a fresh budget. Preserve total/global violations until disconnect/idle expiry; clamp time regressions. Use a bounded one-per-window security event and no chat content/IP/password logs. Source tests use a test-only clock/runtime/store, never production mocks.

`Enabled`, `WindowSeconds`, `MaxMessages`, `MaxGlobalMessages`, `MaxMessageCharacters`, `DisconnectAfterViolations` are validated owner-consumed settings. `MaxTrackedSessions`/idle retention are bounded deployment safeguards, not client inputs. IMMEDIATE settings become effective only after a live packet-handler owner applies the new immutable policy; saved/hydrated values alone do not acknowledge runtime. Failed host attach/hydration remains unavailable. Changes that affect window timing take effect without resetting current window credits.

## Honest response and acceptance gates

No successful chat ACK is synthesized for a dropped request, and no undocumented `0xB025` error payload is invented. The foundation `SERVER_CHAT_RESPONSE` includes a `ChatErrorCode` field but its client-state compatibility (including the `%d seconds` error's tail) is not proven without B-3. Therefore the source edge will block over-budget requests and disconnect at the configured repeated-violation threshold; **client unlock/feedback UX must be verified on staging before claiming full SEC-019 acceptance**.

Unit/packet tests must cover first/boundary/total/global limits, channel-switch bypass, concurrency, state-cap exhaustion/idle reclamation, no refresh on blocked flood, policy changes without quota reset, monotonic regression, malformed/unknown/oversize/PM requests, prior terminal results, enable/disable/reload/dispose and deferred effective state without host. Actual packet pipeline integration, real module control with test-only persistence, and source build/security audits are required; load measurements are not production SLO claims. No arbitrary game actions or raw SQL are exposed.
