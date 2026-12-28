# PRODUCT_ARCHITECTURE.md

Status: **DESIGNED** (boundaries normative; implementation state recorded per layer — honest statuses per AGENT.md §5/§14).
Required artifact: AGENT.md §15. Normative source: AGENT.md §2, §3.

## 1. One product, separated codebases

The product is one system with explicit, versioned integration contracts — never a merged codebase, never a forced common language (AGENT.md §3.1):

| Layer | Repository | Responsibility | Style |
|---|---|---|---|
| Packet-filter runtime | `ducksoup/` (upstream main @ 0919317, DBAD) | Gateway/Agent/Download proxy runtime, sessions, typed packets, plugin host | .NET 10, C# (`net10.0` verified in csprojs) |
| Feature modules (deployable) | `ducksoup/plugins/` pattern → product modules in `platform/src/Modules/` | Independently deployable feature modules; no core pollution, no parallel loader | .NET 10 |
| Authoritative server operations | `vSRO-ServerAddon/` (master @ 5474aa6, MIT) | GameServer/ShardManager execution requiring authoritative server-side mutation | C++ (vSRO 1.188 ABI) |
| Native client integration | `sro_devkit/` (devel @ 3766fcf, DBAD) | Client UI (menu, extra icons, windows), packet composition, assets | C++ (x86 ABI, `.clang-format`) |
| Shared contracts + integration tree | `platform/` (product-owned, local history only) | `Platform.Contracts` (feature IDs, activation modes, actions, persistence snapshots), `Platform.Database` (Filter DB), `Platform.DuckSoup` (lifecycle wiring), modules, local feed | .NET 10 |

Current export carries the source trees at repository root (`ducksoup/`, `plugins/`, `sro_devkit/`, `vSRO-ServerAddon/`, `platform/`), not nested `vendored/` archives. `vendored/VENDORED.md` records baseline provenance. Local product overlays are tracked in this root repository; upstream histories/pins are not silently changed or pushed.

## 2. Trust and data boundaries

```
 Original client (vSRO 1.188, DevKit-patched)
        │  game packets
        ▼
 DuckSoup filter runtime ── module handlers (_serverHandlers/_clientHandlers)
   │        │        │
   │        │        └── real Gateway/Agent/Download upstream (unchanged authority)
   │        └── product modules (AUTO-011 …) → PluginDB / Filter DB (Platform.Database)
   └── WebApiPlugin (JWT-authenticated backend, existing `E`)
        ▲                      ▲
 Management Panel (CMP)         Central Admin Panel (CAP)
 per-customer control plane     multi-customer product operations
        │                              │
        └──── tenant-isolated API ─────┘
                     │
             vSRO-ServerAddon (authoritative GS/SM actions, _ExeGameServer queue)
```

- **Product-owned Filter DB** holds configuration, feature state, schedules, audit records, runtime status, plugin metadata, licensing references (`Documentation/Database/DATABASE_AUDIT.md`, `DATABASE_MIGRATIONS.md`; implemented schema: `filter.FeatureDefinition/SettingDefinition/SettingValue/ActionRequest`, migration 0001).
- **Original game DBs** (`SRO_VT_ACCOUNT`, `SRO_VT_SHARD`, `SRO_VT_LOG`) are inspected, never assumed; names/schemas are discovered from source/configuration and the live/supplied DB; additive versioned migrations only; no destructive modification (AGENT.md §3.2).
- **Client never sends SQL**: it sends authenticated allowlisted action IDs; the backend authorizes, validates, executes parameterized SQL or an authoritative GameServer action, and records an audit event (AGENT.md §8, §12).

## 3. Contract inventory (versioned, per AGENT.md §3.1/§11.6)

