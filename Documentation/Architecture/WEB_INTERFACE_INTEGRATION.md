# VSROPlus Game Guides / Web Interface investigation

Status: **IN_PROGRESS / BLOCKED B-2/B-3**. Source and current public-page inspection executed 2026-12-28; actual target database schema and client URL/rendering behavior remain unavailable. **No alternative in-game web mechanism has been designed or implemented.** External CMP/CAP operator panels are not an in-game browser replacement.

Required artifact: AGENT.md §9/§15. Exact foundation pins in `vendored/VENDORED.md`; OpenVSRO reference-only and excluded.

## 1. Executed source investigation

Scanned 1,557 readable source/docs/text/SQL files across `ducksoup/`, `plugins/`, `sro_devkit/`, `vSRO-ServerAddon/`, excluding build output. **Zero exact `_RefGameGuides` or `_RefWebInterface` table names** were found in those source trees. This proves only source absence, NOT absence in a target vSRO DB/client. Physical result: `reports/evidence/2026-12-28-web-interface-source-investigation.json`.

Native source does supply relevant entry points:

- `sro_devkit/source/libs/ClientLib/src/GInterface.h`: `GDR_GAMEGUIDE = 32` and `ToggleGameGuide()` declaration.
- `GInterfaceWndRelation.cpp:75..110`: `HOOK_ORIGINAL_MEMBER(0x0079f690, &CGInterface::ToggleGameGuide)`, `ToggleGGuide` gets/creates the `GameGuide` IRM section, toggles visibility/focus, and deletes created section on close. It is an existing native window path, **not a verified URL/browser API**. The final GetResObj dereference still depends on valid original resources; no invented null/ABI patch is applied here.
- `GlobalDataManager.h:83`: `m_gameGuideDataMap` at documented source offset 0x270. `Data/GameGuideData.h` declares packed-4 `CGameGuideData` with ID, unknown field, `m_linkrelation_maybe`, and wide message/menu strings. The name *maybe* is explicitly unverified: do not treat it as a confirmed DB foreign key or URL field, or pass STL strings through a new ABI.
- `IFflorian0Guide.cpp`: example guide icon opens `GDR_FLORIAN0` through IRM; it uses existing `icon\\etc\\webgacha2_{1,2}.ddj`, sound and native callbacks. This is a resource/window example, not evidence of `_RefWebInterface` handling.

Traditional resinfo/2DT/TextData/DDJ paths and hazards remain in `docs/audit/SRO_DEVKIT_NATIVE_UI_WORKFLOW.md` and the client-resource matrix. New offline validation/delta tooling is documented in `Documentation/Release/CLIENT_RESOURCE_DELTA_TOOLING.md`; it does not resolve native browser compatibility.

## 2. Current public-source recheck (not a target DB substitute)

Full current public pages fetched 2026-12-28: `https://www.vsroplus.com/` and all five extracted chunks of `https://www.vsroplus.com/features`. They advertise operator web control, in-game icons/windows, custom actions, security and many gameplay systems; the fetched content **does not specify either table schema, columns, relationships or the client URL mechanism**. Advertised features are vendor claims, not runtime compatibility proof.

Searches `VSROPlus _RefGameGuides _RefWebInterface Game Guides Silkroad`, exact `"_RefWebInterface" Silkroad`, exact `"_RefGameGuides" vSRO` returned unrelated/community/alternative browser-client results and no usable target-table definition in this execution. The search is not an exhaustive proof of nonexistence. No unrelated OpenSRO/browser emulator repository was fetched, cloned, copied or used as a foundation; no proprietary downloads or vendor account access was attempted.

## 3. Read-only staging metadata inspector (prepared, NOT executed)

`platform/installation/inspect_vsro_web_interface.readonly.sql` enumerates exact names across all schemas, column types/lengths/nullability/identities, indexes and foreign-key relationships via SQL Server system catalogs. It contains **SELECT only**, no guessed dbo/table layouts, no DDL/DML, no dynamic SQL and no sample URLs/player data. An authorized operator must run it against a supplied isolated staging shard database with read-only metadata access (B-2). A zero-row result applies only to that inspected DB.

After metadata is returned, inspect redacted staging sample rows using the discovered actual columns: identify registrations, display IDs, URL representation, relation to guides, TextData entries, Media resources and how the supplied **vSRO 1.188** client resolves them (B-3). Do not import undocumented scripts or arbitrary URLs into the original game DB.

## 4. Decision gate remains open

| Required evidence | Status |
|---|---|
| Four-foundation source trace | EXECUTED, partial relevant native entry points |
| Current vendor public docs/table-definition search | EXECUTED, insufficient schema/URL details |
| Actual target `_RefGameGuides` / `_RefWebInterface` schema + rows | B-2 BLOCKED, inspector not run |
| Client registration/display/URL/navigation/rendering behavior | B-3 BLOCKED |
| TextData/DDJ/Media.pk2 dependencies in real customer client | B-3 BLOCKED |
| Reuse original mechanism or justify precise alternative limitation | UNDECIDED — no alternative permitted yet |

Regardless of the future decision: allowlisted server-owned destinations/actions, strong session/RBAC/tenant boundaries, no client SQL, no unrestricted client URL/script, least-privilege parameterized backend operations, no credentials in URL/localStorage. CMP/CAP are operator control planes; do not load them into a game-client Web Interface merely to avoid this mandatory research gate.
