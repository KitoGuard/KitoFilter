# FEATURE_CATALOG.md — normalized, deduplicated commercial-filter feature catalog

> AGENT.md §6 deliverable (stop gate). Baseline date: 2026-12-27. Seed source: AGENT.md §15.12 consolidated normalized feature families (master discovery checklist), split into independently testable features; vendor inventories §15.3–§15.11; four-repository capability baseline (see `Documentation/Engineering/REPOSITORY_AUDIT.md`).
> ID rules (§15.13): stable, never reused, prefix per domain, 3-digit. One canonical ID per feature; vendor variants become subfeatures only when behavior differs materially.
> Companion artifacts: vendor comparison per §15.14 is encoded in the `Evidence` column via vendor codes; re-check state lives in `Documentation/Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3.2. Dependency matrices: `Documentation/Architecture/FEATURE_SIDE_DEPENDENCY_MATRIX.md`.

## 0. Legend (applies to every row)

**Vendor codes** (per §15.14; `✓` documented/advertised, `—` not listed, `?` unknown, `h` historical, `c` community claim):
`MG`=MaxiGuard, `VP`=VSROPlus, `vX`=vSroMax, `X9`=X9 Filter Guard, `U`=Umbrella Guard, `wF`=wFilter v3, `V7x`=Legacy Venom7x, `SB`=Other source bundle.

**Evidence URLs & dates** (exact URL + date checked is defined once per vendor here; each row's Evidence cell names the vendors + the AGENT.md inventory section that enumerates the family):
| Code | Exact URL | Date checked | Confidence |
|---|---|---|---|
| MG | https://maxiguard.org/docs-site/?lang=en | 2026-12-27 | VENDOR_DOCUMENTED (re-checked) |
| VP | https://vsroplus.com (+ elitepvpers.com/forum/sro-pserver-guides-releases/4938357 supplementary) | 2026-12-27 | VENDOR_DOCUMENTED (re-checked) |
| vX | https://sroway.com/threads/vsromax-filter-thread.1334 (pub 2026-09-15) | 2026-12-27 | VENDOR_CLAIM (re-checked) |
| X9/U/wF/V7x/SB | Exact URLs and retrieval ledger in `COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3.2.1 | 2026-12-28 | X9 full page; wF/V7x/SB original-listing extracts; U partial/index-only. Vendor claims remain claims. |

**Repository status columns** — `D`=DuckSoup core, `P`=DuckSoup Plugins, `K`=SRO_DevKit, `A`=vSRO-ServerAddon; values: `E` verified existing (evidence cited in Dependencies), `P` partial, `N` absent/new, `B` blocked, `?` unknown-needs-verification. §5 vocabulary (`EXISTS/PARTIAL/MISSING/NOT_REQUIRED/UNKNOWN/BLOCKED`) maps to these.

**Sides codes** (Required sides; a feature is not complete until every required side is done; `NOT_REQUIRED` must be justifiable per §15.16):
`PL` packet/protocol, `F` product Filter DB, `G` original game DB (read-only unless additive), `CL` native client, `TX` TextData, `DJ` DDJ, `PK` Media.pk2 merge, `MP` Customer Management Panel, `CA` Central Admin Panel, `SC` scheduler/automation, `RT` realtime transport, `IN` installer/updater.

**Activation** (short forms of `Platform.Contracts.ActivationMode`): `IMM` immediate, `OP` next operation, `TP` next teleport, `LOG` next login, `CR` client restart, `UPD` client update, `FR` filter restart, `GR` gameserver restart, `SM` shardmanager restart, `DM` database migration, `INF` infrastructure change.

**Priority / Complexity / Status**: `P0` core platform, `P1` high, `P2` mid, `P3` later / `S M L XL` / `RESEARCH · DESIGNED · READY · IN_PROGRESS · IMPLEMENTED · TESTED · BLOCKED` (§14). All rows start RESEARCH/DESIGNED until their sides land; `IMPLEMENTED` requires end-to-end (§15.16).

---

## 1. SEC — security, anti-abuse, account/session protection (20 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies (files/symbols/SQL/packets) | Security & failure behavior | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| SEC-001 | Packet framing & length validation | Malformed/truncated/oversized packets dropped before dispatch | MG✓ vX✓ (AG §15.12.SEC, §15.5.A) | P | N | — | — | PL,MP | Typed chat 0x7025 exact framing/trailing/truncation + terminal denial source; global parser/fuzz/security policy still partial | Fail-closed: drop+log; never forward malformed frames | IMM | Current source packet negative tests; full fuzz pending | P0/M | B-2/B-3 live parser/runtime; complete framing family pending | IN_PROGRESS |
| SEC-002 | Opcode allow/deny policy | Configurable per-opcode allow/deny at filter edge | MG✓ vX✓ (AG §15.12.SEC) | P | N | — | — | PL,MP,CA,F | opcode registry (see packet matrix); `filter.SettingValue` rows; hot-reload | Deny = drop+audit; unknown opcode default-deny for C→S in protected state | IMM | Unit: allow/deny matrix cases | P0/M | — | DESIGNED |
| SEC-003 | Opcode rate/cooldown rules | Per-opcode request-rate and cooldown enforcement | MG✓ vX✓ | N | N | — | — | PL,F,MP | rate limiter module; `filter.SettingValue`; in-memory token buckets | Exceed = drop+escalate counter; burst-safe | IMM | Unit: rate-window cases | P1/M | — | DESIGNED |
| SEC-004 | Malformed/duplicate/replay/out-of-state rejection | Replayed or state-inconsistent requests rejected | MG✓ VP✓ vX✓ | P | N | — | — | PL,F | session state machine (NET-012); idempotency keys (`filter.ActionRequest` UNIQUE) | Reject+audit; auto-escalation thresholds | IMM | Unit: replay/state fixtures | P0/M | — | DESIGNED |
| SEC-005 | Per-connection rate limits | Packet/byte/request caps per connection | MG✓ vX✓ | N | N | — | — | PL,MP | connection limiter; per-session counters | Exceed = throttled then kicked; audited | IMM | Unit: limit cases | P1/M | — | DESIGNED |
| SEC-006 | Per-IP connection limits & temp ban | IP connection count/burst; temporary bans | MG✓ VP✓ vX✓ | N | E | — | — | PL,F,MP | `plugins/IPLimit` (verified exists, net10.0, pins DuckSoup.API 2.4.0); ban store F | Ban escalation audited; allow-list overrides | FR | Unit + integration vs plugin | P0/S | B-4 API drift | DESIGNED |
| SEC-007 | HWID/PC limits + exceptions | PC-bound session limits; trusted-user exceptions | MG✓ VP✓ (AG §15.12.SEC) | N | N | — | — | PL,F,MP | HWID capture at handshake; `filter.Customer`-scoped policy | Privacy-bounded (policy: only where reliable) | LOG | Unit: HWID edge cases | P2/L | — | DESIGNED |
| SEC-008 | Scoped connection limits | World/region/event/job-specific connection limits | MG✓ vX✓ | N | N | — | — | PL,G,F,SC | region mapping (VSRO188 entities, `DuckContext`); rule engine | Scoped overrides with precedence rules | IMM | Unit: scope precedence | P3/L | — | DESIGNED |
| SEC-009 | Service exposure & route validation | Gateway/Download/Agent route validation | MG✓ vX✓ (AG §15.5.A) | N | N | — | — | PL,IN | listener topology (NET-001); route table | Unknown route = drop; no direct client→GS exposure | INF | Integration: route matrix | P1/L | B-3 binaries | DESIGNED |
| SEC-010 | Handshake/session validation | Handshake validation; session timeouts | MG✓ | P | N | — | — | PL | SilkroadSecurityAPI handshake; timeout watcher | Timeout = clean close; counters audited | IMM | Unit: timeout cases | P1/M | — | DESIGNED |
| SEC-011 | Core exploit-state validation | Item move/trade/skill/teleport state consistency enforced server-side | MG✓ VP✓ vX✓ (AG §15.12.SEC) | N | N | — | P | PL,G,A | ServerAddon action path; VSRO188 entities; state rules F | Reject illegal transitions; alert operators | IMM | Unit + integration: exploit replays | P0/XL | needs GS-side harness (B-3) | DESIGNED |
| SEC-012 | Bot/automation policy | Policy-based automation enforcement with FP analysis | MG✓ vX✓ (AG §15.5.B) | N | N | — | — | PL,F,MP,CA | policy rules F; detection signals (heuristic only) | Conservative thresholds; operator review first | IMM | Integration: signal fixtures | P3/XL | policy/legal review | DESIGNED |
| SEC-013 | Clientless allow/block policy | Clientless logins allowed/limited/blocked per customer | MG✓ (AG §15.12.SEC) | N | P | — | — | PL,F,MP | `plugins/ClientlessLogin` (exists; behavior audit pending) | Default-deny for unauthenticated clientless flows | FR | Integration: clientless session | P2/M | plugin drift B-4 | DESIGNED |
| SEC-014 | VM/proxy detection (conditional) | Only where technically reliable + legally acceptable | MG? vX✓ | N | N | — | — | PL,MP | opt-in policy; evidence quality gate | Never auto-ban on soft signals alone | IMM | Unit: signal quality | P3/L | legal review | DESIGNED |
| SEC-015 | Ban/allow-list management | IP/HWID bans, allow-lists, operator exceptions, auto-escalation | MG✓ VP✓ vX✓ | N | P | — | — | PL,F,MP,CA | ban registry F; CMP/CAP screens (ADMIN-015) | All changes audited; expiry enforced | FR | Unit + UI tests | P1/M | — | DESIGNED |
| SEC-016 | GM restrictions & command authorization | GM login IP/PC restrictions; GM command auth | MG✓ VP✓ (AG §15.12.SEC) | N | N | — | — | PL,G,F,MP | GM role store; VSRO188 account read-side | Least privilege; every command audited | IMM | Unit: authz matrix | P1/M | — | DESIGNED |
| SEC-017 | Account lock / secondary PIN | Lock, PIN, recovery flow with audit trail | MG✓ (AG §15.13 example SEC-001) | N | N | — | — | PL,F,MP,CL,TX,DJ,PK | `filter.Customer` + credential hash (SHA-256 only); native UI (PLAYER-003) | Hashed storage; rate-limited recovery; audited | LOG | Unit + E2E UI flow | P1/L | — | DESIGNED |
| SEC-018 | Trade-goods CAPTCHA | CAPTCHA on sensitive trade/registration flows | MG✓ (AG §15.12.SEC) | P | P | — | — | PL,F,MP | `plugins/ReplaceCaptcha` (exists) + IBUV interplay (opcode 0x2322 verified) | Duplicate-safe validation; bypass = audit+reject | FR | Integration: captcha flow | P2/M | plugin audit | DESIGNED |
| SEC-019 | Anti-flood (chat/global/login/events) | Flood control on chat, global, login, registration | MG✓ VP✓ | P | P | — | — | PL,F,MP | `platform/src/Modules/ChatFloodModule` + existing 0x7025; total/global monotonic budgets; `SEC-019_CHAT_FLOOD_SLICE.md` | Edge block/disconnect; bounded best-effort scoped audit; no fake ACK or GM-channel exemption | IMM | 53 current-source packet/runtime/loader/audit tests (shared suite) | P1/M | B-2/B-3; client unlock, login/registration/events and broader mute incomplete | IN_PROGRESS |
| SEC-020 | Suspicious-activity review workflow | Security events logged, alerting, operator review | MG✓ | N | N | — | — | F,MP,CA,RT | `filter.AuditRecord` (+2 indexes, migration 0001 E); alert rules | Append-only audit; review state machine | IMM | Unit: alert thresholds | P1/L | RT transport decision | DESIGNED |

