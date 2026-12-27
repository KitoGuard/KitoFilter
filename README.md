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
| `vendored/` | Pinned snapshots of the four foundation repos + product `platform/` tree — see [`vendored/VENDORED.md`](vendored/VENDORED.md) for provenance, licenses, and exclusions |
| `build/` | Scratch (empty) |

The foundation repos live at their upstreams (ducksoup-sro/ducksoup, ducksoup-sro/plugins,
JellyBitz/vSRO-ServerAddon, florian0/sro_devkit). Snapshots here are working trees only; full
git history stays with the upstreams and the local workspace clones. The OpenVSRO reference
archive is intentionally excluded pending license verification (B-5).
