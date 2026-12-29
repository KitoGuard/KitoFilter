# DuckSoup DB unification + immediate RC-1 — execution receipt

**2026-12-28 · implemented source and locally built candidate · INTERNAL / NOT_RELEASED / PRODUCTION BLOCKED / NOT SIGNED.** No SQL Server, Windows-native, authorized game/client or commercial-license acceptance is claimed. The source/build phase ran locally. The user subsequently authorized automatic commit/push to the current GitHub branch; artifact/evidence commit **037e4cae3ee5343e0689176fc8d6f041d305771d** was pushed and independently verified as the remote branch HEAD. No main merge or GitHub production release.

## 1. Delivered

- **Canonical physical product DB = DuckSoup's existing `ISettings.ProxyDb`**, default DuckSoup. Preserve legacy `dbo` settings/users/services/events/machines and EF history; co-locate product-owned `platform`, `filter`, `control`. **SRO_VT_ACCOUNT, SRO_VT_SHARD, optional SRO_VT_LOG remain separate and non-destructive.**
- Additive paired **0004_ducksoup_shared_product_db**: read-only actual legacy contract check, host marker and tenant-qualified installation binding/backfill. Nullable MachineId link; no guessed customer/machine/owner/auth association. Rollback removes only0004 product objects. Immutable0001 SHA remains unchanged.
- Strict encrypted verified-certificate physical identity checks for core/CMP/CAP/tools; independent role credentials, no core-password/plaintext/catalog/alias fallback. Product preflight before migration journal/DDL and on persistence/control opens; module/CMP bootstrap requires an actual fixed installation binding. Secure core defaults to pre-migrated/read-only startup. Existing separate Filter DB data is **not automatically transferred**; mismatch fails closed.
- Actual checked-out source/query/schema/version audit + exact mappings/conflicts/current isolated handoff under `Documentation/Database/`. Legacy global default-write settings, HMACSHA512 users and newer API2.4/Database2.3 WebAPI/CorsOrigins drift are preserved/documented, not imported or invented.
- **RC-1 produced now**, not postponed until product completion: six managed source publish units, manifest/notes/placeholder templates, paired migrations/rollback, license/dependency ledger, ZIP integrity and SHA256, with all mandatory gates explicitly blocked. Current-source DLL enforcement replaces cached foundation copies; packaged plugin AutoStart=false.

## 2. Git/source identity

- Connected branch: `arena/aec9fceaf2cf4841b8d6082f540f8f99-A`.
- Prior completed runbook commit: `8c8da0d9d38a9d81c4c46d43c3593e3a3fc8faa5` (historical).
- **Packaged/tested source commit: `149165819f810af4efd50225a64e2c534a88d4b1`** — 130 source/doc/text-evidence files. Exact list: `reports/evidence/rc1-final-2026-12-28/source-commit-files.json`.
- Artifact/final evidence/report are committed separately after this source commit; the final response reports that publication hash. The build manifest intentionally pins the source commit, not the later artifact-only HEAD. Product/foundation/spec bytes are checked unchanged between them.
- Full unchanged AGENT.md SHA256: `22b6e2d19513502535e3a604bd8a23f6392d142541a09eca7ffb2d2d0040174a`. Foundation import pins DuckSoup0919317 / Pluginsc4fd142 / ServerAddon5474aa6 / DevKit3766fcf. No OpenVSRO code/assets used or bundled.

## 3. Exact candidate

`releases/0.3.0-rc.1/KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip`

- Version **0.3.0-rc.1 / RC-1 / internal-candidate**.
- **53,032,542 bytes**; **458 entries**, including manifest/checksums; all entry hashes verified. This is a quarantined framework-dependent review/staging bundle, **not a standalone customer installer**; matching source checkout is required for source-path staging helpers/verification tools.
- ZIP SHA256:
  `51e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf`
