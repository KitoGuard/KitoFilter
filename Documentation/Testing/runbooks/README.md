# SQL / Windows native blocker-clearance runbooks

> **Current RC-1 layout supersedes older fixtures:** product schemas now share DuckSoup ProxyDb and product catalog1–4. Use `Documentation/Database/SHARED_DATABASE_STAGING.md` plus SQL009/010 for current isolated setup/verification. Old helpers001–008 and three-migration/KitoFilter_Test evidence are historical, not current acceptance. No SQL/Windows execution occurred on this runner.

Authoritative step-by-step commands, prerequisites, expected results and safety/closure criteria: [`Documentation/Engineering/EXECUTION_REPORT_2026-12-28.md`](../../Engineering/EXECUTION_REPORT_2026-12-28.md), §§9–11.

These are **operator-run staging instructions and guarded test fixtures**, not production migrations, an installer, client SQL endpoints, or acceptance badges. The current Debian runner has executed portable source/tests/grammar checks only. **Live SQL and Windows native builds remain BLOCKED / NOT EXECUTED.** Do not edit `AGENT.md`, immutable 0001, foundation ABI/compiler settings or original game/user data.

## Files

| File | Scope |
|---|---|
| `probe_current_runner.py` | Offline prerequisites only. Exclusive JSON output; exit **2** means BLOCKED. Never connects to SQL or performs a foreign-ABI build; never logs connection/password env values. |
| `sql/001_create_isolated_test_databases.sql` | Fresh SQL2022+ Developer **KITOFILTER_STAGING** instance only; refuses all existing user DBs/linked servers. Creates fixture ACCOUNT/SHARD + separate Filter DB; game fixtures read-only. **Not original vSRO schemas.** |
| `sql/002_snapshot_isolation.sql` | Read-only deterministic fixture/hash/isolation snapshot for profile 001; refuses unexpected game tables. |
| `sql/003_verify_phase.sql` | Read-only journal/schema/constraint/unrelated-data assertions; fixed `Phase=baseline/full/v2/v1/empty/atomic`; requires exact product test DB. |
| `sql/004_seed_product_fixture.sql` | Only temporary product setting/customer/disabled-installation/audit test records; no password/license/session/game mutations or runtime ack. |
| `sql/005_verify_product_fixture.sql` | Check preserved 0001 data across 0003/0002 rollback and reapply; never infer runtime acknowledgment. |
| `sql/006_verify_permissions.sql` | Test real CMP/CAP SQL roles with temporary WITHOUT LOGIN users, actual SQL229 deny attempts; roll back all temporary users/writes. Not real app/session/tenant acceptance. |
| `sql/007_create_filter_for_restored_game_dbs.sql` | Separate original-schema profile: requires both authorized restored ACCOUNT/SHARD copies online/read-only; creates **only** fresh Filter DB. |
| `sql/008_snapshot_restored_game_schema.readonly.sql` | Read-only actual schema/column/FK/row-count-estimate/read-only snapshot; refuses empty/fixture game schemas. Binary query projection handles cross-DB collation differences without altering data. |

Only fixed names `SRO_VT_ACCOUNT`, `SRO_VT_SHARD`, `KitoFilter_Test` and the disposable `KITOFILTER_STAGING` instance are allowed. SQL input requires classic ODBC `sqlcmd -E -N -b -V 16` with a trusted matching server certificate; no `-C` or SQL password argv. Product migrations run through **Platform.Tools**, not direct execution that bypasses the journal/checksums/atomic transaction.

## Evidence and limits

- Prepared/executed portable validation: `reports/evidence/runbook-validation-2026-12-28/` (full report-relative path, not in this directory).
- New actual SQL attempts: `reports/evidence/sql-migrations-<UTC>-<PID>/`.
- New actual Windows builds: `reports/evidence/windows-native-<UTC>-<PID>/`.
- Backups/restore database files stay private on the SQL VM, **never in Git**. Review native MSBuild binlogs for secrets before any evidence commit.
- A migration rollback is inclusive and atomic **per migration**, not a whole-catalog transaction. 0001 drops product records but preserves the framework journal/unrelated probe; reinstall cannot recover destroyed data. Actual fresh-target restore/CHECKDB is required for recovery proof.
- Native DevKit needs **VC80/x86**, not v142/v143; Addon needs **v142 / solution x86 → project Win32**. CMake v6 presets need 3.25+; chosen profile 3.31.6. No invented CMake wrapper for Addon, x64 build, native injection, game action replay, whole-client/PK2 replacement or commercial release.
- All snippets/eight SQL helpers passed offline PowerShell/SQL160 grammar parsing; **that is not Windows/SQL runtime execution**. Preserve real failed commands and stop/reconcile; never replay uncertain effects.
