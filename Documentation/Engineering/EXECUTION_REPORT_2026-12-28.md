# Execution report — KitoFilter, 28 December 2026

**Result: substantial implemented and tested source milestones; NOT a production-ready or complete product.** Work continued beyond audits/scaffolding. All reported results are real builds/tests/source inspections; SQL Server, native/game binary and full deployment acceptance remain explicit gates.

## 1. Binding specification, repository and foundations

The complete remote/local `AGENT.md` was read and verified unchanged: **189,821 bytes / 4,728 LF-terminated lines** (4,729 viewer rows including the terminal empty row), SHA-256 `22b6e2d19513502535e3a604bd8a23f6392d142541a09eca7ffb2d2d0040174a`, pinned starting remote commit `200b47df0ee31791a1bcb15d41492f9480a03a0e`.

Work is local in `/home/user/repo`, branch `arena/aec9fceaf2cf4841b8d6082f540f8f99-A`. Foundation provenance remains DuckSoup `0919317`, Plugins `c4fd142`, SRO_DevKit `3766fcf`, vSRO-ServerAddon `5474aa6`; vSRO **1.188** is the compatibility target. OpenVSRO remains excluded/reference-only, never a foundation replacement. No upstream pushes, live game/user-data changes or secrets were committed.

### Final execution freeze (verified again before this documentation follow-up)

| Commit/result | Exact recorded meaning |
|---|---|
| `4c61478` (`4c614780d2144ebdb4c055f3d601e0d641843b9e`) | Real scoped CMP plugin and separate authenticated SQL-backed CAP/control-plane source milestone |
| `687391e` (`687391edf12f70c0742379fefe7d975f6bc8d371`) | Final **tested implementation source**: chat policy, current packet pipeline, resource tooling and independent persistence/runtime truth |
| **HEAD `512b6bc`** (`512b6bce4d87f5b7e704b34336a0f18ea27a28fe`) | Clean local handoff/documentation-only commit at the final execution freeze and at the start of this follow-up; no later source change or upstream push |
| Managed tests | **246 passed = 38 + 73 + 82 + 53; 0 failed / 0 skipped** |
| Resource tests | **41 passed**; combined executed count **287**, not 287 managed tests |
| Three clean managed builds | Platform **465**, DuckSoup **613**, plugins **8** warnings; **0 errors** each |
| Current dependency audit | **0 findings**, not a license/security waiver for historical archives |
| Source binding | **1,619** exact source-input fingerprints; post-commit source/evidence check recorded |

Earlier milestones `0cc786f` (audit) and `6de896f` (correctness/servicing) are retained. The authoritative execution evidence is `reports/evidence/milestone3-final-2026-12-28/` and `reports/evidence/2026-12-28-post-commit-verification.json`. This follow-up adds documentation/runbook fixtures and gets its own local commit; **512b6bc is the historical execution HEAD, not a promise that HEAD will remain unchanged after committing this report**. `git log`/the final reply identify the new documentation HEAD.

`0001_initial_filter_db.sql` forward remains immutable: SHA-256 `18443c3612acbc6543b0e2c8498d8fb93e29cd815baa540e7b01a006fd957167`. No game/user data, foundation ABI or product implementation is changed by this follow-up.

## 2. Mandatory order and what actually landed

| AGENT step | Executed result | Still gated / incomplete |
|---|---|---|
| State/four foundations + §§4–7/15 | Full historical source/audit/catalog/matrix gate verified and refreshed under `Documentation/`; 196 stable feature IDs, eight companion matrices and native §21 reports | Per-feature runtime/DB/native acceptance, not the audit gate |
| §13.1 baseline | SDK 10.0.405; initial 74 tests; core/plugins baseline builds and warnings recorded | Native MSVC/toolchain and supplied binaries B-1/B-3 |
| §13.2 contracts/security/runtime truth | Revision-bound owner acknowledgment, tenant/install scopes, server-owned opaque sessions, PBKDF2 passwords, RBAC/audiences, scoped audit/idempotency and diagnostics | Live session/permission/tenant SQL checks B-2 |
| §13.3 Filter DB | Atomic migration executor/read-only planning; paired 0001/0002/0003 SQL; separate control tables; static parameterized DAO; offline provisioning/rollback; restricted SQL roles | **No SQL migration/permission/rollback execution** B-2 |
| §13.4 DuckSoup/extensions | Shared product ABI/pre-OnEnable injection, installation-scoped hydration, isolated plugin startup, manual-loader null fix, lifecycle guards and terminal packet-denial/strict chat framing | Full real core load/reload/restart/staging B-2/B-3 |
| §13.5 GS/SM | Re-audited existing worker queue/result update; unsafe grants remain unexposed, no direct live inventory/currency SQL mutation | Claim/dedup/game-thread/ABI/crash proof B-1/B-2/B-3 |
| §13.6 native/resources | Source entry points/examples traced; real offline DDS/DDJ/TextData/resinfo/hash/delta tool with actual pinned-sample tests; legacy DDJ discrepancy recorded | Native menus/icons/windows/action code, actual PK2/client/ABI acceptance B-1/B-3; no invented 2DT/compiler/browser alternative |
| §13.7 panels | Real CMP DuckSoup plugin + loaded-module controls, separate CAP executable/backend/UI; real auth/CSRF/RBAC/static-SQL operation paths | Live SQL/full deployed UI; CAP release/rollout/package-tier scope incomplete |
| §13.8 families | Notice source path plus SEC-019 typed chat/global anti-flood slice, tests and real CMP generic setting integration | Full SEC-019 login/registration/events/mute/client feedback and remaining families incomplete |
| §13.9 tooling/release | Offline migration/provisioning, safe resource overlays, source verifier and operator guides | General installer/updater/signed releases/production rollback rehearsal/licensing incomplete |
| §13.10/§14 tests | Latest **246 managed + 41 resource tests**, clean three-solution builds, zero current vulnerability findings | Real SQL/native/game/load/failure/security/release acceptance remains open |

Steps 5/6 have not been pretended complete or replaced by a foreign runtime. Independent managed control/chat and offline resource work proceeded only with explicit per-side limits and blockers.

## 3. Implemented control-plane milestone

- **CMP**: real `ManagementPanel : IPlugin`, existing DuckSoup process/lifecycle, `DuckSoupInstallationRuntime` over actually loaded `IControlFeatureModule` modules. Settings are validated, exact expected revisions enforced, notice permissions/entitlements checked, scoped audits available.
- **CAP**: separate `CentralAdminPanel`, customer/installation registration, installation-bound feature licensing/entitlements and revocation. It cannot attach a game runtime, save player settings or send game notices. No player-mutation endpoint or arbitrary SQL/packet route exists.
- Fixed audiences, per-request current server grants, customer/installation binding, audience-specific HttpOnly Strict cookies, same-origin/CSRF writes, bounded JSON/strict enums, content-security headers, rate budgets and redacted errors. Test-only models live **only in tests**, never as a production fallback.
- Runtime operation/audit reservation precedes effects. Duplicate/conflicting keys do not re-execute; uncertain completion is `Pending`/`InDoubt`, not automatic replay or optimistic success. License issue/revoke needs recent password step-up, **not falsely claimed two-person approval**. One-time keys are hashed and forcibly removed from persisted/replayed receipts.
- `PersistedRevision`/`IsPersisted`/last-persistence result now distinguish confirmed DB saves from in-memory saved config. Effective runtime values/revisions remain independent. Failed writes can leave a real owner-applied value in memory, shown as unconfirmed/InDoubt—not a fake durable save. SQL confirmation requires exact saved revision/value, including binary collation/length, not a successful zero-row commit.
- Startup reads installation-scoped saved settings before owner activation and ignores prior-process acknowledgment. Failed hydration cannot later attach a default runtime. Minimum readiness checks actual control tables/columns/common permissions and exact current journal count, **not full migration checksum/game/native/deployment health**.

Source versions: shared product libraries/contracts **0.2.0-alpha2**, control-v1.1 API. NoticeModule alpha3 and ChatFloodModule alpha1 remain independent module versions. Old feed archives are untouched historical artifacts, not patched distribution.

## 4. Real next-family work: SEC-019 chat/global slice

`platform/src/Modules/ChatFloodModule` uses the existing **0x7025 CLIENT_CHAT_REQUEST** and Agent handler. No new opcode/native ABI/game SQL action is invented. Per-session GUID total/global budgets use monotonic time, bounded tracked sessions/idle sweeps, thread-safe credits, validation and repeated-violation edge disconnect. Changing policy never resets current credits/expiry; cycling chat channels cannot evade total count; client-declared GM channel gives no exemption.

