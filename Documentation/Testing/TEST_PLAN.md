# TEST_PLAN.md

Status: **IMPLEMENTED for the contract/module layer** (74/74 executed and stable 2026-12-27); runtime/DB/client layers pending blockers (recorded per section, honestly).
Required artifact: AGENT.md §15. Normative source: AGENT.md §14.

## 1. Definition of Done gate (§14 — binding)

A feature is complete only when: requirement + evidence documented; every required repo/component implemented; every `NOT_REQUIRED` layer has a technical reason; client UI/assets/packets exist where required; migrations safe/versioned/tested/reversible; server-side authorization and validation enforced; runtime activation verified and accurately reported; panel controls perform real operations; CAP respects tenant isolation; tests pass **with recorded evidence**; install/update/rollback documented and tested; **no placeholder/mock/TODO/fake response/unimplemented branch represented as complete**. Statuses: `RESEARCH → DESIGNED → READY → IN_PROGRESS → IMPLEMENTED → TESTED`, plus `BLOCKED`.

## 2. Current suites (all executed 2026-12-27, command + expected output)

```
cd platform && export PATH=/home/user/.dotnet:$PATH
dotnet test platform.slnx -c Release --nologo
# expect: 25/25 + 49/49 = 74/74 passed   (Platform.Tests.dll + Platform.DuckSoup.Tests.dll)
```

### Platform.Tests — 25 tests (platform @ 88763d8)
- `ContractsTests` — contract record semantics (`ActionRequestSnapshot` terminal-status/reason rules).
- `MigrationCatalogTests : IDisposable` — migration catalog integrity.
- `MigrationRunnerTests` — migration runner behavior.
- `SqlBatchTests` — SQL batching semantics.

### Platform.DuckSoup.Tests — 49 tests
- `FeatureRegistryTests`, `SettingResolverTests` — registry validation; activation semantics (IMMEDIATE vs deferred, supersede, truthful resolve).
- `ActionRequestTrackerTests` — pipeline: idempotency dedup, authorize/reject, execute, dead-letter at MaxAttempts=3, exception reason preservation.
- `PersistenceWiringTests` — sink write-through wiring (incl. `WhenSavesCompleteAsync` drain).
- `FilterDbPersistenceTests` — static-SQL/parameter builders; **injection-sentinel proof** (caller text never reaches SQL text); snapshot mapping.
- `NullPersistenceTests` — honest default (IsAvailable=false, Skip outcomes).
- `NoticeModuleTests`, `NoticeBroadcastTests` (Tests.cs) — module contract, degraded honesty, action flow.
- `NoticeSchedulerTests`, `GatewayNoticeTests` (NoticeBroadcastAdvancedTests.cs) — scheduler lifecycle/refusal/effective-text, module integration, gateway injection append/recount/passthrough.

## 3. Required test taxonomy per feature (§14) vs current coverage

| Test class | Required by §14 | State |
|---|---|---|
| Unit | ✔ | `IMPLEMENTED`/`TESTED` (74 tests) |
| Integration | ✔ | partial — module/host-service seams tested via fakes; full filter integration needs B-3 staging |
| Database | ✔ | schema/builders tested logically; **live MSSQL migration execution pending B-2** |
| Packet | ✔ | opcode inventory cross-checked statically; live packet behavior pending B-3 |
| Client UI | ✔ | blocked by B-1 (source-level checklist only — NATIVE_UI_WORKFLOW) |
| Permission / negative | ✔ | action-pipeline negative paths covered (reject, unauthorized, dead-letter); RBAC layer not built yet |
| Retry/idempotency | ✔ | tracker tests cover dedup + dead-letter; DB-level idempotency pending B-2 |
| Disconnect/restart | ✔ | scheduler stop covered; filter-restart boundaries need runtime (B-3) |
| Concurrency | ✔ | thread-safety hardening tested where it exists (tracked in-flight saves); GS queue hardening `P` |
| Load | ✔ | not yet (no runtime) — honesty: cannot claim |
| Regression | ✔ | full-suite green gates every commit; flake fixed with predicate assertions (2026-12-27) |

## 4. Rules for claiming results

- Never claim success for a build/test/runtime action/DB migration unless it was actually executed and observed (AGENT.md §16). Test claims cite: suite, count, date, commit.
- Flaky tests are fixed, not retried away (the 2026-12-27 write-through ordering flake was fixed by predicate assertions, not by re-running).
- `TESTED` status requires this file (or the feature row) to carry the executed evidence.

## 5. Update log

- 2026-12-27: created; suites/counts verified by executed runs (5× stable at 74/74, platform @ 88763d8).

## 2026-12-28 executed milestone 1

`dotnet test platform.slnx -c Release`: **105/105** (38 Platform.Tests, 67 Platform.DuckSoup.Tests), 0 skipped. Physical log/TRX under `reports/evidence/`. Adds migration transaction/journal/commit failure isolation and preflight/read-only-plan tests; saved/effective/revision/wrong-owner/wrong-boundary/invalid-value tests; local concurrent execution/retry/scoped-key/copied-args/ordered-sink tests; no-recipient/deferred-scheduler truth. Test doubles are explicitly test-only and never counted as SQL Server or native-game integration. B-1/B-2/B-3 still prevent live acceptance.

## 2026-12-28 executed milestone 2

Clean source verification (`platform/scripts/verify-source.sh`): **175/175** (38 DB/contracts, 67 module/runtime, 70 control-plane), 0 failures/skips; all three managed solutions clean/build passed and current transitive vulnerability audit **0 findings**. Physical logs/TRX/JSON: `reports/evidence/source-verification-2026-12-28/`. Includes role/audience/tenant/installation denial, session expiry/version/revocation, password step-up, replay/uncertain completion, entitlement gate, real local HTTP/cookie/CSRF/strict JSON tests, real contract plugin load, saved hydration and permission/schema source checks. Test-only store/runtime models are not deployed and are **not live SQL/native/game acceptance**.

Two development issues were executed and fixed before green verification: initial panel build's cross-assembly internal drain method error, and a JS syntax-check cwd path typo. Earlier failed logs are retained, not labeled passing. SQL permission grants, migration DDL/rollback, full core startup, native/client rendering and load/failure staging remain blocked.

## 2026-12-28 executed milestone 3 (current)

Final verifier: **246/246 managed** (38 + 73 + 82 + 53), **41/41 offline resource tests**, zero failures/skips/current vulnerability findings, all managed clean solutions 0 errors. Physical logs/TRX/JSON/fingerprints `reports/evidence/milestone3-final-2026-12-28/`. New packet tests compile actual foundation source in Release (solution mapping explicitly fixed), real McMaster product ABI load, total/global budget/time/concurrency/capacity/disconnect/negative wire tests, real owner settings through in-process CMP adapter, independent persistence truth, bounded audit full/failure/drain/scope, SQL-source/TLS/readiness guards, real pinned DDS/DDJ/resinfo/TextData checks and original-preserving/case-safe deterministic overlays.

Preserved executed failures: 13 first chat-fixture failures from unbuilt/unlocked packets; corrected to real serialized/read-only network contract; first resource run exposed legacy wrapper mismatch, now strict rejected/diagnosed without modifying the source sample. Synthetic 200000 attempts/1000 sessions measured 33.4297ms in a prior clean pass, not a production SLO. Prior CAP browser smoke at 4c61478: page200/health503/auth401, no page errors, listener stopped. No SQL transaction/live core/game packet/render/native window/PK2 acceptance implied. Full broader SEC-019, native/GS/release/load/failure and licensing gates remain.
