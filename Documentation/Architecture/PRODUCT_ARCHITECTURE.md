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

Vendored read-only snapshots of all of the above live under `vendored/` (pins and licenses in `vendored/VENDORED.md`); upstream histories stay with upstream — the GitHub export (`KitoFilter.git`) carries `vendored/` snapshots only.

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
