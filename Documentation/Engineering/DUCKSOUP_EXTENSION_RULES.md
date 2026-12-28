# DUCKSOUP_EXTENSION_RULES.md

Status: **IMPLEMENTED** (facts verified in ducksoup main @ 0919317; product wiring exercised by platform milestones 1–4).
Required artifact: AGENT.md §15. Normative source: AGENT.md §11.3, §11.4; evidence: platform commits 974fd41 → 88763d8.

## 1. Core facts the product relies on (verified paths/symbols)

- **Plugin contract**: `IPlugin : IDisposable { Name/Version/Author/ServerType; OnEnable(); OnServerStart(IAsyncServer); List<Command> RegisterCommands(); }` — no `OnDisable`; `Dispose` is the teardown hook.
- **Discovery/loading**: `PluginManager` scans `plugins/*/plugin.json` (`{"MainLibrary","AutoStart"}`) → `PluginLoader.CreateFromAssemblyFile` → reflects `IPlugin` → `OnEnable()`; commands wrapped as `InternalPluginCommand`; dispatch matches `args[0]` name/alias → `Execute(args.Skip(1))`.
- **Service access**: `ServiceFactory.Load<T>()` (type-matched guard; throws when absent — product modules catch and degrade honestly).
- **Packet interception**: `IServerManager.RegisterModuleHandler<T>(ServerType, Func<T,ISession,Task<Packet>>)` registers into `PacketHandler._serverHandlers` (server→client) with priority sorting; `RegisterClientHandler` is the client→server counterpart; `UnregisterModuleHandler` removes by delegate identity (`PacketLibrary/Handler/PacketHandler.cs`). `_PacketHandler<T>.Handle` re-reads via `CreateCopy<T>()` when the concrete type differs, then invokes the module handler; the returned `Packet` continues the pipeline (IPLimit mutates the response and sets `ResultType`).
- **Session send surfaces**: `ISession.SendToClient(...)`; `API.Extensions.SessionExtension.SendNotice(this ISession, string)` = `await session.SendToClient(await SERVER_CHAT_UPDATE.of(ChatType.Notice, message))` (`ChatType` in `PacketLibrary.VSRO188.Agent.Enums.Chat`; `ISession` in `PacketLibrary.Handler`).
- **Session sets**: `ISharedObjects.{Download,Gateway,Agent}Sessions` (`ConcurrentHashSet<ISession>`; impl `DuckSoup/Library/SharedObjects.cs`). `ServerType` enum lives in namespace `API` (`API/Globals.cs`).
- **Typed packets**: `PacketLibrary/VSRO188/**` with `Read()`/`Build()`; gateway notice surface: `SERVER_GATEWAY_NOTICE_RESPONSE` 0xA104 (`byte Count`, `List<Notice>`) / `CLIENT_GATEWAY_NOTICE_REQUEST` 0x6104. Note `SERVER_GATEWAY_NOTICE_RESPONSE.of(Notice)` returns the base `Packet` type — construct directly when the concrete shape matters.

## 2. Where core changes are allowed

- Product-first rule: feature behavior goes into **plugins/modules** (platform `FeatureModuleBase`); core edits only for genuine host gaps, additive and upstreamable-quality, never reformatting (AGENT.md §11.4 "no parallel loader", §16).
- Hot-path discipline (§11.3): no blocking async, bounded work, no unmeasured concurrency changes; module handlers must not do unbounded loops over sessions without per-session error isolation (see `BroadcastToAgentSessionsAsync` pattern: try/catch per session, delivered/failed counters).

## 3. Local feed flow (B-4 resolution)

- Product modules restore `DuckSoup.* 2.2.0-RELEASE` from `platform/feed` (`nuget.config`), nupkgs packed **from the audited checkout** — legacy plugins keep historical pins untouched (recorded in `REPOSITORY_AUDIT.md` B-4 row).
- Product module packaging: `dotnet pack src/Modules/<Module> -c Release -o feed` (NoticeModule currently 0.1.0-alpha2).

## 4. Testing rules

- Product tests use the test-host pattern: module under test with `BroadcastImplementation`/handler fakes, `NullPersistence` default, no core process required (see `Testing/TEST_PLAN.md`).
- Internal test hooks: `[assembly: InternalsVisibleTo("Platform.DuckSoup.Tests")]`; beware ref-assembly stripping of internals for `ProjectReference` consumers (AGENT_STATUS gotcha).

## 5. Update log

- 2026-12-27: created; every fact re-verified against source during milestones 3–4 (patch/pipeline semantics confirmed from `PacketLibrary/Handler/PacketHandler.cs`, `ServerManager.cs`, `SessionExtension.cs`, `ISharedObjects.cs`).
