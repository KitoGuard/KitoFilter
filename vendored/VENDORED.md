# VENDORED.md — third-party snapshots included in this repository

This repository contains **read-only working-tree snapshots** (produced via `git archive HEAD`)
of the four foundation repositories required by AGENT.md §2, plus the product-owned `platform/`
tree. The local clones in the original workspace keep their full git histories; these snapshots
pin the exact audited state. **Never push these to their upstreams; upstream commits go through
the upstream projects only.**

| Snapshot | Upstream (source of truth) | Pinned state (branch @ commit) | License |
|---|---|---|---|
| `ducksoup/` | https://github.com/ducksoup-sro/ducksoup.git | main @ 0919317 | DBAD (`LICENSE.txt` included) |
| `plugins/` | https://github.com/ducksoup-sro/plugins.git | main @ c4fd142 | **no license file detected in-tree** — usage governed by upstream repo state; flagged for review |
| `vSRO-ServerAddon/` | https://github.com/JellyBitz/vSRO-ServerAddon.git | master @ 5474aa6 (tags 1.0.0.0–1.0.5.0) | MIT (`LICENSE` included) |
| `sro_devkit/` | https://gitlab.com/florian0/sro_devkit.git | devel @ 3766fcf | DBAD (`LICENSE.txt` included) |
| `platform/` | none — product-owned (local history only, branch main @ 88763d8) | main @ 88763d8 | product-owned |

Snapshot date: 2026-12-27.

## Deliberately excluded from this repository

- `research/OpenVSRO-native-intelligence/` — reference-only archive (56 files, sparse clone of
  github.com/meyoten24-dotcom/OpenVSRO @ 47fe999f). **Excluded because its license is unverified**
  (blocker B-5 in `Documentation/Engineering/REPOSITORY_AUDIT.md`); redistribution to GitHub is
  not authorized until the license review completes. Provenance: `research/OpenVSRO-native-intelligence/PROVENANCE.md` (workspace-local).
- The four live clones (`ducksoup/`, `plugins/`, `vSRO-ServerAddon/`, `sro_devkit/`) and the
  local `platform/` git repository with their full histories — represented here by the snapshots
  above; histories live in the workspace and at the upstreams.

## Current root export overlays (2026-12-28)

The source snapshots are at root, not under this `vendored/` directory. The pins above identify the imported foundation baseline, not a claim that current tracked source is byte-identical: current local product overlays service vulnerable dependency versions and add narrow core contract/persistence/failed-init integration. All changes live on the Arena root branch; no upstream pushes/history rewrites. Product `platform/` now includes real control-plane source/migrations/tests; contracts 0.2.0-alpha1. The original local feed archives remain historical, are not overwritten and must not be shipped as patched output. Native source snapshots and excluded OpenVSRO remain unchanged.