## 2. NET — network/proxy/packet protection (14 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| NET-001 | Protected listener topology | All client traffic enters filter-owned listeners | MG✓ vX✓ (AG §15.5.A) | E | N | — | — | PL,IN | DuckSoup NetCoreServer 8.0.7 listeners (verified dep); port map config | Filter is the only client-facing endpoint | INF | Integration: topology scan | P0/M | — | DESIGNED |
| NET-002 | Proxy redirection | Client is redirected to filter; real GS hidden | MG✓ vX✓ | E | N | — | — | IN,MP | redirection config; installer writes client redirect | Real endpoints never exposed to players | INF | E2E: redirect chain | P0/M | — | DESIGNED |
| NET-003 | Packet codec fidelity | Correct framing for vSRO 1.188 C↔S traffic | MG✓ (AG §15.12.NET) | E | — | — | — | PL | SilkroadSecurityAPI (verified dep); 423 declared opcodes (cross-check JSON) | Codec errors = drop+log, never crash | IMM | Regression: fixture corpus | P0/S | — | DESIGNED |
| NET-004 | Edge opcode block/limits | Opcode blocklist + limits enforced at listener | MG✓ vX✓ | P | N | — | — | PL,F,MP | SEC-002/003 share policy store | Default-deny for protected flows | IMM | Unit: edge cases | P0/M | — | DESIGNED |
| NET-005 | Exploit pattern library | Versioned, updatable exploit signatures | MG✓ (AG §15.12.NET) | N | N | — | — | PL,F,CA | pattern store F; pattern schema; CAP editor | Patterns versioned+audited; bad update = rollback | FR | Unit: pattern match | P1/M | — | DESIGNED |
| NET-006 | Handshake redirect | Handshake magic/validation rewritten by filter | MG? vX✓ | N | N | — | — | PL | handshake rewriter module | Invalid handshake = drop | IMM | Unit: handshake cases | P1/M | — | DESIGNED |
| NET-007 | Multi-endpoint single-machine deploy | Gateway/Download/Agent co-hosted | MG✓ vX✓ (AG §15.11) | P | N | — | — | IN | DuckSoup multi-listener; deploy config | Port collisions detected at start | INF | Integration: co-host | P1/M | — | DESIGNED |
| NET-008 | Filter self-protection & fail policy | Per-endpoint fail-open/fail-close decision; health watchdog | — | N | N | — | — | PL,MP,DIAG | watchdog; policy F | Explicit, customer-visible policy; never silent | FR | Unit: failure injection | P0/M | — | DESIGNED |
| NET-009 | Filter→panel realtime transport | Live telemetry to CMP/CAP | VP✓ (live view) | N | N | — | — | RT,MP,CA | SignalR vs WebSocket decision documented in matrices | Authenticated; bounded event rate | FR | Integration: transport | P1/L | design decision pending | DESIGNED |
| NET-010 | Plugin handler isolation | Third-party-ish plugins can't destabilize core | — | E | — | — | — | PL | McMaster.NETCore.Plugins (verified dep); unload semantics | Plugin crash ≠ core crash (verify current behavior) | FR | Unit: fault injection | P1/L | — | DESIGNED |
| NET-011 | Session bandwidth accounting | Per-session byte accounting | MG? | N | N | — | — | PL,F,DATA | counters F (DATA-005) | Bounded write rate | IMM | Unit: accounting | P3/S | — | DESIGNED |
| NET-012 | Session state machine | Track login/select/ingame transitions filter-side | MG✓ | P | N | — | — | PL | state tracker; gates SEC-004/011 rules | Out-of-order transitions flagged | IMM | Unit: state fixtures | P0/M | — | DESIGNED |
| NET-013 | Authenticated client action channel | Client→filter action packets (id+args only) | MG✓ (via UI actions) | N | N | P | — | PL,F,CL | opcode assignment per §2.4 rule (collision-checked); `filter.ActionRequest` | Client never sends SQL; authz server-side | IMM | Unit + E2E: action roundtrip | P0/L | — | DESIGNED |
| NET-014 | Panel↔filter version handshake | Compatibility handshake with CMP/CAP | — | N | N | — | — | RT,IN | version contract (Platform.Contracts contracts-v1) | Version mismatch = explicit error | INF | Unit: handshake | P2/S | — | DESIGNED |

