# REPOSITORY_STYLE_AUDIT.md

Status: **IMPLEMENTED** (audit executed on the actual checkouts, 2026-12-27).
Required artifact: AGENT.md §15. Companion: `REPOSITORY_AUDIT.md` (build/licensing audit), `CODING_STANDARDS.md` (binding rules derived from this audit).

## 1. Method

Direct inspection of the audited working clones (`ducksoup/`, `plugins/`, `vSRO-ServerAddon/`, `sro_devkit/`) and the product tree (`platform/`) — style files listed only where they actually exist (probed 2026-12-27). No assumptions from upstream web pages.

## 2. Findings per repository

### ducksoup/ (main @ 0919317, DBAD)
- Style inputs present: `.editorconfig`, `README.md`. No `Directory.Build.props/targets` at root; per-project csprojs carry `TargetFramework` (verified `net10.0` in `API/API.csproj`, `DuckSoup/DuckSoup.csproj`; `Database/Database.csproj`, `SilkroadSecurityAPI/SilkroadSecurityAPI.csproj` present).
- Conventions observed in source: file-scoped namespaces; `TryX` boolean-result method family; async/await with `Task<Packet>` handler signatures; Serilog structured logging with positional templates; typed packet classes with `Read()`/`Build()` pairs and static `of(...)` factories (some factory overloads return the base `Packet` type — see AGENT_STATUS gotcha).
- Build baseline recorded: **0 errors / 717 warnings** (`AGENT_STATUS.md` §verified). Warnings are upstream state — not our cleanup target; do not "fix" unrelated warnings while extending.
- Hot-path discipline: plugin-facing surfaces use `ConcurrentHashSet<ISession>` (`ISharedObjects.{Download,Gateway,Agent}Sessions`), registry dictionaries guarded by `lock`.

### plugins/ (main @ c4fd142, **no license file in-tree** — flagged in VENDORED.md)
- No style files in-tree. Reference plugins follow lifecycle: `IPlugin` implementations + `plugin.json` (`{"MainLibrary": ..., "AutoStart": true}`), commands as `Command` subclasses.
- Build baseline: **0 errors / 40 warnings**. IPLimit is the reference for the module-handler interception pattern (`RegisterClientHandler`/response mutation).

### vSRO-ServerAddon/ (master @ 5474aa6, MIT, tags 1.0.0.0–1.0.5.0)
- No formal style files; README/README.CLIENT document injection (Stud_PE) and the `_ExeGameServer` action queue. Projects: `vSRO-GameServer`, `vSRO-ShardManager`, `vSRO-ClientPatch` under `vSRO-ServerAddon.sln`.
- C++ with memory-patch/config-driven behavior; treat as read-only baseline until product work starts (B-1 blocked builds).

### sro_devkit/ (devel @ 3766fcf, DBAD)
- Style inputs present: `.clang-format`, `CONTRIBUTING.md`, `CMakeLists.txt`, `CMakePresets.json`, Doxyfile, `mkdocs.yml`.
- Formatting authority: `.clang-format`; build via CMake presets (`docs/audit/SRO_DEVKIT_BUILD_AND_TOOLCHAIN.md` §2 canonical commands); no-ImGui variant documented. Windows toolchain required — builds blocked here (B-1).

### platform/ (product-owned)
- Own conventions (already enforced by code + tests): sealed/file-scoped C#, records for snapshots, static-parameterized SQL only, `InternalsVisibleTo` for tests, SCREAMING_CASE activation modes, Serilog templates. See `CODING_STANDARDS.md` §4.

## 3. Cross-cutting observations

- No repo shares a formatting authority with another; the product must not synchronize them (AGENT.md §11).
- Upstream drift risk recorded as B-4 (PARTIALLY RESOLVED via `platform/feed` local nupkgs packed from the audited checkout).
- `xUnit` test conventions in the product tree: `Assert.Contains` argument order (expected-substring first), predicate-based assertions over collection position (write-through order is nondeterministic — gotcha logged after the 2026-12-27 flake).

## 4. Update log

- 2026-12-27: created from live filesystem probe + build baselines recorded during platform milestones 1–4.
