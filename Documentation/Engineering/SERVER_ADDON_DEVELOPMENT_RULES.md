# SERVER_ADDON_DEVELOPMENT_RULES.md

Status: **RESEARCH baseline** (read-only reference; no product ServerAddon code exists yet; builds blocked by B-1).
Required artifact: AGENT.md §15. Normative source: AGENT.md §11.5, §12; evidence: checkout `vSRO-ServerAddon/` master @ 5474aa6 (MIT, tags 1.0.0.0–1.0.5.0), `vendored/vSRO-ServerAddon/` snapshot.

## 1. What the repository provides

C++ DLL-injection addon for vSRO 1.188 server files (README): components `vSRO-GameServer.dll` (inject into `SR_GameServer.exe`), `vSRO-ShardManager.dll` (inject into `SR_ShardManager.exe`), `vSRO-ClientPatch`; solution `vSRO-ServerAddon.sln`. Injection via *Stud_PE* import-table additions; behavior configured from per-component config files; memory patches applied from config.

**Authoritative action channel**: GameServer actions execute in realtime via `INSERT` into `SRO_VT_SHARD.dbo._ExeGameServer` (created automatically if absent) — e.g. item grant to a player's inventory (README §Gameserver Actions). This queue is the product's hook for authoritative in-game mutations (recorded in `FEATURE_COVERAGE_GAP_ANALYSIS.md` §2: "existing support `E`, hardening `P`").

## 2. Rules for product work (binding, AGENT.md §11.5/§12)

1. **Authoritative game-thread execution**: actions run on the server's own logic; never mutate live character/world state by direct DB writes that bypass GameServer authority (§12).
2. **Queue operations**: before any new `_ExeGameServer` action type, verify concurrency, retries, transaction semantics, and in-game object ownership; add idempotency keys + transactional records to prevent duplicate delivery (§12; product contract: `ActionRequest` pipeline).
3. **Binary compatibility**: preserve 1.188 binary layouts; verify addresses/signatures from the checkout, never infer (`SILKROAD_NATIVE_COMPATIBILITY_RULES.md` §2 discipline).
4. **Backups first**: README's own rule — backup `SR_GameServer.exe` / `SR_ShardManager.exe` before injection work; the product inherits this for staging procedures.
5. **Style**: C++ conventions of the repo; no modernization rewrites; config-driven values, not hardcoded ones (repo's own pattern).
6. **Licensing**: MIT (`LICENSE` included) — redistribution permitted with attribution; still reviewed in the release checklist (B-6 covers DBAD repos; MIT here is the easy case).

## 3. Build/toolchain reality

- Requires MSVC (vSRO-era toolchain) — B-1: no Windows/MSVC/VS2005+Wine toolchain in this environment; no build attempted (recorded blocker; do not "verify" by building here).
- Product plan (roadmap §13.5): GameServer/ShardManager authoritative action + runtime services after Filter DB and plugin lifecycle milestones; design work may proceed source-level, flagged as unverified until B-1 staging.

## 4. Update log

- 2026-12-27: created from README/README.CLIENT + checkout structure inspection; no product code added to the upstream repo (upstream pushes forbidden).
