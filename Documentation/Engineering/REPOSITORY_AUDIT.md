# REPOSITORY_AUDIT.md

> Required by `AGENT.md` §4.1 (repository and build audit) and §23.2 (workspace baseline).
> Historical audit: **2026-12-27 (UTC)**. Current verification: **2026-12-28 (UTC)** at `/home/user/repo`. The current-state addendum below supersedes historical environment/repository claims.
> Evidence policy: every claim below cites the checkout path, command, or observed output. Nothing marked `EXISTS` is inferred from README text alone.

---

## 1. Cloud environment (verified)

| Item | Value |
|---|---|
| OS | Debian GNU/Linux 12 (bookworm), kernel 6.1.190+, x86_64 |
| CPU / RAM / Disk | 2 vCPU / 3.8 GiB RAM / 20 GiB free on `/` |
| Git | 2.39.5 (`git lfs` **absent**; no LFS pointers present in any checkout — verified via `git check-attr filter` = 0 hits) |
| Compilers | GCC/G++ 12.2.0; **MSVC absent**; **Clang absent**; historically CMake/Ninja absent; current CMake is `/usr/bin/cmake`, Ninja remains absent (see current addendum) |
| .NET SDK | **10.0.405** installed at `/home/user/.dotnet` via `dot.net/v1/dotnet-install.sh` (needed by DuckSoup/plugins; `net10.0` per csproj files) |
| Other | Python 3.11.18, Node v22.23.5, OpenJDK 21 (not relevant to the four repos) |

## 2. Historical foundation provenance (current export contains tracked snapshots, not independent histories)

| Repo | Remote | Branch @ commit | Files | Size | License (checkout text) |
|---|---|---|---|---|---|
| `ducksoup/` | https://github.com/ducksoup-sro/ducksoup.git | `main` @ `0919317d39cf3ebcd5fef087ed1338996a148e9d` | 956 | 5.3 MB | DBAD (`LICENSE.txt`) |
| `plugins/` | https://github.com/ducksoup-sro/plugins.git | `main` @ `c4fd1421cec368813f552788732e4be1f2f7fe3f` | 60 | 428 KB | inherits DuckSoup project docs (no separate LICENSE file — **flag for review**) |
| `sro_devkit/` | https://gitlab.com/florian0/sro_devkit.git | `devel` @ `3766fcfb85a02b03c653964bf698bfd7a7cbc6be` | 628 | 6.9 MB | DBAD (`LICENSE.txt`) |
| `vSRO-ServerAddon/` | https://github.com/JellyBitz/vSRO-ServerAddon.git | `master` @ `5474aa69f0d9812633e73c2be49fb0a71ae7ca52` | 69 | 656 KB | MIT (© 2021 Engels Quintero) |
| `research/OpenVSRO-native-intelligence/` | OpenVSRO `docs/native-intelligence` @ `47fe999f` (sparse) | — | 57 | 7.2 MB | **UNVERIFIED — reference only** |

Branch/tag fetch: all remotes fetched with `git fetch --all --tags`. Tags: ducksoup 4, vSRO-ServerAddon 6 (1.0.0.0–1.0.5.0), plugins 0, sro_devkit 0 (but ~28 feature/fix branches on GitLab). Working trees clean at audit time (`git status --porcelain` = 0 in all four).

**Commercial-redistribution note (AGENT.md §12):** DuckSoup + SRO_DevKit are DBAD ("don't be a dick" — includes clause 1b: no selling the unmodified original with no work done; clause 2: if you become rich through modifications/services, share the love). vSRO-ServerAddon is permissive MIT. **No commercial release before this legal review is completed** — recorded as an open gate, not a blocker for development work.

## 3. DuckSoup Core — build audit (BUILT ✓)