## 4. RULE — gameplay configuration and restrictions (20 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| RULE-001 | Character/mastery caps | Level cap and mastery caps configured per customer | MG✓ VP✓ (AG §15.12.RULE) | N | N | — | E | G,A,MP | ServerAddon INI LEVEL_MAX 110 + masteries 330/220 (verified, MIT) | Caps enforced authoritative GS-side; filter validates | GR | Config roundtrip test | P1/S | — | DESIGNED |
| RULE-002 | Character-count/creation rules | Char slots/creation restrictions | MG✓ | N | N | — | N | G,F,MP,SC | creation hook (AUTO-003); rule rows F | Creation rejected with reason; audited | IMM | Unit: slot edge cases | P2/M | — | DESIGNED |
| RULE-003 | Item plus/blue/option limits | Enchant and option ceilings | MG✓ (AG §15.12.RULE) | N | N | — | N | PL,G,F | VSRO188 item entities (read-side E); validation module | Above-cap = reject+audit | IMM | Unit: plus bounds | P2/M | — | DESIGNED |
| RULE-004 | Social membership constraints | Party/guild/union/academy/Fortress constraints | MG✓ | N | N | — | N | PL,G,F | social entities (read-side E) | Constraint matrix per scope | IMM | Unit: membership cases | P3/L | — | DESIGNED |
| RULE-005 | Item-use restrictions by context | Item use blocked per world/region/event/job/PvP state | MG✓ VP✓ vX✓ (AG §15.12.RULE) | N | N | — | N | PL,G,F,MP | region map; rule engine (RULE-019 infra) | Reject+reason; audited | IMM | Unit: context matrix | P1/L | — | DESIGNED |
| RULE-006 | Skill restrictions by context | Skill use blocked per region/state | MG✓ | N | N | — | N | PL,G,F | skill catalog; state tracker (NET-012) | Reject+reason | IMM | Unit: state cases | P2/L | — | DESIGNED |
| RULE-007 | Persistent action cooldowns | Cooldowns tracked server-side | MG✓ (AG §15.13 example RULE-003) | N | N | — | N | F,PL,SC | `filter.SettingValue` Saved/Effective (migration 0001 E); cooldown store | Server-authoritative; client display advisory only | IMM | Unit: cooldown math | P1/L | — | DESIGNED |
| RULE-008 | Cooldown persistence | Survives relog/restart where required | MG✓ | N | N | — | — | F | persistence in F (RULE-007) | Consistency checked on load | LOG | Unit: relog fixtures | P2/S | — | DESIGNED |
| RULE-009 | Cooldown grouping | Overlapping/grouped cooldown semantics | MG✓ | N | N | — | — | F | group model over RULE-007 | Group rules validated at config time | IMM | Unit: grouping | P3/S | — | DESIGNED |
| RULE-010 | Teleport/Reverse/Return/Trace windows | Restricted by schedule/location | MG✓ vX✓ | N | N | — | N | PL,G,F,SC | schedule engine (EVT-001); teleport ops (opcode 0x705A family verified) | Schedule-aware allow/deny; audited | IMM | Unit: schedule cases | P2/L | — | DESIGNED |
| RULE-011 | Resurrection rules | Delays/destinations/penalties | MG✓ | N | N | — | N | PL,G,A | GS action path (ServerAddon extension) | Penalty application idempotent | OP | Unit: penalty cases | P2/L | B-3 | DESIGNED |
| RULE-012 | Berserk/pet-ride restrictions | Restricted per context | MG✓ | N | N | — | N | PL,F | rule engine | Reject+audit | IMM | Unit: state cases | P3/M | — | DESIGNED |
| RULE-013 | Stall/exchange restrictions | Stall/exchange blocked per location/combat/job/level/cooldown | MG✓ VP✓ vX✓ | N | N | — | N | PL,G,F | stall ops (opcode 0x70B1 verified); region map | Reject+audit; no client-only enforcement | IMM | Unit: restriction matrix | P1/M | — | DESIGNED |
| RULE-014 | Exit/restart combat locks | Exit/restart blocked during combat/events | MG✓ | N | N | — | N | PL,F | combat-state tracker (NET-012) | Block with reason | IMM | Unit: state cases | P2/M | — | DESIGNED |
| RULE-015 | PK/PvP/duel rules | Points/drops/penalties/ranking controls | MG✓ VP✓ vX✓ | N | N | — | N | PL,G,F,DATA | PK entities (read-side E); DATA-002 | Drops deterministic+logged | IMM | Unit: PK math | P2/L | — | DESIGNED |
| RULE-016 | NPC/monster/drop controls | Spawn/attack/drop/interaction controls | MG✓ VP✓ (AG §15.12.RULE) | N | N | — | N | PL,G,A,SC | spawn rules; GS actions | Changes audited; safe rollback | GR | Integration: spawn cases | P2/L | B-3 | DESIGNED |
| RULE-017 | Presentation rules | Buff removal/camera/name visibility | MG✓ | N | N | — | N | PL,CL | client settings (CLIENT-012) | Operator-controlled presentation only | CR | Manual verify | P3/M | — | DESIGNED |
| RULE-018 | Premium/mall item behavior | Premium/Avatar/Devil/mall item behavior controls | MG✓ | N | N | — | N | PL,G,F,MP | entitlement store F | Entitlement checked authoritative | LOG | Unit: entitlement cases | P2/L | — | DESIGNED |
| RULE-019 | Per-region scoping engine | World/region scoped config (shared infra) | MG✓ vX✓ (AG §15.5.D) | N | N | — | — | F,MP | region↔world map (VSRO188 entities E); scope resolver | Scope precedence defined+tested | IMM | Unit: resolution | P1/M | — | DESIGNED |
| RULE-020 | INI patch pack integrity | DevKit/ServerAddon INI patch set applied consistently | — | — | — | E | E | A,K | ServerAddon INI patches (0x70A7 exploit fix, UNIQUE_LOGS 32/33 verified); DevKit LoadGameOption hook | Patches versioned; drift detection | GR | Patch diff test | P1/S | — | DESIGNED |

## 5. JOB — job/trade systems (12 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| JOB-001 | Job mode config / TriJob | Job mode selection; TriJob where compatible | MG✓ VP✓ (AG §15.12.JOB) | N | N | — | N | PL,G,F,MP | job config F; VSRO188 job entities (read-side E) | Mode changes validated+audited | OP | Unit: mode transitions | P2/L | — | DESIGNED |
| JOB-002 | Job type/suit validation | Suit/type consistency enforced | MG✓ | N | N | — | N | PL,G,F | suit validation module | Invalid suit = reject+audit | IMM | Unit: suit cases | P2/M | — | DESIGNED |
| JOB-003 | Job creation requirements | Level/gold requirements | MG✓ | N | N | — | N | PL,G,F | requirement rules | Reject with reason | IMM | Unit: thresholds | P3/S | — | DESIGNED |
| JOB-004 | Job EXP rules | Gain/loss and caps | MG✓ | N | N | — | N | PL,G,A | EXP rules; GS action path | Idempotent application | OP | Unit: EXP math | P2/M | B-3 | DESIGNED |
| JOB-005 | Job penalties | Join/leave/death/logout/violation penalties | MG✓ | N | N | — | N | F,PL,A | penalty rules F | Idempotent; audited | OP | Unit: penalty cases | P2/L | — | DESIGNED |
| JOB-006 | Job PC/IP/HWID limits | Per-PC job session limits | MG✓ VP✓ | N | N | — | N | PL,F | SEC-007 infra | Exceptions audited | LOG | Unit: limit cases | P3/M | — | DESIGNED |
| JOB-007 | Trader goods validation | Purchase/sale/pickup/drop/transport-pet validation | MG✓ VP✓ | N | N | — | N | PL,G,F | goods rules; trade opcodes (0x7081 exchange verified) | Illegal goods flow rejected | IMM | Unit: goods cases | P2/L | — | DESIGNED |
| JOB-008 | Route rewards & multipliers | Route completion rewards; party multipliers | MG✓ | N | N | — | N | F,G,A,SC | reward calc; transaction-safe grant (ITEM-004) | Duplicate-safe; audited | OP | Unit: reward math | P2/L | — | DESIGNED |
| JOB-009 | Job NPC/thief spawn rules | Spawn behavior config | MG✓ | N | N | — | N | G,A,SC | spawn rules (RULE-016 infra) | Audited config changes | GR | Integration: spawn | P3/L | B-3 | DESIGNED |
| JOB-010 | Job PvP rules | Job-vs-job / job-vs-non-job attack rules | MG✓ | N | N | — | N | PL,G,F | PvP rule engine | Reject illegal targets | IMM | Unit: target matrix | P2/L | — | DESIGNED |
| JOB-011 | Job action restrictions | Teleport/trace/reverse/res/stall/exchange/berserk/skill/suit restrictions | MG✓ (AG §15.4.I) | N | N | — | N | PL,F | RULE-005/007/010/013 infra composition | All rejections audited | IMM | Unit: composition matrix | P2/L | — | DESIGNED |
| JOB-012 | Job rankings/counters | Kill/death counters; event integration | MG✓ | N | N | — | N | F,DATA,MP | counters F; DATA-002 | Append-only counters | IMM | Unit: counter math | P3/M | — | DESIGNED |

