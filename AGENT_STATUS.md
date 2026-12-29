# Current handoff — KitoFilter / vSRO 1.188

Updated 2026-12-28. Read the **entire unchanged `AGENT.md`** as the binding specification, not this handoff alone. Earlier handoffs/announcements are historical in git; no unfinished announcement is completion evidence.

## 1. Repository and foundations

- Workspace: `/home/user/repo`, root tracked source snapshots, branch `arena/aec9fceaf2cf4841b8d6082f540f8f99-A`. Use `git log -5 --oneline` / `git status --short` for the actual current HEAD/dirty state; historical milestone facts are below; **current Git policy in §10 synchronizes main + the working branch**.
- Verified starting remote/spec commit: `200b47df0ee31791a1bcb15d41492f9480a03a0e`. Complete local/remote spec is identical: 4,728 LF-terminated lines (4,729 viewer rows including the terminal empty row), 189,821 bytes, SHA-256 `22b6e2d19513502535e3a604bd8a23f6392d142541a09eca7ffb2d2d0040174a`. Do not edit it.
- Foundation provenance: DuckSoup `0919317`, Plugins `c4fd142`, SRO_DevKit `3766fcf`, vSRO-ServerAddon `5474aa6`; import `3c016a34305b8752564d8c6eec8aa390f6986683`. Root `vendored/VENDORED.md` records the pins, not a claim that local overlays are unchanged. **OpenVSRO is excluded/reference-only, never a replacement foundation.**
- Local milestones already committed: `0cc786f` (verified audit refresh), `6de896f` (atomic migrations/runtime truth/dependency servicing, 105 tests), `4c61478` (scoped CMP + isolated CAP, 175 tests). Chat/resource/persistence correctness is now committed at **`687391e`** and verified by exact final source fingerprints; later documentation-only metadata does not alter tested implementation. Use git log for the actual latest HEAD.
- `0001_initial_filter_db.sql` forward SHA-256 stays `18443c3612acbc6543b0e2c8498d8fb93e29cd815baa540e7b01a006fd957167`. No original game/user data was mutated.

## 2. Current implementation and genuine evidence

- **Historical milestone3 contracts/libraries0.2.0-alpha2** (current RC candidate0.3.0-rc.1 in §9/12), control-v1.1 API. No mixing with historical 0.1.0 feed binaries. Old local feed archives are untouched, not patched release artifacts.
- Atomic SQL Server migration executor: GO batches + journal + commit under Serializable/XACT_ABORT/application lock; read-only plan, immutable checksums, paired 0001/0002/0003 rollback. SQL source compiled/unit reviewed; **never executed against SQL Server here**.
- Saved/effective/acknowledgment revisions are independent. New persistence confirmation (`PersistedRevision`, `IsPersisted`, bounded result) is also independent: owner-applied memory does not claim a DB save. DAO requires exact saved revision/value, not a successful zero-row commit. Startup hydrates trusted installation scope before owner activation, never trusts old-process acknowledgments and refuses defaults on failed hydration.
- `NoticeModule` alpha3: real typed notice packets, scheduler and gateway notice injection; no-recipient sends fail; interval changes stay pending until real scheduler/restart owner boundary. Packet submission is **not** client rendering.
- `ManagementPanel` is a real DuckSoup `IPlugin`/in-process loaded-module adapter; `CentralAdminPanel` is a separate host/executable **with no game runtime**. Self-contained UI and real static-SQL customer/installation/licensing/audit operations exist. Opaque server sessions, PBKDF2 passwords, per-request grants/audience/scope, CSRF/same-origin, bounded input/rates, transactional reservation/audit, one-time hashed/redacted license keys and 5-minute password step-up. CAP cannot save settings/send notices/mutate players. No public bootstrap/default account/fake runtime.
- Core loader shares product ABI types, injects persistence before `OnEnable`, isolates failed startup and fixes manual-load null handling. CMP/feature disposal and repeat-enable guards are covered. Current packet pipeline treats Block/Disconnect as terminal; strict typed chat framing rejects truncation/trailing bytes before rebuild.
- `ChatFloodModule` alpha1: **SEC-019 chat/global slice IN_PROGRESS, not complete family**. Bounded monotonic per-session total/global budgets, malformed validation, no GM-channel exemption, no credit reset on config changes, bounded idle/capacity behavior, packet-edge block/disconnect and content-free bounded best-effort audit. No fabricated `0xB025` reply; client unlock/feedback remains B-3. Login/registration/events/account/IP-wide mute are not implemented.
- Offline `platform/tools/client_resources.py`: DX9 DDS/DDJ validation/wrap/extract, append-only 16-column TextData merge preserving original bytes/locales/encoding, resinfo syntax/IDs, hash manifests and deterministic safe overlays. **Not a PK2 writer/2DT compiler/native-window implementation.** Strict validator found an actual legacy DDJ wrapper length mismatch; original unchanged, diagnostic-only mode cannot approve it.
- Latest target verification: **246 managed tests (38 + 73 + 82 + 53), 41 resource tests**, zero failures/skips; clean platform/core/plugins builds and zero current vulnerability findings. Physical final evidence: `reports/evidence/milestone3-final-2026-12-28/`. Source manifests include untracked inputs, so a base HEAD alone must not be mistaken for the tested source snapshot. Earlier green 231/236-test logs precede later edits.
- Real CAP unauthenticated browser smoke at source milestone `4c61478`: HTML 200, DB health 503, blocked UI state, no page-script errors; explicit local HTTP, no mock SQL. Listener stopped. This is **not** signed-in/customer/live-SQL acceptance. `2026-12-28-cap-browser-check.json` and screenshot record the limited result.

