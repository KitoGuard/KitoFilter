# KitoFilter — workspace snapshot

State snapshot of the Commercial Silkroad Premium Filter Platform project as of 2026-12-27.
**Start here:** [`AGENT_STATUS.md`](AGENT_STATUS.md) (current status, blockers, next unblocked steps)
and [`AGENT.md`](AGENT.md) (the binding project spec).

## Layout

| Path | Contents |
|---|---|
| `AGENT.md` | Binding project spec (4,728 lines) |
| `AGENT_STATUS.md` | Agent handoff: state, blockers B-1…B-7, next steps, gotchas, verification commands |
| `Documentation/` | §15 deliverable tree: Feature Catalog (196 features), Dependency Matrices, audits, DB registry, vendor research |
| `docs/` | §21 SRO_DevKit audit deliverables (7 documents) |
| `audit/` | Reproducible audit tooling (opcode cross-check) + results JSON |
| `reports/` | `IMPLEMENTATION_TRACKER.md` — living status table |
| `ducksoup/` | Foundation repo working tree (main @ 0919317) — packet-filter runtime core (.NET 10) |
| `plugins/` | Foundation repo working tree (main @ c4fd142) — reference plugins; **no license in-tree — flagged** |
| `vSRO-ServerAddon/` | Foundation repo working tree (master @ 5474aa6, MIT) — GameServer/ShardManager injection addon |
| `sro_devkit/` | Foundation repo working tree (devel @ 3766fcf, DBAD) — native client dev framework |
| `platform/` | Product integration tree (main @ 88763d8) — contracts, Filter DB, AUTO-011 module, tests (74/74); **history stays local, tree published by user direction 2026-12-28** |
| `vendored/` | Pinned snapshots of the four foundation repos + product `platform/` tree — see [`vendored/VENDORED.md`](vendored/VENDORED.md) for provenance, licenses, and exclusions |
| `build/` | Scratch (empty) |

The foundation repos live at their upstreams (ducksoup-sro/ducksoup, ducksoup-sro/plugins,
JellyBitz/vSRO-ServerAddon, florian0/sro_devkit). The trees under their named paths are
tracked-file snapshots of the audited clean checkouts (commit `3c016a3`, 2026-12-28, user-directed);
no `.git` histories are included, build junk is excluded, and upstreams remain the source of truth.
Licenses: DBAD (ducksoup, sro_devkit), MIT (vSRO-ServerAddon), plugins = none in-tree (flagged).
The OpenVSRO reference archive is intentionally excluded pending license verification (B-5).