Current foundation packet pipeline treats Block/Disconnect as terminal so a later plugin cannot clear the denial. Typed chat parser checks exact variable-length framing/truncation/trailing bytes before rebuild. Source/packet tests exercise current foundation projects in Release, not historical feed handlers.

Security events are content-free, bounded and best-effort: no chat text/IP/password history, no packet-path SQL waits. Queue admission is not durability; offered/persisted/failed/dropped are separate and shutdown is bounded. Installation wrapper fixes audit scope server-side. Administrative operation audit remains a separate transactional path.

**Full SEC-019 remains IN_PROGRESS.** No fabricated `0xB025` reply/error is sent; actual client chat unlock/feedback, login/registration/events paths, broader account/IP mute and live host behavior require B-2/B-3 before full acceptance. `SEC-019_CHAT_FLOOD_SLICE.md` is the per-side design/test/limitations contract, not a completion badge.

## 5. Real client-resource work and discovered discrepancy

`platform/tools/client_resources.py` (Python standard library only) implements strict DX9 DDS/DDJ inspection/wrap/extract, append-only 16-column TextData merge preserving original bytes/BOM/locales/newlines, traditional resinfo syntax/IDs, SHA-256 manifests, case-insensitive collision checks, exact customer-baseline hashes and deterministic overlay zips. It rejects traversal/URL/drive/ADS/device paths, symlinks, changed hashes, unknown kinds/fields and overwrites. It **never writes Media.pk2, compiles 2DT, instantiates a native window or copies a whole customer client**.

Actual pinned examples inspected without modification:

| Asset | DDS | Wrapper result |
|---|---|---|
| `ub_window_02.ddj` | 112×92 RGB16A, 20,608-byte payload | Exact remaining length 20,744; strict format pass |
| `ub_new_mainbar2.ddj` | 800×68 DXT1, 27,200-byte payload | **Declared 27,592 vs actual 27,336 remaining bytes: 256-byte discrepancy** |

The second example is rejected by strict validation/packaging. `--diagnose-legacy` reports the intact DDS body and mismatch but does not approve/repair it. Its original client-loader tolerance remains unknown B-3. No source sample was silently changed to make a test green. Existing 2DT is hash-only with an explicit unverified-grammar warning.

The VSROPlus Game Guides/Web Interface source/public-doc investigation was also executed: no exact table names in 1,557 scanned foundation text files; native guide/IRM/map entry points traced. Full public pages do not establish target table/URL layout. Actual target DB/client inspection remains B-2/B-3; a **read-only metadata script was prepared, not run**. No alternative in-game browser mechanism was built.

## 6. Genuine verification and observed failures

Final reproducible command:

```sh
export PATH=/home/user/.dotnet:$PATH
bash platform/scripts/verify-source.sh /home/user/repo/reports/evidence/milestone3-final-2026-12-28
```

The verifier refuses an existing output directory, so reruns cannot overwrite evidence or double-count old TRX. It records base git state plus exact current tracked/untracked source hashes, immutable migration check, SDK, all clean-build logs, vulnerability JSON, JS syntax and tests.

- **Managed: 246 passed / 0 failed / 0 skipped** = Platform.Tests 38 + Platform.DuckSoup.Tests 73 + Platform.ControlPlane.Tests 82 + Platform.PacketIntegration.Tests 53.
- **Resource: 41 passed**, including real sample inspection, mismatch rejection, encodings/locale preservation, safe baseline collisions/paths and exclusive deterministic packaging.
- Current three managed clean builds: platform **465 warnings**, DuckSoup **613 warnings**, plugins **8 warnings**, all **0 errors**. Foundation warnings persist; platform now includes current foundation projects, so its larger warning count is not a regression/improvement score against the prior 15-warning product-only build. Exact counts are in `build-summary.json`.
- Current transitive vulnerability reports: **0 findings** across platform/core/plugins. This does not make old archives safe or waive commercial-license review.
- Real local Kestrel auth/CSRF tests and McMaster plugin-contract load tests ran and stop/dispose their fixtures. SQL stores/runtimes used by boundary tests are explicitly test-only, not SQL/game acceptance.
- Test-only synthetic limiter run in the earlier clean pass: 200,000 attempts / 1,000 sessions in **33.4297 ms**, no network/SQL/client; not a production SLO.
- Real CAP browser smoke at `4c61478`: page 200, health 503 with **blocked Filter DB** UI, no page-script errors; expected 401 unauthenticated session and 503 console resource messages. Temporary listener stopped. No signed-in live-customer UI acceptance claimed.

Executed failed development runs are retained: initial panel accessibility error, node cwd typo; initial chat fixtures passed unbuilt/unlocked packets and had 13 failures (corrected to actual serialized/read-only network contract); resource first run failed on the real legacy DDJ discrepancy (correctly rejected/diagnosed, not repaired). Final green evidence supersedes these but does not erase them.

## 7. B-1…B-7 and production acceptance

| Blocker | Honest current consequence |
|---|---|
| **B-1** native toolchain | Windows/MSVC/VS2005 staging absent; native DevKit/ServerAddon builds and ABI acceptance cannot be claimed. |
| **B-2** SQL/customer schema | No real migration/apply/rollback/permission/concurrency/session/entitlement/restart roundtrip; full DuckSoup startup not accepted. |
| **B-3** 1.188 binaries/Media | No client packet rendering/chat unlock/native click/focus/lifetime/disconnect/asset merge/GameServer mutation acceptance. |
| **B-4** legacy API drift | Product shared ABI is source-tested; independent legacy plugin pins still need staging compatibility. |
| **B-5** reference licensing | OpenVSRO archive excluded; no implementation/asset copied from it; license remains unknown. |
| **B-6** commercial licensing | DBAD + absent plugin in-tree license unresolved; no commercial release/redistribution. |
| **B-7** dependency security | Current sources serviced/audited zero findings; historical feed/output remains unsafe and must not ship. |

The existing ServerAddon queue runs directly from `DatabaseFetchThread` against `CGObjPC`, then separately updates `Action_Result` (not row deletion), without verified claim/dedup/game-thread/crash recovery. It stays unexposed. CAP releases/rollout/package tiers, general installer/updater/signed release and full load/failure/recovery verification are still incomplete.

Next required external inputs: **authorized isolated SQL staging/read-only schemas; Windows native staging and legally supplied pinned vSRO 1.188 binaries/customer Media assets**. Secrets must be provided through a secret manager/environment, not chat/source/argv/logs. Until those gates pass, source/unit/format results do not equal full feature or production completion.

## 8. Physical deliverables

- Current handoff: `AGENT_STATUS.md`; current tracker: `reports/IMPLEMENTATION_TRACKER.md`; mandatory sequence: `Documentation/Engineering/EXECUTION_CHECKLIST.md`.
- Catalog/matrices/audits: `Documentation/Features/FEATURE_CATALOG.md`, `Documentation/Architecture/FEATURE_SIDE_DEPENDENCY_MATRIX.md`, `Documentation/Engineering/REPOSITORY_AUDIT.md`, `Documentation/Database/` and distinct native `docs/audit/` + `docs/architecture/`.
- Deployment/recovery: `Documentation/Release/CONTROL_PLANE_STAGING_GUIDE.md`, `CLIENT_RESOURCE_DELTA_TOOLING.md`, `INSTALLER_UPDATER_ROLLBACK.md`, `RELEASE_CHECKLIST.md`.
- Source gates: `SEC-019_CHAT_FLOOD_SLICE.md`, `WEB_INTERFACE_INTEGRATION.md`, `SERVER_ADDON_AUTHORITATIVE_EXECUTION_GATE.md`.
- This follow-up runbook: this report **§§9–11**, eight guarded SQL helpers in `Documentation/Testing/runbooks/sql/`, offline `Documentation/Testing/runbooks/probe_current_runner.py`; corrected native toolchain audit in `docs/audit/SRO_DEVKIT_BUILD_AND_TOOLCHAIN.md`.
- Final logs/TRX/JSON/fingerprints: `reports/evidence/milestone3-final-2026-12-28/`; all earlier executed evidence retained separately.


## 9. B-2 runbook — live SQL forward/rollback rehearsal

**Prepared, NOT live-executed on this runner.** This clears the **SQL migration/rollback subgate** only when the actual commands/assertions below pass on authorized isolated SQL Server. It does not manufacture a vSRO schema, accept live DuckSoup/CMP/CAP sessions, or close all of B-2. No raw ServerAddon queue/action may be enabled.

### 9.1 Exact prerequisites and isolation

