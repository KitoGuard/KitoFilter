# Platform — product integration tree (Filter DB + shared contracts + DuckSoup wiring)


> **0.3.0-rc.1 current DB/packaging milestone:** product `filter/control/platform` schemas co-locate with the checked-out DuckSoup **ProxyDb** contract; original SRO_VT_* stay separate. Explicit verified TLS/core identity/fixed installation binding required; no automatic standalone Filter data/auth import. Catalog1–4; see `Documentation/Database/{DATABASE_AUDIT,DATABASE_MIGRATIONS,SHARED_DATABASE_STAGING}.md`. Internal-only RC pipeline: `scripts/build-rc.sh`, `release/release.json`; NOT_RELEASED/BLOCKED, no automatic installer/updater/native/SQL/license acceptance. Older sections/evidence describing a standalone Filter catalog are historical.

This tree is the **product-owned integration layer** required by AGENT.md §3.1/§3.2/§13.
It is deliberately **outside** the four foundation repositories (DuckSoup, plugins, SRO_DevKit,
vSRO-ServerAddon) so that cross-repo contracts and the product-owned Filter DB schema live in one
versioned place. It never replaces or merges the foundation repos.

Contents:
- `src/Platform.Contracts` — versioned cross-repo contracts: feature IDs, activation modes (AGENT.md §10),
  setting descriptors/snapshots (saved vs effective vs pending), authenticated action contracts.
- `src/Platform.Database` — forward-only, checksum-verified SQL migration framework for the
  product-owned Filter DB (AGENT.md §3.2), plus the migration script registry.
- `src/Platform.DuckSoup` — DuckSoup plugin-lifecycle integration for contracts-v1:
  `FeatureModuleBase` (implements DuckSoup `IPlugin`), `FeatureRegistry`, `SettingResolver`
  (SettingSnapshot truth semantics), `ActionRequestTracker` (status machine + idempotency),
  `PlatformModuleCommand` (operator command group `platform <status|features|settings|actions>`).
- `src/Modules/NoticeModule` — first product feature module (catalog AUTO-011 / EVT-017):
  contract registration, truthful settings, authorized `NOTICE-SEND` action. Real typed notice broadcast, periodic scheduler and gateway injection are implemented; live-host/client acceptance remains B-2/B-3.
- `migrations/` — versioned T-SQL migrations (forward + rollback scripts).
- `feed/` — product-owned local NuGet feed: DuckSoup.* 2.2.0-RELEASE (packed from the audited
  checkout) + `Platform.Contracts.0.1.0-alpha1`. Resolves blocker **B-4 for product modules**:
  everything pins the core version; the legacy plugins keep their historical pins (documented drift).
- `nuget.config` — local feed + nuget.org.
- `tests/Platform.Tests` — unit tests for the migration framework and contracts (38 at the current milestone).
- `tests/Platform.DuckSoup.Tests` — lifecycle/registry/resolver/tracker/command/module tests (67 at the current milestone).

Build: `dotnet build platform.slnx -c Release` — Test: `dotnet test platform.slnx -c Release`.
(The solution is **platform.slnx** — the XML solution format produced by the .NET 10 SDK;
there is no `platform.sln`.) Requires the .NET 10 SDK (installed at /home/user/.dotnet here).

## Deploying a module into DuckSoup (runtime)

DuckSoup's `PluginManager` scans `plugins/<Name>/` relative to its working directory and loads
`plugin.json` → `MainLibrary` with `AutoStart: true`, then instantiates the `IPlugin`
implementation and calls `OnEnable()`. Deployment for NoticeModule:

```
plugins/NoticeModule/plugin.json        ({"MainLibrary": "NoticeModule.dll", "AutoStart": true})
plugins/NoticeModule/NoticeModule.dll   (+ Platform.DuckSoup.dll, Platform.Contracts.dll and deps)
```

Build the module Release output already carries `deploy/plugin.json` for copying.
**Live load into the DuckSoup core is not yet verifiable here:** the core requires a SQL Server
connection at startup (blocker B-2). Everything up to the plugin boundary is unit-tested; the
first real `OnEnable` inside a running core happens on the Windows/MSSQL staging environment.

