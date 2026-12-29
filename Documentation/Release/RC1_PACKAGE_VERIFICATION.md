# RC-1 package integrity and release handoff

**Review milestone: 2026-12-28 · PACKAGE INTEGRITY VERIFIED · INTERNAL / NOT_RELEASED / NOT_SIGNED · production acceptance BLOCKED.** This is a verification/documentation milestone, **not a rebuilt package, new release version, signed installer or deployment**. Original RC-1 files are unchanged.

## 1. Exact artifact and source identity

| Item | Verified value |
|---|---|
| Product candidate | **0.3.0-rc.1 / RC-1 / internal-candidate** |
| ZIP | [KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip](../../releases/0.3.0-rc.1/KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip) |
| ZIP size | **53,032,542 bytes** |
| Uncompressed entry bytes | **169,675,795 bytes**; verified budget, not extracted |
| Packaged/build source commit | `149165819f810af4efd50225a64e2c534a88d4b1` |
| Verification baseline HEAD | `a0c966d31a4558bad58076c67be358b031b775bf` |
| Current release publication HEAD | Consult current Git history/final handoff; this later docs/evidence commit is distinct from the packaged source |
| Signature / release status | **NOT_SIGNED / NOT_RELEASED / production BLOCKED** |

**Trusted expected ZIP SHA-256** (pinned in the reviewed verifier, not learned from the ZIP):

```text
51e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf
```

Adjacent `build-manifest.json`, `SHA256SUMS`, `RELEASE_NOTES.md` match the corresponding archive entries **byte-for-byte**. The outer `*.zip.sha256` and original `verification.json` match the pinned digest/source/version. All **six release-directory files** retain their original hashes and sizes.

## 2. Fresh integrity results

| Check | Result and boundary |
|---|---|
| ZIP members | **458** unique, safe, case-insensitive paths; no symlink/special/encrypted/directory entries; regular DEFLATE files within bounded sizes |
| ZIP CRC verification | **458/458**, including an independent full CRC sweep |
| `SHA256SUMS` | **457** hashes, exact coverage of every entry except itself |
| Build manifest payload | **456** file hashes **and declared byte lengths**, exact coverage excluding manifest/checksum files |
| Deterministic reconstruction | Fresh complete-payload ZIP reconstruction is **byte-identical**, same SHA-256; **not compiled-source reproducibility** |
| Source identity | **1,695** source fingerprints match; product/foundation/spec unchanged from packaged source |
| Original compiled-file receipt | **309** on-disk retained output hashes match before fresh no-build tests; **no clean rebuild in this milestone** |
| Managed unit provenance | Six primary DLL hashes match archive manifest and original source-build receipt |
| Shared assembly copies | **24** checks; all match current-source core bytes, including **12** originally differing cached SDK copies |
| Module safety | All three packaged plugin descriptors have **AutoStart=false** |
| Product SQL | **4 forward + 4 rollback** scripts, all byte-identical to source; three permission/inspection scripts also match |
| Database identity | `ducksoup-proxy-v1`; product `platform/filter/control` schemas share existing DuckSoup **ProxyDb**; original SRO_VT_ACCOUNT/SHARD/optional LOG remain separate |
| Dependency/license ledger | **89 package-version entries**, including build tools; **9** available license texts match hashes; **4** unknown/URL-only foundation-package metadata entries remain BLOCKED; none legally approved |
| Templates/exclusions | Two placeholder templates checked for credential defaults; historical feed/legacy plugins/OpenVSRO/SRO native binaries/game/client/Media/backups excluded. SQLClient transport runtime dependencies are not accepted SRO native modules. |

**Why the counts differ:** the 458-member archive contains 456 ordinary payload files, the build manifest and `SHA256SUMS`. The manifest cannot hash itself; the checksum file cannot hash itself. The separately pinned outer ZIP hash protects the complete archive. A matching hash relative to trusted reviewed source is **integrity**, not a digital signature, provenance certification or legal/production acceptance.

Embedded documents match the original `1491658` source snapshot. Living documentation and Git synchronization policy have since advanced; **do not rewrite embedded RC-1 docs or repack the ZIP just to update prose**. A later runtime/dependency/migration/payload change requires a **new candidate version and new exact source/build/evidence**, not a new label on this artifact.

## 3. Fresh tests versus historical build proof

| Fresh execution | Result |
|---|---:|
| Managed suite, `--no-build` | **265 passed** = 57 contracts/DB + 73 DuckSoup + 82 control-plane + 53 packet integration; four unique TRX, **0 failed / 0 skipped** |
| Resource-tool suite | **41 passed**, separate from managed/native/client acceptance |
| Existing release/audit tool suite | **15 passed** |
| Independent integrity verifier suite | **24 passed**; malformed hashes/byte counts/coverage, case/traversal/symlink/size budgets, duplicate JSON, promotion, truncation and no-overwrite cases |
| Actual compiled SQL and staging grammar | **29 SQL inputs + 2 PowerShell fences, 0 errors**; parser only, no SQL/PowerShell/Windows execution |
| Actual corrupted-copy refusal | Scratch copy with one byte changed: expected **exit 1**, rejected by trusted outer SHA **before content trust**; original unchanged |
| Evidence/reconstruction reuse | Both expected **exit 1**, no output overwrite |
| Runner prerequisites | Expected **exit 2 / BLOCKED**, not SQL/native acceptance |

Do **not** combine these counts with prior runs or describe all tests as managed. The original source-build receipt remains **465 platform / 613 core / 8 plugin warnings, zero errors**, and original vulnerability snapshots report zero findings. Those are **historical matching-source receipts**, not new clean builds/advisory scans in this milestone. A fresh release-time vulnerability scan is still required before any approved production release.

