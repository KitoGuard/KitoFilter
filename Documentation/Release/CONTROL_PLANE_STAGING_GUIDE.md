# CMP/CAP staging guide — source milestone, not a production release

## 1. What is real and what is still gated

- `platform/src/ManagementPanel`: a real DuckSoup `IPlugin`, Kestrel HTTP host, fixed customer/installation binding, in-process adapter to loaded `IControlFeatureModule` modules. It can inspect runtime snapshots, save validated settings, send authorized notices, and read scoped audits. No fake standalone runtime.
- `platform/src/CentralAdminPanel`: separate executable/HTTP host, customer registration, installation registration, installation-bound license issuance/revocation and entitlement lists. CAP never attaches an `IInstallationRuntime` and has no player mutation route. Releases/rollout/tiers beyond explicit feature entitlements are **not implemented**.
- Both use opaque random server-owned sessions, PBKDF2 passwords, per-request role/grant checks, separate audiences/cookie names, strict same-site HttpOnly cookies, same-origin + CSRF mutation checks, bounded payloads/rates, append-only audit and idempotent operation records. License issue/revoke requires recent password step-up approval (5 minutes). License keys are shown once, hashed in SQL, and removed from persisted/replayed receipts.
- This source milestone is built/unit/local-HTTP tested. Live SQL, DB permissions, full DuckSoup startup, native client/server packet rendering and game mutations remain **B-1/B-2/B-3**. No production-ready label or distributable release is authorized (B-6).

## 2. Prerequisites and safety

Use an **isolated product Filter DB**, never `SRO_VT_*` or a system database. All product SQL constructors reject obvious game/system DB names, attached files, unencrypted SQL and unverified certificates. A staging server needs a valid SQL certificate. Configure separate restricted CMP and CAP SQL users; do not give either `db_owner` or any access to original game DBs. Offline migration/provisioning uses a third, privileged staging-only account.

A .NET 10 SDK/runtime plus ASP.NET Core shared framework is required for the modified DuckSoup host and CAP. Native MSVC/VC80/Windows and pinned 1.188 binaries are still separate missing prerequisites, not replaceable by Linux compilers.

No default account/password exists. Credentials and connection strings come from an operator secret manager, **not source files, argv, package manifests, screenshots or logs**. `KITOFILTER_ALLOW_DEVELOPMENT_HTTP=1` is an explicit local/test-only exception; production requires HTTPS. Use distinct hostnames/origins for CMP and CAP. The source does not implicitly trust forwarded headers; terminate HTTPS directly or configure a reviewed trusted-proxy policy before deployment.

## 3. Source verification (executed commands are recorded separately)

```sh
export PATH="$HOME/.dotnet:$PATH"    # only if the SDK was installed there
bash platform/scripts/verify-source.sh
```

This cleans/builds platform/core/legacy plugins, syntax-checks the embedded JS, executes all managed tests, saves TRX/logs, and fails on vulnerability findings. It does **not** waive SQL/native/runtime/release gates. Legacy plugin API pins remain intentionally newer (B-4); only product modules share the audited 2.2.0 API.

## 4. Isolated Filter DB setup (NOT executed here; B-2)

Set `KITOFILTER_TOOL_FILTER_DB` securely to the isolated product connection. From `platform/`:

```sh
dotnet run --project src/Platform.Tools -c Release -- plan migrations
dotnet run --project src/Platform.Tools -c Release -- apply migrations
```

The plan is read-only. Apply checks immutable checksums and unknown journal versions, then executes each migration's batches+journal atomically under an exclusive database application lock. Current catalog: 0001 original Filter DB; 0002 saved/effective revisions; 0003 control sessions/grants/installations/licenses/operations/audit. Back up first; never edit 0001's forward script.

Apply `platform/installation/filter_db_permissions.sql` as a privileged operator in that same isolated DB; bind your own restricted SQL users to `KitoFilterCmp` and `KitoFilterCap` separately. The script creates **no logins or passwords**. Execute real deny/allow/tenant/expiry/rollback tests before promoting it. Application checks are not substitutes for DB permission verification.

## 5. Operator provisioning (offline only, NOT executed here)

Set `KITOFILTER_OPERATOR_LOGIN`, `KITOFILTER_OPERATOR_PASSWORD`, `KITOFILTER_OPERATOR_ROLE` through a secret manager, then:

```sh
dotnet run --project src/Platform.Tools -c Release -- provision-operator
```

Central roles: `CentralOwner`, `LicenseManager`, `CentralViewer`, `CentralSupport`. Customer roles: `CustomerAdmin`, `CustomerOperator`, `CustomerViewer`; additionally set a real `KITOFILTER_CUSTOMER_ID` and optionally a registered `KITOFILTER_INSTALLATION_ID`. Tenant membership is verified by DB foreign keys. Provisioning is not a web endpoint, prints only a principal ID, and removes its password environment variable in-process. The calling shell/secret manager must clear its own copy.

