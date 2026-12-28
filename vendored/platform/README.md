# Platform — product integration tree (Filter DB + shared contracts + DuckSoup wiring)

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
  contract registration, truthful settings, authorized `NOTICE-SEND` action. Broadcast to live
  sessions is deferred (typed packet path pending) — the module logs and tracks, it does not pretend.
- `migrations/` — versioned T-SQL migrations (forward + rollback scripts).
- `feed/` — product-owned local NuGet feed: DuckSoup.* 2.2.0-RELEASE (packed from the audited
  checkout) + `Platform.Contracts.0.1.0-alpha1`. Resolves blocker **B-4 for product modules**:
  everything pins the core version; the legacy plugins keep their historical pins (documented drift).
- `nuget.config` — local feed + nuget.org.
- `tests/Platform.Tests` — unit tests for the migration framework and contracts (25).
- `tests/Platform.DuckSoup.Tests` — lifecycle/registry/resolver/tracker/command/module tests (29).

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