- Feature IDs (`AUTO-011`, `SEC-*`, … — catalog, 196 IDs) and per-feature side matrices (`FEATURE_SIDE_DEPENDENCY_MATRIX.md`).
- Activation modes: 12 values in `Platform.Contracts/Contracts.cs` (`IMMEDIATE=0` … `UNSUPPORTED=11`).
- Action requests: `ActionRequest` table + `ActionRequestSnapshot`/`ActionRequestRecord` pipeline (`Submit→TryAuthorize→TryExecuteAsync`, idempotency keys, dead-letter at MaxAttempts=3).
- Persistence seam: `IPersistence`/`PersistenceOutcome` (`platform/src/Platform.Contracts/Persistence.cs`).
- Packet schemas: typed `PacketLibrary` classes; opcode collision discipline documented in `CLIENT_SERVER_PACKET_FLOW.md` §2 (DS=423 / OV=461 declarations, 177 matched, cross-check JSON `audit/opcode_crosscheck_2026-12-27.json`).

## 4. Implementation state (evidence, 2026-12-27)

| Area | State | Evidence |
|---|---|---|
| Contracts + Filter DB migration framework | `IMPLEMENTED`/`TESTED` | platform @ 974fd41, 25/25 tests |
| DuckSoup lifecycle wiring (FeatureModuleBase, resolvers, tracker) | `IMPLEMENTED`/`TESTED` | @ 2ec616e, 54/54 |
| Persistence bridge + NoticeModule broadcast | `IMPLEMENTED`/`TESTED` (DB writes pending B-2 staging) | @ a6db36d, 67/67 |
| AUTO-011 end-to-end (command + scheduler + gateway injection) | `IMPLEMENTED` (live-client verification pending B-3) | @ 88763d8, 74/74 |
| CMP / CAP frontends | `RESEARCH` | boundaries only (see CUSTOMER_AND_CENTRAL_PANEL_BOUNDARIES.md) |
| Native client UI, ServerAddon actions | `RESEARCH` (B-1 blocked builds) | docs/audit/SRO_DEVKIT_* |
| Installer/updater/rollback | `RESEARCH` | Release/INSTALLER_UPDATER_ROLLBACK.md |

Blockers B-1..B-7 with current status: `Documentation/Engineering/REPOSITORY_AUDIT.md` §blockers.

## 5. Update log

- 2026-12-27: created; per-layer states cite commits and test runs executed on 2026-12-27.

## 6. Current dependency-ordered source work (2026-12-28)

Atomic Filter DB migration seams + runtime owner/revision truth + local action concurrency were completed/tested first (105 tests). Then authenticated control contracts/RBAC/session/tenant/audit/licensing, 0003 DAO, core shared-contract bootstrap/hydration, CMP in-process adapter and CAP isolated backend/UI were built/tested (175 tests). Product libraries/contracts now 0.2.0-alpha1 (control-v1.1); old feed is historical and untouched. Both operator panels are real implementations at source/test level, **not live DB/game accepted**. No arbitrary player SQL/packet endpoint was added; raw ServerAddon grant queue remains unsafe/unexposed. Native build/ABI/client/resource acceptance requires B-1/B-3. Staging guide and source verification evidence are linked in panel boundaries §7.

## 7. Current source/test slice (2026-12-28)

Libraries/contracts 0.2.0-alpha2; 246 managed + 41 resource tests. Packet integration explicitly uses current foundation projects in Release. Typed chat exact framing and terminal denial preserve edge security, while `ChatFloodModule` supplies a bounded monotonic chat/global slice with real generic CMP owner settings and best-effort scoped audit (full SEC-019 IN_PROGRESS). Persistence confirmation is independent of owner acknowledgment and source DAO refuses false zero-row durability. Offline DDS/DDJ/TextData/resinfo/manifest/delta tools preserve originals; no native window/PK2 writer/2DT/browser replacement is invented. Raw GS/SM/native/client execution still B-1/B-2/B-3; exact current ordered results/gates live in `Engineering/EXECUTION_REPORT_2026-12-28.md`.
