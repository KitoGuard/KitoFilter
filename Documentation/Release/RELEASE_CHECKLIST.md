# RELEASE_CHECKLIST.md

Status: **IN_PROGRESS / internal RC pipeline implemented; production release gates OPEN/BLOCKED** — source verification/offline provisioning/migration/resource tools exist, but no signed installer/updater/release; this checklist is the binding gate sequence. Every item must be executed (not assumed) before a release claim; failures are recorded, never hidden (AGENT.md §16).
Required artifact: AGENT.md §15. Normative source: AGENT.md §13 (step 9–10), §14, §16, §12 (licensing).

**Latest milestone:** RC-1 integrity recheck and documentation handoff completed; original artifact unchanged. [RC1_PACKAGE_VERIFICATION.md](RC1_PACKAGE_VERIFICATION.md) and §9 distinguish verified package hashes from production/native/SQL/legal/signing acceptance. Verified changes are committed and synchronized to **main + working branch**, not a GitHub production release.

## 0. Production preconditions (mandatory; open unless explicitly scoped/checked)

- [ ] B-1 staging available (Windows/MSVC/VS2005+Wine) — DevKit + ServerAddon builds verifiable.
- [ ] B-2 authorized isolated SQL2022 staging: source-compatible shared DuckSoup ProxyDb plus separate original SRO_VT_ACCOUNT/SHARD/optional LOG — real migration/rollback/recovery/permissions/tenant acceptance, not toy schemas.
- [ ] B-3 inputs available (vSRO 1.188 client/server binaries) — runtime packet/client verification.
- [x] B-5: OpenVSRO remains reference-only/permanently excluded from the current RC packaging allowlist; no archive licensing conclusion.
- [ ] B-6 resolved (DBAD commercial-redistribution review for ducksoup + sro_devkit; plugins repo has **no license in-tree** — must be resolved before any redistribution).
- [ ] B-7 fresh approved-release advisory scan: original RC source snapshots report zero findings, but integrity recheck is not a fresh vulnerability audit; historical feed/output remains excluded/unpatched.

## 1. Source freeze and audits

- [ ] Pin upstream snapshot commits; refresh `vendored/` archives + `VENDORED.md` pins; verify no upstream drift since last audit.
- [ ] License review per §12 for all four repositories **and every bundled dependency** (actual license texts in checkouts, not web summaries).
- [ ] `docs/` §21 audits re-run where repositories changed.

## 2. Clean builds

- [ ] `platform/`: `dotnet build platform.slnx -c Release` 0 errors; warning delta vs baseline reported (DuckSoup upstream baseline 717 warnings is not our cleanup gate).
- [ ] DuckSoup core + plugins build (0 errors) at pinned commits.
- [ ] SRO_DevKit + vSRO-ServerAddon builds **on B-1 staging** with canonical commands (`docs/audit/SRO_DEVKIT_BUILD_AND_TOOLCHAIN.md` §2).

## 3. Tests

- [x] Historical milestone3/runbook source evidence:246 managed +41 resource; preserved, NOT current shared-DB/RC acceptance. Current source/RC gates require the separate exact receipt below.
- [ ] Migration dry-run + rollback on B-2 staging; dead-letter/idempotency exercised against real DB.
- [ ] Client UI per-window checklist (B-1/B-3) — no source-level-only claims for a release.

## 4. Packaging

- [ ] Product modules packed from the audited checkout into the release feed; versions bumped; feed content hash-manifested.
- [ ] Deploy layout verified end-to-end: `plugins/<Module>/` (`plugin.json` + DLL) on a clean DuckSoup install (B-3 staging).
- [ ] Client asset bundle (DDJ/TextData/Media.pk2 deltas) built + version-tagged (`FEATURE_TO_CLIENT_RESOURCE_MATRIX.md` rows complete).

## 5. Panels, docs, honesty gate

- [ ] All 23 §15 artifacts present and current (this checklist included); per-feature statuses honest (`IMPLEMENTED` vs `TESTED` distinction enforced).
- [ ] CMP/CAP controls perform real operations only; tenant isolation verified (§14 items 8–9).

## 6. Verification before signing

- [ ] Security/load/failure/regression suites from §14 run on staging; results recorded.
- [ ] Rollback rehearsal executed (see `INSTALLER_UPDATER_ROLLBACK.md`) — not documented-only.
- [ ] Release notes generated from tracker rows + honest status table; `AGENT_STATUS.md` synced.

## 7. Update log

- 2026-12-27: created as the gate sequence; every box currently open — no release claim may cite this file until boxes carry execution evidence.

