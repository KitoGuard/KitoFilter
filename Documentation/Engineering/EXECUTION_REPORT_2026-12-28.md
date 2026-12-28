# Execution report — KitoFilter, 28 December 2026

**Result: substantial implemented and tested source milestones; NOT a production-ready or complete product.** Work continued beyond audits/scaffolding. All reported results are real builds/tests/source inspections; SQL Server, native/game binary and full deployment acceptance remain explicit gates.

## 1. Binding specification, repository and foundations

The complete remote/local `AGENT.md` was read and verified unchanged: **4,729 lines / 189,821 bytes**, SHA-256 `22b6e2d19513502535e3a604bd8a23f6392d142541a09eca7ffb2d2d0040174a`, pinned starting remote commit `200b47df0ee31791a1bcb15d41492f9480a03a0e`.

Work is local in `/home/user/repo`, branch `arena/aec9fceaf2cf4841b8d6082f540f8f99-A`. Foundation provenance remains DuckSoup `0919317`, Plugins `c4fd142`, SRO_DevKit `3766fcf`, vSRO-ServerAddon `5474aa6`; vSRO **1.188** is the compatibility target. OpenVSRO remains excluded/reference-only, never a foundation replacement. No upstream pushes, live game/user-data changes or secrets were committed.

Local completed source milestones before this new slice: `0cc786f` audit refresh, `6de896f` correctness/servicing, `4c61478` real control planes. The tested chat/resource implementation is committed locally at **`687391e`** (full hash in post-commit evidence), with exact source fingerprints in the final verification evidence; `git log -5 --oneline` is authoritative for HEAD. `0001_initial_filter_db.sql` forward hash remains immutable and was rechecked.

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
- Current three managed clean builds: **0 errors**. Foundation warnings persist; platform now includes current foundation projects, so its larger warning count is not a regression/improvement score against the prior 15-warning product-only build. Exact counts are in `build-summary.json`.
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
- Final logs/TRX/JSON/fingerprints: `reports/evidence/milestone3-final-2026-12-28/`; all earlier executed evidence retained separately.
