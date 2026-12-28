# WEB_INTERFACE_INTEGRATION.md

Status: **RESEARCH** — the AGENT.md §9-mandated investigation has **not** been executed yet; this document records what is known and the binding investigation plan. No alternative design may be built before that investigation.
Required artifact: AGENT.md §15. Normative source: AGENT.md §9.

## 1. Mandate

Before inventing a new Web Interface mechanism, investigate the documented VSROPlus integration through: Game Guides, `_RefGameGuides`, `_RefWebInterface` — inspecting the actual target schema and client behavior on vSRO 1.188 (AGENT.md §9).

## 2. Investigation status (honest)

- Workspace-wide grep 2026-12-27: `_RefWebInterface` appears **only in AGENT.md** — no schema inspection, no client-behavior analysis exists yet. The table structures, identifiers, URL representation, registration/display behavior, client handling, and TextData/resource requirements are all **unknown** until the investigation below is done.
- The four foundation repos + vendored snapshots contain no `_RefWebInterface`/`_RefGameGuides` code (they are runtime DB objects of the game server, not repo code).
- Protocol-documentation references (SilkroadDoc, pushedx API) are registered as `PENDING_RECHECK` (`COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3.3).

## 3. What is known (labeled evidence)

- Vendor context: VSROPlus is `VENDOR_DOCUMENTED` (re-checked live 2026-12-27, RESEARCH_SOURCES §3.2) for its web panel + Discord support; supplementary historical listing documents vendor SQL object naming including `SRO_VT_SYSTEM._RefEventRegister`, `_RefGame_World`, `_RefInstance_World_Region` and `vPLUS.*` procedures — **behavior-hook examples only; never copied into the original game DB**.
- Existing product backend substrate: `plugins/Web/` WebApiPlugin (services CRUD, sessions, packet send, machines, audit, roles, rate limit, metrics, events) — reusable as the *backend*, independent of the in-game web-interface mechanism question.

## 4. Investigation plan (blocking, per §9)

1. Obtain a real vSRO 1.188 server DB/schema (requires B-2/B-3 inputs — staging with `SRO_VT_SHARD`).
2. Locate `_RefWebInterface` / `_RefGameGuides` (presence, columns, relations, identifiers, sample rows from a *supplied/staging* DB only — never audit-mutate live data, §12).
3. Trace client handling of the web-interface URL representation on 1.188 (client binary behavior — B-3).
4. Determine registration/display behavior, TextData/resource requirements.
5. Decide per §9: reuse through a controlled, versioned integration **or** document the exact limitation, then design an alternative.

## 5. Security boundaries (apply regardless of decision)

Never execute arbitrary scripts; never expose arbitrary SQL; never trust an unrestricted client-provided URL (AGENT.md §9). Any web-surface endpoint inherits the panel boundary rules (`CUSTOMER_AND_CENTRAL_PANEL_BOUNDARIES.md` §5) and the action pipeline (authenticated action IDs, `TryAuthorize` before `TryExecuteAsync`).

## 6. Update log

- 2026-12-27: created; investigation recorded as NOT STARTED (grep-evidenced) to prevent premature alternative designs.
