# NATIVE_CLIENT_UI_ARCHITECTURE.md

Status: **DESIGNED** — audit complete, product client code absent; builds blocked by B-1 (no MSVC/VS2005+Wine toolchain), runtime verification blocked by B-3 (no client binaries).
Required artifact: AGENT.md §15. Normative source: AGENT.md §8, §11.1–11.2, §16.
Detailed audit evidence: `docs/audit/SRO_DEVKIT_FULL_REPOSITORY_AUDIT.md`, `SRO_DEVKIT_NATIVE_UI_WORKFLOW.md`, `SRO_DEVKIT_SOURCE_CODE_MAP.md`, `SRO_DEVKIT_CLIENT_RESOURCES_INVENTORY.md`; strategy: `docs/architecture/DEVKIT_INTEGRATION_STRATEGY.md`, `FEATURE_TO_CLIENT_RESOURCE_MATRIX.md`.

## 1. Position

The native in-game UI is a first-class deliverable, not an optional enhancement (AGENT.md §8): configurable native Main Menu, extra/side icons, and in-game windows delivered through SRO_DevKit-based client integration with real server/filter communication.

## 2. Client UI implementation paths (audit-verified)

- **Path A — traditional resinfo workflow**: fully documented and example-verified (IFflorian0, NIFKyuubi09 worked examples; window-position persistence in recent devel commits).
- **Path B — NewInterface/2DT workflow**: example-verified but grammar partially unknown; chosen only with that caveat (NATIVE_UI_WORKFLOW "When to choose which path").
- Entry/initialization flow and patch table are line-verified: client packet-handler registration patch point **0x0084c9bf** (`CNetProcessIn::RegisterPacketHandlers`, `docs/audit/SRO_DEVKIT_SOURCE_CODE_MAP.md` §2.1, line-verified 2026-12-27 — earlier transcription 0x008491d1 was wrong; do not reintroduce).

## 3. Required behaviors (AGENT.md §8, mapped to implementation targets)

| Requirement | Target surface |
|---|---|
| Menu layout/categories/entries/ordering/visibility/state | DevKit menu customization (Path A/B) + product config in Filter DB |
| Extra/side icons with normal/hover/pressed visuals | custom DDJ assets + resource mapping (FEATURE_TO_CLIENT_RESOURCE_MATRIX) |
| Buttons opening a native in-game window | DevKit window framework |
| Buttons opening a validated website URL | safe client action — client-provided URL is never trusted blindly (§9/§12) |
| Buttons invoking authenticated server-side operations | client action/packet → filter/backend → authoritative GS/SM |
| Buttons invoking allowlisted SQL-backed actions | client sends action ID + validated args only — **never SQL** |
| Visibility conditions (level/world/region/event/char state/entitlement/permission) | server-driven state on the client side |
| Localization, TextData, tooltips, shortcuts, notifications | TextData/DDJ pipeline (first-class deliverable, §16) |
| Panel configuration + deployment/version status | CMP contract (CLIENT_UPDATE / CLIENT_RESTART activation modes) |

## 4. End-to-end action trace (binding)

`Native Client UI → Client Action/Packet → DuckSoup or Authenticated Backend → GameServer/ShardManager (when authoritative game mutation is required) → Database (when required) → Result/Notification → Native Client UI` (AGENT.md §8). No decorative button without a real handler and result path.

## 5. Testing obligations (per window/feature)

Opening/closing, focus, mouse input, repeated clicks, resource loading, window lifetime, disconnects, malformed/unauthorized requests; a side-icon click must not close or crash the client (AGENT.md §8). Until a runtime environment exists (B-1/B-3), steps 1–6 of the per-window checklist are source-level only (NATIVE_UI_WORKFLOW testing checklist).

## 6. Update log

- 2026-12-27: created from the completed DevKit audit set + AGENT.md §8; patch point re-verified at 0x0084c9bf.