## 3. Environment and commands

Debian 13; .NET SDK 10.0.405 installed at `/home/user/.dotnet`; Python 3.13 / standard library, Node 20; CMake present. Windows/MSVC/VS2005/Wine, live SQL Server and supplied game binaries absent. Do not invent native build success or install an unrelated emulator/foundation.

```sh
export PATH=/home/user/.dotnet:$PATH
bash platform/scripts/verify-source.sh             # NEW timestamped evidence directory, refuses overwrite
cd platform && dotnet test platform.slnx -c Release
# From repository root:
python3 -m unittest discover -s platform/tools/tests -v
git diff --check
```

The platform solution explicitly maps current foundation projects into Release for packet integration; it no longer silently tests Debug/outdated feed handlers. Core's inherited warnings persist; warning counts are not a quality-improvement score. Source audits do not make historical archives safe.

## 4. Active gates and honest remaining work

| Gate | Current disposition |
|---|---|
| B-1 | Windows/MSVC/VS2005 native toolchain missing; DevKit/ServerAddon build/ABI acceptance blocked. |
| B-2 | No isolated SQL/customer schema; migration apply/rollback, permissions, real sessions/licensing/transactions/restart roundtrip/full core startup unexecuted. |
| B-3 | No pinned 1.188 client/server binaries or customer Media.pk2; packet rendering/chat unlock/window/icon/resource/live game acceptance blocked. |
| B-4 | Product pins/shared ABI source tested; legacy plugins still pin newer API versions and need compatibility staging. |
| B-5 | Reference archive license unknown; archive excluded, no code/download copied into foundations/releases. |
| B-6 | DBAD commercial redistribution and missing in-tree plugin license unresolved; no commercial release/distribution. |
| B-7 | Current changed dependency graphs have zero findings after scoped servicing; old feed/output is unsafe historical material, not a release. |

Required §4–7/15 source/audit/catalog/matrix gate is satisfied. Full §13/§14 product completion is **not**. Raw ServerAddon queue directly calls `CGObjPC` from `DatabaseFetchThread`, then separately updates `Action_Result` (NOT row deletion), with no verified claim/dedup/game-thread/recovery proof; it stays unexposed. Native menus/icons/windows/actions and actual PK2 asset install are incomplete. CAP releases/rollout/tier-package management, general installer/updater/signed release and full load/failure/security acceptance remain incomplete.

VSROPlus source/public-page investigation now executed; no exact table names in four source trees, relevant native guide entry points traced. Actual `_RefGameGuides`/`_RefWebInterface` target schema/URL behavior B-2/B-3 remains unknown; `inspect_vsro_web_interface.readonly.sql` is prepared **not run**. Do not invent an in-game browser alternative.

## 5. Next ordered execution

1. Obtain authorized isolated SQL staging + read-only target schemas and Windows/native staging + pinned binaries/Media assets; never credentials in chat/source/argv/logs.
2. Execute migration/permission/tenant/entitlement/transaction/crash/restart recovery tests, then full real DuckSoup plugin load/reload/dispose and notice/chat-client verification. Do not replay uncertain `Pending`/`InDoubt` effects automatically.
3. Validate native GameServer game-thread/ABI/authoritative operations before grant/reward/UI features; actual guide/WebInterface investigation before a replacement; actual resource merge/client lifetime/click/disconnect tests before native completion.
4. Continue independent feature work only with per-side matrix/acceptance, current source tests and physical reports; full features remain IN_PROGRESS until every required side/gate is passed.
5. Build genuine installer/updater/release/rollback/recovery tooling and resolve licensing/security packaging gates before any production release. No upstream push.

## 6. Key reports and source map