## Feature-module contract (v1)

1. Subclass `FeatureModuleBase`; implement `Name/Version/Author/ServerType`.
2. In `OnInitializeContract`, register features (`FeatureRegistry.TryRegister` with a valid
   `FeatureId` from the catalog), settings (`SettingDescriptor`), and action contracts
   (`ActionContract`); assign `Actions.Handler`.
3. Never execute SQL from client input (AGENT.md §8/§12): actions arrive as identifiers +
   validated args, pass `TryAuthorize` (external authorization) before `TryExecuteAsync`.
4. Settings are honest: `SettingSnapshot.IsEffective == false` while an activation is pending;
   persistence to `filter.SettingValue` activates with B-2's resolution — nothing is simulated.
5. Persistence is a property, not a promise: assign `module.Persistence = new FilterDbPersistence(connectionString)` (Platform.Database) to activate write-through into `filter.SettingValue`/`filter.ActionRequest`; the default `NullPersistence` keeps state volatile and logs that fact (B-2).

**Status honesty:** the migration runner's SQL Server executor compiles but has NOT been executed
against a live SQL Server instance yet (cloud blocker B-2 in Documentation/Engineering/REPOSITORY_AUDIT.md).
Unit tests cover the orchestration logic with a fake executor; DB integration testing is pending a staging MSSQL.
The same applies to `Platform.DuckSoup` runtime loading (B-2) and to DevKit/ServerAddon builds (B-1).

## Current control-plane milestone (2026-12-28)

`Platform.ControlPlane` and `Platform.ControlPlane.Web` supply server-owned opaque sessions, scoped RBAC, explicit CMP/CAP audiences, CSRF/rate limits, durable operation/audit contracts and real self-contained UI. `ManagementPanel` is a DuckSoup plugin with an in-process runtime adapter; `CentralAdminPanel` is a separate CAP executable with **no game runtime**. `Platform.Tools` provides offline migration/provisioning; no default account or public bootstrap. See `Documentation/Release/CONTROL_PLANE_STAGING_GUIDE.md` for all config/security/deployment/recovery gates.

Current contract/product library version **0.2.0-alpha1**, control-v1.1; old feed archives are retained as historical baseline and are **not overwritten**. All product core/modules must share current contracts. `SettingSnapshot` includes independent saved/effective revisions and runtime acknowledgment; saves alone do not apply settings. Startup restores installation-scoped saved data before owner apply. Test-only stores exist **only under tests/** and are never deployed by either panel.

Full current managed suite: **175** tests (38 + 67 + 70), including local real Kestrel/cookie/CSRF HTTP tests. Actual SQL Server, permissions and game/native runtime acceptance remain B-1/B-2/B-3. Licensing/release gates remain; this is not a production release. `scripts/verify-source.sh` records repeatable clean-build/test/security evidence.

## Current packet/resource milestone (2026-12-28)

Current libraries/contracts **0.2.0-alpha2**. Managed suite **246** (38 + 73 + 82 + 53), offline resources **41**; source verifier records clean platform/core/plugins builds and zero current dependency findings in a NEW exclusive evidence directory. The platform solution includes current foundation projects mapped to Release for real packet tests—never silently relies on Debug/historical feed handlers.

`ChatFloodModule` alpha1 is the SEC-019 chat/global **IN_PROGRESS slice**, not the whole anti-flood family. Existing typed0x7025 only, bounded monotonic/session budgets, strict framing/terminal denial, real generic CMP owner settings and bounded best-effort scoped audit; no fake0xB025/native/GS mutation. Client unlock/feedback/login/registration/events remain incomplete/B-3. Saved config, confirmed `PersistedRevision` and effective owner acknowledgment are independent; failed DB write is InDoubt, not fake durable success.

`tools/client_resources.py` provides real offline strict DDS/DDJ/resinfo/TextData/hash/overlay safety, **not a PK2 writer/2DT compiler/native window**. Actual pinned DDJ mismatch is strict-rejected and diagnostics-only, original untouched. Detailed physical report: `Documentation/Engineering/EXECUTION_REPORT_2026-12-28.md`; full SQL/native/core/game/license/installer release gates remain open.
