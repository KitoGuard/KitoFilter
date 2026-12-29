# Database migrations — shared DuckSoup ProxyDb

**2026-12-28 · 0.3.0-rc.1 internal candidate · NOT_RELEASED · B-2 LIVE_SQL BLOCKED.** Supersedes separate physical Filter DB assumptions. `DATABASE_AUDIT.md` is the checked-out source/connection/schema authority; `SHARED_DATABASE_STAGING.md` is the current staging workflow.

## 1. Required layout and immutable boundaries

Use existing **DuckSoup `ISettings.ProxyDb`** (default DuckSoup) as the physical host for legacy `dbo` plus product-owned `platform`, `filter`, `control`. Keep original **SRO_VT_ACCOUNT, SRO_VT_SHARD, optional SRO_VT_LOG separate and non-destructive**. Never apply product scripts there or move original records. Product IDs/roles/settings/operations are not legacy user/global-setting identities.

Runtime and offline tool constructors reject game/system DBs, plaintext/unverified TLS and mismatched core/public canonical host identity. Existing separate Filter DB data has **no automatic transfer path**: stop on mismatch, preserve both DBs, obtain separately authorized backup/transfer/reconciliation/recovery proof. No empty replacement catalog or password/owner/role import is allowed.

## 2. Actual legacy prerequisites (read-only product validation)

Source `ducksoup/API/Database/Migrations/` contains four legacy EF migrations:
`20230113152954_initial`, `20230113154739_2023_01_13_1`, `20230130080820_2023_01_30_1`, `20230802152022_2023_08_02_1`.

The last drops **Blacklist/Whitelist** and adds SecurityType. Product migrations never run or edit these, never edit `dbo.__EFMigrationsHistory`, and never assume a customer schema from newer plugin packages. `DuckSoupDatabaseContract` requires the five current dbo tables, 27 required column types/length/nullability and four IDs. Product executor preflight occurs **before creating its journal or executing DDL** and after opening each migration transaction. Read-only plan also validates the legacy prerequisite; an empty unrelated Filter DB is NOT an accepted fixture.

Offline export (no DB connection):
```bash
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll export-ducksoup /absolute/NEW/source-generated.sql
```
`FileMode.CreateNew` refuses overwrite. Export uses checked-out EF migrations, not cached API2.4. Generated SQL is suitable only for explicit review/new isolated ProxyDb setup; **do not run blindly against existing data**. Secure core defaults to pre-migrated/read-only startup; legacy migration opt-in remains operator-controlled and unsafe on unreconciled existing data.

## 3. Product migration registry (all paired)

| ID / script stem | Addition | Rollback / data boundary | Current proof |
|---|---|---|---|
| **0001_initial_filter_db** | `filter.FeatureDefinition`, FeatureRuntimeState, SettingDefinition/Value, AuditRecord, ActionRequest, PluginMetadata, Customer, LicenseRef; `platform.__SchemaMigration` | Drops product tables only, including AuditRecord; preserves journal/schema until runner removes row. Product data loss requires confirmation/backup. | Source/unit/grammar, **SQL BLOCKED** |
| **0002_runtime_ack_revisions** | Saved/effective revisions and runtime acknowledgment metadata on SettingValue; old rows unacknowledged | Removes only added metadata; does not rewrite saved settings | Source/unit/grammar, **SQL BLOCKED** |
| **0003_control_plane_identity_licensing** | `control.Installation`, Operator/Grant/Session, LicenseBinding/Entitlement, Operation, Audit and tenant candidate keys | Drops only 0003 product objects after 0004 reversal; preserves legacy dbo and original DBs | Source/unit/grammar, **SQL BLOCKED** |
| **0004_ducksoup_shared_product_db** | Read-only legacy preflight; product HostDatabaseContract and DuckSoupInstallationBinding; backfill from existing control.Installation | Drops only those two 0004 product tables, in FK-safe order; preserves all legacy tables/history and product1–3 data | Current source/managed/grammar verification; **SQL BLOCKED** |

Full paths are `platform/migrations/<stem>.sql` and `<stem>.rollback.sql` for all four. **0001 forward bytes are immutable**, SHA-256 `18443c3612acbc6543b0e2c8498d8fb93e29cd815baa540e7b01a006fd957167`. Do not edit applied scripts to adapt customer data. Preserve old checksums and add a new numbered migration for future schema changes.

0004 marker: ContractKey `ducksoup-proxy-v1`, ContractVersion1, current `DB_NAME()`, HostApiVersion `2.2.0-RELEASE`, UTC registration. Existing incompatible identity is rejected, not rewritten. Binding: InstallationId PK, CustomerId + InstallationId FK/unique key, marker FK, **nullable** legacy MachineId FK and created-at time. Backfill never guesses a legacy machine, owner, role, password, game account or auth association. New registration inserts the tenant binding in the same SQL transaction as operation/audit.

## 4. Runner, replay, audit and scoping

Implementation: `platform/src/Platform.Database/{MigrationFramework,SqlServerMigrationExecutor}.cs`.