- Solution `DuckSoup.sln`: `DuckSoup` (exe), `API`, `Database`, `PacketLibrary`, `SilkroadSecurityAPI` — all `net10.0`, `LangVersion=latestmajor`, `Nullable=enable`, version `2.2.0-RELEASE`.
- Key deps: EF Core **10.0.0-preview** + SqlServer provider, `McMaster.NETCore.Plugins 2.0.0` (plugin loader), `NetCoreServer 8.0.7` (transport), `Quartz 3.14` (scheduler), `Watson 6.3.10` (webserver), `Serilog`, `JWT 11`, `Newtonsoft.Json 13`, `LanguageExt 4.4.9`.
- Baseline build (observed 2026-12-27): `dotnet build DuckSoup.sln -c Release` → **0 errors, 717 warnings**; exit 0. Warnings are mostly nullable (`CS86xx`), obsolete-API (`CS0618` on `ISession.Get*Security`), and **NU1902/NU1903: vulnerable transitive `System.Security.Cryptography.Pkcs 9.0.4`** (moderate + high advisories GHSA-2fmv-rv2c-59x7 / GHSA-846f-f764-76mx) — recorded as security follow-up.
- Runtime architecture (verified from source): `Program.cs` constructs `SettingsManager, DatabaseManager, SharedObjects, UserService, AuthService, PartyManager, ServerManager, WebserverManager, CommandManager, PluginManager, EventManager` and starts the command loop. Plugin contract `API/Plugin/IPlugin.cs`: `Name/Version/Author/ServerType`, `OnEnable()`, `OnServerStart(IAsyncServer)`, `RegisterCommands()`, `IDisposable`; commands grouped via `InternalPluginCommand` in `DuckSoup/Library/Plugins/PluginManager.cs`.
- **Version drift finding:** `plugins/*/*.csproj` reference **published NuGet** `DuckSoup.API 2.4.0-RELEASE`, `DuckSoup.Database 2.3.0-RELEASE`, `DuckSoup.PacketLibrary 2.2.2-RELEASE` — all newer than the core checkout (2.2.0). The plugins build against the NuGet feed, so local API changes require publishing or a local package override. Recorded as an integration constraint for any core extension work.
- README claims `.NET 10/C# 14` and Linux support; csproj confirms `net10.0` → README-consistent (`AGENT.md` §2.1 "actual checkout is authoritative" satisfied).

## 4. DuckSoup Plugins — build audit (BUILT ✓)

- 8 projects, all `net10.0`: AutoNotice, ClientlessLogin, DatabaseCommands, ExampleEvent, ExampleWebPlugin, IPLimit, ReplaceCaptcha, Web/WebAPI (WebApiPlugin).
- Baseline build (observed): `dotnet build plugins.sln -c Release` → **0 errors, 40 warnings**; exit 0.
- Reality check against AGENT.md §2.1 expectations: `AutoNotice` and `DatabaseCommands` are **empty stub classes** (e.g. `plugins/AutoNotice/AutoNotice.cs` = empty class) — `MISSING` implementations behind real projects; IPLimit is a real handler plugin (IP counting + disconnect on `SERVER_GATEWAY_LOGIN_RESPONSE`); ExampleWebPlugin/WebApiPlugin implement real web routes (`/api/v1/web/*` with auth, rate limiting, audit log, CORS in core DB per `Web/WebAPI/README.md`); ClientlessLogin implements a real clientless gateway/agent client; ExampleEvent implements the event lifecycle contract.

## 5. SRO_DevKit — audit (build BLOCKED in this environment)

- Framework layout: `source/libs/{JMX_Library/{BSLib,GFX/{GFX3DFunction,FM,GFXMainFrame},SROInterfaceLib},ClientNet,ClientLib,NavMesh,SimpleViewer,MathHelpers,TypeId}` + `source/DevKit_DLL` (incl. imgui tool windows + examples `IFflorian0`, `NIFKyuubi09`) + `source/support` + `source/tests`.
- Toolchain (verified from repo, not assumed): CMake ≥3.19 via `CMakePresets.json` (presets `default`, `no-imgui`); CPM downloads `dxsdk9b-minimal` (DirectX 9 headers/libs) and `imgui v1.67`; **CI (`.gitlab-ci.yml`) builds inside Docker with Wine + Visual Studio 2005** (`xvfb-run wine cmd /c helpers/ninja-build.cmd`); `cmake/DevKit.cmake` enforces static CRT (`/MD`→`/MT`) and reads MSVC env `INCLUDE`. Official getting-started docs target VS2005 explicitly.
- Code style: `.clang-format` (LLVM-based, checked in), `CONTRIBUTING.md`, `docs/code-style.md` present — must be honored before any DevKit edit (AGENT.md §11.2).
- `client-resources/` inventory (complete, 8 files): `feature/quickstart/CPSQuickStart.ini`; `feature/old_underbar/Media/interface/underbar/{ub_new_mainbar2.ddj, ub_window_02.ddj}` + `Media/res_ui/nifundermenubar.2dt`; `examples/nifkyuubi09/Media/res_ui/nifkyuubi09.2dt`; `examples/ifflorian0/Media/resinfo/{ifflorian0.txt, ginterface.txt}` + `server_dep/silkroad/textdata/textuisystem.txt`. The dedicated §21 deep audit was completed historically; seven physical deliverables exist under `docs/audit/` and `docs/architecture/`. Native build/runtime acceptance is still blocked.
- **Blocker (exact):** no Windows/MSVC/Wine/VS2005 toolchain in this Linux sandbox. Per repo docs the supported build is VS2005 ×86 targeting the original client binary; a MinGW/GCC build would violate the MSVC ABI compatibility requirement (AGENT.md §11.1 — do not fake compatibility). DevKit work continues source-level (class maps, resource workflow, style-compliant code) with build verification deferred to a compatible Windows environment.

