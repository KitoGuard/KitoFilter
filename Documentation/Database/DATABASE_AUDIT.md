# DATABASE_AUDIT.md

> Required by `AGENT.md` §4.4 (database audit) and §15 (deliverables).
> Status: **SOURCE AUDIT (2026-12-27, refreshed 2026-12-28)** — everything below is verified **from source only** (`SOURCE_EXTRACTED`) because no live SQL Server is available in this environment (`REPOSITORY_AUDIT.md` blocker B-2). Anything not verifiable from the checkouts is labeled `ASSUMPTION`/`UNKNOWN`.

---

## 1. Database landscape (component map)

| Layer | Database | Owner | Evidence |
|---|---|---|---|
| Product/runtime config | EF Core SQL Server context (`DuckSoup`) | DuckSoup Core | `ducksoup/API/Database/Context/DuckSoup.cs` |
| Product/panel data (plugin-owned) | EF Core SQL Server context (`WebApiContext`) | WebApiPlugin | `plugins/Web/WebAPI/README.md`, `Web/WebAPI/Database/` |
| Original game DBs (read-side mappings) | `SRO_VT_SHARD`, `SRO_VT_LOG`, `SRO_VT_ACCOUNT` | Customer (original game) | `ducksoup/Database/VSRO188/` (270 entity classes) |
| Authoritative game actions queue | `SRO_VT_SHARD.dbo._ExeGameServer` (+ log DB from INI, default `SRO_VT_SHARDLOG`) | Customer (original game) + addon | `vSRO-ServerAddon/README.md`, `vSRO-GameServer/AppManager.{h,cpp}` |
| vSRO 1.188 schema reference | extracted schema of OpenVSRO fork | research only | OpenVSRO archive `09-DATABASE-OBJECT-CATALOG.md` (REFERENCE_DERIVED) |

## 2. Product-owned DB (DuckSoup core context) — `SOURCE_EXTRACTED`

Context base: `ducksoup/Database/DuckContext.cs` — `UseSqlServer` with `CommandTimeout(30)`, `QueryTrackingBehavior.NoTracking`; connection strings via static `Dictionary<Type,string>` (`DuckContext.ConnectionStrings`).

Tables (from `API/Database/Context/DuckSoup.cs` + entities):

| Table | Columns | Notes |
|---|---|---|
| `Event` | `EventId` PK, `Eventname`, `Crontime`, `Comment?` | Quartz-driven events (Quartz 3.14 in DuckSoup.csproj) |
| `GlobalSetting` | `SettingsId` PK, `key`, `value` | generic KV settings; `DatabaseHelper.GetSettingOrDefault` **inserts default on first read** (side-effect on read — flag) |
| `Machine` | `MachineId` PK, `Address` (max 15 chars → IPv4), `Notice?` | filter topology node |
| `Service` | `ServiceId` PK, `Name`, `RemotePort`, `BindPort`, `ByteLimitation`, `AutoStart`, FK Local/Remote/Spoof→Machine | defines proxied services (Gateway/Agent/Download); indexes on the three FKs |
| `User` | `userId` GUID PK, `username`, `tokenVersion` | auth users (JWT via `JWT 11` package; `AuthService` in Program.cs) |

EF migrations exist: `API/Database/Migrations/20230113152954_initial.cs` → `20230802152022_2023_08_02_1.cs` (+ `DuckSoupModelSnapshot.cs`). WebApiPlugin README states core seeds default `CorsOrigin` rows on first migrate and the plugin keeps its own `AuditEntry` table in the **plugin** context, migrated on plugin load.

**Product-DB gaps vs AGENT.md §3.2:** no feature-state, schedules-beyond-events, audit (core), licensing/tenant/customer, runtime-status, or migration-framework tables yet — the old DuckSoup context itself lacks these product tables; the separate product **Filter DB now exists as source** (0001/0002/0003 + production static DAO), with real SQL acceptance B-2. This is not an invitation to place product tables in the game DB.

## 3. Original game DB access from the product — `SOURCE_EXTRACTED`