- 2026-12-28: source verifier records clean platform/core/plugins builds (0 errors), 246 managed + 41 resource tests, zero current transitive findings, exact source fingerprints and immutable 0001 hash. **This checks source gates only**, not clean customer installation/native/client/SQL/rollback/licensing/release acceptance. Platform now includes current foundation projects for packet tests; inherited warnings persist and are reported in build-summary.json. Final evidence: `reports/evidence/milestone3-final-2026-12-28/`.

## 8. Immediate internal RC-1 source-build checklist (historical receipt; not production acceptance)

Internal candidate version **0.3.0-rc.1**, managed-only review/staging **NOT_RELEASED / BLOCKED / NOT_SIGNED**. Pipeline/config source exists and is tested independently from real SQL/native/game gates. Final artifact/evidence must match the source hash, not an earlier green run; see `releases/0.3.0-rc.1/verification.json`, manifest and the DB/RC engineering report when generated.

- [x] Actual DuckSoup/Plugins DB source/query/migration audit stored under Database/; shared ProxyDb mapping/conflicts, legacy auth/global settings and WebAPI API drift documented. Separate SRO_VT_* preserved.
- [x] Additive paired0004, tenant binding and read-only host/product guards implemented; executor preflights before product DDL, no separate-Filter data transfer/legacy auth import.0001 remains immutable.
- [x] Secret-free templates, RC notes, six-unit publish config, exact manifests/SHA256/deterministic ZIP/integrity verifier implemented. Module AutoStart=false and current-source foundation DLL enforcement recorded; historical feed/native/client assets excluded.
- [x] Incremental pipeline performs clean platform/core/plugins builds, distinct managed/resource/release-tool suites, source/build fingerprints, current vulnerability audit and compiled SQL/PowerShell grammar; exclusive output and dirty-source refusal implemented. **Completed run** is recorded only by matching receipt, not this source checklist.
- [x] Dependency/license ledger explicitly marks unverified legal compatibility **NOT_RELEASED**; DuckSoup/DevKit DBAD and absent Plugins license **BLOCKED**. Native/core/client/runtime/loader acceptance is not inferred from compilation.
- [ ] Live shared SQL fresh apply4/replay0, verified in-place upgrade1, inclusive rollback/reapply, real restore/recovery; legacy/game invariants and marker identity handling. **B-2 BLOCKED**.
- [ ] Restricted real SQL229/tenant/session-security-version/concurrency/idempotency/audit/stale-revision/restart/module hydration acceptance. **B-2 BLOCKED**.
- [ ] Windows VC80/v142 Debug/Release, ABI/toolchain/PE/ODBC acceptance. **B-1 BLOCKED**.
- [ ] Authorized pinned vSRO1.188 server/client/Media, actual packet/native/game feedback/unlock and clean module deployment. **B-3 BLOCKED**.
- [ ] Legacy API2.4/Database2.3 plugin reconciliation with checked-out API2.2. **B-4 BLOCKED; legacy plugin binaries excluded**.
- [ ] Foundation and every bundled dependency legal redistribution/compatibility approval. **B-6 BLOCKED; NOT_RELEASED**.
- [ ] Signed customer installer/updater, CAP release-channel rollout, full feature completion, production rollback/load/security/acceptance. **NOT_IMPLEMENTED / NOT_RELEASED**.

Before handing off the candidate: verify outer ZIP SHA256 and every archive entry; compare exact source commit/build-output fingerprints; inspect warnings/inherited debt, exclusions and ledger; keep private/quarantined. Report **managed/resource/release-tool counts separately**, not combined as managed. Use only user-authorized safe main+working Git synchronization; no customer SQL credentials/data in artifacts or evidence, production release or deployment. Subsequent milestones use new versions/output/notes/fresh proof; cannot promote this RC by editing status fields.

## Completed RC-1 receipt — 2026-12-28

Source **149165819f810af4efd50225a64e2c534a88d4b1**, clean source pipeline successful. Artifact: `releases/0.3.0-rc.1/KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip` — **458entries /53,032,542bytes**, SHA256 `51e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf`; all entries verified and complete payload reconstructed byte-identically. Six managed publishes, all three plugin AutoStart=false;24shared-copy checks/12differing cached foundation DLLs replaced with fresh core.

