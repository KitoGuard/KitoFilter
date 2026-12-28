# DATABASE_MIGRATIONS.md

> Required by `AGENT.md` §15 (deliverables). Registry and policy for **product-owned Filter DB** migrations.
> Created: 2026-12-27. Owner: `platform/` integration tree (separate from the four foundation repos, AGENT.md §3.1).

---

## 1. Framework

- Location: `platform/src/Platform.Database/` (`MigrationRunner`, `SqlServerMigrationExecutor`, `MigrationCatalog`, `SqlBatch`).
- Contract: `platform/README.md`, code doc comments. Contract version: `contracts-v1`.
- Semantics:
  - **Forward-only** additions preferred; edits to applied migrations are **forbidden** (checksum journal, fail-closed).
  - Journal: `platform.__SchemaMigration` (MigrationId PK, Name, SHA-256 checksum, AppliedAtUtc, AppliedBy, DurationMs).
  - Ordering by 4-digit `NNNN` prefix; GO-batch splitting handled by the runner (SqlClient does not parse `GO`).
  - Each migration ships an optional `.rollback.sql`; rollback runs in reverse order and removes journal rows. Rollbacks are best-effort and **must be staging-tested before production** (AGENT.md §14).
  - Dry-run (`PlanAsync`) reports pending/applied state without changes.
- Test evidence (2026-12-27): **25/25 xUnit tests pass** (`dotnet test platform.slnx -c Release`) covering batch splitting, checksum stability, ordering, idempotent re-apply, checksum-mismatch fail-closed, failure isolation (earlier migrations stay applied), reverse rollback, missing-rollback error, plan reporting, contract validation (12 activation modes, feature-ID format).
- **Honest limitation:** the SQL Server executor is compile-verified only — no MSSQL instance exists in this environment (blocker B-2, `REPOSITORY_AUDIT.md` §7). 0001 has **not been executed** against a live SQL Server. Execution against a staging instance is the first acceptance step once a DB is provided.

## 2. Migration registry

| Version | Name | Purpose | Forward script | Rollback script | Status |
|---|---|---|---|---|---|
| 0001 | `initial_filter_db` | Product Filter DB v1: `filter.FeatureDefinition`, `filter.FeatureRuntimeState`, `filter.SettingDefinition`, `filter.SettingValue` (with activation modes), `filter.AuditRecord` (+indexes), `filter.ActionRequest` (idempotency key, retry/dead-letter), `filter.PluginMetadata`, `filter.Customer`, `filter.LicenseRef`, journal `platform.__SchemaMigration` | `platform/migrations/0001_initial_filter_db.sql` | `platform/migrations/0001_initial_filter_db.rollback.sql` | `DESIGNED` — reviewed, unit-tested runner, **not yet DB-executed** |

Schema notes (all additive, product-owned only — never touches `SRO_VT_*` game data):
- `SettingValue` distinguishes `SavedValue` / `EffectiveValue` / `PendingActivation` / `LastApplyResult` per AGENT.md §10 (saved ≠ effective).
- `ActionRequest` enforces `UNIQUE(IdempotencyKey)` (duplicate-delivery prevention), bounded `Status` lifecycle (Pending→Authorized→Executing→Succeeded/Failed/Rejected/DeadLettered), and carries validated args only — never client SQL.
- `LicenseRef` stores `SHA-256` key hashes only (no plaintext secrets, AGENT.md §12).
- Feature domain prefixes constrained by CHECK to the AGENT.md §15.13 set.

## 3. How to add a migration (rules)

1. New file `platform/migrations/NNNN_name.sql` (+ optional `NNNN_name.rollback.sql`); `NNNN` strictly increasing, never reused or edited.
2. Additive DDL only; wrap creates in `IF OBJECT_ID(...) IS NULL` / `IF NOT EXISTS` guards (idempotent under the journal anyway).
3. `--` header comment states purpose + which AGENT.md section motivates it.
4. Any change to original game DBs (`SRO_VT_*`) requires explicit justification, narrow scope, and a verified rollback — default answer is **no** (AGENT.md §3.2).
5. Update this registry; run `dotnet test`; record results.

## 4. Rollback policy