1. A **new, disposable Windows SQL Server 2022 Developer (16.x, serviced CU)** named instance **`KITOFILTER_STAGING`**, private TCP **14433**, no production routes/logins/linked servers/game hosts. Record actual engine/CU/OS/instance in evidence. SQL 2022 is the chosen rehearsal engine, **not a claim about the customer's original server version**; repeat on that version/collation before its acceptance.
2. Three distinct DBs: **`SRO_VT_ACCOUNT`**, **`SRO_VT_SHARD`**, **`KitoFilter_Test`** (product Filter DB). Default profile below creates **fresh, clearly labeled fixture game DBs**, makes both read-only and refuses existing DBs. This proves product isolation, **not vSRO gameplay/schema compatibility**. See §9.6 for authorized original-schema restores.
3. SQL service bound to a valid **Server Authentication TLS certificate**, private-key access for its service identity, SAN matching the actual staging FQDN, issuing chain trusted by both clients. Enable TCP/static port and server encryption in SQL Server Configuration Manager; allow only the builder on the private firewall. Use **`-N`**, never `-C`, and `Encrypt=True;TrustServerCertificate=False`, never a trust bypass. Named-instance discovery/SQL Browser is unnecessary with the explicit TCP port.
4. **Classic ODBC `sqlcmd`** (Microsoft SQL command-line utilities + **ODBC Driver 18**), **PowerShell 7**, Git, **.NET SDK 10.0.405**. This workflow is not written for the Go `sqlcmd` CLI; save `sqlcmd -?` before running it. A dedicated Windows-integrated staging administrator handles creation/backups/migrations; real CMP/CAP identities must be **separate restricted users**, never that account/`db_owner`/`sysadmin`. No SQL password goes into argv/source/logs.
5. Current repository transferred legally/securely to the Windows builder, including all four pinned foundations/current product changes. Freeze the chosen local commit, use LF/no BOM for immutable SQL (**disable `core.autocrlf` before the staging checkout**, not globally), and require the original 0001 SHA-256 above. No upstream push. Shut down **all** test CAP/CMP/DuckSoup/GS/SM writers before backups/rollback; no uncertain game operation is replayed.
6. A **SQL-server-local**, new backup destination, e.g. **`C:\KF-SQL-Backups`**, enough disk, SQL service read/write ACL, private retention policy. It is **not a client-side path** on a remote builder and `.bak` files must not enter Git. On the chosen default virtual-account SQL VM, elevated PowerShell can prepare it:

```powershell
New-Item -ItemType Directory -Path 'C:\KF-SQL-Backups'  # stop if already used for another run
icacls.exe 'C:\KF-SQL-Backups' /grant 'NT SERVICE\MSSQL$KITOFILTER_STAGING:(OI)(CI)M'
# If SQL uses a custom service identity, grant that actual identity instead.
```

### 9.2 Shared fail-fast evidence helper (PowerShell 7)

Run from the staging **repository root**. Each SQL/native attempt gets a **new** evidence directory; every external command captures stdout/stderr and its real exit code. Stop on an unexpected result; inspect the journal/plan after uncertainty, do not blindly rerun the script. The helper never records an environment dump/connection string.

```powershell
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$Repo = (git rev-parse --show-toplevel).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Run inside the staging checkout.' }
$SourceCommit = (git rev-parse HEAD).Trim()
function New-KfEvidence([string]$Label) {
    $id = "$Label-$([DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))-$PID"
    $path = Join-Path $Repo "reports/evidence/$id"
    if (Test-Path $path) { throw 'Evidence reuse is forbidden.' }
    [void][IO.Directory]::CreateDirectory($path)
    return $path
}
function Stop-KfBlocked([string]$Gate, [string]$Reason) {
    [ordered]@{ gate=$Gate; status='BLOCKED'; source_commit=$SourceCommit;
        reason=$Reason; acceptance='NOT_ACCEPTED'; executions='See command-results.tsv; do not infer skipped steps passed.' } |
        ConvertTo-Json | Set-Content (Join-Path $Evidence "$Gate-blocker.json")
    throw "$Gate BLOCKED: $Reason"
}
function Invoke-Kf {
    param([string]$Step, [string]$Exe, [string[]]$Arguments, [int]$ExpectedExit=0)
    $log = Join-Path $Evidence "$Step.log"
    if (Test-Path $log) { throw "Duplicate evidence step: $Step" }
    try {
        & $Exe @Arguments > $log 2>&1
        $code = $LASTEXITCODE
        if ($null -eq $code) { $code = 126 }
    } catch {
        $_.Exception.GetType().Name | Add-Content -LiteralPath $log
        $code = 127
    }
    "$Step`t$code`t$ExpectedExit`t$([bool]($code -eq $ExpectedExit))" |
        Add-Content -LiteralPath (Join-Path $Evidence 'command-results.tsv')
    if ($code -ne $ExpectedExit) {
        $gate = if ((Split-Path $Evidence -Leaf) -like 'sql-*') { 'B-2' } else { 'B-1' }
        Stop-KfBlocked $gate "$Step failed (exit $code); preserve $log and reconcile before continuing."
    }
}
```

### 9.3 Create, back up, plan, apply and verify (fresh fixture profile)

Replace the **example FQDN only** with the authorized VM's actual TLS name. Do not point this at an existing customer's instance. The SQL input script additionally refuses a wrong instance/edition/existing DB.

```powershell
$Evidence = New-KfEvidence 'sql-migrations'
$SourceCommit | Set-Content (Join-Path $Evidence 'source-head.txt')
if (-not $IsWindows) { Stop-KfBlocked 'B-2' 'This integrated-auth SQL profile requires the authorized Windows staging builder.' }
foreach ($tool in @('sqlcmd.exe','dotnet.exe')) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { Stop-KfBlocked 'B-2' "Missing prerequisite $tool; no live SQL acceptance." }
}
$env:SQLCMDSERVER = 'tcp:kf-sql-staging.example.internal,14433'  # replace with authorized actual FQDN
if ($env:SQLCMDSERVER -match 'example\.internal') { Stop-KfBlocked 'B-2' 'Set the authorized actual TLS FQDN before connecting.' }
$sqlcmd = (Get-Command sqlcmd.exe).Source
$dotnet = (Get-Command dotnet.exe).Source
$Migrations = Join-Path $Repo 'platform/migrations'
$Sql = Join-Path $Repo 'Documentation/Testing/runbooks/sql'
$SqlProfile = 'fresh-fixtures'  # or 'restored-game-schemas' ONLY after the separate restores in 9.6
switch ($SqlProfile) {
    'fresh-fixtures' { $CreateScript='001_create_isolated_test_databases.sql'; $SnapshotScript='002_snapshot_isolation.sql' }
    'restored-game-schemas' { $CreateScript='007_create_filter_for_restored_game_dbs.sql'; $SnapshotScript='008_snapshot_restored_game_schema.readonly.sql' }
    default { Stop-KfBlocked 'B-2' 'Unknown SQL staging profile.' }
}
$SqlProfile | Set-Content (Join-Path $Evidence 'sql-profile.txt')
$ToolProject = Join-Path $Repo 'platform/src/Platform.Tools/Platform.Tools.csproj'
$ToolDll = Join-Path $Repo 'platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll'
$sqlArgs = @('-S',$env:SQLCMDSERVER,'-E','-N','-b','-V','16','-r','1','-l','15','-t','120','-W','-w','65535')
Invoke-Kf '01-sqlcmd-version' $sqlcmd @('-?')
Invoke-Kf '02-sdk-version' $dotnet @('--version')
if ((Get-Content (Join-Path $Evidence '02-sdk-version.log')).Trim() -ne '10.0.405') { throw 'Wrong pinned SDK.' }
Invoke-Kf '03-server' $sqlcmd ($sqlArgs + @('-d','master','-Q',
    "SET NOCOUNT ON; SELECT @@VERSION AS EngineVersion, SERVERPROPERTY('InstanceName') AS InstanceName, SERVERPROPERTY('Edition') AS Edition;"))
Get-ChildItem $Migrations -Filter '*.sql' | Sort-Object Name | Get-FileHash -Algorithm SHA256 |
    Select-Object Path,Hash | ConvertTo-Json | Set-Content (Join-Path $Evidence 'migration-file-hashes.json')
if ((Get-FileHash (Join-Path $Migrations '0001_initial_filter_db.sql')).Hash -ne
    '18443C3612ACBC6543B0E2C8498D8FB93E29CD815BAA540E7B01A006FD957167') { throw '0001 changed or checkout line endings were converted.' }