- Adjacent `build-manifest.json`, `SHA256SUMS`, `*.zip.sha256`, `verification.json`, `RELEASE_NOTES.md`.
- Complete payload re-archived with the committed deterministic writer: **byte-identical**, same SHA256. Integrity is not signature/authenticity, legal approval or deployment acceptance.

| Managed unit | Declared project version | Packaged file count (before descriptor) |
|---|---|---:|
| DuckSoup core | 2.2.0-RELEASE (foundation identity preserved) | 67 |
| Separate CAP | 0.1.0-alpha1 | 44 |
| Offline Tools | 0.3.0-rc.1 | 79 |
| ManagementPanel/CMP plugin | 0.1.0-alpha1 | 66 |
| NoticeModule | 0.1.0-alpha3 | 77 |
| ChatFloodModule | 0.1.0-alpha1 | 77 |

Product release version is not a claim that every component is RC-complete. Primary DLL hashes and each declared version are in the manifest. **24 shared-copy checks, 12 differing cached API/Database/PacketLibrary/SilkroadSecurityAPI copies replaced** with the freshly published core bytes. Current source root foundation DLLs and every shared module copy are verified; actual Windows/game loader acceptance stays blocked. Three packaged descriptors all have AutoStart=false.

Excluded: historical feed/nupkg archives, legacy API-drifting plugins, OpenVSRO, native DevKit/ServerAddon binaries, game/client/Media/PK2 assets, PDBs, EXEs, passwords/customer tokens/backups. Included SQLClient transport runtime dependencies are not accepted SRO native components. Templates contain placeholders, no weak core credential defaults; core legacy unsafe defaults remain a source/security staging concern and must not be used.

## 4. Fresh verification from the clean source commit

Executed pipeline:
```bash
export PATH=/home/user/.dotnet:$PATH
bash platform/scripts/build-rc.sh /home/user/rc1-build/0.3.0-rc.1-source-1491658 /home/user/repo/releases/0.3.0-rc.1
```
.NET SDK10.0.405 / Debian13 Linux. Exact retained evidence:
**`reports/evidence/rc1-final-2026-12-28/`**, including `source-verification/`, publish logs/results, SQL+PowerShell grammar, source/database/license ledgers, deterministic reconstruction and integrity receipts. No publish scratch binaries copied into evidence.

| Verification | Result |
|---|---:|
| Platform clean Release build | 0 errors / 465 inherited warnings |
| DuckSoup clean Release build | 0 errors / 613 inherited warnings |
| Plugins clean Release build | 0 errors / 8 inherited warnings; compilation ≠ core/API acceptance |
| Platform.Tests | 57 passed |
| Platform.DuckSoup.Tests | 73 passed |
| Platform.ControlPlane.Tests | 82 passed |
| Platform.PacketIntegration.Tests | 53 passed |
| **Managed total (four unique TRX)** | **265 passed / 0 failed / 0 skipped** |
| Resource tools | **41 passed** (separate, not managed/native/client acceptance) |
| RC packaging/audit tools | **15 passed** (separate) |
| Current transitive vulnerability findings | **0**, three checked solution graphs; no historical archive/native safety claim |
| SQL grammar | **29 inputs:21 SQL files +7 actual compiled SQL strings +1 checked-out EF export, 0 errors** |
| Current staging PowerShell AST | **2 fences / 0 errors**, parser only, not installed pwsh/Windows execution |
| Source fingerprints / built-file fingerprints | **1695 / 309** |
| Six sequential managed publishes | 6 successful; framework-dependent, no native builds |
| Archive integrity + reconstruction | 458 entries verified / byte-identical |
| Current runner prerequisite probe | expected exit2 **BLOCKED**, no SQL/native execution |

`verify_receipt.py` checks the exact ZIP/source/manifest/1695 fingerprints/TRX/warnings/grammar/spec/0001/AutoStart/exclusions/shared-DLL/license/template/determinism receipt, and source unchanged after publication. `receipt-validation.json` is its result. Test/grammar/build tools do **not** prove SQL transactions/permissions/concurrency, original game schema, native ABI, client feedback or commercial release rights. Existing196 feature rows remain13IN_PROGRESS/183DESIGNED; no completion promotion.