## 6. vSRO-ServerAddon — audit (build BLOCKED in this environment)

- Three MSVC projects (`Win32` platform): `vSRO-GameServer`, `vSRO-ShardManager`, `vSRO-ClientPatch` (solution `vSRO-ServerAddon.sln`).
- Verified capabilities (from source): INI-configured memory patches (`InitPatchValues` — level caps, stall price limit, party/PK/penalty levels, job/guild/academy/alchemy params, CTF/BA event rewards, agent capacity, exploit fixes) via `AppManager::Initialize` (`vSRO-GameServer/AppManager.cpp`); **action queue** `SRO_VT_SHARD.dbo._ExeGameServer` polled by `DatabaseFetchThread` (README + `AppManager.h`); unique spawn/kill hooks (`OnUniqueSpawnMsg/OnUniqueKilledMsg`, `m_dbUniqueLog` → `SRO_VT_SHARDLOG`); ODBC via `Database/SQLConnection|SQLCommand`; ASM edition offsets documented in `README.CLIENT.md` (v1.188 addresses).
- **Blocker (exact):** MSVC/Windows required (vcxproj + x86 injection into SR_GameServer/SR_ShardManager via Stud_PE). No fake build performed.
- Security note: `_ExeGameServer` executes by char name + action id with arbitrary params; AGENT.md §2.1/§12 require auditing concurrency/idempotency and putting authorization in front of any panel-driven use.

## 7. Blockers register

| # | Blocker | Affected work | Class |
|---|---|---|---|
| B-1 | No Windows/MSVC/VS2005+Wine toolchain | SRO_DevKit, vSRO-ServerAddon builds | Environmental |
| B-2 | No live MSSQL Server / customer DBs (`SRO_VT_*`) | DB verification, migration testing | Environmental |
| B-3 | No original game client / server binaries (vSRO 1.188) | Runtime packet/client verification | Environmental |
| B-4 | Plugins consume newer published NuGet than core checkout | Local core API changes don't flow to plugins automatically | Technical/Process — PARTIALLY RESOLVED 2026-12-27: product modules (platform/src/*) restore DuckSoup.* 2.2.0-RELEASE from `platform/feed` (packed from the audited checkout); legacy plugins keep their historical pins untouched |
| B-5 | OpenVSRO archive license unverified | Any copy/redistribution from research archive | Legal |
| B-6 | DBAD license commercial-redistribution review pending | Release/packaging | Legal |
| B-7 | Vulnerable transitive dependency `System.Security.Cryptography.Pkcs 9.0.4` | DuckSoup security posture | Security |

## 8. Research inputs classification

- `research/OpenVSRO-native-intelligence/` — `REFERENCE_ONLY`; registered with full provenance in [`Documentation/Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md`](../Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md) §3.1. Used so far for: opcode cross-check (see `CLIENT_SERVER_PACKET_FLOW.md` §2) and reference DB schema (`DATABASE_AUDIT.md` §4). Never built, never copied into product code.

## 9. Next audit steps (tracked)

- [x] Deep SRO_DevKit §21 audit deliverables (`docs/audit/SRO_DEVKIT_*.md`, `docs/architecture/DEVKIT_INTEGRATION_STRATEGY.md`).
- [x] Source verification of `_ExeGameServer` polling loop (`AppManager.cpp:570–1006`), re-read 2026-12-28: 60s initial delay, SELECT of UNKNOWN results, per-row native mutation, separate result UPDATE, 100ms polling; no transactional claim/lease or duplicate-safe mutation. **Live acceptance remains B-2/B-3; do not expose this raw queue to panels.**
- [ ] NuGet audit + fix for B-7.
- [x] B-4 package flow decided: product-owned local feed (`platform/feed`, nuget.config) for product modules; legacy plugin pins left as-is (documented drift).
- [ ] Staging environment for B-1/B-2/B-3 (Windows VM spec + MSSQL + client/server binaries) — request/identify inputs.