- Current user-facing execution report: `Documentation/Engineering/EXECUTION_REPORT_2026-12-28.md`; living tracker: `reports/IMPLEMENTATION_TRACKER.md`; mandatory checklist: `Documentation/Engineering/EXECUTION_CHECKLIST.md`.
- Catalog `Documentation/Features/FEATURE_CATALOG.md` (196 stable IDs), dependency matrices `Documentation/Architecture/FEATURE_SIDE_DEPENDENCY_MATRIX.md`, source/DB/style/research audits under `Documentation/` and native §21 deliverables under distinct `docs/`.
- Staging/security/deployment/recovery: `Documentation/Release/CONTROL_PLANE_STAGING_GUIDE.md`; offline resource workflow: `CLIENT_RESOURCE_DELTA_TOOLING.md`; raw GS gate: `Documentation/Architecture/SERVER_ADDON_AUTHORITATIVE_EXECUTION_GATE.md`.
- Production code only under `platform/src/`, four foundation trees and static migrations/installation scripts. **Test-only stores/clocks/runtimes are exclusively under tests/**. No persistent preview listener is needed or currently running.

## 7. Documentation follow-up — final execution summary and blocker runbooks

Historical final execution HEAD **512b6bc** was verified clean before this follow-up; tested implementation remains **687391e**, following control-plane source **4c61478**. This later local commit changes documentation/staging-runbook fixtures/evidence only, no product/foundation implementation, immutable 0001 or binding spec. Use git log for the new documentation HEAD.

- The execution report now contains concrete guarded **live SQL migration/rollback/reinstall/fresh-target restore** and **Windows VC80 DevKit / v142 ServerAddon clean Debug+Release x86** runbooks (§§9–11). Exact scripts/profiles under `Documentation/Testing/runbooks/`; native toolchain audit corrected. Fresh fixture SQL isolation is explicitly distinct from authorized restored vSRO schemas.
- New actual evidence `reports/evidence/runbook-validation-2026-12-28/`: **246 managed + 41 resource tests passed again**, offline tool build **0 warnings/errors**, real preset parsing, Python syntax and PowerShell/SQL160 grammar checks passed. Missing-DB CLI refusal exit **1** and missing-toolchain preflight exit **2** are retained as expected refusals, **not SQL/native success**.
- All **1,619** tested implementation fingerprints/spec/immutable-forward hash rechecked unchanged. Earlier full clean managed build warning/audit evidence remains authoritative; no claim of a new native or live SQL build/apply/rollback.
- **B-1/B-2 remain BLOCKED**, no SQL network/Windows native execution. Runbook closure is narrower than full production/game acceptance; B-3/B-6 and authoritative GS/PK2/UI/release gates remain open. No new feature completion/push/secret/production-data change.

## 8. Shared DuckSoup DB / immediate RC-1 milestone (2026-12-28)

Current source implements co-located product schemas in actual DuckSoup ProxyDb, paired0004 host/tenant bindings, read-only preflights and strict encrypted same-host identity, secure core pre-migrated mode, no legacy/global/auth/game data import or separate-DB transfer. Required actual-source audit/maps/registry/current isolated workflow are in `Documentation/Database/`. Legacy API2.4 plugin drift stays B-4/excluded.

Incremental internal **0.3.0-rc.1** pipeline now exists (`platform/scripts/build-rc.sh`, release config/templates/notes, deterministic manifest/SHA256 builder/verifier and license ledger). Six managed source publish units, AutoStart=false, fresh core foundation DLL enforcement; NOT_RELEASED/NOT_SIGNED/production BLOCKED. Separate managed/resource/release-tool/compiled SQL+PowerShell grammar evidence is mandatory and exact completed receipts belong to the matching RC manifest/report, not the older246+41 runs. B-1/B-2/B-3/B-6 remain BLOCKED; no feature catalog completion promotion, no native/SQL/commercial waiver and no push.

## 9. RC-1 produced / fresh committed-source receipt (2026-12-28)

Source149165819f810af4efd50225a64e2c534a88d4b1; actual internal0.3.0-rc.1 artifact in releases/0.3.0-rc.1;458entries verified, ZIP SHA25651e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf, deterministic byte-identical reconstruction. Fresh265managed(57+73+82+53) +41resource +15release-tool,0fail/skip/current vulnerabilities; clean platform/core/plugins0errors with465/613/8 inherited warnings;29SQL+2PowerShell grammar0errors,1695source/309built-file hashes.89unapproved dependency licenses; NOT_RELEASED/NOT_SIGNED/production BLOCKED. Exact final evidence reports/evidence/rc1-final-2026-12-28, report Documentation/Engineering/DB_UNIFICATION_RC1_REPORT_2026-12-28.md. B-1/B-2/B-3/B-4legacy/B-6 remain blocked; no native/SQL/commercial/production acceptance, no feature row promotion. Remote synchronization is now authorized as recorded below.

## 10. Current Git synchronization instruction — 2026-12-28

The user's latest instruction **supersedes both the original local-only/no-push restriction and the later working-branch-only/no-main-update restriction**: automatically commit completed, verified, secret-free changes and synchronize them to **both `main` and the connected working branch** on `https://github.com/KitoGuard/KitoFilter.git`. Current working branch: `arena/aec9fceaf2cf4841b8d6082f540f8f99-A`. Apply this at each completed milestone while working on the repository, without repeatedly asking permission. This is a standing workflow instruction, not an installed unattended/background synchronization service.

Before publishing: inspect all tracked/untracked changes, complete the relevant checks, fetch current remote refs and preserve other contributors' changes. Prefer safe fast-forward/ordinary atomic pushes to `main` and the working branch; update local main too and verify both remote heads plus a clean working tree. If history diverges, reconcile non-destructively and revalidate changed code before publishing. **Never force-push, rewrite remote history, overwrite unrelated branches, bypass branch protection, expose secrets/customer data or claim a rejected/unverified push succeeded.** Report authentication/protection/conflict blockers honestly. Main synchronization is explicitly authorized; a GitHub production release, live deployment, release acceptance or gate waiver is not.

Historical raw reports/package/evidence stating no push describe the source-build snapshot before this revised instruction and remain immutable. The RC-1 source/ZIP/checksum/test receipts are unchanged; branch synchronization is not SQL/native/legal/production acceptance. The final response records the actual published commit hash.

Confirmed payload synchronization: source149165819f810af4efd50225a64e2c534a88d4b1 and artifact/evidence037e4cae3ee5343e0689176fc8d6f041d305771d pushed normally to the arena branch; remote HEAD independently matched037e4ca, working tree clean. GitHub accepted the50.58MB RC ZIP with a recommended-size warning. The follow-up synchronization receipt is docs/metadata only and is pushed automatically as well; no main merge/release/deploy. Exact receipt: reports/evidence/rc1-final-2026-12-28/github-sync-2026-12-28.json.

## 11. Main + working-branch synchronization — confirmed payload (2026-12-28)

User-authorized fast-forward completed: remote main200b47df0ee31791a1bcb15d41492f9480a03a0e was9commits behind and had no divergent changes. A normal atomic push synchronized **main and the arena working branch to de8d19952613c8f9b2cec5bc6eac150c2337afae**, containing all completed source/docs/DB migrations/RC package/evidence commits. Both remote heads were independently verified with ls-remote; local main was fast-forwarded, working tree clean, and the connected arena branch retained. No force/history rewrite/main merge commit/production release/deployment occurred. Subsequent policy/receipt documentation is committed and synchronized to BOTH branches as well; the final current tip is reported after that push.

Exact payload receipt: reports/evidence/rc1-final-2026-12-28/github-main-sync-2026-12-28.json. The prior no-main language in historical raw receipts/package reflects the earlier instruction and is not current policy. The source1491658/RC ZIP SHA256/test/native/SQL/legal blockers remain unchanged; Git branch synchronization is not production release acceptance.

## 12. RC-1 integrity/release-documentation follow-up — 2026-12-28

Baselinea0c966d31a4558bad58076c67be358b031b775bf, packaged source149165819f810af4efd50225a64e2c534a88d4b1. OriginalRC1ZIP53,032,542bytes/SHA25651e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf and all six release files unchanged:458CRC/457checksum/456manifest SHA+byte-length checks, fresh byte-identical payload reconstruction.1695source/309retained built outputs and unit/shared-ABI/migration/license/exclusion receipts match. No payload change/version bump/rebuild.

Fresh265managed(--no-build),41resource,15existing release-tool,24independent integrity tests passed,0failed/skip;29SQL+2PS grammar0errors. Actual altered-copy/output-reuse refusalsexpected1; runner prerequisites2/BLOCKED. Original clean build465/613/8warnings/0errors and vulnerability0snapshots are historical, not a new advisory scan/build. Initial summary-count bookkeeping diagnostic retained, corrected aggregation passed; no logs/test runs combined.

Current guide Documentation/Release/RC1_PACKAGE_VERIFICATION.md; INSTALLER_UPDATER_ROLLBACK/RELEASE_CHECKLIST updated; fresh evidence reports/evidence/rc1-integrity-review-2026-12-28. Product/foundation/spec/migrations/RCbinary/sidecars untouched; B-1/B-2/B-3/B-4legacy/B-6/signing/installer/updater/production remain OPEN/BLOCKED, NOT_RELEASED. Verified docs/evidence are committed and synchronized to BOTH main and working branch under §10; final publication hash reported after remote verification.