## 6. SOC — party, guild, union, academy, Fortress (12 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| SOC-001 | Party matching eligibility | Level/job/race/team filters on matching | MG✓ (AG §15.13 example SOC-001) | N | N | — | N | PL,G,F | party ops (opcode 0x7060 verified); eligibility rules | Illegal match rejected | IMM | Unit: eligibility | P2/M | — | DESIGNED |
| SOC-002 | Party master & permissions | Master appointment and permission model | MG✓ | N | N | — | N | PL,F | permission model | Audited changes | IMM | Unit: permission cases | P3/S | — | DESIGNED |
| SOC-003 | Party data/pings/roles/logs | Member data, pings, roles, logs | MG✓ VP✓ | N | N | — | N | PL,DATA | party entities (read-side E) | Logs bounded+retained | IMM | Unit: data cases | P3/M | — | DESIGNED |
| SOC-004 | Party leave/invite protections | Autoleave, invite protection, matching protection | MG✓ | N | N | — | N | PL,F | protection rules | Reject abusive invite patterns | IMM | Unit: abuse cases | P3/M | — | DESIGNED |
| SOC-005 | Guild lifecycle controls | Create/join/leave, member caps, level reqs, penalties | MG✓ | N | N | — | N | PL,G,F | guild entities (read-side E) | Caps enforced authoritative | IMM | Unit: lifecycle | P2/M | — | DESIGNED |
| SOC-006 | Union rules | Union guild caps and chat restrictions | MG✓ | N | N | — | N | PL,G,F | union rules | Enforced server-side | IMM | Unit: caps | P3/M | — | DESIGNED |
| SOC-007 | Grant Name authorization | Grant-name editing restricted+audited | MG✓ VP✓ | N | N | — | N | PL,G,F,MP | name-change rules; audit | Unauthorized changes blocked | IMM | Unit: authz | P2/S | — | DESIGNED |
| SOC-008 | Academy controls | Create/invite/join/leave/ban; mentor/student limits | MG✓ | N | N | — | N | PL,G,F | academy rules | Level/gold reqs validated | IMM | Unit: academy lifecycle | P3/M | — | DESIGNED |
| SOC-009 | Fortress systems | Registration/rewards/kill-death counters/heart damage/history | MG✓ VP✓ (AG §15.4.H) | N | N | — | N | G,F,DATA,MP | fortress entities (read-side E); history F | Counters append-only; rewards idempotent | IMM | Unit: reward math | P2/XL | — | DESIGNED |
| SOC-010 | Guild war/survival/ranking | Guild war, survival, ranking integration | MG✓ | N | N | — | N | G,F,DATA | ranking infra (DATA-002) | Fair tie-breaks documented | IMM | Unit: ranking | P3/L | — | DESIGNED |
| SOC-011 | Event party privacy | Party restrictions inside events | MG✓ | N | N | — | N | PL,F | EVT-014 infra | Event-scoped overrides | IMM | Unit: event cases | P3/M | — | DESIGNED |
| SOC-012 | Fortress War tooling | FW-related operator tools | MG✓ (AG §15.3.A) | N | N | — | N | MP,G,A | ADMIN-007 infra | Dual-control for destructive ops | IMM | UI + authz tests | P3/L | — | DESIGNED |

## 8. ITEM — items, alchemy, inventory, economy (20 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| ITEM-001 | Safe live item delivery | Grant/chest/claim workflows | MG✓ VP✓ (AG §15.13 example ITEM-001) | N | N | — | P | F,G,A,MP,CL | ServerAddon action 1 add-item (verified, `_ExeGameServer`); `filter.ActionRequest` idempotency | Duplicate-safe, transaction-safe, audited (AGENT.md §15.16) | OP | Unit + integration: duplicate grant | P0/L | B-2/B-3 for DB+GS verification | DESIGNED |
| ITEM-002 | Currency transfer & rewards | Gold/Silk/coin/token ops | MG✓ VP✓ | N | N | — | P | F,G,A,MP | ServerAddon action 2 gold delta (verified) | Idempotent, dual-control optional, audited | OP | Unit: currency math | P0/L | same as ITEM-001 | DESIGNED |
| ITEM-003 | Item creation/editing | Identity/race/degree/plus/blue/durability validation | MG✓ | N | N | — | N | F,G,MP | item catalog (VSRO188 entities E); validator | Invalid specs rejected pre-execution | IMM | Unit: validator | P2/L | — | DESIGNED |
| ITEM-004 | Transaction integrity | Idempotency/duplicate prevention shared infra | MG✓ (AG §15.16) | N | N | — | — | F | `ActionRequest` UNIQUE IdempotencyKey + status machine 0–6 (migration 0001 E) | Replays no-op; dead-letter on repeated failure | IMM | Unit: idempotency | P0/M | — | DESIGNED |
| ITEM-005 | Stall/exchange integration | Restriction-aware stalls/exchange | MG✓ | N | N | — | N | PL,F | RULE-013; stall ops (0x70B1 verified) | Restrictions authoritative | IMM | Unit: restriction cases | P2/M | — | DESIGNED |
| ITEM-006 | Offline stall / stall network | Stalls persist/networked | VP✓ vX✓ | N | N | — | N | PL,G,F,CL | client resources; persistence | Feature-flagged per customer | CR | E2E: offline stall | P3/XL | client evidence needed | DESIGNED |
| ITEM-007 | Shop/mall controls | Item mall/NPC/Bank Shop/race exchanger | MG✓ | N | N | — | N | PL,G,F,MP | mall catalog; price rules | Price changes audited | IMM | Unit: price rules | P2/L | — | DESIGNED |
| ITEM-008 | Market price controls | Dynamic shop/market price controls | MG✓ | N | N | — | N | F,SC,MP | price engine SC | Bounded by validation | IMM | Unit: bounds | P3/L | — | DESIGNED |
| ITEM-009 | Silk-per-hour | Time/activity-based Silk rewards | MG✓ | N | N | — | N | F,SC,A | timer service; eligibility rules | Anti-abuse thresholds; audited | IMM | Unit: eligibility | P2/M | — | DESIGNED |
| ITEM-010 | Random reward pools | Lucky Spin/Magic POP/ticket pools | MG✓ (AG §15.12.ITEM) | N | N | — | N | F,MP,SC | **legal/fairness/abuse review required (AGENT.md §15.12.EVT)** | Odds recorded; audited; review gate | IMM | Unit: pool math | P3/L | legal review gate | DESIGNED |
| ITEM-011 | Auto Alchemy / custom rates | Auto-enchants; rate modifiers | MG✓ (AG §15.12.ITEM) | N | N | — | N | PL,G,F,CL | alchemy ops (opcode 0x7150 verified) | Rate bounds validated; game-integrity review | IMM | Unit: rate bounds | P3/L | game-integrity review | DESIGNED |
| ITEM-012 | Astral/Immortal/upgrade caps | Upgrade cap rules | MG✓ | N | N | — | N | PL,G,F | cap validation | Above-cap rejected | IMM | Unit: caps | P3/S | — | DESIGNED |
| ITEM-013 | Live custom scrolls | Gender/race/job/appearance scrolls — only when data/media/client support proven | MG✓ VP✓ (AG §15.12.ITEM) | N | N | — | N | F,G,CL,PK,TX,DJ | **proof gate: DDJ+TextData+entity support must be verified first** | Feature withheld until proof complete | CR | E2E: appearance change | P3/XL | B-3 client + asset proof | DESIGNED |
| ITEM-014 | Inventory sorting/expansion | Sort/expand inventory/storage/pet/guild storage | MG✓ | N | N | — | N | PL,G,F,CL | inventory ops (0x7034 verified) | Expansion grants audited | IMM | Unit: sort + grant | P2/M | — | DESIGNED |
| ITEM-015 | Pet inventory/pickup filters | Pet transfer + pickup filtering | MG✓ | N | N | — | N | PL,F,CL | pet entities; filter rules | Rules server-validated | IMM | Unit: filter cases | P3/M | — | DESIGNED |
| ITEM-016 | Best-slot placement | Auto-placement to best slot | MG✓ | N | N | — | N | PL,CL | placement rules | Advisory + validated moves | IMM | Unit: placement | P3/M | — | DESIGNED |
| ITEM-017 | Item binding | Bind to account/character | MG✓ | N | N | — | N | F,G,PL | binding rules | Binding enforced on transfer paths | IMM | Unit: transfer attempts | P3/M | — | DESIGNED |
| ITEM-018 | Item comparison/tooltip | Comparison UI in client | MG✓ | N | N | P | — | CL,PK,DJ,TX | DevKit IF* tooltips; DDJ assets | N/A (presentation) | CR | Manual verify | P3/M | B-1 build | DESIGNED |
| ITEM-019 | Trade CAPTCHA & anti-dup | Trade-time CAPTCHA; duplicate-safe purchase | MG✓ | P | P | — | — | PL,F | SEC-018/ITEM-004 infra | Bypass attempts audited | IMM | Integration: trade flow | P2/M | — | DESIGNED |
| ITEM-020 | Purchase/sale event hooks | Hook points for rules/audit on trades | MG✓ (AG §15.12.AUTO hooks) | N | N | — | N | PL,F,SC | AUTO-003 hook registry | Hooks bounded (no sync DB in handler) | IMM | Unit: hook isolation | P2/M | — | DESIGNED |

