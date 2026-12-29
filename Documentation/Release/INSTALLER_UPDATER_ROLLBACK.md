# INSTALLER_UPDATER_ROLLBACK.md

Status: **IN_PROGRESS / incremental internal RC tooling implemented; production tooling BLOCKED** — real offline migration/provisioning, source verification and safe resource-delta tools now exist; a general installer/updater is still absent (roadmap step 9). this document is the contract for it, and explicitly lists what is NOT built so no success is ever claimed prematurely (AGENT.md §16).
Required artifact: AGENT.md §15. Normative source: AGENT.md §13 (steps 9–10), §14 (item 11), §16.

## 1. Required capabilities (from the roadmap)

1. Installer — first installation of the product onto a customer installation (filter modules, Filter DB, panels backend, client patch bundle, ServerAddon components).
2. Updater — version/channel-driven rollout from the Central Admin Panel (CAP owns release/version/channel management, `CUSTOMER_AND_CENTRAL_PANEL_BOUNDARIES.md` §1).
3. Compatibility checks — vSRO 1.188 baseline verification per installation before apply.
4. Rollback — rehearsed, not documented-only.
5. Operator documentation.

## 2. Packaging units (design decision, aligned with existing layout)

| Unit | Content | Delivery mechanism |
|---|---|---|
| Filter module package | `plugins/<Module>/` (`plugin.json` + DLL + deploy files) | deploy folder; `AutoStart` honored by PluginManager scan |
| Platform core package | `Platform.Contracts/Database/DuckSoup` nupkgs (local feed, packed from audited checkout) | `platform/feed` or release feed; B-4 flow |
| Database migration set | versioned `filter.*` migrations (`DATABASE_MIGRATIONS.md`) | migration runner on staging-verified DB |
| Client patch bundle | DDJ/TextData/Media.pk2 deltas + native patches (`FEATURE_TO_CLIENT_RESOURCE_MATRIX.md`) | requires `CLIENT_UPDATE`/`CLIENT_RESTART` activation modes |
| ServerAddon package | `vSRO-GameServer.dll` / `vSRO-ShardManager.dll` + configs | injection per upstream README discipline (backups first) |

## 3. Updater principles (design)

- Signed manifest per release (version, channel, minimum compatibility, artifact hashes); CAP rollout per channel; installation health reported back subject to access controls (§3.4).
- Client updates are **never** applied silently: activation modes `CLIENT_UPDATE`/`CLIENT_RESTART` surface in CMP before/after update (`RUNTIME_CONFIGURATION_ACTIVATION.md`).
- No external filter service dependencies (§16; SROFort-class products rejected as dependencies).

## 4. Rollback design (per unit)

| Unit | Rollback mechanism | Status |
|---|---|---|
| Filter DB | additive, versioned migrations; documented reverse path per migration (`DATABASE_MIGRATIONS.md`); never destructive to original game data (§3.2) | migrations exist (0001); reverse documentation exists; **execution/rollback untested until B-2** |
| Filter modules | previous package restored to `plugins/<Module>/`; module contract is dispose-safe (`OnDisposing` deterministic teardown — proven by NoticeModule tests) | mechanism proven at module level |
| Client patch | pre-update Media.pk2/client-file backups; `CLIENT_UPDATE` gates re-application | design only (B-1/B-3) |
| ServerAddon | restore backed-up `SR_GameServer.exe`/`SR_ShardManager.exe` (upstream README rule) | design only (B-1) |
| Updater itself | updater keeps last-known-good manifest; failed update = no partial state (transactional apply per unit) | design only |

## 5. Explicitly NOT implemented (honesty list)

- No installer exists. No updater exists. No signed manifests. No channel infrastructure in CAP (CAP source/backend/UI now exists for customers/installations/licensing only).
- No staging rehearsal has ever been executed (requires B-1/B-2/B-3).
- Therefore **no installation/update/rollback claim may appear in any status until items above exist and the checklist §6 rehearsal is executed.**

## 6. Update log

