# DUCKSOUP_PLUGIN_DEVELOPMENT_RULES.md

Status: **IMPLEMENTED** — this is the currently proven plugin/module development path (74/74 tests at platform @ 88763d8).
Required artifact: AGENT.md §15. Normative source: AGENT.md §11.4; contracts: `platform/README.md` "Feature-module contract (v1)".

## 1. Two valid plugin shapes

1. **Upstream-style plugin** (legacy compatibility): implement `IPlugin` directly, ship `plugin.json` (`{"MainLibrary":"<DllName>.dll","AutoStart":true}`) in `plugins/<Name>/`. Reference: `plugins/IPLimit/` (interception pattern), `plugins/Web/` (backend services).
2. **Product feature module** (preferred for product features): derive `FeatureModuleBase` (implements `IPlugin`), get the contract pipeline for free. Reference: `platform/src/Modules/NoticeModule/` — the first complete module (AUTO-011).

## 2. Product module checklist (order matters)

1. **Project**: `src/Modules/<Name>/<Name>.csproj` → ProjectReference `Platform.DuckSoup.csproj`; `deploy/plugin.json` copied to output (`CopyToOutputDirectory="PreserveNewest"`); explicit `<Version>` when repacking to the feed.
2. **Contract** (`OnInitializeContract`): `FeatureRegistry.TryRegister(FeatureId, description, ActivationMode)` (FeatureId must exist in the catalog — validated registration); register `SettingDescriptor`s (key, ValueType, DefaultValue, **ActivationMode**, Owner, Description); register `ActionContract`s (`ActionId`, Min/MaxArgs, Executor, ActivationMode); assign `Actions.Handler`.
3. **Lifecycle**: template method is `OnEnable → OnInitializeContract → OnEnabled`; override `OnEnabled` for host-service wiring (`ServiceFactory.Load<IServerManager>/<ISharedObjects>`), degrade honestly on absence (log, don't pretend); override `OnDisposing` for deterministic teardown (scheduler stop, handler unregister).
4. **Settings discipline**: every setting declares one activation mode; `IMMEDIATE` applies and supersedes pending; deferred modes need `TryRequestActivation` → boundary → `TryMarkApplied` (`RUNTIME_CONFIGURATION_ACTIVATION.md`).
5. **Actions discipline**: commands and programmatic paths submit through the full pipeline (`Actions.Submit(idempotencyKey, actionId, args)` → `TryAuthorize` → `TryExecuteAsync`); arg bounds are enforced → `Reject`; exceptions preserve `ex.Message`; MaxAttempts=3 then dead-letter.
6. **Persistence**: `Persistence` property (default `NullPersistence` = volatile + honest log). Assign `FilterDbPersistence` only on a host with MSSQL (B-2). Never fake saves; write-through failures are logged, never hidden.
7. **Tests**: cover contract registration, activation semantics, action pipeline (including dead-letter), degraded mode, scheduler/lifecycle where applicable. Place in `tests/Platform.DuckSoup.Tests/`; suite must stay green (`Testing/TEST_PLAN.md`).
8. **Packaging**: bump `<Version>`, `dotnet pack … -o feed`, update the tracker row.

## 3. Binding product rules encoded by the base class

- FeatureId validated against `FeatureRegistry` before settings/contracts register.
- Contract idempotency: `OnEnable` may run once; module Dispose is idempotent.
- Commands: `RegisterCommands()` adds module commands to `base.RegisterCommands()` (platform status/features/settings/actions surface).
- Honesty statuses: a module that cannot reach host services **reports degraded** and fails its actions with a clear reason (`NoticeModule` degraded path is the tested reference).

## 4. Style

Follow `CODING_STANDARDS.md` §4 (file-scoped, sealed, Serilog positional templates, `InternalsVisibleTo`, static-parameterized SQL only). No unrelated reformatting of vendored upstream code.

## 5. Update log

- 2026-12-27: created; steps verified against the actual module code and test suite at platform @ 88763d8.