## 9. EVT — event and scheduler systems (18 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| EVT-001 | Scheduler & recurrence engine | Timezone-aware recurring events; chaining | MG✓ VP✓ vX✓ (AG §15.13 example EVT-001) | P | N | — | — | F,SC,MP,CA | Quartz (verified DuckSoup dep); schedule store F | Missed-run policy explicit | FR | Unit: recurrence + TZ | P0/L | — | DESIGNED |
| EVT-002 | Registration/check-in | Waiting room, check-in, cancellation | MG✓ | N | N | — | N | PL,F,CL | registration store; PLAYER-002 UI | Registration validated; caps enforced | IMM | Unit: lifecycle | P1/L | — | DESIGNED |
| EVT-003 | Participant eligibility | Level/job/party/guild/PC constraints | MG✓ | N | N | — | N | PL,F | EVT-015 rules | Reject with reason; audited | IMM | Unit: eligibility | P1/M | — | DESIGNED |
| EVT-004 | Timed unique spawning | Scheduled unique/monster spawns + cleanup | MG✓ VP✓ vX✓ | N | N | — | N | G,A,SC | spawn scheduler; VSRO188 spawn entities (read-side E) | Spawn changes audited; cleanup guaranteed | GR | Integration: spawn/cleanup | P1/L | B-3 | DESIGNED |
| EVT-005 | Reward distribution | Claim validation + distribution | MG✓ | N | N | — | N | F,A,MP | ITEM-004 idempotency; claim store | Duplicate claims impossible | IMM | Unit: claim dedupe | P1/M | — | DESIGNED |
| EVT-006 | PvP arena formats | CTF/BA/LMS/FFA arena events | MG✓ (AG §15.3.A) | N | N | — | N | PL,G,F,SC,CL | event framework; arena zones | Score integrity server-side | IMM | Integration: arena flow | P2/XL | B-3 | DESIGNED |
| EVT-007 | Team survival formats | Team/Guild/Job Survival; Last Team Standing | MG✓ | N | N | — | N | PL,G,F,SC | EVT-001/003/005 infra | Same as EVT-006 | IMM | Integration: team flow | P2/XL | B-3 | DESIGNED |
| EVT-008 | Objective formats | Battle Royale/Defend Tower/Castle/Madness/Cataclysm/Perennial/Styria | MG✓ | N | N | — | N | PL,G,F,SC | EVT-001/003/005 infra | Same as EVT-006 | IMM | Integration: objectives | P3/XL | B-3 | DESIGNED |
| EVT-009 | Unique events | Unique Slayer/Matching/Boss Job/Unique Event/Roc/Bone Roc | MG✓ VP✓ (`_RefEventRegister` naming = behavior example ONLY, never copied) | N | N | — | N | G,F,SC | unique spawn tracking; VSRO `_UniqueMatchingAreas`-analog (read-side only) | Matchmaking fairness documented | IMM | Integration: matching | P2/L | — | DESIGNED |
| EVT-010 | Social events | Hide & Seek/Search & Destroy/Kill the GM/GM Killer/Trivia/Math/Drunk/Tai Xiu/XSMB (market names preserved as discoveries) | MG✓ (AG §15.5.I) | N | N | — | N | PL,F,SC | event framework | **Gambling-like variants: legal review gate** | IMM | Unit: trivia/score | P3/L | legal review gate | DESIGNED |
| EVT-011 | Economy events | Lucky Staller/Alchemy event/First Type/Retype/Lottery/Lucky Party Number | MG✓ | N | N | — | N | PL,F,SC | ITEM-010 gate | Same legal gate | IMM | Unit: scoring | P3/L | legal review gate | DESIGNED |
| EVT-012 | Auto Caravan | Automated caravan event | MG✓ | N | N | — | N | PL,G,A,SC | job integration (JOB-*) | Route integrity enforced | IMM | Integration: caravan | P3/L | B-3 | DESIGNED |
| EVT-013 | Attendance-style events | Longest Online/Timer Only | MG✓ | N | N | — | N | F,SC | timer service | Anti-AFK policy documented | IMM | Unit: timers | P3/M | — | DESIGNED |
| EVT-014 | Event privacy & scoping | World/region restrictions per event | MG✓ | N | N | — | N | PL,F | RULE-019 scope engine | Scope precedence tested | IMM | Unit: scoping | P2/M | — | DESIGNED |
| EVT-015 | Event constraints | Equipment/level/job/party/guild/PC constraints | MG✓ | N | N | — | N | PL,F | EVT-003 shared rules | Enforced server-side | IMM | Unit: constraint matrix | P2/M | — | DESIGNED |
| EVT-016 | Event counters/leaderboards | Kill counters, leaderboards | MG✓ | N | N | — | N | F,DATA,CL | DATA-002; PLAYER-010 UI | Append-only counters | IMM | Unit: counters | P2/M | — | DESIGNED |
| EVT-017 | Event notices | Event announcements + client notification | MG✓ | N | P | — | — | PL,F,SC,CL | NoticeModule alpha3 typed notice/scheduler/gateway source + CMP SendNotice; original AutoNotice remains a stub | Rate-limited; audited | IMM | Unit: notice path | P1/M | B-2/B-3 full host/client/event acceptance | IN_PROGRESS |
| EVT-018 | Event audit history | Full event audit trail | MG✓ | N | N | — | — | F,MP,CA | `filter.AuditRecord` (E) | Append-only | IMM | Unit: audit queries | P1/S | — | DESIGNED |

