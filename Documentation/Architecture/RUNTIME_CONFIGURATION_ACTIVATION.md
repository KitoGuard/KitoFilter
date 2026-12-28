# RUNTIME_CONFIGURATION_ACTIVATION.md

Status: **DESIGNED**, core path `IMPLEMENTED`/`TESTED` (panel ack loop and live-runtime acknowledgement pending B-2/B-3).
Required artifact: AGENT.md §15. Normative source: AGENT.md §10.

## 1. Principle

A saved setting is not proof that a running component applied it. Every setting declares **one verified activation mode**; the product distinguishes persisted configuration from effective runtime state everywhere it is displayed or reported.

## 2. Activation modes (implemented contract)

`Platform.Contracts/Contracts.cs` lines 13–35, SCREAMING_CASE (binding decision — 27 PascalCase references failed CS0117 during integration; do not "fix" casing):

| Value | Member | Meaning |
|---|---|---|
| 0 | `IMMEDIATE` | acknowledged by the active runtime |
| 1 | `NEXT_OPERATION` | applied on the next relevant operation |
| 2 | `NEXT_TELEPORT` | applied after teleport |
| 3 | `NEXT_LOGIN` | applied on next login |
| 4 | `CLIENT_RESTART` | client restart required |
| 5 | `CLIENT_UPDATE` | client binary/assets update required |
| 6 | `FILTER_RESTART` | filter restart required |
| 7 | `GAMESERVER_RESTART` | GameServer restart required |
| 8 | `SHARDMANAGER_RESTART` | ShardManager restart required |
| 9 | `DATABASE_MIGRATION` | migration required |
| 10 | `INFRASTRUCTURE_CHANGE` | external infrastructure change required |
| 11 | `UNSUPPORTED` | cannot currently be applied safely |

## 3. Per-setting record (required by §10)

Each setting records: owner (`ComponentOwner`), persistence, runtime consumer, refresh/acknowledgement mechanism, active-session impact, activation mode, rollback, and verification evidence. Display fields for panels: saved value, effective value, pending state, required action, last apply result, timestamp.

Schema support (migration 0001, `Documentation/Database/DATABASE_MIGRATIONS.md`):
- `filter.SettingValue`: `UQ(SettingId, ScopeType, ScopeId)`; `ScopeType CHECK ('Global','Server','Account','Character')`; `PendingActivation tinyint NULL` — non-null means pending boundary apply; `LastApplyResult nvarchar(64)`.
- `filter.SettingDefinition`: `UQ(FeatureId, SettingKey)`; `ValueType CHECK (bool,int,string,json)`; `OwnerComponent tinyint`.

## 4. Implemented runtime semantics (evidence: platform @ 88763d8, 74/74 tests)

`platform/src/Platform.DuckSoup/SettingResolver.cs`:
- Settings keyed `featureId/settingKey`; `TryRegister` validated against `FeatureRegistry`.
- `TrySetValue`: applies immediately for `IMMEDIATE` and supersedes a pending deferred value; deferred modes go through `TryRequestActivation` (deferred-only enforced) → pending until `TryMarkApplied`.
- `Resolve` is truthful: returns the snapshot that reflects saved vs effective vs pending — never fabricates an effective value.
- Optional write-through: `Sink` (`IPersistence`) saves every change; `FeatureModuleBase` wires it only when `Persistence.IsAvailable`, otherwise logs that state is volatile (honesty rule).

Worked examples in the first product module (`platform/src/Modules/NoticeModule/NoticeModule.cs`):
- `NoticeText` = `IMMEDIATE` (scheduler/provider re-reads it every use).
- `NoticeIntervalSeconds` = `FILTER_RESTART` (scheduler reads the interval once at `Start`; changing it requires a filter restart — the module says so).

## 5. Not yet implemented (honest gaps)

1. Panel-side display of pending/last-apply fields (panels do not exist yet — see `CUSTOMER_AND_CENTRAL_PANEL_BOUNDARIES.md`).
2. Runtime acknowledgement loop for boundary modes (panel → runtime ack → `TryMarkApplied` with evidence).
3. Cross-component boundaries (`GAMESERVER_RESTART`, `SHARDMANAGER_RESTART`, `CLIENT_UPDATE`) need ServerAddon/client-integration surfaces (B-1 blocked).
4. Staged verification of `PendingActivation`/`LastApplyResult` against a live MSSQL (B-2).

## 6. Update log

- 2026-12-27: created; enum values, schema columns and resolver semantics verified against source at platform @ 88763d8.

## Execution correction — 2026-12-28

The prior resolver did not satisfy saved/effective truth despite passing old tests. It now keeps independent effective value/revision and `HasRuntimeAcknowledgement`; `IsEffective` also requires no pending boundary and matching saved/effective revision. Registration/save alone is **not** effective. Trusted owner acknowledgments include captured revision, value, owner and exact required boundary; stale/wrong-owner/wrong-boundary acknowledgments fail. Failed apply preserves prior effective value and pending state.

NoticeModule acknowledges its immediate text provider (not delivery), consumes **effective only** on scheduler/gateway/action paths, and acknowledges a deferred interval only after actual owner scheduler startup/disable. Saving an interval in degraded mode cannot start a scheduler. A notice action succeeds only after submission to at least one session; no client-rendering claim. Version now `0.1.0-alpha3`, matching project metadata. Revision/bounds/JSON/concurrency/sink tests are included in the 105/105 milestone evidence.

Panel authors must not call an acknowledgment API or infer DB durability from `TrySetValue`. The old `TryMarkApplied` shortcut is removed. Native/GS boundaries and live DB/host acceptance remain B-1/B-2/B-3.

## Current saved/persisted/effective distinction (2026-12-28)

`SettingSnapshot` now includes `PersistedRevision`, `IsPersisted` and `LastPersistenceResult` **in addition to** saved/effective/ack revision state. A memory save and owner apply can happen before/without a successful DB write; the real CMP UI explicitly labels unconfirmed saves instead of falsely implying persistence. Only a trusted successful sink result/DB hydration confirms the saved revision; late confirmations cannot confirm a newer value. DAO confirms exact revision/value (binary collation + length/null semantics) rather than commit/zero-row success. Failed final writes yield InDoubt, not automatic replay or success. These confirmation fields are runtime projections, not a new DB schema migration.

Startup hydration is fixed to trusted Server/installation scope before owner activation, resets prior-process effective acknowledgment and cannot activate defaults on failure, including later server attach. Chat policy IMMEDIATE acknowledgment requires an actual vSRO188 Agent packet owner; six owner-consumed settings reconfigure the immutable policy without wiping windows/credits. Existing Notice interval remains FILTER_RESTART while text provider applies independently. CAP never applies any runtime setting. Tests: 246 managed + 41 resource; live DB/restart/client/native remains B-2/B-3.
