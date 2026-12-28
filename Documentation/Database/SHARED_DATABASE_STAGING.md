# RC-1 shared database staging — current isolated handoff

**Prepared, not SQL/Windows/game executed. B-2 BLOCKED.** Canonical contract: `DATABASE_AUDIT.md` + `DATABASE_MIGRATIONS.md`. These commands replace the **old separate KitoFilter_Test / apply3** assumptions for current source. Historical SQL helpers001–008/runbook evidence remain valid only for their recorded source/workflow; do not reuse them as current shared-DB acceptance.

## 1. Prerequisites and safe isolation

- Authorized SQL Server2022 Developer16.x private staging instance, ODBC sqlcmd18 with verified trusted server certificate, dedicated TLS TCP endpoint/firewall and integrated privileged operator. No `-C`, TrustServerCertificate, credentials in argv/history/logs, or production endpoints. Operator must verify instance/edition/network identity themselves; a Developer edition check alone does not prove isolation.
- A **new** `DuckSoup_RC1_Staging` (or allowlisted DuckSoup_RC1_* name) for fresh source fixture, or separately authorized consistent restore/clone of the actual DuckSoup ProxyDb. Do not create fake legacy tables/EF IDs by hand and call that acceptance.
- Separate original `SRO_VT_ACCOUNT`, `SRO_VT_SHARD`, optional `SRO_VT_LOG` remain independent. Full core/game acceptance needs authorized schema-compatible restores and actual1.188 assets, not empty toy game DBs. No product script targets them.
- Preserve rowcounts, real DBA-approved cryptographic data comparisons, legacy EF history and backups for the existing ProxyDb/original DBs. SQL counts alone are coarse checks, not data/recovery proof. Keep backup files/passwords/sensitive evidence outside Git/package.
- Run all writers stopped; dedicated **core**, **CMP**, **CAP**, **migrator** identities. Core may need original legacy settings/user operations; CMP/CAP must never get legacy user-hash/data or original game write permissions.

## 2. Fresh isolated source fixture (not existing data)

From a clean verified build/RC package, use an authorized operator terminal. Values below are examples with an invalid DNS placeholder, **not credentials or runnable defaults**.

```powershell
$SqlEndpoint = 'sql-staging.example.invalid,14433' # replace after certificate/instance/isolation verification
$ProxyDb = 'DuckSoup_RC1_Staging'
# The helper refuses existing DBs; only creates a NEW empty ProxyDb, not legacy/game schema.
sqlcmd -S $SqlEndpoint -E -N -b -d master -v ProxyDb="$ProxyDb" `
  -i Documentation/Testing/runbooks/sql/009_create_shared_proxydb_fresh_only.sql
if ($LASTEXITCODE -ne 0) { throw 'Fresh isolated ProxyDb creation failed' }

# Generate exact checked-out EF SQL OFFLINE. New output path; no SQL connection or execution.
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll export-ducksoup C:/private-rc1/NEW-ducksoup-source.sql
if ($LASTEXITCODE -ne 0) { throw 'Offline legacy export failed' }
# REVIEW: includes historical Blacklist/Whitelist DROPS. Only this explicitly NEW isolated DB.
sqlcmd -S $SqlEndpoint -E -N -b -d $ProxyDb -i C:/private-rc1/NEW-ducksoup-source.sql
if ($LASTEXITCODE -ne 0) { throw 'Fresh isolated legacy source migration failed' }

# Secure operator environment: authorized integrated identity, canonical physical host/catalog.
$env:KITOFILTER_DUCKSOUP_SERVER = $SqlEndpoint
$env:KITOFILTER_DUCKSOUP_DATABASE = $ProxyDb
$env:KITOFILTER_TOOL_FILTER_DB = "Server=$SqlEndpoint;Database=$ProxyDb;Integrated Security=True;Encrypt=Mandatory;TrustServerCertificate=False"
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll plan platform/migrations
if ($LASTEXITCODE -ne 0) { throw 'Read-only shared legacy preflight/plan failed' }
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll apply platform/migrations
if ($LASTEXITCODE -ne 0) { throw 'Product forward failed' } # EXPECT4, not an executed result here
sqlcmd -S $SqlEndpoint -E -N -b -d $ProxyDb -v ProxyDb="$ProxyDb" ExpectedProductCount="4" `
  -i Documentation/Testing/runbooks/sql/010_verify_shared_proxydb_readonly.sql
if ($LASTEXITCODE -ne 0) { throw 'Shared metadata/count check failed' }
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll apply platform/migrations
if ($LASTEXITCODE -ne 0) { throw 'Idempotent replay failed' } # EXPECT0
```

Obtain the exact printed plan/applied count; compare product journal IDs/checksums to source. Preserve legacy history/schema/rows before and after. Required grammar tooling parses these instructions but has **not executed PowerShell/sqlcmd or SQL Server** on this Linux runner.

## 3. Existing source-compatible ProxyDb / upgrade from product1–3