## 11. PLAYER — native player services and UI (18 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| PLAYER-001 | Native event schedule UI | In-client schedule window | MG✓ (AG §15.13 example PLAYER-001) | N | N | P | — | CL,PK,TX,DJ,PL,F | DevKit traditional path (CIFMainFrame+CIRMManager, verified); resinfo+ginterface merge; EVT-001 data | Read-only UI; no client authority | CR | E2E: window + data (checklist NATIVE_UI_WORKFLOW) | P1/L | B-1 build | DESIGNED |
| PLAYER-002 | Event registration UI | Register/check-in from client | MG✓ | N | N | N | — | CL,PL,F | NET-013 action channel; PLAYER-001 window | Server validates every action | IMM | E2E: registration | P2/L | B-1/B-3 | DESIGNED |
| PLAYER-003 | PIN/recovery native flow | Account lock/PIN dialogs | MG✓ | N | N | N | — | CL,F,TX | SEC-017 backend; native dialogs | Rate-limited; hashed | LOG | E2E: PIN flow | P2/L | B-1 | DESIGNED |
| PLAYER-004 | Title manager | Custom titles/colors UI | MG✓ (AG §15.3.B) | N | N | N | — | CL,F,G,TX,PK | native window; title store F | Titles granted server-side only | CR | E2E: title apply | P2/L | B-1 | DESIGNED |
| PLAYER-005 | Name/guild colors & tags | Presentation customization | MG✓ | N | N | N | — | CL,F,TX,PK | client resources; color rules | Operator-bounded palettes | CR | Manual + E2E | P3/L | B-1 | DESIGNED |
| PLAYER-006 | Achievements | Achievement system + claims | MG✓ (AG §15.3.B) | N | N | N | — | CL,F,G,TX,DJ | achievement engine F; claims via ITEM-004 | Claims idempotent | IMM | E2E: achievement claim | P2/XL | B-1/B-3 | DESIGNED |
| PLAYER-007 | Attendance & daily rewards | Daily/weekly/monthly rewards | MG✓ VP✓ | N | N | N | — | CL,F,A,SC | attendance engine; EVT-013 timers | Idempotent daily grants | LOG | E2E: daily claim | P2/L | B-3 | DESIGNED |
| PLAYER-008 | Battle Pass | Progression + rewards | MG✓ | N | N | N | — | CL,F,A,MP | progression store F | Anti-abuse thresholds | LOG | E2E: progression | P3/XL | B-1/B-3 | DESIGNED |
| PLAYER-009 | Item chest claim UI | Live item chest claim | MG✓ | N | N | N | — | CL,F,PL | ITEM-001 delivery; native window | Claim idempotent | IMM | E2E: chest claim | P2/L | B-1 | DESIGNED |
| PLAYER-010 | Rankings/unique status/DPS | Dynamic ranking, unique history/target, DPS meter | MG✓ (AG §15.3.C) | N | N | N | — | CL,F,PL,DATA | DATA-002 feeds; native windows | Read-only; server-computed values | CR | E2E: data refresh | P2/L | B-1 | DESIGNED |
| PLAYER-011 | Info panels | Character/party/guild info panels | MG✓ | N | N | P | — | CL,PK,TX | DevKit CIF* panels (read-side E in ClientLib) | Read-only | CR | Manual verify | P3/M | B-1 | DESIGNED |
| PLAYER-012 | Player commands | Authorized in-game commands | MG✓ VP✓ | N | N | N | — | CL,PL,F | command parser; ADMIN-007 authz path | Every command authorized+audited | IMM | Unit: authz matrix | P2/M | — | DESIGNED |
| PLAYER-013 | Message center | Notifications/notices/changelog UI | MG✓ | N | N | N | — | CL,F,TX | native window; notice feed F | Rate-limited rendering | CR | E2E: notice display | P2/M | B-1 | DESIGNED |
| PLAYER-014 | Preferences & self-service | Character preferences panel | MG✓ | N | N | N | — | CL,F | preference store F | Scope-limited self-service | IMM | E2E: preference apply | P3/M | B-1 | DESIGNED |
| PLAYER-015 | Chat enhancements | Item link/emoji/timestamps/colors/mute | MG✓ (AG §15.13 example CLIENT-001) | N | N | P | — | CL,PK,DJ,TX,PL | DevKit chat path (0x7025 verified); chat render hooks | No client-only enforcement (SEC-019 server-side) | CR | Manual + E2E | P2/L | B-1 | DESIGNED |
| PLAYER-016 | Colored globals w/ item links | Global chat with item links | MG✓ (AG §15.3.G) | N | N | P | — | CL,PL,TX | PLAYER-015 infra; item-link protocol | Rate-limited; audited | CR | E2E: global render | P2/M | B-1 | DESIGNED |
| PLAYER-017 | In-game web links | Only if native architecture supports safe impl | MG✓ | N | N | ? | — | CL | **feasibility gate: no arbitrary process/browser launch; policy-validated URLs only** | URL allowlist; never exec code | CR | Review + E2E | P3/L | feasibility pending | DESIGNED |
| PLAYER-018 | Custom notices | Server-driven custom notices | VP✓ | P | P | — | — | PL,F,SC,CL | AutoNotice implementation; EVT-017 | Rate-limited | IMM | Integration: notice | P1/M | — | DESIGNED |

## 12. CLIENT — native client usability/presentation (16 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| CLIENT-001 | Native main menu & extra icons | Menu entries + side icons | MG✓ (AG §8 mandatory) | N | N | P | — | CL,PK,DJ,TX,PL | `CAlramGuideMgrWnd::CreateGuideIcon` hook (0x0065c6f0 verified); 3-state DDJs | Icons map to real actions only (AGENT.md §8) | UPD | E2E per icon | P0/L | B-1 build + DDJ generation tooling | DESIGNED |
| CLIENT-002 | Action buttons | Buttons trigger real authorized actions | MG✓ | N | N | N | — | CL,PL,F | NET-013; ONG_COMMAND (verified) | Same authz as PLAYER-012 | IMM | E2E: button action | P1/M | B-1 | DESIGNED |
| CLIENT-003 | Auto Potion | HP/MP/cure automation policy | MG✓ | P | N | P | — | CL,PL,F | DevKit CGInterface autopotion timers (verified); policy F | Client automation allowed; server validates effects | IMM | Manual + policy tests | P2/M | B-1 | DESIGNED |
| CLIENT-004 | Pet potion/pickup filters | Pet automation filters | MG✓ | N | N | N | — | CL,PL | pickup filter rules | Server validates pickups | IMM | Manual | P3/M | B-1 | DESIGNED |
| CLIENT-005 | Auto stat/skill | Auto stat/skill/mastery controls | MG✓ | N | N | N | — | CL,PL,F | point rules; validated requests | Server caps authority (RULE-001) | IMM | Manual | P3/M | B-1 | DESIGNED |
| CLIENT-006 | Auto equipment profiles | Icon/login/teleport-triggered profiles | MG✓ (source-product advertised) | N | N | N | — | CL,PL,F | profile store F; trigger hooks | Action validation identical to manual | IMM | Unit: triggers | P3/L | B-1 | DESIGNED |
| CLIENT-007 | Inventory UX | Pages/extended tooltips/auto-sort/quickbar | MG✓ | N | N | P | — | CL,PK,DJ,TX | DevKit inventory ops (0x7034 verified) | Presentation only | CR | Manual | P3/L | B-1 | DESIGNED |
| CLIENT-008 | Combat info | Monster HP display/party role icons | MG✓ | N | N | N | — | CL,PK,DJ,TX | entity data via verified CIC* wrappers | Read-only | CR | Manual | P3/M | B-1 | DESIGNED |
| CLIENT-009 | AFK bubbles/indicators | AFK bubble + macro indicator | MG✓ | N | N | N | — | CL,PK,TX | state tracker | Presentation only | CR | Manual | P3/S | B-1 | DESIGNED |
| CLIENT-010 | Chat presentation extras | Emoji/colored globals/custom sounds/price format | MG✓ | N | N | P | — | CL,PK,DJ,SO,TX | PLAYER-015 infra; sound assets | Presentation only | CR | Manual | P3/M | B-1 | DESIGNED |
| CLIENT-011 | Custom login/loading screens | Branded login/loading | MG✓ | N | N | N | — | CL,PK,DJ | login screen resources (`ps*.txt` path verified) | Image-only; no logic | UPD | Manual | P3/M | B-1 | DESIGNED |
| CLIENT-012 | Map/name visual switchers | Map icons/name-title visibility | MG✓ | N | N | N | — | CL,PK,DJ,TX | map resources | Presentation only | CR | Manual | P3/M | B-1 | DESIGNED |
| CLIENT-013 | Old-style EXP underbar | Optional classic underbar | DevKit example (E) | — | — | E | — | CL,PK,DJ | `CNIFUnderMenuBar` + `nifundermenubar.2dt` + DDJs (verified, CONFIG_OLD_UNDERBAR) | Optional per customer | UPD | Manual + E2E | P2/S | B-1 | DESIGNED |
| CLIENT-014 | Combat HUD extras | HUD presentation extensions | MG✓ (AG §15.3.B) | N | N | N | — | CL,PK,DJ,TX | DevKit UI paths | Presentation only | CR | Manual | P3/L | B-1 | DESIGNED |
| CLIENT-015 | Window position persistence | Custom windows remember positions | DevKit (E) | — | — | E | — | CL | `SaveGWndsPostionData`/`LoadGWndsPostionData` hooks (verified, devel 2025-07) | Local-only data | CR | Manual | P2/S | B-1 | DESIGNED |
| CLIENT-016 | Release build hygiene | Dev/debug tools excluded from customer builds | AGENT.md §14/§15 | — | — | E | — | IN | CONFIG_IMGUI exclusion (dcc6d0a rework verified); preset `no-imgui` | Tool surfaces never ship to players | INF | Build audit | P0/S | B-1 | DESIGNED |

