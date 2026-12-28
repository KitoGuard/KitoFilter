# RELEASE_CHECKLIST.md

Status: **IN_PROGRESS / release gates open** — source verification/offline provisioning/migration/resource tools exist, but no signed installer/updater/release; this checklist is the binding gate sequence. Every item must be executed (not assumed) before a release claim; failures are recorded, never hidden (AGENT.md §16).
Required artifact: AGENT.md §15. Normative source: AGENT.md §13 (step 9–10), §14, §16, §12 (licensing).

## 0. Preconditions (all mandatory, all currently open)

- [ ] B-1 staging available (Windows/MSVC/VS2005+Wine) — DevKit + ServerAddon builds verifiable.
- [ ] B-2 staging available (MSSQL + `SRO_VT_*`-shaped DBs) — migrations executable + reversible.
- [ ] B-3 inputs available (vSRO 1.188 client/server binaries) — runtime packet/client verification.
- [ ] B-5 resolved (OpenVSRO archive license) or archive permanently excluded (currently excluded from all release artifacts).
- [ ] B-6 resolved (DBAD commercial-redistribution review for ducksoup + sro_devkit; plugins repo has **no license in-tree** — must be resolved before any redistribution).
- [ ] B-7 release artifact gate: current graphs are serviced/zero findings; old feed/output is not patched and must not enter any release.

## 1. Source freeze and audits

- [ ] Pin upstream snapshot commits; refresh `vendored/` archives + `VENDORED.md` pins; verify no upstream drift since last audit.
- [ ] License review per §12 for all four repositories **and every bundled dependency** (actual license texts in checkouts, not web summaries).
- [ ] `docs/` §21 audits re-run where repositories changed.

## 2. Clean builds

- [ ] `platform/`: `dotnet build platform.slnx -c Release` 0 errors; warning delta vs baseline reported (DuckSoup upstream baseline 717 warnings is not our cleanup gate).
- [ ] DuckSoup core + plugins build (0 errors) at pinned commits.
- [ ] SRO_DevKit + vSRO-ServerAddon builds **on B-1 staging** with canonical commands (`docs/audit/SRO_DEVKIT_BUILD_AND_TOOLCHAIN.md` §2).

## 3. Tests

- [x] Current source `dotnet test platform.slnx -c Release` green (246/246) + 41 resource tests; final evidence recorded in `Testing/TEST_PLAN.md` §5 update log (suite, counts, date, commit).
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