## 10. Current checkout and executed evidence — 2026-12-28

- Repository: `/home/user/repo`; branch `arena/aec9fceaf2cf4841b8d6082f540f8f99-A`; starting HEAD and remote main `200b47df0ee31791a1bcb15d41492f9480a03a0e`. Origin `https://github.com/KitoGuard/KitoFilter.git`. No pushes in this execution.
- Remote AGENT at that commit was downloaded in full and byte-compared to the fully read local file: SHA-256 `22b6e2d19513502535e3a604bd8a23f6392d142541a09eca7ffb2d2d0040174a`, 189,821 bytes, 4,729 physical lines (4,728 newlines). Original unchanged. Evidence: `reports/evidence/2026-12-28-{origin-main,spec-sha256}.txt`.
- All four foundations are tracked source snapshots imported at `3c016a3`, pinned as in §2, **not separately cloned git histories in this export**. Tracked file counts: DuckSoup 956; plugins 60; SRO_DevKit 628; ServerAddon 65. OpenVSRO archive is absent; historical reference JSON remains evidence only and cannot be re-executed without its input.
- Current OS Debian 13 (trixie), x86_64 kernel 6.1.190+, 2 CPUs, 3.8 GiB RAM; .NET SDK 10.0.405. `cl`, `msbuild`, `wine`, `clang`, `ninja`, `sqlcmd`, `docker` absent; CMake present. Native MSVC/VC80 compatibility cannot be replaced by Linux GCC.

| Executed command (cwd relative to repo) | Result | Physical evidence |
|---|---|---|
| `dotnet test platform.slnx -c Release` (`platform`) | 25 + 49 = **74 passed**, 0 failed, 0 skipped | `reports/evidence/2026-12-28-baseline-tests.log`, `baseline-tests/*.trx` |
| `dotnet build DuckSoup.sln -c Release` (`ducksoup`) | **0 errors, 717 warnings**, exit 0 | `reports/evidence/2026-12-28-ducksoup-build.log` |
| `dotnet build plugins.sln -c Release` (`plugins`) | **0 errors, 40 warnings**, exit 0 | `reports/evidence/2026-12-28-plugins-build.log` |
| `dotnet --info` | SDK 10.0.405 verified | `reports/evidence/2026-12-28-dotnet-info.log` |

Seven secondary vendor references rechecked with exact retrieval limitations (2 full fetches, 3 original-listing search extracts, 2 partial references). Evidence: research source register §3.2.1 and `audit/vendor_recheck_2026-12-28.json`. The 196 catalog IDs remain stable.

### Correctness/security findings before new integration

1. `MigrationRunner`/`SqlServerMigrationExecutor`: each GO batch committed independently and journal writes used separate connections. Contrary to old comments, migration+journal was **not atomic**. `PlanAsync` created the journal despite a no-write claim. Existing unit tests did not cover transaction isolation. Harden before extending SQL.
2. `0001` rollback omitted `filter.AuditRecord` and removed the journal before the runner's journal deletion; it was not runnable as documented. Keep forward-script checksum immutable; repair rollback and test source coverage before staging.
3. `SettingResolver`: save implied effective; NoticeModule providers used `EffectiveValue ?? SavedValue`, consuming deferred values. Replace with independent owner-acknowledged effective state and stale-ack protection before panel controls.
4. `ActionRequestTracker.TryAuthorize` was only an external state transition, **not RBAC/authentication**; keys global/volatile; concurrent execution and configurable retry bound require fixes. Never treat it as a panel authorization boundary.
5. Existing WebApiPlugin and core JWT are substrate only: no product tenant/membership enforcement. CMP cannot issue licenses; CAP cannot mutate game players. New control contracts require real negative tests.
6. Both builds and product restore confirm B-7 (`Pkcs 9.0.4`, NU1902/NU1903). Investigate patched dependency overrides without hiding audit warnings; baseline feed hashes must not be overwritten.

The historical §§4–7/15 stop gate is satisfied at source/report level and is preserved. The above findings are correctness prerequisites in §13.2/3, not a reason to repeat completed audits. No native/live DB/client feature is promoted on source evidence.

## 11. Tested correctness/security milestone — 2026-12-28