## 13. ADMIN — administration, live controls, auditing (16 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| ADMIN-001 | Runtime-state overview | Panels show REAL runtime state (saved vs effective) | AGENT.md §10/§15 (AG §15.3 F/P layer model) | P | P | — | — | F,MP,CA | Real CMP module snapshots/UI; independent saved/persisted/effective revisions + last results; CAP isolated product views | Never fake effective state | IMM | Runtime/persistence truth + local HTTP tests | P0/M | B-2 live DB/core; full overview incomplete | IN_PROGRESS |
| ADMIN-002 | Per-feature enable/disable | Dependency-checked toggles with safe apply | MG✓ (AG §15.13 example ADMIN-001) | N | N | — | — | F,MP,CA | FeatureDefinition/FeatureRuntimeState (migration 0001 E); dependency graph | Invalid transitions rejected; rollback path | IMM | Unit: transition matrix | P0/M | — | DESIGNED |
| ADMIN-003 | Config management | Validation/versioning/rollback/change previews | MG✓ | P | P | — | — | F,MP,CA | SettingDescriptor validation/exact expected revision; durable reservation/audit; generic CMP settings UI; full previews/rollback incomplete | Change previews before apply; audited | IMM | Unit: versioning | P1/L | B-2; full config previews/version rollback pending | IN_PROGRESS |
| ADMIN-004 | Event CRUD & live controls | Scheduler CRUD; live start/stop | MG✓ | N | N | — | — | F,SC,MP,CA | EVT-001; live controls | Audited; guarded transitions | IMM | E2E: event lifecycle | P1/L | — | DESIGNED |
| ADMIN-005 | Session monitoring | Online players/sessions live view | VP✓ (live view) | N | N | — | — | RT,MP,CA | NET-009 transport; session registry | Privacy-bounded; permission-scoped | IMM | Integration: live feed | P1/M | RT decision | DESIGNED |
| ADMIN-006 | Account/character inspection | Search + permitted actions | MG✓ VP✓ | N | N | — | — | G,F,MP,CA | VSRO188 read-side (270 entities E) | Read-side only by default; writes audited | IMM | Unit: permissions | P1/M | — | DESIGNED |
| ADMIN-007 | Operator actions | Notices/GM commands/teleport/revive/spawn | MG✓ VP✓ | N | P | — | P | F,G,A,MP,CA | NoticeModule real typed notices only; guarded control service; other GS mutations unexposed | Allowlisted ops ONLY (no arbitrary SQL, AGENT.md §12) | IMM | Unit: op allowlist | P0/L | B-1/B-2/B-3; raw GS queue not safe/exposed | IN_PROGRESS |
| ADMIN-008 | Grant & correction | Item/currency corrections w/ dual-control | MG✓ | N | N | — | P | F,G,A,MP | ITEM-001/002 paths; dual-control | Confirmations recorded | IMM | E2E: correction | P1/M | B-2/B-3 | DESIGNED |
| ADMIN-009 | RBAC & sessions | Operator roles/scopes/session handling | MG✓ | P | P | — | — | F,MP,CA | `Platform.ControlPlane` + opaque session/PBKDF2/scoped grants/CMP-CAP audiences; separate from legacy JWT | Least privilege; session expiry | IMM | 82 control tests incl auth/session/RBAC/CSRF/HTTP/SQL-source guards | P0/L | B-2 SQL sessions/permission acceptance | IN_PROGRESS |
| ADMIN-010 | Action audit logs | Structured audit of operator actions | AGENT.md §12 | P | P | — | — | F,MP,CA | `SqlControlStore` transactional operation/audit + scoped UI; 0003 `control.Audit`; runtime-security audit best-effort separate | Append-only; queryable | IMM | Unit: audit queries | P0/M | B-2 SQL transaction/permissions/retention | IN_PROGRESS |
| ADMIN-011 | Log reports | Security/error/gameplay logs + history | MG✓ | N | N | — | — | F,MP,CA | DATA-004/007 | Retention policy enforced | IMM | Unit: retention | P2/M | — | DESIGNED |
| ADMIN-012 | Health & metrics | Server health, subsystem status, alerts | VP✓ | N | N | — | — | RT,MP,CA | DIAG-001/005 feeds | Alerts actionable | IMM | Unit: alert rules | P1/M | RT decision | DESIGNED |
| ADMIN-013 | Crash diagnostics | Crash capture + diagnostics | MG✓ | N | N | — | — | DIAG,MP,CA | DIAG-004 pipeline | PII-minimized dumps | FR | Unit: dump handling | P2/M | — | DESIGNED |
| ADMIN-014 | Multi-server awareness | Multi-GameServer/SM awareness | VP✓ | N | N | — | — | F,RT,MP,CA | registry of GS/SM instances; NET-009 | Instance-scoped permissions | IMM | Integration: multi-instance | P2/L | — | DESIGNED |
| ADMIN-015 | Live feature-state controls | Immediate runtime state changes | MG✓ (Conditionals/Command queues) | P | P | — | — | F,RT,MP | Real loaded-module owner apply for supported settings; revision/persistence/ack truth + scoped audit; broader state/revert operations pending | Changes validated+audited+revertible | IMM | Unit: apply/revert | P0/M | B-2 live core/DB; broad state-control paths incomplete | IN_PROGRESS |
| ADMIN-016 | Customer/license/release mgmt | CAP: customers, licenses, releases | AGENT.md §3.4 | P | P | — | — | F,CA,IN | Separate CAP host/UI + static SQL customer/installation/license/entitlement transactions, one-time hashed/redacted keys; releases/rollout/package tiers absent | Secrets never logged; hashed keys | INF | Control authorization/idempotency/one-time-secret/local HTTP tests | P0/L | B-2/B-6; releases/rollout/installer incomplete | IN_PROGRESS |

## 14. AUTO — automation, triggers, queues, scheduled tasks (12 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| AUTO-001 | Scheduled commands/tasks | Recurring scheduled operations | MG✓ (AG §15.12.AUTO) | P | N | — | — | F,SC,MP | Quartz (E); schedule store | Bounded execution; audited | FR | Unit: schedule | P1/M | — | DESIGNED |
| AUTO-002 | Conditional rules | Bounded if-this-then-that rules | MG✓ (Conditionals) | N | N | — | — | F,SC,MP | rule DSL; validation; AUTO-003 hooks | Bounded, validated, audited (no arbitrary SQL) | IMM | Unit: rule eval | P2/L | — | DESIGNED |
| AUTO-003 | Game-event hook framework | Login/create/teleport/kill/alchemy/trade hooks | MG✓ VP✓ (SQL trigger naming = behavior example ONLY) | N | N | — | — | PL,F,SC | hook registry; event taxonomy (verified hook targets in DevKit/ServerAddon where applicable) | Hooks never run inline SQL on game DB | IMM | Unit: hook isolation | P0/L | — | DESIGNED |
| AUTO-004 | Async command queue | Validated asynchronous operations | MG✓ (two command queues claim) | N | N | — | P | F,A,SC | `ActionRequest` status machine (E) | Idempotency+retries+dead-letter | IMM | Unit: queue lifecycle | P0/M | B-2 | DESIGNED |
| AUTO-005 | Queue resilience | Retries/dead-letter/concurrency limits | AGENT.md §12 | N | N | — | — | F,SC | dead-letter store; worker pool | Poison messages quarantined | IMM | Unit: poison cases | P1/M | — | DESIGNED |
| AUTO-006 | DB trigger/procedure integration | Only where actual schema supports | MG✓ (60+ triggers claim = behavior example) | N | N | — | — | G,F | **proof gate: schema + transaction semantics verified first; additive only** | Never modify game DB rows directly | DM | Integration: trigger audit | P2/L | B-2 | DESIGNED |
| AUTO-007 | Startup automation | Server-start hooks | MG✓ | N | N | — | — | F,SC,A | startup hooks | Failures logged not fatal | GR | Unit: startup | P2/S | — | DESIGNED |
| AUTO-008 | Attendance/idle automation | Idle/attendance automation | MG✓ | N | N | — | — | F,SC | timer service | Anti-abuse bounds | IMM | Unit: idle rules | P3/M | — | DESIGNED |
| AUTO-009 | Dual command queues | Fast/slow lanes for command execution | MG✓ (two command queues claim) | N | N | — | — | F,SC | AUTO-004 lanes | Lane isolation; saturation policy | IMM | Unit: lane isolation | P2/M | — | DESIGNED |
| AUTO-010 | Automation chaining | Chained scheduled actions | MG✓ | N | N | — | — | F,SC | chain model over AUTO-001/002 | Cycle detection | IMM | Unit: chains | P3/M | — | DESIGNED |
| AUTO-011 | Announcement automation | Scheduled notices | VP✓ | P | P | — | — | F,SC,PL,MP | NoticeModule alpha3 typed broadcast + scheduler + gateway; existing native notice rendering, no new window required | Rate-limited | IMM / FR (interval) | Notice tests + control/HTTP owner-boundary tests | P1/S | B-2/B-3 live DB/host/client rendering | IN_PROGRESS |
| AUTO-012 | Maintenance mode | Scheduled maintenance automation | MG✓ | N | N | — | — | F,SC,MP,CA | maintenance state machine | Player-visible status honest | IMM | E2E: maintenance | P2/M | — | DESIGNED |