Exact new evidence: [summary.json](../../reports/evidence/rc1-integrity-review-2026-12-28/summary.json), [integrity.json](../../reports/evidence/rc1-integrity-review-2026-12-28/integrity.json), command/log/TRX records and verifier/tests under `reports/evidence/rc1-integrity-review-2026-12-28/`. An initial summary checker used an incorrect hardcoded command count; its diagnostic is retained, corrected unique-label aggregation passed, and **no tests/package/logs were changed or combined**. Directory/session date labels follow this milestone; raw runner timestamps are retained verbatim even when the machine clock differs.

## 4. Reproduce read-only verification (repository root)

Use a trusted checkout and the **reviewed pinned expected hash**. Never trust only a checksum supplied alongside an untrusted download. The commands below do **not** extract/launch the package, connect to SQL or install anything.

```bash
cd /home/user/repo
(cd releases/0.3.0-rc.1 && sha256sum -c KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip.sha256)
PYTHONDONTWRITEBYTECODE=1 python3 platform/tools/build_release_candidate.py verify \
  releases/0.3.0-rc.1/KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip
PYTHONDONTWRITEBYTECODE=1 python3 reports/evidence/rc1-final-2026-12-28/verify_receipt.py

# NEW/exclusive external scratch directory; existing JSON/reconstruction outputs are refused.
REVIEW="$(mktemp -d /home/user/rc1-integrity-check.XXXXXX)"
PYTHONDONTWRITEBYTECODE=1 python3 reports/evidence/rc1-integrity-review-2026-12-28/verify_rc1_integrity.py \
  --root /home/user/repo --output "$REVIEW/integrity.json" \
  --reconstruct-to "$REVIEW/reconstructed-rc1.zip"
```

The independent verifier pins the original hash, checks CRC/SHA256/manifest sizes/sidecars/source/units/migrations/license text hashes and writes only explicit new JSON/reconstruction paths. It never modifies RC-1 or extracts archive paths. Full source checks require the matching reviewed source (current docs-only overlays are allowed); they intentionally fail if product source changes. Do not weaken checks to validate an older binary against new source.

Reconstruction was tested with **Python 3.13.18 / zlib 1.3.1**. Another codec build may produce different compressed bytes: investigate that separately; do not overwrite the original ZIP or equate a payload re-archive with reproducible compilation. Original pinned SHA256 integrity remains the primary check.

```bash
# Fresh Python suites; no writes to the original artifact or prior evidence.
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover \
  -s reports/evidence/rc1-integrity-review-2026-12-28 -p test_verify_rc1_integrity.py -v
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s platform/release/tests -v
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s platform/tools/tests -v
# Managed tests additionally require verified matching .NET10 Release outputs.
export PATH=/home/user/.dotnet:$PATH
TESTS="$(mktemp -d /home/user/rc1-managed-check.XXXXXX)"
dotnet test platform/platform.slnx -c Release --no-build \
  --logger 'trx;LogFilePrefix=rc1-review' --results-directory "$TESTS"
```

## 5. Remaining release gates and safe handoff

- **B-1 BLOCKED:** canonical Windows VC80/v142 Debug+Release builds, native ABI/PE/ODBC; a Linux managed build or CRC cannot substitute.
- **B-2 BLOCKED:** real isolated SQL forward4/replay0/upgrade1/rollback/reapply/recovery, legacy/game invariants, metadata/SQL229 role/tenant/authz/idempotency/audit/concurrency/restart/bootstrap acceptance. Pair presence/hash equality is not rollback execution.
- **B-3 BLOCKED:** authorized pinned vSRO1.188 server/client/Media assets, actual loader/game/native/client feedback/unlock; no game deployment performed.
- **B-4 BLOCKED for legacy plugins:** API2.4/Database2.3 versus source API2.2/CorsOrigins drift; binaries excluded, not repaired by this milestone.
- **B-5 EXCLUDED/reference-only:** no OpenVSRO code/assets bundled or used as a replacement foundation.
- **B-6 BLOCKED / NOT_RELEASED:** DBAD compatibility, missing Plugins license and combined bundled-dependency legal approval. License text/hash/metadata is not legal clearance.
- **B-7 / signing / rollout OPEN:** new release-time vulnerability audit, authentic signing/trust, general installer/updater, CAP release-channel rollout and real installation/rollback/load/security acceptance. No GitHub production release or live deployment.

Keep the candidate quarantined for authorized review. Do not enable packaged plugins automatically, expose client SQL or replay Pending/InDoubt actions. Existing standalone Filter DB data has no automatic transfer path. Source-generated legacy EF SQL contains historical **Blacklist/Whitelist drops**: never apply blindly to existing data. Follow [SHARED_DATABASE_STAGING.md](../Database/SHARED_DATABASE_STAGING.md) and verified backup/recovery before any authorized isolated SQL work; original game DBs and legacy data must remain intact. A restored host marker with another catalog name needs explicit approved identity handling, not automatic rebind.

[INSTALLER_UPDATER_ROLLBACK.md](INSTALLER_UPDATER_ROLLBACK.md) and [RELEASE_CHECKLIST.md](RELEASE_CHECKLIST.md) now distinguish **integrity verified** from **release accepted**. The user-authorized repository workflow commits verified updates and synchronizes **main plus the working arena branch**, non-force and remote-verified (AGENT_STATUS.md §10). Git synchronization is not signing, deployment, commercial distribution approval or a release-gate waiver.