- Plan is **read-only**: missing product journal returns empty after valid legacy preflight. It never calls EnsureJournalTable.
- Journal `platform.__SchemaMigration`: MigrationId PK, Name, SHA256 checksum, AppliedAtUtc, AppliedBy, DurationMs. Separate from EF history.
- Preflight checks every applied checksum and unknown version before mutation. GO must be on a line alone; reviewed fixed migration input only, **not arbitrary client SQL**.
- All batches plus journal change share one SQL connection/transaction per migration with a transaction-owned exclusive `sp_getapplock`. Re-read under the lock, skip matching applied IDs. Failure/cancellation disposes uncommitted transaction; earlier committed migrations remain. No claimed cross-migration/global transaction.
- Fresh valid legacy DB apply should return **4**; replay **0**. Upgrade from verified product1–3 in the SAME legacy ProxyDb should return **1**. These are acceptance expectations, **not executed SQL results**.
- Runtime product guard requires exact product journal IDs1–4/count4 + valid legacy columns/IDs + host marker/binding table; control readiness also validates its required product schema/keys/indexes. Module/CMP startup requires actual trusted binding, not merely a configured GUID.
- Existing authoritative product operations remain audience/principal/customer/installation-bound and idempotent; security-version/authz rechecked in transaction, audit included. Memory change/persistence/effect are distinct; Pending/InDoubt is never blindly replayed. No exactly-once native-game guarantee.
- CMP/CAP use least-privilege product roles plus legacy metadata/history only. Migration/provisioning identity is separate; no runtime DDL, no legacy password/hash reads or game grants for product roles. See installation permission scripts; real SQL229/ownership-chain proof is mandatory.

## 5. Inclusive rollback and recovery

```bash
# Environment supplied securely by authorized isolated operator; canonical public identity also required.
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll plan platform/migrations
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll apply platform/migrations
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll rollback platform/migrations 4 --confirm-product-data-rollback
```

Target is **inclusive**. Full catalog at4: target4 reverses only0004; target3 reverses4+3; target2 reverses4+3+2; target1 reverses4+3+2+1. Runner validates all candidate rollback scripts before mutation, executes descending, removes each journal row atomically and preserves journal until removal. After target4, old product1–3 data remains but **current RC runtime must refuse readiness**; reapply restores0004 with1 pending. Target1 destroys product data; no generic promise of lossless downgrade. Schema permissions may need re-grant after reapply. Stop all writers first, backup and verify real restore, test exact previous binary/schema compatibility, never infer it from a green build.

Reverse scripts are not whole-installation backup recovery. Preserve original game/legacy rowcounts/checksums/history before/after; reconcile product snapshot/in-flight operations and settings. DBA recovery to a **new isolated DB** requires manually reviewed marker-identity rebind or original name restoration: 0004 deliberately refuses automatic DB-name rewrite. Keep passwords/user data/backups/evidence with sensitive row contents outside Git/release packages.

## 6. Adding a migration / milestone packaging

1. New increasing `NNNN_name.sql` + paired rollback. Additive/product schemas only; never rename legacy/game DBs, import identities or edit earlier forward checksums.
2. Tenant/customer FKs, uniqueness, audit/idempotency and rollback data impact must be explicit; review unknown objects/constraints, TLS/metadata visibility and private permissions.
3. Update catalog/count/version/contract/readiness/tests, these docs and the RC build manifest together. Validate actual compiled SQL strings and source files with offline grammar tools, plus fresh managed tests; **parser/test doubles do not prove SQL engine behavior**.
4. Execute isolated forward/replay/rollback/reapply/recovery, concurrent/checksum/SQL229/tenant/restart checks before any release acceptance.
5. Produce a new exclusive internal candidate package from a clean verified source commit, with dependencies/license blockers and SHA256; never overwrite an earlier artifact or reuse its evidence.

Historical evidence: 105 managed at milestone1, 175 at control milestone, 246 managed +41 resource at milestone3/runbook follow-up. Those runs checked the old catalog and are preserved as history, **not current four-migration/shared-DB acceptance**. Current counts/hashes/build warnings belong to the matching RC evidence/manifest and engineering report.

## Completed RC-1 receipt — 2026-12-28

Source **149165819f810af4efd50225a64e2c534a88d4b1**, clean source pipeline successful. Artifact: `releases/0.3.0-rc.1/KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip` — **458entries /53,032,542bytes**, SHA256 `51e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf`; all entries verified and complete payload reconstructed byte-identically. Six managed publishes, all three plugin AutoStart=false;24shared-copy checks/12differing cached foundation DLLs replaced with fresh core.

Fresh managed **265=57+73+82+53**, resource **41**, release-tool **15**;0fail/skip. Clean Release builds0errors, inherited warnings platform465/core613/plugins8. Current transitive findings0;29SQL inputs +2PowerShell fences grammar0errors, not execution;1695source/309built-file fingerprints.89dependency entries/9available package license texts, all legal compatibility unapproved;4unknown foundation-package metadata entries BLOCKED. No SQL/native/game/legal/production acceptance or feature promotion. Full report: `Documentation/Engineering/DB_UNIFICATION_RC1_REPORT_2026-12-28.md`; exact final logs/TRX/manifest/determinism/receipt validator: `reports/evidence/rc1-final-2026-12-28/`. Internal quarantined **NOT_RELEASED / NOT_SIGNED / PRODUCTION BLOCKED**, automatic commit/push to the current GitHub branch now authorized; no production release or main merge.