## 15. DATA — analytics, reporting, logging, metrics (10 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| DATA-001 | Unique kill history | Auditable unique kill records | MG✓ (AG §15.13 example DATA-001) | N | N | — | N | F,G,PL,MP | unique kill events (hook); history F | Append-only; queryable | IMM | Unit: history | P1/M | — | DESIGNED |
| DATA-002 | Rankings & trends | Player/gameplay rankings + trends | MG✓ | N | N | — | N | F,DATA,MP | aggregation jobs; snapshot tables | Bounded aggregation windows | IMM | Unit: aggregation | P2/M | — | DESIGNED |
| DATA-003 | Abuse analytics | Security analytics + alert thresholds | MG✓ | N | N | — | — | F,SEC,MP,CA | SEC-020 feeds; threshold rules | Alerts to review workflow | IMM | Unit: thresholds | P2/L | — | DESIGNED |
| DATA-004 | Structured logging | Unified logging pipeline + retention | AGENT.md §12 | P | N | — | — | F,MP,CA | log pipeline; levels | Retention enforced; no secrets | FR | Unit: retention | P0/M | — | DESIGNED |
| DATA-005 | Metrics & tracing | Metrics + trace correlation | AGENT.md §12 | N | N | — | — | F,DIAG,MP,CA | metrics store; trace IDs (ActionRequest) | Bounded cardinality | IMM | Unit: metrics | P1/M | — | DESIGNED |
| DATA-006 | Audit pipeline | Filter DB audit pipeline | AGENT.md §12 | E | — | — | — | F | AuditRecord + 2 indexes (migration 0001 E) | Append-only | IMM | Unit: pipeline | P0/S | — | DESIGNED |
| DATA-007 | Historical reports | Job/PvP/event history reports | MG✓ | N | N | — | — | F,MP,CA | DATA-002 storage; report queries | Read-only | IMM | Unit: reports | P2/M | — | DESIGNED |
| DATA-008 | Economy analytics | Gold/Silk/item flow analytics | MG✓ | N | N | — | — | F,DATA,MP | flow events (ITEM-020 hooks) | Anomaly alerts | IMM | Unit: flows | P3/M | — | DESIGNED |
| DATA-009 | Engagement analytics | Attendance/engagement metrics | MG✓ | N | N | — | — | F,DATA,MP | EVT-013 timers | Privacy-bounded | IMM | Unit: metrics | P3/S | — | DESIGNED |
| DATA-010 | Operator exports | Data export for operators | MG✓ | N | N | — | — | F,MP,CA | export service | Permission-scoped; audited | IMM | Unit: exports | P3/S | — | DESIGNED |

## 16. DIAG — diagnostics, performance, crash reporting (8 features)

| ID | Name | User-visible behavior | Evidence | D | P | K | A | Sides | Dependencies | Security & failure | Act | Tests | Pri/Cplx | Blockers | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| DIAG-001 | Filter health endpoint | Health/readiness of filter runtime | AGENT.md product scope | P | P | — | — | DIAG,MP,CA | Real panel /api/v1/health; DB control minimum readiness vs runtime attached; full game subsystem metrics incomplete | Honest states only | FR | Local HTTP ready/503 tests + actual SQL-blocked CAP browser | P0/S | B-2/B-3 full core/game health | IN_PROGRESS |
| DIAG-002 | Dev client diagnostics | ImGui dev tools (dev builds only) | DevKit (E) | — | — | E | — | CL | 16 imgui_windows (verified); CLIENT-016 gate | Never in release | INF | Build audit | P1/S | B-1 | DESIGNED |
| DIAG-003 | Packet inspection tooling | Dev packet capture/decode | DevKit+DS (E) | P | — | P | — | DIAG,CL | 423 declared DS opcodes; ImGui PacketViewer-equivalents | Dev-only | INF | Manual | P2/M | B-1 | DESIGNED |
| DIAG-004 | Crash dumps | Crash capture + reporting | MG✓ | N | N | — | — | DIAG,MP,CA | dump handler; upload path | PII-minimized | FR | Unit: dump flow | P2/M | — | DESIGNED |
| DIAG-005 | Performance monitoring | Bounded DB work; perf counters | MG✓ | N | N | — | — | F,DIAG | DATA-005; query budgets | Budget violations alarm | IMM | Unit: budgets | P1/M | — | DESIGNED |
| DIAG-006 | Installer diagnostics | Install/update/diagnostics tool | AGENT.md product scope | N | N | — | — | IN,MP,CA | installer (Release/INSTALLER_UPDATER_ROLLBACK.md) | Verifiable artifacts | INF | E2E: install | P1/L | — | DESIGNED |
| DIAG-007 | Update diagnostics | Update/version verification | AGENT.md product scope | N | N | — | — | IN,DIAG | version manifest; checksums | Failed update = safe rollback | INF | E2E: rollback | P1/M | — | DESIGNED |
| DIAG-008 | Action tracing | End-to-end action request tracing | AGENT.md §12 | P | P | — | — | F,DIAG,MP | Scoped durable control.Operation receipt/audit + local ActionRequestTracker; no automatic uncertain replay | Full lifecycle visible | IMM | Unit: trace | P1/M | B-2 SQL recovery; full cross-native trace incomplete | IN_PROGRESS |

## 17. Catalog summary

- **Total features: 196** (SEC 20 · NET 14 · RULE 20 · JOB 12 · SOC 12 · ITEM 20 · EVT 18 · PLAYER 18 · CLIENT 16 · ADMIN 16 · AUTO 12 · DATA 10 · DIAG 8 = 196) — within the §6 target band (150–250+), every row split to be independently testable; no umbrella rows (§15.12 rule).
- **Repo status**: `E` verified-existing rows: 6 (SEC-006, NET-001/003/010, CLIENT-013/015/016, DATA-006, DIAG-002/003 — exact evidence cited per row); `P` partial: 30+; remainder `N` new work with infra dependencies resolved in the matrices.
- **Review gates that block specific rows** (not the whole catalog): gambling-like pools/events (ITEM-010, EVT-010/011) → legal/fairness review; VM/proxy detection (SEC-014) → legal review; live custom scrolls (ITEM-013) → asset/entity proof gate; DB trigger integration (AUTO-006) → schema proof gate; macro/bot-style automation (CLIENT-005/006 adjacent) → game-integrity policy.
- **Vendor evidence discipline (§15.14/§15.15)**: three primary vendors re-checked 2026-12-27 (URLs in §0 table); Secondary-reference dispositions are refreshed 2026-12-28 in the source register §3.2.1; blocked/partial claims remain unknown and are not promoted by indexed snippets. No feature row may move past DESIGN until its vendor re-check (if claimed as vendor reference) is complete.
- **Not required justifications** (samples, §15.16 rule): `—` in K/A columns for pure-filter rows = no client/GS surface required; client-side restrictions never security (SEC-* rows enforce server-side).

### 2026-12-28 status clarification

At the start all 196 rows were DESIGNED. Current source slices now have explicit **IN_PROGRESS** rows (13), not TESTED/IMPLEMENTED full-feature badges: control/session/audit/runtime/config, notice, typed chat and diagnostics. **No complete feature was promoted without all-side acceptance.** Counts/IDs remain stable; exact per-side source/tests/limits live in the tracker and execution report. Old approximate E-row count is historical, not a completion metric.