Invoke-Kf '04-create-isolated-dbs' $sqlcmd ($sqlArgs + @('-d','master','-i',(Join-Path $Sql $CreateScript)))
$dbArgs = $sqlArgs + @('-d','KitoFilter_Test')
Invoke-Kf '05-isolation-before' $sqlcmd ($dbArgs + @('-i',(Join-Path $Sql $SnapshotScript)))
Invoke-Kf '06-build-offline-tool' $dotnet @('build',$ToolProject,'-c','Release')
# Windows-integrated auth; no secret string is echoed or passed as an argument.
$env:KITOFILTER_TOOL_FILTER_DB = "Server=$env:SQLCMDSERVER;Database=KitoFilter_Test;Integrated Security=True;Encrypt=True;TrustServerCertificate=False;Connect Timeout=15"
Invoke-Kf '07-plan-before' $dotnet @($ToolDll,'plan',$Migrations)
Invoke-Kf '08-readonly-plan-proof' $sqlcmd ($dbArgs + @('-v','Phase=baseline','-i',(Join-Path $Sql '003_verify_phase.sql')))

$BackupDir = 'C:\KF-SQL-Backups'  # path on SQL VM, not remote client
$BackupStamp = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')
foreach ($db in @('SRO_VT_ACCOUNT','SRO_VT_SHARD','KitoFilter_Test')) {
    $bak = "$BackupDir\$db.$BackupStamp.before.bak"
    Invoke-Kf "09-backup-$db" $sqlcmd ($sqlArgs + @('-d','master','-Q',
        "BACKUP DATABASE [$db] TO DISK=N'$bak' WITH COPY_ONLY,CHECKSUM; RESTORE VERIFYONLY FROM DISK=N'$bak' WITH CHECKSUM;"))
}
Invoke-Kf '10-apply-forward' $dotnet @($ToolDll,'apply',$Migrations)       # expected: Applied migrations: 3
Invoke-Kf '11-plan-after' $dotnet @($ToolDll,'plan',$Migrations)          # 1,2,3 AlreadyApplied=true, exact checksums
Invoke-Kf '12-schema-full' $sqlcmd ($dbArgs + @('-v','Phase=full','-i',(Join-Path $Sql '003_verify_phase.sql')))
Invoke-Kf '13-reapply-noop' $dotnet @($ToolDll,'apply',$Migrations)       # expected: Applied migrations: 0
Invoke-Kf '14-seed-product-only' $sqlcmd ($dbArgs + @('-i',(Join-Path $Sql '004_seed_product_fixture.sql')))
Invoke-Kf '15-product-fixture' $sqlcmd ($dbArgs + @('-i',(Join-Path $Sql '005_verify_product_fixture.sql')))
Invoke-Kf '16-apply-real-roles' $sqlcmd ($dbArgs + @('-i',(Join-Path $Repo 'platform/installation/filter_db_permissions.sql')))
Invoke-Kf '17-effective-permissions' $sqlcmd ($dbArgs + @('-i',(Join-Path $Sql '006_verify_permissions.sql')))
```

**Expected, not observed here:** each normal step exit **0**, forward count **3**, replay count **0**, nine `filter`/eight `control` tables, journal IDs **1/2/3** with original checksums, enabled/trusted constraints, CMP owner INSERT and CAP audit DELETE rejected by real SQL **229**. The permission probes are temporary `WITHOUT LOGIN` users and roll back; they **do not** claim real application connection/session/tenant acceptance.

### 9.4 Real atomic failure and checksum rejection (test catalog copies only)

Keep the original `platform/migrations/` intact. The following uses scratch catalogs in a **new local staging directory outside the repo**, not a release catalog. No game DB writes occur. Expected failures must exit **1**, and subsequent SQL assertions must exit **0**.

```powershell
$Scratch = Join-Path 'C:\KF-Staging' (Split-Path $Evidence -Leaf)
if (Test-Path $Scratch) { throw 'Scratch reuse forbidden.' }
[void][IO.Directory]::CreateDirectory($Scratch)
$AtomicCatalog = Join-Path $Scratch 'atomic-catalog'
$BadCatalog = Join-Path $Scratch 'checksum-catalog'
[void][IO.Directory]::CreateDirectory($AtomicCatalog)
[void][IO.Directory]::CreateDirectory($BadCatalog)
Copy-Item (Join-Path $Migrations '*.sql') $AtomicCatalog
Copy-Item (Join-Path $Migrations '*.sql') $BadCatalog
$utf8 = [Text.UTF8Encoding]::new($false)
[IO.File]::WriteAllText((Join-Path $AtomicCatalog '0004_forced_failure_probe.sql'),
    "CREATE TABLE filter.KfAtomicityProbe(ProbeId int NOT NULL PRIMARY KEY);`nGO`nTHROW 51204, 'EXPECTED isolated atomicity probe failure', 1;`n",$utf8)
[IO.File]::WriteAllText((Join-Path $AtomicCatalog '0004_forced_failure_probe.rollback.sql'),
    "IF OBJECT_ID(N'filter.KfAtomicityProbe',N'U') IS NOT NULL DROP TABLE filter.KfAtomicityProbe;`n",$utf8)
[IO.File]::AppendAllText((Join-Path $BadCatalog '0001_initial_filter_db.sql'),
    "`n-- EXPECTED CHECKSUM REJECTION: scratch test copy only.`n",$utf8)
Invoke-Kf '18-atomic-rejection' $dotnet @($ToolDll,'apply',$AtomicCatalog) -ExpectedExit 1
Invoke-Kf '19-atomic-rollback-proof' $sqlcmd ($dbArgs + @('-v','Phase=atomic','-i',(Join-Path $Sql '003_verify_phase.sql')))
Invoke-Kf '20-checksum-rejection' $dotnet @($ToolDll,'plan',$BadCatalog) -ExpectedExit 1
Invoke-Kf '21-original-plan-still-valid' $dotnet @($ToolDll,'plan',$Migrations)
Invoke-Kf '22-fixture-after-negative-tests' $sqlcmd ($dbArgs + @('-i',(Join-Path $Sql '005_verify_product_fixture.sql')))
```

The CLI intentionally redacts SQL exception detail. `19-atomic-rollback-proof` must show no probe table or migration 4; `21` must prove unchanged source/journal checksums. A failure is not a pass solely because an exception occurred.

### 9.5 Inclusive rollback, preservation, reinstall and backup recovery

**Stop all hosts first.** Back up the **seeded** product DB and verify the backup before destroying test control/setting data. Rollback is **inclusive**, descending, atomic **per migration**, not atomic across the entire catalog. Migration 3 removes only 3; then target 2 removes 2; target 1 removes 1. If a command fails, preserve the partial state and inspect; never assume the entire downgrade rolled back.

```powershell
$SeededBackup = "$BackupDir\KitoFilter_Test.$BackupStamp.seeded.bak"
Invoke-Kf '23-backup-before-rollback' $sqlcmd ($sqlArgs + @('-d','master','-Q',
    "BACKUP DATABASE [KitoFilter_Test] TO DISK=N'$SeededBackup' WITH COPY_ONLY,CHECKSUM; RESTORE VERIFYONLY FROM DISK=N'$SeededBackup' WITH CHECKSUM;"))
Invoke-Kf '24-rollback-0003' $dotnet @($ToolDll,'rollback',$Migrations,'3','--confirm-product-data-rollback') # count 1
Invoke-Kf '25-verify-v2' $sqlcmd ($dbArgs + @('-v','Phase=v2','-i',(Join-Path $Sql '003_verify_phase.sql')))
Invoke-Kf '26-v2-data-preserved' $sqlcmd ($dbArgs + @('-i',(Join-Path $Sql '005_verify_product_fixture.sql')))
Invoke-Kf '27-rollback-0002' $dotnet @($ToolDll,'rollback',$Migrations,'2','--confirm-product-data-rollback') # count 1
Invoke-Kf '28-verify-v1' $sqlcmd ($dbArgs + @('-v','Phase=v1','-i',(Join-Path $Sql '003_verify_phase.sql')))
Invoke-Kf '29-v1-data-preserved' $sqlcmd ($dbArgs + @('-i',(Join-Path $Sql '005_verify_product_fixture.sql')))
Invoke-Kf '30-reapply-0002-0003' $dotnet @($ToolDll,'apply',$Migrations)  # count 2
Invoke-Kf '31-full-again' $sqlcmd ($dbArgs + @('-v','Phase=full','-i',(Join-Path $Sql '003_verify_phase.sql')))
Invoke-Kf '32-base-data-still-preserved' $sqlcmd ($dbArgs + @('-i',(Join-Path $Sql '005_verify_product_fixture.sql')))
# 0002 rollback intentionally lost revision metadata; reapply initializes 0, not old revision 7 or a runtime ack.
Invoke-Kf '33-full-inclusive-rollback' $dotnet @($ToolDll,'rollback',$Migrations,'1','--confirm-product-data-rollback') # count 3
Invoke-Kf '34-empty-journal-preserved' $sqlcmd ($dbArgs + @('-v','Phase=empty','-i',(Join-Path $Sql '003_verify_phase.sql')))
Invoke-Kf '35-empty-plan' $dotnet @($ToolDll,'plan',$Migrations)        # all AlreadyApplied=false
Invoke-Kf '36-reinstall' $dotnet @($ToolDll,'apply',$Migrations)        # count 3; old test data is NOT recovered by reinstall
Invoke-Kf '37-reinstall-schema' $sqlcmd ($dbArgs + @('-v','Phase=full','-i',(Join-Path $Sql '003_verify_phase.sql')))
Invoke-Kf '38-reinstall-plan' $dotnet @($ToolDll,'plan',$Migrations)
Invoke-Kf '39-isolation-after' $sqlcmd ($dbArgs + @('-i',(Join-Path $Sql $SnapshotScript)))
if ((Get-FileHash (Join-Path $Evidence '05-isolation-before.log')).Hash -ne
    (Get-FileHash (Join-Path $Evidence '39-isolation-after.log')).Hash) { throw 'Game-DB/unrelated-data snapshot changed.' }