Retained initial issue: first full precommit aggregate failed on **case-sensitive expected assembly paths vs lowercase TRX storage** after tests/builds/grammar passed. Fixed canonicalization; a new exclusive run and then clean committed-source pipeline passed. Initial logs are preserved, not overwritten/combined. Raw EF-generated SQL evidence preserves the generator's trailing blank line; the earlier staged whitespace diagnostic for those raw files was not a SQL/parser/test failure. Old246+41/three-migration proof is historical only.

## 5. Dependency/license audit

- Exact **89 package/version entries**, **9 available package license text files** plus foundation texts in package; metadata/ledger mirrored in final evidence.
- **85 metadata-present packages are still legally UNVERIFIED / NOT_RELEASED**. Four metadata-unknown/URL-only foundation package entries are explicitly BLOCKED: DuckSoup.API2.2.0-RELEASE, DuckSoup.Database2.2.0-RELEASE, DuckSoup.PacketLibrary2.2.0-RELEASE, SilkroadSecurityAPI2.2.0-RELEASE.
- DuckSoup/DevKit DBAD commercial/compatibility review **BLOCKED**; Plugins has no in-tree license and legacy binaries are excluded. ServerAddon MIT text present; native binary not bundled. A source license text or vulnerability0 does not approve a combined commercial distribution. Current candidate remains private/quarantined.

## 6. Mandatory blockers / next acceptance

| Gate | Current status and exact missing acceptance |
|---|---|
| B-1 | **BLOCKED** Windows VC80/v142 Debug+Release/MSVC/SDK/native/PE/ABI/ODBC toolchains; no GCC/Wine/emulator substitute |
| B-2 | **BLOCKED** authorized SQL2022 shared ProxyDb/source-compatible original DB staging; live apply4/replay0/upgrade1/inclusive rollback/reapply, real restore/recovery, legacy/game invariants, metadata/SQL229 roles/tenant/authz/idempotency/audit/concurrency/restart hydration |
| B-3 | **BLOCKED** legally supplied pinned vSRO1.188 server/client/Media and real native/game/client feedback/unlock/loader validation |
| B-4 | **BLOCKED for legacy plugin runtime** API2.4/Database2.3 vs checked-out core2.2/CorsOrigins absent; legacy plugins excluded |
| B-5 | **EXCLUDED/reference-only**, no OpenVSRO packaging or licensing conclusion |
| B-6 | **BLOCKED / NOT_RELEASED** DBAD/missing Plugins license and all bundled-dependency combined redistribution/compatibility approval |
| B-7 | Current source findings0; historical feed/build archives excluded, not certified/patched |

**Not provided:** automatic separate-Filter DB data transfer, legacy users/passwords/roles/settings/audit import, raw client SQL, original game-DB consolidation or native exactly-once grants; full SEC-019/client/native feature acceptance; signed installer/updater/CAP release-channel rollout; production install/update/rollback or commercial acceptance.

Use `Documentation/Database/SHARED_DATABASE_STAGING.md` for current isolated prerequisites/commands. Generated legacy EF SQL includes historical Blacklist/Whitelist drops: explicitly review **only for new isolated ProxyDb**, never blindly apply to existing data. Product0004/rollback never edits legacy tables/history; restored host marker names need separately authorized identity handling, not automatic rebind. Complete actual SQL/native/client/legal gates before any live deployment; future milestones use new versions/fresh source/evidence/exclusive output, never overwrite RC-1.

## 7. Confirmed GitHub synchronization (user instruction revised)

The user authorized automatic commit/push to the working branch after the local source-build snapshot. Source **149165819f810af4efd50225a64e2c534a88d4b1** and artifact/evidence publication **037e4cae3ee5343e0689176fc8d6f041d305771d** are now on `origin/arena/aec9fceaf2cf4841b8d6082f540f8f99-A`; `git ls-remote` independently matched the publication hash and the working tree was clean. The later synchronization-receipt commit contains only metadata/docs; final tip is reported after its normal push. Persistent instruction: AGENT_STATUS.md §10. Receipt: reports/evidence/rc1-final-2026-12-28/github-sync-2026-12-28.json.