- 2026-12-27: created; design decisions aligned with the existing deploy/feed/migration layout; not-built list is normative.

## 7. Source tooling update (2026-12-28)

The old "nothing implemented" statement is historical: offline `Platform.Tools` migration/provisioning and reproducible `scripts/verify-source.sh` now exist, plus `CONTROL_PLANE_STAGING_GUIDE.md` and restricted SQL-role script. Both panel source/UI hosts now exist; CAP release/channel rollout and a general installer/updater/signed manifest are still NOT implemented. No DB rollback rehearsal or native/client installation has been executed. Source test evidence cannot waive B-1/B-2/B-3/B-6 or authorize a production release.

## 8. Resource/source milestone (2026-12-28)

`platform/tools/client_resources.py` now validates known DDS/DDJ/resinfo/TextData, preserves customer originals, verifies case-insensitive baseline hashes and creates exclusive deterministic **overlay zips**, not Media.pk2 patches or signed installers. Actual pinned DDJ length discrepancy is strict-rejected/diagnostic-only; no original asset is repaired. `verify-source.sh` refuses existing evidence directories, records exact source fingerprints, clean builds/tests/audits and 0001 immutability. Current result: 246 managed + 41 resource tests, zero failures/current vulnerability findings. SQL/native install/rollback remains unexecuted; general updater/release/channel/rollout still absent.

## 9. RC-1 / immediate incremental packaging (2026-12-28, current)

**A local INTERNAL candidate is allowed now; production/commercial redistribution is NOT_RELEASED.** Packaging no longer waits for eventual feature/native/SQL completion. The real pipeline is `platform/scripts/build-rc.sh` + `platform/tools/build_release_candidate.py`; config `platform/release/release.json` fixes **0.3.0-rc.1 / RC-1 / internal-candidate / NOT_RELEASED / BLOCKED / NOT_SIGNED**. A general customer installer, signed updater, CAP channel rollout and production rollback remain absent. This is not a commercial-rights waiver.

```bash
# .NET10.0.405 + Python3 + Node on PATH; clean committed current arena branch, NO push.
# Both paths MUST be NEW/exclusive; work is outside repo. Refuses existing output/evidence.
export PATH=/home/user/.dotnet:$PATH
bash platform/scripts/build-rc.sh /home/user/rc1-build/NEW-work /home/user/repo/releases/0.3.0-rc.1
python3 platform/tools/build_release_candidate.py verify releases/0.3.0-rc.1/KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip
(cd releases/0.3.0-rc.1 && sha256sum -c KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip.sha256)
```

Pipeline executes full current clean platform/core/plugins Release builds, four-suite managed TRX, resource tests, distinct release-tool tests, current transitive vulnerability audit, 0001 immutability, source/build-output fingerprints and **actual compiled SQL + new staging PowerShell fence grammar**. It then sequentially publishes six framework-dependent managed units, exports checked-out legacy EF SQL without connecting, rechecks grammar, builds exclusive deterministic ZIP/manifest/SHA256 and verifies every entry. Evidence/source commit and hashes must match. Existing directories, dirty source, unknown/mismatched catalog/version/checksum, changed compiled outputs or source gates fail closed. No SQL/native/game execution is implied.

### Current package contents / provenance

