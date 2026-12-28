# SILKROAD_NATIVE_COMPATIBILITY_RULES.md

Status: **IMPLEMENTED as policy** (enforced source-level; runtime verification pending B-1/B-3).
Required artifact: AGENT.md §15. Normative source: AGENT.md §11.1, §16; evidence: `docs/audit/SRO_DEVKIT_*`, `Documentation/Architecture/CLIENT_SERVER_PACKET_FLOW.md`.

## 1. Target baseline

vSRO 1.188 is the target baseline; verify actual binaries and schemas — never assume (AGENT.md §16). The original client ABI is immutable from the product's perspective: x86 ABI, structure/class layouts, vtables, calling conventions, memory ownership, lifecycle, binary compatibility (§11.1).

## 2. ABI discipline

1. Verify actual signatures and offsets from the audited sources — do not infer them. The client patch table is line-verified: client packet-handler registration patch point **0x0084c9bf** (`CNetProcessIn::RegisterPacketHandlers`, `docs/audit/SRO_DEVKIT_SOURCE_CODE_MAP.md` §2.1). Historical transcriptions that differ (e.g. 0x008491d1) are wrong — do not reintroduce.
2. No STL objects across binary boundaries unless proven safe; no unsupported modern C++ or incompatible runtime types across ABI boundaries.
3. Avoid unnecessary raw assembly, arbitrary memory patching, undocumented hooks; use the existing native UI hierarchy, event dispatch, resource loader, and packet interfaces.
4. Follow surrounding source naming/class conventions in native code (see `REPOSITORY_STYLE_AUDIT.md` §2 sro_devkit).

## 3. Packet compatibility rules

- New feature packets follow the extension constraints in `CLIENT_SERVER_PACKET_FLOW.md` §3 (derived from AGENT.md §8/§12/§16): typed packet classes, collision check against the combined declaration space before anything new (cross-check evidence: DS=423 / OV=461 declarations, 177 matched, `audit/opcode_crosscheck_2026-12-27.json`, script `audit/tools/opcode_crosscheck.py` — default one-line summary, JSON via `--json OUT`).
- Client-side opcode composition facts: `CLIENT_SERVER_PACKET_FLOW.md` §2.4.
- Client never sends SQL; it sends authenticated allowlisted action IDs + validated args (AGENT.md §8; enforced by the product action pipeline: `Submit → TryAuthorize → TryExecuteAsync`).

## 4. Client assets are first-class

Native menu, extra icons, DDJ, TextData, Media.pk2 are first-class deliverables (AGENT.md §16). Resource mapping per feature is tracked in `docs/architecture/FEATURE_TO_CLIENT_RESOURCE_MATRIX.md`; changes are gated by activation modes `CLIENT_RESTART`/`CLIENT_UPDATE` (`RUNTIME_CONFIGURATION_ACTIVATION.md` §2).

## 5. Reference-archive boundary

The OpenVSRO `docs/native-intelligence` archive (`research/OpenVSRO-native-intelligence/`, sparse clone @ 47fe999f, PROVENANCE.md) is **reference-only**: its license is unverified (blocker B-5), so nothing from it is copied into product code or redistributed to the GitHub export; its content reaches the product as knowledge (opcode inventory, architecture notes), recorded in `COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3.1.

## 6. Update log

- 2026-12-27: created; ABI/patch/packet rules transcribed from the §21 audit set and the 2026-12-27 opcode cross-check run.