- `ducksoup/Database/VSRO188/` contains **270 EF entity classes** mapped to customer tables across `SRO_VT_SHARD/` (e.g. `_Item.cs`, `_Guild.cs`, `_SiegeFortress.cs`, `_CharQuest.cs`, `Tab_RefHive.cs`, ranking tables), `SRO_VT_LOG/` (`_Log*` entities) and `SRO_VT_ACCOUNT/` (+ `Context/` for per-DB contexts). This is DuckSoup's read-side integration surface with the original game databases.
- `vSRO-ServerAddon` writes/creates `_ExeGameServer` (action queue; auto-created if missing) and logs uniques into the INI-configured log DB (default `SRO_VT_SHARDLOG`), with reward/config values stored in `vSRO-GameServer.ini`, not SQL. Action semantics (from README): `Action_ID` + `CharName16` + params (e.g. 1 = add item by CodeName/amount/stats/plus; 2 = gold delta; 3 = Hwan level).
- **`UNKNOWN` until a live/staging DB is supplied:** exact column lists/types, indexes, triggers/jobs, permissions, and whether customer schemas match stock vSRO 1.188. Per AGENT.md §3.2/§4.4 no schema assumption is made; the OpenVSRO-extracted catalog below is treated as a **hypothesis set** to verify.

## 4. Reference schema baseline (OpenVSRO archive) — `REFERENCE_DERIVED`, UNVERIFIED against live DB

