# CUSTOMER_AND_CENTRAL_PANEL_BOUNDARIES.md

Status: **DESIGNED** (boundaries normative; current source implementations are IN_PROGRESS with managed/local-HTTP evidence; live SQL/DuckSoup acceptance is still B-2/B-3).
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
- Historical missing list is superseded by §7: real CMP/CAP source/frontends and session/tenant/licensing/entitlement paths now exist; live SQL/host acceptance remains blocked.
- Panel data contracts will consume the same contracts as runtime: activation modes, action pipeline (`Submit→TryAuthorize→TryExecuteAsync`), persistence snapshots — no separate "panel truth".

## 5. Security requirements carried into both panels (AGENT.md §12)

Strong authentication + granular RBAC; tenant isolation; secrets never hard-coded or logged; validation of payload/session state/permissions/target state/rate limits; parameterized SQL with least-privilege accounts; audit logs for administrative and sensitive actions; sensitive-action approval in CAP.

## 6. Update log

- 2026-12-27: created; scopes transcribed normatively from AGENT.md §3.3–3.5; backend reality verified against `plugins/Web` and the gap analysis of 2026-12-27.

## 7. Implemented source slice — 2026-12-28

- `ManagementPanel` is a real `IPlugin`/Kestrel CMP host **in the existing DuckSoup process**. `DuckSoupInstallationRuntime` enumerates real loaded module exports. Core shares `IPlugin` and `IControlFeatureModule` contract types with McMaster, injects installation-scoped Filter DB persistence before `OnEnable`, and isolates failed plugin initialization. Existing plugin lifecycle remains intact.
- `CentralAdminPanel` is a separate fixed-Central-audience executable with **no game runtime**. Customer/installation creation, license issuance/revocation and entitlement list operations are static SQL-backed transactions, not dummy responses. Releases/rollout/packages/tiers beyond explicit entitlements are not yet implemented or shown as working screens.
- Product-owned opaque sessions/password hashes/grants are separate from DuckSoup's legacy JWT/UserRole substrate. Per-request current grants, matching audience and installation scope are required; CMP cannot create a customer/license, even as CustomerAdmin; CAP cannot save settings/send notices, even as CentralOwner. SQL write paths re-read current session/grants under transaction. License writes require recent password step-up approval.
- Runtime operation+audit reservation is durable **before** invoking a module; repeated/conflicting keys do not re-execute. Uncertain completion returns `InDoubt`/`Pending`, not silent success or automatic replay. License keys are generated once, stored as SHA-256 hashes, and redacted from persisted/replayed receipts.
- Shared self-contained UI uses HttpOnly, audience-specific Strict cookies; same-origin/CSRF writes; no localStorage bearer token, no arbitrary packet/SQL route, no external CDN or fake charts. Actual runtime values/acknowledgments are displayed. Server permissions are authoritative, not the button state.
- Startup restores installation-scoped saved settings before owner activation and never trusts old-process effective/ack state. Failed hydration cannot start defaults. Separate SQL permission script denies owner table writes to CMP and game-action writes to CAP; **not yet SQL Server permission-tested**.

Evidence: 175/175 managed tests (38+67+70), including real local Kestrel/cookie/CSRF tests and real McMaster contract-load test; `reports/evidence/source-verification-2026-12-28/`. Test stores/runtimes are only in test projects and are **not** SQL/DuckSoup/game runtime evidence. Deployment/security/recovery: `Documentation/Release/CONTROL_PLANE_STAGING_GUIDE.md`. Current contract/library version 0.2.0-alpha1, control-v1.1. No production release or live SQL acceptance claimed.

## 8. Current milestone refresh (2026-12-28)

CMP generic settings now also integrate real ChatFloodModule owner policy exports; CAP entitlement-only scope unchanged. `PersistedRevision`/last persistence confirmation are displayed separately from memory saved/effective/ack state. Failed/uncertain writes never become fake DB success. Lifecycle guard prevents disposed CMP reopening; runtime-security audit is bounded/best-effort, distinct from transactional control-operation audit. Current library contract 0.2.0-alpha2; **246 managed + 41 resource tests**, including 82 control and 53 current-source packet/loader tests. Real CAP SQL-blocked browser smoke at prior 4c61478 has no page errors and expected health503/auth401; stopped listener, no signed-in/live SQL acceptance. Final evidence `reports/evidence/milestone3-final-2026-12-28/`.