Fresh managed **265=57+73+82+53**, resource **41**, release-tool **15**;0fail/skip. Clean Release builds0errors, inherited warnings platform465/core613/plugins8. Current transitive findings0;29SQL inputs +2PowerShell fences grammar0errors, not execution;1695source/309built-file fingerprints.89dependency entries/9available package license texts, all legal compatibility unapproved;4unknown foundation-package metadata entries BLOCKED. No SQL/native/game/legal/production acceptance or feature promotion. Full report: `Documentation/Engineering/DB_UNIFICATION_RC1_REPORT_2026-12-28.md`; exact final logs/TRX/manifest/determinism/receipt validator: `reports/evidence/rc1-final-2026-12-28/`. Internal quarantined **NOT_RELEASED / NOT_SIGNED / PRODUCTION BLOCKED**, original source-build receipt; current verification/main+working synchronization follows §9, with no production release/deployment.

- [x] Matching clean committed-source RC pipeline executed; exact265managed/41resource/15release-tool and clean build/audit/grammar/hash receipts retained.
- [x] RC-1 archive generated locally,458entries checked and byte-identical reconstruction proven; secret-free templates/paired migrations/license blockers/notes/manifest/SHA256 present.
- [ ] All listed SQL/native/client/legal/signing/install/update/production gates remain OPEN/BLOCKED. Internal artifact does not change them.

## 9. RC-1 package-integrity / documentation milestone (2026-12-28, current)

**Completed verification does not close production gates.** Review baselinea0c966d31a4558bad58076c67be358b031b775bf; packaged source149165819f810af4efd50225a64e2c534a88d4b1. Artifact remains0.3.0-rc.1, INTERNAL / NOT_RELEASED / NOT_SIGNED / production BLOCKED; no runtime/source/package rebuild or version bump for this docs-only review.

- [x] Trusted ZIP SHA256 verified: `51e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf`,53,032,542bytes; all six original release-directory files unchanged.
- [x]458ZIP entries checked for safe/case-unique paths, regular non-encrypted files, bounded expansion and CRC;457checksum rows cover exactly every other entry;456manifest payload hashes **and byte lengths** match. Uncompressed entries169,675,795bytes, no extraction.
- [x] Adjacent manifest/checksums/notes are byte-identical; original verification receipt/source/version/channel/database contract match; five embedded documents match their1491658snapshot and are not rewritten for newer prose.
- [x] Fresh full-payload reconstruction byte-identical;1695source fingerprints/309retained build outputs match. Six primary DLL provenance checks,24shared-copy checks and3AutoStart=false descriptors verified. No compiled-source reproducibility/native loader claim.
- [x] Four forward +four rollback scripts and threepermission/inspection scripts match source; original SRO_VT_* stay separate; no SQL migration/rollback executed.89dependency entries/9license texts/4unknown metadata entries retain unapproved legal status.
- [x] Fresh **265managed (--no-build),41resource,15existing release-tool,24independent verifier tests**,0failed/skipped.29SQL inputs +2PowerShell fences grammar0errors, no SQL/Windows execution. Counts/runs separated.
- [x] Real one-byte-corrupted scratch COPY refused before content trust; existing JSON/reconstruction outputs refused, expectedexit1; runner prerequisites expectedexit2/BLOCKED; original package untouched.
- [x] Read-only verification commands, checksum-count explanation, original-vs-current evidence and safe handoff documented; new exclusive proof under reports/evidence/rc1-integrity-review-2026-12-28. No new clean-build/advisory-scan claim; original465/613/8warning/0error and zero-finding snapshots stay historical.
- [ ] B-1 Windows native/ABI/PE/ODBC builds/acceptance — **BLOCKED**.
- [ ] B-2 live shared SQL forward/replay/rollback/recovery/tenant/SQL229/authz/concurrency/audit/restart acceptance — **BLOCKED**.
- [ ] B-3 authorized pinned1.188 assets and actual loader/game/client/native feedback — **BLOCKED**.
- [ ] B-4 legacy API2.4/Database2.3 versus API2.2 reconciliation — **BLOCKED; legacy plugins excluded**.
- [ ] B-6 DBAD/absent Plugins license and combined dependency redistribution/compatibility approval — **BLOCKED / NOT_RELEASED**.
- [ ] Fresh release-time vulnerability audit, authentic signing, general installer/updater, CAP channel rollout and production rollback/load/security acceptance — **OPEN / NOT_IMPLEMENTED / NOT_RELEASED**.

Authoritative current guide: [RC1_PACKAGE_VERIFICATION.md](RC1_PACKAGE_VERIFICATION.md); new summary/command/log/TRX/refusal evidence is separate from the original RC build. Keep verification-only artifact/version unchanged; payload changes require a new version/fresh build/new immutable artifact. Standing Git instruction: commit verified secret-free updates and synchronize **both main and the working branch**, non-force and remote-verified; never bypass protection or confuse branch upload with release/signature/deployment acceptance.