Implementation: transaction-scoped migrations/read-only planning/rollback repair; saved/effective owner-revision acknowledgment and serialized sinks; concurrent action execution, immutable args, scoped local idempotency, configured retry bounds, executing-state snapshots; truthful notice consumption/delivery. **105 tests pass** (38 + 67); logs/TRX: `reports/evidence/milestone1-tests/` and dated log. 0002 adds only product metadata; 0001 forward unchanged. Live SQL/host/native/client acceptance still blocked.

B-7 servicing: pin `Pkcs 9.0.21` in product runtime, DuckSoup Database, and legacy plugin targets. Primary advisories verified 2026-12-28: https://github.com/advisories/GHSA-2fmv-rv2c-59x7 and https://github.com/advisories/GHSA-846f-f764-76mx. A broader audit found vulnerable EF **design-time** XML/build-tool dependencies (26 findings across two projects), which ordinary restore had not reported. Those are serviced with XML 9.0.21 and MSBuild Tasks/Utilities 17.14.28 (private assets), preserving EF/API pins; sources: https://github.com/advisories/GHSA-c399-9853-6jmj and https://github.com/advisories/GHSA-w3q9-fxm7-j8fq.

Final `dotnet list ... package --vulnerable --include-transitive --format json` reports **0 findings** in product, core and plugins (physical `*-vulnerabilities-{after,final}.json`). Existing feed archives remain historical and untouched; never redistribute old unpatched baseline output. B-7 is **mitigated for current resolved source builds**, release/clean-build recheck required, not a claim of live Windows security acceptance. Core security builds exited 0 (691 warnings on dependency rebuild; 297 on later incremental rebuild); plugins exited 0/8 warnings. Only a clean rebuild gives a comparable full warning count.

## 12. Source/control milestone — 2026-12-28

Actual source now includes control-v1.1 / libraries 0.2.0-alpha1, separate CMP/CAP hosts/UI, real loaded-module adapter, server-owned password/session/grants, durable static-SQL licensing/operations/audit, 0003 migrations, offline tooling and permission scripts. Core integration is narrow: shared product contract types + optional pre-OnEnable persistence hydration + failed plugin startup isolation + ASP.NET shared framework dependency. No game/native ABI or original data schema change; no upstream push.

Executed clean verifier: **175/175**, 0 skipped; three managed clean builds passed; all current transitive audits 0 findings. Full evidence `reports/evidence/source-verification-2026-12-28/{*-build.log,tests.log,tests/*.trx,*-vulnerabilities.json,summary.json}`. Starting dirty source state is recorded there; this verification is not a release freeze. CMake still available, native MSVC/SQL/binaries still absent. B-1/B-2/B-3/B-4 legacy/B-5/B-6 remain, B-7 mitigated in current builds but old feed/output must not ship.

No native/window/GS mutation feature is promoted. The highest independent next family is a bounded typed chat anti-flood policy (SEC-019), reusing existing client chat opcode/handler without a new native opcode or game mutation. Client asset validation/merge infrastructure can also proceed independently; PK2/client acceptance remains gated.

## 13. Executed source/packet/resource milestone — 2026-12-28

Independent source work continued, not scaffolding-only: ChatFloodModule (SEC-019 chat/global slice), current-source strict chat framing/terminal packet denial, generic CMP owner apply, independent persisted/saved/effective confirmation, bounded content-free scoped best-effort audit, offline DX9 DDS/DDJ/TextData/resinfo/hash/baseline-safe overlays. Product contracts/libraries 0.2.0-alpha2. Native source/binaries are not replaced or ABI-patched; raw GS worker queue remains unexposed. Prepared SELECT-only target WebInterface metadata inspector, not run; source/public-doc investigation partial, alternative undecided.

Final verifier target: 246 managed + 41 resource tests, three clean builds 0 errors/current transitive audits0; full physical results in `reports/evidence/milestone3-final-2026-12-28/` (SDK/status/source fingerprints/immutable0001/TRX/JSON). New platform solution includes foundation projects for current packet tests, so inherited warnings are now part of its clean build; no false comparison to the earlier product-only15-warning build. Initial fixture/resource failures remain recorded; actual legacy ub_new_mainbar2 wrapper has declared27592 vs actual27336 bytes (256 discrepancy), strict rejected/diagnostic-only and original unchanged. Browser smoke limited to real CAP SQL-blocked login at 4c61478, stopped listener.

All B-1..B-7 dispositions and next required external inputs are current in `EXECUTION_REPORT_2026-12-28.md` / `AGENT_STATUS.md`. Legal/native/SQL/customer/runtime/release gates remain open; no complete product or full feature is claimed. No upstream pushes/secret/game-data changes.