1. Authorized backup + **real restore/recovery** of existing ProxyDb to an isolated environment; inspect actual metadata/history and customer extensions before any source legacy migration. Never call export/apply legacy EF automatically; last legacy migration can delete Blacklist/Whitelist.
2. Configure role connections/canonical public identity and `settings.ProxyDb` to the actual isolated ProxyDb name. No alias assumptions; no switch to a fresh separate Filter DB.
3. `plan` must validate required legacy tables/27 columns/four IDs without creating journal/DDL. If missing/conflicting, stop and log **BLOCKED**, do not fabricate metadata or weaken the TLS guard.
4. If product migrations1–3 are already in that **same physical DB**, preserve checksums and data; forward should apply only0004 (**EXPECT1**), then replay0. Compare installation/customer IDs and existing settings/audit/actions byte/data invariants; every installation gets a binding with **null MachineId** unless independently authorized mapping is provided. No legacy owner/auth guess.
5. An existing separate Filter DB is **not automatically moved**. Both DBs must be backed up and a separately reviewed transfer/reconciliation plan supplied; current source rejects mismatched role/core catalog rather than silently deleting/losing records.
6. A restored marker bound to another DB name intentionally fails. Do not edit0004 or silently rewrite the marker: use a separately authorized documented identity-rebind/recovery process (not implemented), or restore with its original name in isolated server topology. This remains an explicit recovery acceptance gate.

## 4. Roles, bootstrap and negative acceptance

Apply `platform/installation/filter_db_permissions.sql` only after product4, with the privileged operator. Apply optional `ducksoup_core_permissions.sql` only after legacy schema and caller review. Create/login-map distinct private identities outside scripts and add members to corresponding roles. Re-grant after product object re-creation. Do not give CMP/CAP dbo, db_owner, DDL or game privileges.

Secret-manager runtime environment: `KITOFILTER_REQUIRE_SHARED_DB=1`, core `KITOFILTER_DUCKSOUP_DB`, CMP/CAP role connections to the same canonical ProxyDb, public identity for CAP/tool, trusted registered CustomerId/InstallationId. `settings.ProxyDb` must match. Keep `KITOFILTER_DUCKSOUP_RUN_LEGACY_MIGRATIONS=0`; migrate before startup. Disable all product/legacy plugin AutoStart until reviewed. Panel HTTPS binding or explicit loopback development flag follows existing control-plane guide; production HTTP is not approved.

Mandatory real SQL/native checks:
- Readiness false on missing/wrong legacy table/column/ID, missing0004/marker/binding, mismatched catalog/server/identity or wrong customer/installation. No secret/data leakage, no fallback.
- CMP/CAP can read required legacy metadata/history but **SELECT legacy User/passwordHash and legacy settings rows, legacy DML, DDL, original-game writes fail SQL229**. CMP fixed installation cannot access another customer's settings/session/audit; CAP audience does not acquire game actions.
- New registration transaction produces tenant binding + authoritative operation/audit; duplicate operation key/retry preserves identity/no duplicate installation; grant/session-version revocation checked before mutation. Different customers/installation negative tests and race/concurrent migration/checksum mismatch/cancellation use real SQL.
- Saved≠persisted≠effective, stale conflicting revisions, terminal action protection, unconfirmed audit/no uncertain replay, restart/reload and data hydration tested with real core and permissions, not only memory stores.
- Actual module loader shared current-source API identity + full core/native/game/client feedback. No private cached older API DLL is substituted; legacy API2.4 plugins remain excluded until separately reconciled.

## 5. Inclusive rollback/reapply/recovery

```powershell
# All writers stopped; backup/recovery evidence secured BEFORE any product rollback.
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll rollback platform/migrations 4 --confirm-product-data-rollback
if ($LASTEXITCODE -ne 0) { throw 'Rollback4 failed' } # EXPECT1
sqlcmd -S $SqlEndpoint -E -N -b -d $ProxyDb -v ProxyDb="$ProxyDb" ExpectedProductCount="3" `
  -i Documentation/Testing/runbooks/sql/010_verify_shared_proxydb_readonly.sql
if ($LASTEXITCODE -ne 0) { throw 'Rollback4 verification failed' }
# Current RC runtime must NOT be ready at3. All existing product1–3 + legacy data remains.
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll apply platform/migrations
if ($LASTEXITCODE -ne 0) { throw 'Reapply4 failed' } # EXPECT1
# Reapply permissions and re-run ExpectedProductCount4, then metadata/tenant/restart checks.
# Full product rollback1 (DESTRUCTIVE to product data, NEVER original/legacy data):
dotnet platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll rollback platform/migrations 1 --confirm-product-data-rollback
if ($LASTEXITCODE -ne 0) { throw 'Full product rollback failed' } # EXPECT4
sqlcmd -S $SqlEndpoint -E -N -b -d $ProxyDb -v ProxyDb="$ProxyDb" ExpectedProductCount="0" `
  -i Documentation/Testing/runbooks/sql/010_verify_shared_proxydb_readonly.sql
if ($LASTEXITCODE -ne 0) { throw 'Full rollback verification failed' }
# Legacy schema/history/data and original game DBs must match their BEFORE evidence.
```

For upgrade3→4→3, product counts differ as documented, not fabricated; previous binary/schema compatibility must be verified. Backup `VERIFYONLY` alone is not recovery: restore to separately authorized new isolated DB, run DBCC CHECKDB, authoritative data comparisons, metadata/role/tenant/bootstrap checks and actual application recovery. The marker rebind issue above must be explicitly handled. Old restore helpers/runbook commands provide operator safety patterns, **not acceptance for this changed layout**. No SQL/Windows execution or production rollback success is claimed.

## 6. Evidence record

Retain source commit, package/manifest/checksums, tool/SQL versions and TLS/canonical identity verification; exact non-secret commands/exit codes/timestamps; legacy/product metadata/count/checksum comparisons; apply4(or upgrade1)/replay0/rollback/reapply counts; SQL229/tenant/concurrency/idempotency/security-version/audit/rehydration assertions; verified recovery and B-1/B-3 Windows/game evidence. Redact connection secrets/user hashes/tokens/backups. Attach failures, not just success. RC package/source grammar cannot close B-2 or licensing gates.
