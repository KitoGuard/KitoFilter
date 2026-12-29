# KitoFilter 0.3.0-rc.1 — RC-1 internal candidate

**NOT_RELEASED / PRODUCTION BLOCKED / NOT SIGNED.** This is an incremental, locally generated managed review/staging package, not a completed premium filter or authorized commercial distribution. Do not install on live servers.

## Implemented source in this milestone

- Product schemas `platform`, `filter`, `control` now co-locate with the existing **DuckSoup ProxyDb** contract, not original Silkroad databases. Paired additive migration **0004** adds the host marker and tenant-qualified installation binding; leaves existing legacy `dbo` data/EF history/auth untouched.
- CMP/module bootstrap checks the registered core database identity, verified TLS and fixed installation binding. CAP/offline tools require the same explicit canonical server/database identity but use separate credentials. Runtime metadata/history probes fail closed; no automatic move from a previously separate Filter DB.
- Core supports a secure ProxyDb override and pre-migrated runtime mode. An offline tool exports the **actual checked-out EF migration SQL** without connecting; its legacy Blacklist/Whitelist drops require manual isolated review.
- Existing authenticated CMP/separate CAP, saved/persisted/effective truth, Notice source and SEC-019 chat/global slice remain real but incomplete features. No feature is promoted to complete by packaging.
- Reproducible RC pipeline: six framework-dependent managed publish units, static config templates, paired migrations/permissions, source/build/test/dependency/license manifests, deterministic ZIP and SHA-256 verification. Plugins are packaged with **AutoStart=false**. Historical feed archives/legacy plugin binaries/native binaries/client assets are excluded.

## Mandatory open gates

B-1 Windows native builds/ABI; B-2 live SQL migrations/rollback/permissions/tenant/restart/full core; B-3 legally supplied pinned 1.188 binaries/Media and real game/client acceptance; B-4 legacy plugin API drift; B-6 DBAD/absent-plugin-license and bundled-dependency legal compatibility. OpenVSRO remains reference-only/excluded. Current source audits cannot make historical feed archives safe.

All included compiled output is **quarantined for internal review**. Foundation/dependency license metadata/texts are evidence, not legal approval. No native GameServer queue actions, direct game SQL writes, account/role/password imports, live UI/native windows/PK2 installation, CAP release rollout, signed updater or production rollback is provided.

## How to review

1. Verify ZIP SHA-256, then every entry against `SHA256SUMS` and `build-manifest.json` using `build_release_candidate.py verify`.
2. Read database mapping/audit and `SHARED_DATABASE_STAGING.md`. Supply authorized isolated SQL and complete all forward/rollback/recovery/tenant checks before runtime acceptance. Never reuse old three-migration test fixtures with the four-migration/shared-DB catalog.
3. Review the exact foundation/dependency license ledger, vulnerability evidence and open gates. Keep the package private and quarantined.
4. Run Windows/native/client/game acceptance separately; packaging is not a substitute. Do not enable ChatFloodModule before actual client feedback/unlock checks.
5. Future milestones get a new version/output directory and matching source hash, manifests/checksums/tests/release notes. Never overwrite RC-1 or silently reuse its evidence.