- `runtime/DuckSoup/`: freshly published checked-out core; product modules under `plugins/{ManagementPanel,NoticeModule,ChatFloodModule}`; CAP and offline tools in separate runtime folders. **AutoStart=false** in packaged module descriptors; no automatic enable/install/rollout.
- Root API/Database/PacketLibrary/SilkroadSecurityAPI + Platform.Contracts/Database must match fresh source outputs. Module/tool private copies of these shared assemblies are replaced with the verified **current-source core** copies, with old/new hashes recorded. This prevents old NuGet/feed foundation DLLs from silently entering the candidate; loader/game compatibility is still a staging gate.
- `build-manifest.json`: exact source commit/branch, product version, individual assembly versions (core2.2, CMP/CAP/ChatFlood alpha1, Notice alpha3 where overridden), units, source/test/build/dependency/gate evidence, all payload hashes. `SHA256SUMS` covers every other ZIP entry including manifest; outer ZIP has a separate SHA256 file. Integrity is not signature/authenticity or runtime acceptance.
- `database/`: paired product migrations0001–0004, restricted roles/read-only inspector and **source-generated legacy EF SQL** with explicit destructive-history warning; no automatic execution or existing-data transfer.
- `config/`: secret-free placeholder templates; no weak core defaults/passwords, customer tokens, live connections or backup data generated. Explicit secure shared-DB flag/role identity/settings.ProxyDb requirements; original SRO_VT_* stay separate.
- `audits/`: exact source DB callsite/contract inventory, dependency versions/license metadata and available license files, foundation license texts, exclusions/blockers. **Every unverified dependency license is NOT_RELEASED; DBAD compatibility/absent Plugins license remain BLOCKED.** Metadata is not legal approval.
- `docs/`, release notes and exact source evidence. Historical feed archives, legacy plugin binaries (API2.4 drift), native binaries, OpenVSRO, customer/game/client/Media assets, PDBs, secrets/backups are excluded. SQLClient transport runtime libraries are dependencies, not accepted SRO native modules.

### Stage / rollback discipline

Keep candidate quarantined/private. Do not launch or auto-enable it on live servers. Complete `Documentation/Database/SHARED_DATABASE_STAGING.md`, exact permission/tenant/checksum/concurrency/restart/recovery tests and Windows/native/client gates first. Original legacy/game data must remain unchanged by product migration/rollback. Inclusive rollback4 reverses only0004 and makes current runtime unready; full rollback1 destroys product data and requires verified backup/recovery. Do not infer previous binary/schema compatibility, replay Pending/InDoubt actions or rewrite marker identity on restored DBs automatically.

### Incremental milestone updates

For each subsequent milestone: bump a new rc/v0.x version in Directory.Build.props + release.json (preserve explicit component versions honestly), add a new immutable migration if required, update catalog/readiness/tests/audit/maps and notes, run fresh gates from committed source and create a new exclusive output/manifest/checksum. Never overwrite RC-1, combine runs, reuse stale binaries or toggle a flag to claim production. Current pipeline intentionally cannot emit RELEASED/ACCEPTED/SIGNED status. A future approved production pipeline must implement real signing/deploy/recovery and satisfy all remaining gates.

The matching artifact `verification.json`, engineering report and retained command/TRX/build logs are the authoritative completed-build receipt; earlier 246+41 evidence is historical. No source or artifact is pushed upstream.

## Completed RC-1 receipt — 2026-12-28

Source **149165819f810af4efd50225a64e2c534a88d4b1**, clean source pipeline successful. Artifact: `releases/0.3.0-rc.1/KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip` — **458entries /53,032,542bytes**, SHA256 `51e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf`; all entries verified and complete payload reconstructed byte-identically. Six managed publishes, all three plugin AutoStart=false;24shared-copy checks/12differing cached foundation DLLs replaced with fresh core.

Fresh managed **265=57+73+82+53**, resource **41**, release-tool **15**;0fail/skip. Clean Release builds0errors, inherited warnings platform465/core613/plugins8. Current transitive findings0;29SQL inputs +2PowerShell fences grammar0errors, not execution;1695source/309built-file fingerprints.89dependency entries/9available package license texts, all legal compatibility unapproved;4unknown foundation-package metadata entries BLOCKED. No SQL/native/game/legal/production acceptance or feature promotion. Full report: `Documentation/Engineering/DB_UNIFICATION_RC1_REPORT_2026-12-28.md`; exact final logs/TRX/manifest/determinism/receipt validator: `reports/evidence/rc1-final-2026-12-28/`. Internal quarantined **NOT_RELEASED / NOT_SIGNED / PRODUCTION BLOCKED**, automatic commit/push to the current GitHub branch now authorized; no production release or main merge.
