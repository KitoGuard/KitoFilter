# CUSTOMER_AND_CENTRAL_PANEL_BOUNDARIES.md

Status: **DESIGNED** (boundaries normative; both panels `RESEARCH` — no frontend exists).
Required artifact: AGENT.md §15. Normative source: AGENT.md §3.3–3.5, §12.

## 1. Two panels, one rule

The per-customer **Management Panel (CMP)** and the multi-customer **Central Admin Panel (CAP)** are separate products with separate trust domains. Tenant boundaries prevent one customer from accessing another customer's data or runtime (AGENT.md §3.4, §12).

### Management Panel (per customer installation)

Operational control plane for one customer's Silkroad installation. Exposes every implemented feature that genuinely needs operator configuration or monitoring (AGENT.md §3.3):

- feature/system enablement and configuration; effective runtime state vs saved/pending state (`RUNTIME_CONFIGURATION_ACTIVATION.md`);
- server, filter, plugin, GameServer, ShardManager health;
- event/scheduler/trigger/automation management;
- player/account/character administration through authorized backend operations; live commands (item/gold/silk/title/level where supported);
- notices, logs, audit, analytics, alerts, diagnostics;
- permissions, operator roles, action history;
- Media.pk2/TextData/DDJ deployment status where relevant.

Binding rule: **a control must invoke a real backend operation** — no fake toggles, dummy charts, placeholder pages, or optimistic success messages (AGENT.md §3.3).

### Central Admin Panel (product owner)

- customer/installation registration; license issuance, activation, renewal, expiry, revocation, entitlements;
- product packages, feature tiers, entitlement mapping;
- release/version/channel management and update rollout;
- installation/runtime health across customers, subject to access controls;
- license/device binding and secure validation where supported;
- support diagnostics with customer-authorized troubleshooting;
- central audit, operator RBAC, sensitive-action approval.

CAP never performs per-player game mutations; CMP never registers customers or issues licenses.

## 2. Boundary matrix

| Function | CMP | CAP | Runtime (filter/GS/SM) | DB |
|---|---|---|---|---|
| Feature settings for own installation | ✔ (through backend) | — | apply + acknowledge | `filter.SettingValue` |
| Customer/license records | — | ✔ | license validation reads only | Filter DB (licensing refs) |
| Releases/channels/update rollout | — | ✔ | receives signed packages | release store |
| Player mutations (items, gold, teleport) | ✔ authorized ops only | — | GameServer authoritative (`_ExeGameServer` queue) | `SRO_VT_SHARD` via addon |
| Cross-customer visibility | ✘ | ✔ restricted by RBAC | — | tenant scoping mandatory |

## 3. Existing SMC and external tools (policy)

The native Silkroad SMC is inspected for operational compatibility only — never replaced, forked, embedded or made a dependency without explicit user authorization (AGENT.md §3.5). External admin utilities (e.g. `silkroad-smc`, VSRO admin tools) are references only; no code/assets copied without license review.

## 4. Current backend reality (evidence)

- A JWT-authenticated web backend exists as `plugins/Web/` (WebApiPlugin: services CRUD, sessions, packet send, machines, audit, roles, rate limit, metrics, events — per its README/routes; recorded in `FEATURE_COVERAGE_GAP_ANALYSIS.md` §2). This is reusable backend substrate, **not** either panel.
- Missing (gap class `MISSING`): CMP/CAP frontends, tenant isolation, licensing, entitlement mapping.
- Panel data contracts will consume the same contracts as runtime: activation modes, action pipeline (`Submit→TryAuthorize→TryExecuteAsync`), persistence snapshots — no separate "panel truth".

## 5. Security requirements carried into both panels (AGENT.md §12)

Strong authentication + granular RBAC; tenant isolation; secrets never hard-coded or logged; validation of payload/session state/permissions/target state/rate limits; parameterized SQL with least-privilege accounts; audit logs for administrative and sensitive actions; sensitive-action approval in CAP.

## 6. Update log

- 2026-12-27: created; scopes transcribed normatively from AGENT.md §3.3–3.5; backend reality verified against `plugins/Web` and the gap analysis of 2026-12-27.