From `research/OpenVSRO-native-intelligence/09-DATABASE-OBJECT-CATALOG.md` (retrieved commit `47fe999f`; registered in `COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3.1):

- **9 certification tables**: `Module, Content, Division, Farm, FarmContent, Shard, ServerMachine, ServerBody, ServerCord`.
- **114 shard reference tables** extracted via `RefRecords.cpp` (examples verified in the doc: `_REFREGION`, `_REFLEVEL`, `_REFSKILL`, `_REFSKILLMASTERY`, `_REFMAGICOPT*`, `_REFTELEPORT`, `_REFTELELINK`, `_REFEVENTZONE`, `_REFEVENT`, `_REFQUEST`, `_REFHWANLEVEL`, `_REFRENTITEM`, `_REFSHARDCONTENTCONFIG`, `_RefUIString_Mt`, `_RefServerEvent*`, Gacha tables, …).
- **59 instance tables**, **122 stored procedures**, **59 direct-queried tables** (see doc for full lists; `11-SOURCE-DB-MAPPING.md` maps C++ ODBC call-sites to objects; `database/SQL-SCRIPTS-AUDIT.md` audits shipped SQL fix scripts).
- Consistency signal: DuckSoup's `Database/VSRO188/` entity names (e.g. `_RefRentItem`, `Tab_RefHive`, `_SiegeFortress`, `_RefInstance_World_Region`) line up with the reference catalog's table families — supporting, not proving, schema compatibility (matches are name-level `SOURCE_EXTRACTED` vs `REFERENCE_DERIVED`; column-level verification pending a staging DB).

**Usage rule:** this catalog informs *expected* schema (for migration design, action-safety checks, feature mapping). It must never be treated as the customer's actual schema, and no object from it gets created in a game DB without the migration framework + verification pass (AGENT.md §3.2/§15.3).

## 5. SQL safety review (current state)

| Finding | Severity | Evidence | Action |
|---|---|---|---|
| `DatabaseHelper.GetSettingOrDefault` performs a write inside a read helper (inserts default row on miss) | Low | `API/Database/DatabaseHelper.cs` | isolate settings writes from hot path; document side effect |
| Synchronous EF queries possible on packet handlers (IPLimit calls `GetSettingOrDefault` in `OnEnable`; `_sharedObjects.AgentSessions` LINQ per packet in handler) | Medium | `plugins/IPLimit/IPLimit.cs` | cache settings; measure hot path (AGENT.md §11.3) |
| `_ExeGameServer` queue has no documented idempotency/ownership column; executions keyed by action+charname | High (if panels write to it directly) | `vSRO-ServerAddon/README.md`, `AppManager.cpp` (fetch thread) | design product-side action table with idempotency keys + audit before any panel use |
| EF `NoTracking` default reduces overhead for read paths | Info | `DuckContext.OnConfiguring` | keep for reads; explicit tracking for writes |

## 6. Planned next steps (tracked)

1. **Product Filter DB schema** (AGENT.md §3.2/§13.3): additive versioned migrations (separate context/DB), covering feature registry/state, activation modes, audit, tenants/licensing references, action queue + idempotency, plugin metadata. Deliverable: `DATABASE_MIGRATIONS.md` + SQL/EF artifacts.
2. **Migration framework**: versioned, forward-only migrations with documented rollback; tested against an isolated staging MSSQL (blocked on B-2 until environment provided — will design + unit-test migration metadata in the meantime).
3. **Live/staging DB verification checklist** to convert §4 `REFERENCE_DERIVED` rows into verified inventory when access exists.

## 7. Current Filter DB and safety seams (2026-12-28)

The separate product Filter DB **is present in source**, not missing: `platform/migrations/0001_initial_filter_db.sql` defines `platform.__SchemaMigration` and the product tables (`FeatureDefinition`, `FeatureRuntimeState`, `SettingDefinition`, `SettingValue`, `AuditRecord`, `ActionRequest`, `PluginMetadata`, `Customer`, `LicenseRef` — nine filter tables plus the journal). Exact columns/PK/FK/checks/indexes are in that immutable forward script and the registry `DATABASE_MIGRATIONS.md`. No live schema inventory, permissions, jobs, procedures, backups, or runtime DB execution is available (B-2).

`Platform.Database/FilterDbPersistence.cs` supplies static parameterized setting/action writes, compile- and parameter-builder-tested only. `IsAvailable` currently means configured, **not proven reachable**. The legacy async sinks were nondeterministically ordered and could regress persisted state; panel durability must not be inferred from an in-memory save.

Pre-extension findings: multi-batch migrations and journal were not atomic; planning wrote DDL; 0001 rollback omitted `filter.AuditRecord` and dropped the journal prematurely. Fix these with transaction-scoped executor tests before new additive migrations. Never edit 0001 forward SQL/checksum. Original game DB mappings (270 entities) are source mappings, **not a verified customer schema**. Historical OpenVSRO reference is unavailable in this export and remains reference-only.

`AppManager.cpp:570–1006` raw game queue has no transactional claim or authoritative deduplication; mutates native objects before a separate result update. A crash between those steps can replay a grant. No live item/currency grant is exposed through this queue until B-1/B-2/B-3 and a native duplicate-safe protocol are satisfied.

## Current control/runtime-security/persistence audit (2026-12-28)

Separate Filter DB has paired 0003 identity/grants/sessions/installations/licenses/operations/audit source; fixed scopes and tenant-qualified FK constraints; application CMP/CAP roles with explicit denial, privileged offline provisioning and verified encrypted SQL guard. These are compiled/unit/source reviewed, **not SQL Server run**. Minimum readiness checks current journal count and actual control tables/columns/common grants, not full schema checksums/game health.

Saved DB revision/value is confirmed explicitly after the Serializable upsert; zero-row/stale/same-revision conflicting values cannot be called persisted solely because commit succeeded. Binary value/length/null comparison avoids SQL case/trailing-space ambiguity. Runtime memory confirmation fields are separate from old-process DB acknowledgment metadata. `ISecurityAuditPersistence` writes content-free events to scoped `control.Audit`; trusted installation wrapper sets customer/install. Packet path uses a bounded best-effort queue and never waits on SQL; dropped/failed delivery is not durable admin audit. No game/player table mutation was added.

Actual `_RefGameGuides`/`_RefWebInterface` schema remains unknown B-2. A SELECT-only metadata inspector is prepared under `platform/installation/`, not executed. Existing addon directly calls CGObjPC from DatabaseFetchThread then separately updates Action_Result, not deletes rows; claim/game-thread/crash/dedup proof still missing. Source report: `SERVER_ADDON_AUTHORITATIVE_EXECUTION_GATE.md`.