- Product Filter DB: reverse-apply documented rollback scripts via `MigrationRunner.RollbackToAsync`.
- Original game DBs: product migrations never alter them; rollback of original-DB objects is out of scope by design.
- Runtime rollout: rollback of a *feature* additionally requires flipping `FeatureRuntimeState`/`SettingValue` effective state and honoring the setting's `ActivationMode` (see future `RUNTIME_CONFIGURATION_ACTIVATION.md`).

## 5. Correctness milestone — 2026-12-28 (supersedes old framework semantics)

- `IMigrationTransaction` now owns all GO batches plus journal changes on one SQL connection/transaction. SQL Server acquires a transaction-owned `sp_getapplock`, reads the journal again under that lock, and rolls back uncommitted work on failure/cancellation. Preflight checks all applied checksums and unknown journal versions. Planning is read-only (missing journal returns empty), not `EnsureJournalTable`.
- 0001 **forward is unchanged**, SHA-256 `18443c3612acbc6543b0e2c8498d8fb93e29cd815baa540e7b01a006fd957167`. Its rollback now includes `filter.AuditRecord` and preserves the framework journal/schema until the runner removes the migration row atomically. Old rollback comments were not proof of executability.
- New **0002_runtime_ack_revisions** adds saved/effective revisions and a runtime-acknowledgment flag to `filter.SettingValue`; old rows default to unacknowledged. Paired rollback removes only added metadata, preserving settings data. SQL source/compile reviewed, **not SQL Server executed** (B-2).
- SQL runtime snapshot writers now carry revision/ack evidence, reject stale setting revisions and protect terminal action states/identity. In-process writes are serialized instead of nondeterministic fire-and-forget order. Still not a durable exactly-once native-game grant protocol.
- Tested orchestration with a test-only transactional executor: failed later batch/journal/commit leaves no partial migration, prior committed migrations remain, rollback preflight/failure retains journal, plan has no DDL. These are unit tests, **not MSSQL transactional-DDL acceptance**.
- Full current suite: **105/105** (38 contracts/DB + 67 runtime/module), 0 skipped; `reports/evidence/2026-12-28-milestone1-tests.log` + TRX.

## 6. 0003 control plane — 2026-12-28

`0003_control_plane_identity_licensing.sql` adds `control.Installation`, `Operator`, `OperatorGrant`, `Session`, `LicenseBinding`, `LicenseEntitlement`, `Operation`, `Audit` and tenant-qualified license candidate keys. Paired rollback removes only these additions, preserving original game/user data and 0001 customer/license records. Sessions store hashes only, role scopes/installation references are constrained, operations have audience+principal+installation-bound key uniqueness, and licensing is installation/customer-qualified. SQL source + DAO compile reviewed and schema/permission-script negative unit tested; **not SQL Server executed** (B-2).

`SqlControlStore` is the only deployed control-store implementation. Its owner mutations/key reservation/audit share a transaction; runtime reservations and completion are separate to represent uncertain side effects honestly. Current grants/session security version are rechecked under mutation transaction. `SerializeStoredReceipt` unconditionally strips one-time license keys. `InstallationPersistence` fixes module settings to the trusted installation's Server scope. All SQL constructors reject obvious game/system DBs and require encrypted verified-certificate connections. `Platform.Tools` provides read-only plan, apply, explicitly confirmed rollback and offline operator provisioning; none has been run against a DB here.

## 7. Saved-revision confirmation / security audit source (2026-12-28)

No new migration was required for runtime memory `PersistedRevision`/last-confirmation fields: hydration confirms saved data, then the owner separately applies/acks. `FilterDbPersistence` now checks exact saved revision/value after Serializable upsert; same-revision conflicting values cannot overwrite, and zero-row stale updates cannot falsely confirm persistence. `SecurityAuditInsertSql` writes only bounded content-free scoped events to existing `control.Audit`; installation wrapper fixes trusted scope; packet queue best-effort only. Current tests include parameterized SQL-source/connection/permission/readiness guards, not live transactions. **0001/0002/0003 and rollback remain B-2 unexecuted**; old journal IDs alone no longer make the health endpoint ready.