Remove-Item Env:KITOFILTER_TOOL_FILTER_DB
Remove-Item Env:SQLCMDSERVER
```

`33` explicitly destroys test Filter product records; `34` must retain **`platform.__SchemaMigration` with zero rows**, plus the unrelated `dbo.KitoFilterRunbookKeep` row. Neither game DB is dropped/migrated/updated. **Do not drop the framework journal manually.** No automatic `DROP DATABASE`, `WITH REPLACE`, forced SINGLE_USER disconnect or production downgrade is included.

For **backup restore proof**, restore `SeededBackup` to a **new, absent** DB **`KitoFilter_Restore_Test`**, never over an existing DB. These commands are executable after reading the real `FILELISTONLY` output. The fresh standard fixture Filter DB has one data/one log file, but **verify that fact**; if a backup lists more files/filegroups, stop and provide a reviewed MOVE for **every** entry. No logical name is guessed.

```powershell
Invoke-Kf '40-restore-filelist' $sqlcmd ($sqlArgs + @('-d','master','-Q',
    "RESTORE FILELISTONLY FROM DISK=N'$SeededBackup';"))
if ((Read-Host 'Verified FILELISTONLY has exactly ONE D and ONE L entry? type YES') -cne 'YES') {
    Stop-KfBlocked 'B-2' 'Multi-file restore needs complete operator-reviewed MOVE mappings.'
}
$DataLogical = Read-Host 'Exact LogicalName of the D entry from 40-restore-filelist.log'
$LogLogical = Read-Host 'Exact LogicalName of the L entry from 40-restore-filelist.log'
if ([string]::IsNullOrWhiteSpace($DataLogical) -or [string]::IsNullOrWhiteSpace($LogLogical)) {
    Stop-KfBlocked 'B-2' 'Both discovered logical names are required.'
}
# Escape SQL string literals even for names from the authorized backup metadata.
$DataLogical = $DataLogical.Replace("'","''"); $LogLogical = $LogLogical.Replace("'","''")
$RestoreData = "$BackupDir\KitoFilter_Restore_Test.$BackupStamp.mdf"
$RestoreLog = "$BackupDir\KitoFilter_Restore_Test.$BackupStamp.ldf"
Invoke-Kf '41-restore-checkdb' $sqlcmd ($sqlArgs + @('-d','master','-Q',
    "IF COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING' THROW 51210,'Wrong instance.',1;
     IF DB_ID(N'KitoFilter_Restore_Test') IS NOT NULL THROW 51211,'Restore target exists; no overwrite allowed.',1;
     RESTORE DATABASE [KitoFilter_Restore_Test] FROM DISK=N'$SeededBackup'
     WITH MOVE N'$DataLogical' TO N'$RestoreData',MOVE N'$LogLogical' TO N'$RestoreLog',CHECKSUM,RECOVERY;
     DBCC CHECKDB(N'KitoFilter_Restore_Test') WITH NO_INFOMSGS;"))
# sqlArgs contains the frozen actual TCP server (-S at [0], server at [1]); no connection is printed.
$env:KITOFILTER_TOOL_FILTER_DB = "Server=$($sqlArgs[1]);Database=KitoFilter_Restore_Test;Integrated Security=True;Encrypt=True;TrustServerCertificate=False;Connect Timeout=15"
Invoke-Kf '42-restored-plan' $dotnet @($ToolDll,'plan',$Migrations)
Invoke-Kf '43-restored-fixture' $sqlcmd ($sqlArgs + @('-d','KitoFilter_Restore_Test','-Q',
    "SET NOCOUNT ON;
     IF (SELECT COUNT(*) FROM platform.__SchemaMigration)<>3 OR EXISTS(SELECT 1 FROM platform.__SchemaMigration WHERE MigrationId NOT IN(1,2,3)) THROW 51212,'Restored journal incorrect.',1;
     IF (SELECT COUNT(*) FROM filter.Customer WHERE DisplayName=N'KF-RUNBOOK-CUSTOMER')<>1 THROW 51213,'Customer not recovered.',1;
     IF (SELECT COUNT(*) FROM filter.SettingValue WHERE SavedValue=N'fixture-saved' AND EffectiveValue IS NULL AND SavedRevision=7 AND EffectiveRevision=0 AND HasRuntimeAcknowledgement=0)<>1 THROW 51214,'Saved unacknowledged setting not recovered.',1;
     IF (SELECT COUNT(*) FROM control.Installation WHERE InstallationId='00000000-0000-0000-0000-000000000001' AND Status='Disabled')<>1 THROW 51215,'Installation not recovered.',1;
     IF (SELECT COUNT(*) FROM control.Audit WHERE Action=N'runbook-fixture')<>1 THROW 51216,'Audit not recovered.',1;
     IF (SELECT COUNT(*) FROM dbo.KitoFilterRunbookKeep WHERE ProbeId=1 AND Payload=N'keep-through-product-rollback')<>1 THROW 51217,'Unrelated data not recovered.',1;
     SELECT MigrationId,Name,ChecksumSha FROM platform.__SchemaMigration ORDER BY MigrationId;
     PRINT 'PASS: seeded setting/customer/installation/audit/unrelated data recovered in new DB.';"))
Remove-Item Env:KITOFILTER_TOOL_FILTER_DB
```

The unchanged tool's `42` must show all 3 migrations applied with **matching checksums**; `41` must actually restore and complete `DBCC CHECKDB`, not just validate backup headers. `003/005` deliberately allow only `KitoFilter_Test`; do **not** weaken their guards for restore—the explicit read-only `43` is for the new restore target. Do not commit `.bak/.mdf/.ldf` files. A backup that merely passed `VERIFYONLY` is **not** a completed restore rehearsal.

**Closure evidence:** `reports/evidence/sql-migrations-<UTC>-<PID>/` must contain command-results TSV (all real exit codes), source head/immutable hashes, engine/tool versions, every numbered log, before/after identical fixture isolation hashes, 1→2→3 journal/checksum/schema states, data preservation checks, actual permission denials, atomic/checksum rejection proofs, backup metadata and actual fresh-target restore/CHECKDB proof. Store backups privately on the SQL VM; review/redact logs before a local evidence commit. Add a signed/manual `acceptance.json` with `sql_migration_rollback=PASS` only after **all** assertions/counts/restore succeed; record unexecuted tenant/concurrency/full-host checks separately, never as PASS. A concurrent migration/tenant/session/restart/full DuckSoup acceptance run remains required for **full B-2**, even after this narrower gate clears.

### 9.6 Original game-schema profile (separate from fixture proof)

When legally supplied, **sanitized vSRO 1.188 ACCOUNT/SHARD `.bak` files**, their hashes/version/collation and authorization are prerequisites. Use a **separate fresh staging instance/VM snapshot**; do not run `001_create_isolated_test_databases.sql` first and do not replace existing DBs. In `master`, guard the named instance/absent targets as above, execute `RESTORE VERIFYONLY ... WITH CHECKSUM` and `RESTORE FILELISTONLY` for **each** backup, then:

```sql
-- Run in master via sqlcmd -E -N -b -V 16. No existing DB may be replaced.
IF COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING'
 OR CONVERT(nvarchar(128),SERVERPROPERTY('Edition')) NOT LIKE N'%Developer%' THROW 51220,'Wrong isolated instance/edition.',1;
IF DB_ID(N'SRO_VT_ACCOUNT') IS NOT NULL OR DB_ID(N'SRO_VT_SHARD') IS NOT NULL OR DB_ID(N'KitoFilter_Test') IS NOT NULL
 THROW 51221,'Restore targets already exist; refusing overwrite.',1;
RESTORE VERIFYONLY FROM DISK=N'<authorized sanitized ACCOUNT backup>' WITH CHECKSUM;
RESTORE FILELISTONLY FROM DISK=N'<authorized sanitized ACCOUNT backup>';
RESTORE VERIFYONLY FROM DISK=N'<authorized sanitized SHARD backup>' WITH CHECKSUM;
RESTORE FILELISTONLY FROM DISK=N'<authorized sanitized SHARD backup>';
-- Continue only after operator-verified mappings for EVERY returned file; two-MOVE form assumes one D/one L.
RESTORE DATABASE [SRO_VT_ACCOUNT] FROM DISK=N'<authorized sanitized ACCOUNT backup>'
WITH MOVE N'<ACCOUNT logical data>' TO N'<new ACCOUNT data path>.mdf',
     MOVE N'<ACCOUNT logical log>' TO N'<new ACCOUNT log path>.ldf',CHECKSUM,RECOVERY;
RESTORE DATABASE [SRO_VT_SHARD] FROM DISK=N'<authorized sanitized SHARD backup>'
WITH MOVE N'<SHARD logical data>' TO N'<new SHARD data path>.mdf',
     MOVE N'<SHARD logical log>' TO N'<new SHARD log path>.ldf',CHECKSUM,RECOVERY;
DBCC CHECKDB(N'SRO_VT_ACCOUNT') WITH NO_INFOMSGS;
DBCC CHECKDB(N'SRO_VT_SHARD') WITH NO_INFOMSGS;
ALTER DATABASE [SRO_VT_ACCOUNT] SET READ_ONLY;
ALTER DATABASE [SRO_VT_SHARD] SET READ_ONLY;
```

After those guarded fresh-target restores, choose **`$SqlProfile='restored-game-schemas'` in §9.3**. That switches creation to **`007_create_filter_for_restored_game_dbs.sql`** (creates **only** Filter DB, requires both restored game DBs online/read-only) and snapshots to **`008_snapshot_restored_game_schema.readonly.sql`** (actual schema/columns/constraints/row-count estimates/read-only state; refuses empty/fixture game DBs). All other product plan/apply/phase/rollback/restore commands are identical, with a **new** evidence directory. Do not create fixture tables in the restored game DBs. Also execute:

```powershell
Invoke-Kf '44-web-interface-metadata' $sqlcmd ($sqlArgs + @('-d','SRO_VT_SHARD','-i',
    (Join-Path $Repo 'platform/installation/inspect_vsro_web_interface.readonly.sql')))
```

Save before/after original-schema snapshots and input backup hashes/version/collation/authorization. If backups are encrypted/TDE, legally supplied restoration certificates/keys must come from a secure store—not a repository/log or a security bypass. Do not query/log player credentials or modify original rows. Metadata row counts are not full-data cryptographic proof; READ_ONLY enforcement and backup/restore/CHECKDB results remain essential. Source schemas and SQL permissions must be reviewed against actual results, not invented names. Any separate game-host acceptance needing writes requires another authorized disposable copy and the authoritative-execution gate, not this migration runbook.

## 10. B-1 runbook — clean Windows x86 native builds

**Prepared, NOT executed on this Debian runner.** Build the retained foundations/current checkout; never substitute OpenVSRO, Linux GCC/Clang, an x64 target, or a modern STL for VC80. Successful builds clear the **native-source build subgate**, not binary injection/client/game ABI/PK2 acceptance (B-3) or commercial licensing (B-6).

### 10.1 Exact Windows prerequisites

| Target | Chosen reproducible staging profile |
|---|---|
| Host | Disposable Windows 10/11 x64 or Windows Server VM, **PowerShell 7**, Git, no product/SQL/secret-manager credentials loaded into the build shell; enough disk for clean worktree/cache/logs. Record exact image/build/patches. |
| **SRO_DevKit** | Legally installed **VS2005 Professional-or-higher, C++ / VC80 14.00 x86**, bundled **VC/PlatformSDK**, ATL/MFC/VC80 STL and Framework SDK v2.0 as expected by `cmake/preset.json`; standard path **`C:\Program Files (x86)\Microsoft Visual Studio 8`**. Express without the SDK is insufficient. Modern VS2022 is an IDE only; its own guide still requires VS2005. |
| DevKit CMake/generator | **CMake 3.31.6** (v6 presets require **3.25+**, despite file's 3.19 declaration); **Ninja 1.12.1** on PATH. Ninja has **no `-A Win32`**; VC80 compiler/environment selects x86. Preserve static CRT **Debug `/MTd` / Release `/MT`**, Win32/SEH/VC80 STL and original ownership conventions. |
| DevKit DirectX | Source-pinned **dxsdk9b-minimal v1** headers + Win32 **`d3d9.lib`/`d3dx9.lib`** (`Include/`, `Lib/`), SHA-256 **`02cd5961f90b83b716e7238ae0133e6c22c59860efb770872c70f8683af43522`**. Allow approved HTTPS CPM downloads or preseed the exact verified CPM cache; do not disable TLS/hash checks or replace with an arbitrary SDK. |
| DevKit optional/test deps | ImGui **v1.67** SHA-256 `556712944dee7b3489706e19635acabc0b0192c8c99b936359af7fddd17b2c44`; **Python 3**; CxxTest **4.4** SHA-256 `202d62c07822672138944db5fa8b7648d598836a88f213f09790fdbb221e2011` with `ENABLE_TESTING=ON`. Both configs must discover/run `TestTypeId` and the separate VC80 size smoke. |
| **vSRO-ServerAddon** | **VS2019 Build Tools 16.11**, Desktop development with C++, **MSVC v142 / 14.29 x86+x64 tool component** (build **x86**), **Windows 10 SDK 10.0.19041.0** including RC and **x86 ODBC `sql.h`, `sqlext.h`, `odbc32.lib`**. VS2022 may host the installed v142 component, but do not retarget to v143. The explicit commands below select VS2019 MSBuild. |
| Addon build mapping | Existing **`vSRO-ServerAddon.sln`** is MSBuild, **not CMake**. Solution **`Platform=x86`** maps each of 3 projects to **`Win32`**. Passing `Platform=Win32` to the solution or building x64 is wrong. Addon itself has **no DirectX SDK dependency**. |
| Artifact checks | VC80/v142 **dumpbin**, hashes, Debug+Release logs, compiler/SDK/CMake/cache options, PE **`14C` / x86** headers and dependencies. No client/server `.exe` or Media asset is needed merely to compile, but legally supplied pinned binaries/resources are mandatory for the later B-3 tests. |

### 10.2 Fresh worktree and VC80 environment

Reuse only the helper **function definitions** in §9.2, **not a SQL-credential-loaded shell**. Work in a fresh ordinary PowerShell session. MSBuild binlogs may embed environment/configuration; keep them private until secret review, even with `ProjectImports=None`.

```powershell
$Evidence = New-KfEvidence 'windows-native'
$SourceCommit | Set-Content (Join-Path $Evidence 'source-head.txt')
if (-not $IsWindows) { Stop-KfBlocked 'B-1' 'Runner is not Windows; no foreign-ABI build attempted.' }
foreach ($tool in @('git.exe','cmake.exe','ninja.exe','ctest.exe','python.exe')) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { Stop-KfBlocked 'B-1' "Missing native prerequisite $tool." }
}
$NativeRoot = Join-Path 'C:\KF-Staging' (Split-Path $Evidence -Leaf)
if (Test-Path $NativeRoot) { throw 'Native staging reuse forbidden.' }
[void][IO.Directory]::CreateDirectory($NativeRoot)
$SourceRoot = Join-Path $NativeRoot 'src'
Invoke-Kf '01-detached-clean-checkout' 'git.exe' @('-c','core.autocrlf=false','-C',$Repo,'worktree','add','--detach',$SourceRoot,$SourceCommit)
Invoke-Kf '02-windows-version' 'cmd.exe' @('/d','/c','ver')
Invoke-Kf '03-cmake-version' 'cmake.exe' @('--version')
Invoke-Kf '04-ninja-version' 'ninja.exe' @('--version')
Invoke-Kf '05-python-version' 'python.exe' @('--version')
if ((Get-Content (Join-Path $Evidence '03-cmake-version.log') -Raw) -notmatch 'cmake version 3\.31\.6\b') { throw 'Wrong pinned CMake.' }
if ((Get-Content (Join-Path $Evidence '04-ninja-version.log')).Trim() -ne '1.12.1') { throw 'Wrong pinned Ninja.' }
$Vs80 = 'C:\Program Files (x86)\Microsoft Visual Studio 8'
foreach ($file in @('VC\bin\cl.exe','Common7\Tools\vsvars32.bat','VC\PlatformSDK\Include\windows.h','VC\PlatformSDK\Lib\kernel32.lib')) {
    if (-not (Test-Path (Join-Path $Vs80 $file))) { Stop-KfBlocked 'B-1' "Missing VC80/PlatformSDK file $file." }
}
# Capture cmd's environment IN MEMORY ONLY; never redirect/log 'set' or secrets.
function Import-KfVcEnv([string]$Batch, [string]$VcArguments='') {
    foreach ($name in @('INCLUDE','LIB','LIBPATH')) { [Environment]::SetEnvironmentVariable($name,$null,'Process') }
    $lines = & $env:ComSpec /d /c "call `"$Batch`" $VcArguments >nul && set"
    if ($LASTEXITCODE -ne 0) { throw 'VC environment setup failed; no build attempted.' }
    foreach ($line in $lines) {
        if ($line -match '^([^=]+)=(.*)$') { [Environment]::SetEnvironmentVariable($Matches[1],$Matches[2],'Process') }
    }
}
Import-KfVcEnv (Join-Path $Vs80 'Common7\Tools\vsvars32.bat')
Invoke-Kf '06-vc80-compiler-path' 'where.exe' @('cl.exe')
Invoke-Kf '07-vc80-compiler-version' 'cl.exe' @('/?')
if ((Get-Content (Join-Path $Evidence '07-vc80-compiler-version.log') -Raw) -notmatch '\b14\.00\.' -or
    -not ((Get-Command cl.exe).Source.StartsWith("$Vs80\VC\",[StringComparison]::OrdinalIgnoreCase))) {
    Stop-KfBlocked 'B-1' 'Wrong DevKit compiler: require VC80 14.00 under VS8, never v142/v143 STL.'
}
$utf8 = [Text.UTF8Encoding]::new($false)
$ArchProbe = Join-Path $NativeRoot 'x86_probe.cpp'
[IO.File]::WriteAllText($ArchProbe,"typedef char require_x86[sizeof(void*)==4?1:-1];`nint main(){return 0;}`n",$utf8)
Invoke-Kf '08-vc80-x86-compile' 'cl.exe' @('/nologo','/c',"/Fo$NativeRoot\vc80-x86.obj",$ArchProbe)
```

No project/native source file is retargeted or edited. The fresh checkout avoids stale DLL/object success; only newly owned staging paths are created, no destructive `git clean -fdx`/deletion of an existing customer tree.

### 10.3 SRO_DevKit clean Debug + Release

The canonical default preset builds **RelWithDebInfo**; these commands explicitly produce both requested configurations. Pin all feature switches, including diagnostic choices, rather than claiming sample windows are product feature completion.

```powershell
Push-Location (Join-Path $SourceRoot 'sro_devkit')
try {
    Invoke-Kf '09-devkit-presets' 'cmake.exe' @('--list-presets')
    foreach ($configuration in @('Debug','Release')) {
        $build = Join-Path $NativeRoot "devkit-$configuration"
        $diagnostics = if ($configuration -eq 'Debug') { 'ON' } else { 'OFF' }
        $options = @('-DCONFIG_TRANSLATIONS_DEBUG=OFF','-DCONFIG_OLD_UNDERBAR=OFF',
            '-DCONFIG_CHATVIEWER=OFF','-DCONFIG_CHATVIEWER_BADWORDFILTER=ON','-DCONFIG_IMGUI=ON',
            "-DCONFIG_DEBUG_REDIRECT_PUTDUMP=$diagnostics","-DCONFIG_DEBUG_CONSOLE=$diagnostics",
            '-DCONFIG_DEBUG_NET_RECEIVE=OFF','-DCONFIG_OLD_MAINPOPUP=OFF','-DCONFIG_WHOLE_CHAT=OFF',
            '-DCONFIG_MAINPOP_PLAYERINFO=OFF','-DCONFIG_EXT_QUICK_SLOT=OFF')
        Invoke-Kf "10-devkit-$configuration-configure" 'cmake.exe' (@('--preset','default','-B',$build,
            "-DCMAKE_BUILD_TYPE=$configuration",'-DENABLE_TESTING=ON') + $options)
        Invoke-Kf "11-devkit-$configuration-clean-build" 'cmake.exe' @('--build',$build,'--clean-first',
            '--target','DevKit_DLL','tests','TestTypeId','--parallel','2','--verbose')
        Invoke-Kf "12-devkit-$configuration-test-discovery" 'ctest.exe' @('--test-dir',$build,'-N')
        if ((Get-Content (Join-Path $Evidence "12-devkit-$configuration-test-discovery.log") -Raw) -notmatch 'TestTypeId') {
            throw 'No CxxTest discovery: zero tests is NOT a pass.'
        }
        Invoke-Kf "13-devkit-$configuration-ctest" 'ctest.exe' @('--test-dir',$build,'--output-on-failure')
        Invoke-Kf "14-devkit-$configuration-vc80-smoke" (Join-Path $build 'source/tests/tests.exe') @()
        $sizes = Get-Content (Join-Path $Evidence "14-devkit-$configuration-vc80-smoke.log")
        if (@($sizes | Select-String '^\[OK\] sizeof\(').Count -ne 8 -or
            ($sizes | Select-String '\[FAIL\]')) { throw 'VC80 size ABI check failed/incomplete despite possible exit 0.' }
        # source/tests/main ignores vc80_stl's result; stdout checks are mandatory.
        $dll = Join-Path $SourceRoot "sro_devkit/BinOut/$configuration/DevKit_DLL.dll"
        Invoke-Kf "15-devkit-$configuration-pe-headers" 'dumpbin.exe' @('/headers',$dll)
        if ((Get-Content (Join-Path $Evidence "15-devkit-$configuration-pe-headers.log") -Raw) -notmatch '\b14C\b.*\(x86\)') { throw 'Not an x86 PE.' }
        Invoke-Kf "16-devkit-$configuration-dependencies" 'dumpbin.exe' @('/dependents',$dll)
        Get-FileHash -Algorithm SHA256 $dll | Select-Object Path,Hash |
            ConvertTo-Json | Set-Content (Join-Path $Evidence "devkit-$configuration-artifact.json")
        Copy-Item (Join-Path $build 'CMakeCache.txt') (Join-Path $Evidence "devkit-$configuration-CMakeCache.txt")
    }
} finally { Pop-Location }
```

Inspect verbose compile logs/cache for **VC80/x86** and **`/MTd` Debug / `/MT` Release**, pinned DirectX/ImGui/CxxTest fetches and no other STL. A checksum/HTTPS/cache/SDK/compile/link/ABI failure stays a real failure. Optional `no-imgui` is a separate labeled variant, never silently substituted for a failed default build. The eight sizes/CxxTest are **not full client ABI/lifetime acceptance**.

### 10.4 vSRO-ServerAddon clean Debug + Release (all three DLLs)

```powershell
$Vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
if (-not (Test-Path $Vswhere)) { Stop-KfBlocked 'B-1' 'vswhere/VS2019 Build Tools not installed.' }
$Vs2019Lines = @(& $Vswhere -latest -products '*' -version '[16.0,17.0)' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath)
if ($LASTEXITCODE -ne 0 -or $Vs2019Lines.Count -eq 0) { Stop-KfBlocked 'B-1' 'No VS2019 v142 installation found.' }
$Vs2019 = $Vs2019Lines[0].Trim()
$Msbuild = Join-Path $Vs2019 'MSBuild/Current/Bin/MSBuild.exe'
Import-KfVcEnv (Join-Path $Vs2019 'VC/Auxiliary/Build/vcvarsall.bat') 'x86 -vcvars_ver=14.29'
Invoke-Kf '17-v142-compiler-path' 'where.exe' @('cl.exe')
Invoke-Kf '18-v142-compiler-version' 'cl.exe' @('/?')
Invoke-Kf '19-v142-msbuild-version' $Msbuild @('-version','-nologo')
if ((Get-Content (Join-Path $Evidence '18-v142-compiler-version.log') -Raw) -notmatch '\b19\.29\.') {
    Stop-KfBlocked 'B-1' 'Wrong ServerAddon compiler; selected v142 profile requires cl 19.29 / MSVC tools 14.29.'
}
Invoke-Kf '20-v142-x86-compile' 'cl.exe' @('/nologo','/c',"/Fo$NativeRoot\v142-x86.obj",$ArchProbe)
$Kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits/10'
foreach ($file in @('Include/10.0.19041.0/um/Windows.h','Include/10.0.19041.0/um/sql.h',
    'Include/10.0.19041.0/um/sqlext.h','Lib/10.0.19041.0/um/x86/odbc32.lib',
    'Lib/10.0.19041.0/ucrt/x86/ucrt.lib','bin/10.0.19041.0/x86/rc.exe')) {
    if (-not (Test-Path (Join-Path $Kits $file))) { Stop-KfBlocked 'B-1' "Missing exact Windows SDK $file." }
}
$Solution = Join-Path $SourceRoot 'vSRO-ServerAddon/vSRO-ServerAddon.sln'
foreach ($configuration in @('Debug','Release')) {
    $out = Join-Path $NativeRoot "addon-$configuration"
    [void][IO.Directory]::CreateDirectory($out)
    Invoke-Kf "21-addon-$configuration-clean-build" $Msbuild @($Solution,'/nologo','/m:1','/t:Clean;Build',
        "/p:Configuration=$configuration",'/p:Platform=x86','/p:PlatformToolset=v142',
        '/p:WindowsTargetPlatformVersion=10.0.19041.0',"/p:OutDir=$out\",'/verbosity:normal',
        "/bl:$Evidence\addon-$configuration.binlog;ProjectImports=None")
    foreach ($name in @('vSRO-GameServer','vSRO-ShardManager','vSRO-ClientPatch')) {
        $dll = Join-Path $out "$name.dll"
        if (-not (Test-Path $dll)) { throw "Missing newly built $name.dll" }
        Invoke-Kf "22-$name-$configuration-pe-headers" 'dumpbin.exe' @('/headers',$dll)
        if ((Get-Content (Join-Path $Evidence "22-$name-$configuration-pe-headers.log") -Raw) -notmatch '\b14C\b.*\(x86\)') { throw 'Not an x86 PE.' }
        Invoke-Kf "23-$name-$configuration-dependencies" 'dumpbin.exe' @('/dependents',$dll)
        Get-FileHash -Algorithm SHA256 $dll | Select-Object Path,Hash | ConvertTo-Json |
            Set-Content (Join-Path $Evidence "$name-$configuration-artifact.json")
    }
}
Invoke-Kf '24-native-tracked-source-unchanged' 'git.exe' @('-C',$SourceRoot,'diff','--exit-code')
```

`OutDir` is new and per configuration; default project-relative intermediate directories are intentionally retained (a shared `IntDir` would collide on `AppManager.cpp`/`DllMain.cpp`). MSBuild uses **solution x86 / project Win32** and v142, not VC80. Preserve all warnings and the first failing compiler/linker message. Source has ODBC calls but no explicit `odbc32.lib` link directive in the GameServer project; an unresolved `SQL*` LNK2019 is an honest **`B-1/LINK_INPUT_MISSING` source-build gate**, not something installing DirectX or choosing x64 fixes. Do not silently change foundation project linkage; any narrowly scoped correction needs a separate source/test milestone.

**Closure evidence:** `reports/evidence/windows-native-<UTC>-<PID>/`: command-results, frozen commit/OS/compiler paths+versions/SDK/CMake/Ninja/Python, two fresh DevKit configure/clean-build/CTest/8-size logs, **both** DevKit DLL hashes/caches, **six** fresh Addon DLL hashes, all x86 header/dependency logs, two private reviewed Addon binlogs and unchanged tracked source proof. Add `acceptance.json` with **`native_source_build=PASS`** only with both configurations/targets genuinely successful; record B-3/B-6 and native game-thread/ABI/resource tests as **NOT EXECUTED**. No injection/Stud_PE, `.exe` patching, live `_ExeGameServer` INSERT, whole-client/PK2 replacement or release/signing occurs here.

## 11. Current-runner blocker logging and actual follow-up results

The current runner is **Debian 13**, SDK **10.0.405**, CMake **3.31.6**. CMake exists; Windows/VC80/v142/MSBuild/Ninja/Windows SDK/DirectX/SQL Server client and an approved Wine prefix do not. The missing tools are recorded **before** a native configure/build or any SQL network connection. Do not run a Linux native build and label it Windows/x86 ABI acceptance.

```sh
cd /home/user/repo
OUT="reports/evidence/runbook-validation-2026-12-28"  # use a NEW directory on any later retry
mkdir "$OUT"                                       # refuse an existing directory
python3 Documentation/Testing/runbooks/probe_current_runner.py --output "$OUT/runner-prerequisites.json" \
  > "$OUT/runner-prerequisites.log" 2>&1
# Expected exit 2 = BLOCKED; not a test/build failure concealed as a pass.
cmake --list-presets -S sro_devkit > "$OUT/devkit-presets.log" 2>&1
# Preset parsing only; NOT a native configure/build.
```

Keep `runner-prerequisites.json`, command results and an explicit **`blockers.json`** (`B-1=BLOCKED`, `B-2=BLOCKED`, `windows_native_builds=NOT_EXECUTED`, `live_sql_migrations_and_rollback=NOT_EXECUTED`, absent toolchains/authorized DB, action owner = external staging operator). SQL/native runbook snippets are **source-reviewed and offline grammar-checked instructions, not Windows/SQL runtime-validated code**. SQL helpers are fixed guarded staging test scripts; they do not modify the immutable migrations or replace actual game schemas.

This follow-up's actual portable validation is stored separately in **`reports/evidence/runbook-validation-2026-12-28/`**. It verifies the historic committed results/hashes, checks new helper syntax/source consistency, parses real DevKit presets, builds the existing offline tool and exercises its missing-DB fail-closed path, and reruns existing managed/resource tests without changing implementation source. See `command-results.json` / `summary.json` for exact exit codes/counts. No SQL/native PASS is claimed, no prior evidence is overwritten, and no upstream push occurs.


### 11.1 Actual portable command results for this documentation follow-up

| Executed command/check | Actual result | Boundary |
|---|---|---|
| `python3 Documentation/Testing/runbooks/probe_current_runner.py --output <new evidence>/runner-prerequisites.json` | **Exit 2**, expected BLOCKED | Missing Windows/VC80/v142/MSBuild/Ninja/SDKs/SQL client and authorized DB; no SQL/native command executed |
| `cmake --list-presets -S sro_devkit` | **Exit 0**, `default` and `no-imgui` | Real preset parsing only, no configure/compile/link |
| Python `compile(...)` of the new probe | **Exit 0** | Syntax check, no external connection |
| Offline PowerShell AST + SQL160 ScriptDom grammar checks | **Exit 0**, zero parser errors in all runbook blocks/eight SQL scripts | Parser assemblies only; no PowerShell code execution or SQL engine connection |
| `dotnet build platform/src/Platform.Tools/Platform.Tools.csproj -c Release --no-restore` | **Exit 0**, **0 warnings / 0 errors** | Existing product source build, not a native build |
| `dotnet .../Platform.Tools.dll plan platform/migrations` with DB env absent | **Exit 1**, expected `InvalidOperationException` fail-closed | No live SQL plan/apply/rollback; redacted error retained |
| `dotnet test platform/platform.slnx -c Release --no-build --no-restore ...` | **Exit 0**, **246 passed / 0 failed / 0 skipped** | Same source/binaries as the frozen implementation; four fresh TRX files |
| `python3 -m unittest discover -s platform/tools/tests -v` | **Exit 0**, **41 passed** | Resource/source fixtures only |
| Historic source/spec/0001 binding, runbook/source consistency, `git diff --check` | **Exit 0** | 1,619 implementation inputs unchanged; no foundation/spec/immutable forward migration edit |

Reproduction of the offline grammar check (parser source/project is retained **without binaries** under the evidence directory):

```sh
export PATH=/home/user/.dotnet:$PATH
dotnet run --project reports/evidence/runbook-validation-2026-12-28/validator-source/RunbookValidator.csproj -c Release -- /home/user/repo
# System.Management.Automation 7.6.11 + ScriptDom 180.154.0; SQL Server 2022/160 parser.
# Only parses text/ASTs; never invokes PowerShell commands or a database.
```

`grammar-first.log` is an earlier successful parser pass before the last refinements; **`grammar-final.log`** is authoritative for the final report/scripts. `command-results.json` separates expected refusal codes from successful portable checks. The previous three clean-solution warning/audit results in §1/§6 remain the frozen implementation evidence; they were **not** represented as new Windows/SQL or fresh three-solution builds in this documentation follow-up.

A first offline consistency-helper attempt incorrectly compared the historical **viewer-row count 4,729** to a line metric; it is retained in `source-runbook-consistency.log`. The exact unchanged spec has **4,728 LF newlines / 4,729 LF-split viewer rows**, the same 189,821 bytes and SHA-256. The corrected check is `source-runbook-consistency-final.log`; this was a documentation-metric correction, **not** a specification/source change or a managed/resource test failure.