CAP then registers the real customer/installation and issues feature entitlements. No customer is auto-registered by CMP; no implicit license comes from a DuckSoup `Admin` role.

## 6. Launching CAP

Set `KITOFILTER_CAP_FILTER_DB` to the restricted CAP connection and `KITOFILTER_CAP_URL` to a reviewed HTTPS binding with a configured ASP.NET certificate:

```sh
dotnet run --project platform/src/CentralAdminPanel -c Release
```

`/api/v1/health` returns **503** if the real DB/migration catalog is unavailable; there is no fallback database, demo account or synthetic customer list. Cookie lifetime is 30 minutes; security-version changes, disabled operators and revocation invalidate sessions. The UI never stores bearer credentials in localStorage.

## 7. Deploying CMP to DuckSoup (NOT live-host verified here; B-2)

Build the current modified DuckSoup and both product modules; do not use the old feed's unpatched baseline binaries. The core now shares `IPlugin` and `IControlFeatureModule` types via its existing McMaster loader, and injects product persistence **before** `OnEnable`. Exactly one concrete plugin implementation is allowed per assembly. Failed plugin initialization is disposed/isolated, not represented as a running module.

Set securely in the DuckSoup process:

- `KITOFILTER_CMP_FILTER_DB`: restricted CMP product DB connection;
- `KITOFILTER_CUSTOMER_ID`: registered customer ID;
- `KITOFILTER_INSTALLATION_ID`: registered installation UUID;
- `KITOFILTER_CMP_URL`: reviewed HTTPS binding (default loopback HTTP is not a production TLS configuration).

Copy Release output and `plugin.json` to the existing host layout:

```
DuckSoup working directory/
  plugins/NoticeModule/{NoticeModule.dll, plugin.json, dependencies}
  plugins/ManagementPanel/{ManagementPanel.dll, plugin.json, dependencies}
```

Use the same product contract assembly version across core/modules. Prefer a single host-resolved shared contract; never mix the old 0.1.0 contract archive with current 0.2.0-alpha2 assemblies. Do not pack or push to upstream.

Module settings are hydrated from their **installation-scoped** saved records before owner startup. Persisted old-process acknowledgments are not trusted; the current owner must apply/ack again. Failed hydration cannot silently start default runtime. A text provider can acknowledge its config independently of successful packet delivery; interval changes remain pending until actual filter restart/owner scheduler startup. Zero-recipient notice submission fails honestly.

## 8. Recovery and rollback

A durable operation in `Pending` or `InDoubt` is **not safe to automatically replay**. Reconcile actual module state and the record first; there is no generic retry of an uncertain game effect. This source does not expose `_ExeGameServer`: its unclaimed raw queue can duplicate grants after a crash and needs native/SQL/binary verification.

Stop hosts/modules, back up the product DB and artifacts, and use the matching migration catalog. Inclusive rollback requires explicit acknowledgment:

```sh
dotnet run --project src/Platform.Tools -c Release -- rollback migrations 3 --confirm-product-data-rollback
```

0003 rollback removes only new control tables/tenant candidate key; 0002 removes added acknowledgment metadata; corrected 0001 rollback removes all nine `filter` tables but keeps the framework journal for atomic row removal. These are source/unit reviewed **not SQL rehearsed**. No automatic production downgrade/rollback is claimed.

## 9. Acceptance still required

Isolated SQL migration/apply/rollback and permission tests; real core load/reload/dispose; persistence hydration/restart; entitlement expiry/revocation; multi-installation separation; concurrent SQL reservation and uncertain completion; real notice packets/client rendering; HTTPS/certificate/trusted-proxy posture; load/failure/recovery tests; B-4 legacy API compatibility; B-6 full license review. Native menus/icons/windows/assets and signed updater/release rollout remain separate incomplete workstreams.

## 10. Current chat/persistence slice (2026-12-28)

A matching `plugins/ChatFloodModule/` output + plugin.json can be staged beside NoticeModule; its six generic CMP settings require SEC-019 entitlement and CustomerAdmin. Real packet owner acknowledgment is required; no host means pending/unavailable. It reuses vSRO 1.188 0x7025, never sends a fabricated 0xB025 reply. Client unlock/feedback and broader login/registration/events remain B-3/incomplete, so do not enable in production from source tests alone. Runtime security audit queue is bounded/best-effort and reports dropped/failed writes; it is NOT transactional admin audit or a guaranteed event-delivery system.

`PersistedRevision`/`IsPersisted` and last-persistence result now show DB-confirmed saved revisions independently of local saved/effective/ack state. A failed/conflicting write can leave an owner-applied value in memory; it is displayed as unconfirmed/InDoubt, not durable success. Readiness checks real minimum control tables/columns/common grants/current journal count, not full schema checksums or live game health. Final verification: 246 managed + 41 resource tests; raw GS queue still unexposed. See current execution report for exact gates.
