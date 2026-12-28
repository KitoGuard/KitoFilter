# INSTALLER_UPDATER_ROLLBACK.md

Status: **RESEARCH/DESIGNED** — requirements and design decisions recorded; **nothing implemented yet** (roadmap step 9). No installer code exists; this document is the contract for it, and explicitly lists what is NOT built so no success is ever claimed prematurely (AGENT.md §16).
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

- No installer exists. No updater exists. No signed manifests. No channel infrastructure in CAP (CAP itself is `RESEARCH`).
- No staging rehearsal has ever been executed (requires B-1/B-2/B-3).
- Therefore **no installation/update/rollback claim may appear in any status until items above exist and the checklist §6 rehearsal is executed.**

## 6. Update log

- 2026-12-27: created; design decisions aligned with the existing deploy/feed/migration layout; not-built list is normative.

## 7. Source tooling update (2026-12-28)

The old "nothing implemented" statement is historical: offline `Platform.Tools` migration/provisioning and reproducible `scripts/verify-source.sh` now exist, plus `CONTROL_PLANE_STAGING_GUIDE.md` and restricted SQL-role script. Both panel source/UI hosts now exist; CAP release/channel rollout and a general installer/updater/signed manifest are still NOT implemented. No DB rollback rehearsal or native/client installation has been executed. Source test evidence cannot waive B-1/B-2/B-3/B-6 or authorize a production release.