GitHub accepted the53,032,542byte RC ZIP with a50.58MB/recommended50MB warning. No force push, main merge, pull request, GitHub production release, deployment, history rewrite or LFS conversion was performed. Future completed verified secret-free milestones are committed/pushed automatically to this working branch; failures/authentication conflicts are reported rather than hidden. Synchronization changes no SQL/native/game/legal/production blocker or exact source/package checksum/test receipt.

## 8. Main synchronization — latest user instruction (supersedes working-branch-only scope)

The user now explicitly requires **all completed, verified updates to be committed and kept synchronized with main as well as the working branch**. This replaces the earlier no-main-update instruction in §7; it does not authorize force-pushing, exposing secrets, bypassing protection, publishing a production release or deploying.

Fresh remote preflight: main **200b47df0ee31791a1bcb15d41492f9480a03a0e** was9commits behind the working branch,0divergent commits. A normal atomic fast-forward push updated **both remote branches to de8d19952613c8f9b2cec5bc6eac150c2337afae**. Independent `git ls-remote` verification matched both refs. Local main was also fast-forwarded; working tree remained clean and the connected arena branch was retained. All source/DB integration/migration/rollback/docs/evidence/RC files are included; no main merge commit or history rewrite was necessary. The later current-policy/receipt commit is also synchronized to both branches, with its final tip reported after remote verification.

Persistent workflow: AGENT_STATUS.md §10; exact observed payload receipt: `reports/evidence/rc1-final-2026-12-28/github-main-sync-2026-12-28.json`. Relevant current checks are rerun before each publish; remote changes are fetched and preserved rather than overwritten. Rejected/protected/divergent pushes are reported honestly and never treated as successful synchronization.

RC receipt rechecked unchanged:42integrity/source assertions; managed265,resource41,release-tool15 historical matching-source results; source149165819f810af4efd50225a64e2c534a88d4b1; package SHA25651e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf. This update changes only Git policy/receipt documentation, not packaged code, manifests, raw logs or signatures. SQL/native/game/legal acceptance stays BLOCKED / RC NOT_RELEASED.

## 9. Next milestone completed: independent RC-1 integrity / release docs

Review baselinea0c966d31a4558bad58076c67be358b031b775bf, no product/foundation/spec/migration/RCpackage changes. Original53,032,542byteZIP retains SHA25651e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf; all458CRC/457checksum/456manifest hash+byte lengths match, adjacent release files byte-identical and new payload reconstruction byte-identical.1695source/309retained compiled outputs,6primary unit/24shared-copy/3disabled plugin/eightmigration/license/exclusion receipts verified.

Fresh265managed(--no-build),41resource,15existing release-tool,24independent verifier tests passed,0fail/skip;29SQL+2PowerShell grammar0errors. Actual corrupted scratch copy and existing evidence/reconstruction refused1, runner prerequisites2/BLOCKED. No new clean builds, current advisory scan, SQL/native/game/licensing/signature/install/rollback acceptance; original build/vulnerability snapshots remain historical. Initial aggregate hardcoded12command count was rejected because13real base-command receipts existed; corrected unique-label checker and retained diagnostic, no test/package/log change or mixed counts.

Current release handoff Documentation/Release/RC1_PACKAGE_VERIFICATION.md; both mandatory release documents updated with verification-vs-production distinction, exact commands and current main+working Git policy. Exact fresh evidence reports/evidence/rc1-integrity-review-2026-12-28. Candidate remains0.3.0-rc.1 INTERNAL/NOT_RELEASED/NOT_SIGNED/productionBLOCKED, not a new binary/version. This docs/evidence milestone is synchronized to both branches after final validation, with the actual publication hash in the final handoff.
