# CODING_STANDARDS.md

Status: **IMPLEMENTED as policy** (the standards below are binding now; the product repo conventions are already exercised by code).
Required artifact: AGENT.md §15. Normative source: AGENT.md §11, §16.

## 1. Prime rule

Preserve each repository's **actual** conventions — do not force all components into modern C++ or C#, do not reformat unrelated code, do not run broad rewrites (AGENT.md §11, §16). Read the checked-out style files before editing; repository docs (e.g. a README claiming .NET 10/C# 14) are informative, **project files are authoritative**.

## 2. Per-repository constraints (verified from the checkouts)

| Repo | Style inputs found | Binding constraints |
|---|---|---|
| Original Silkroad client / legacy C++ | — | x86 ABI, struct/class layouts, vtables, calling conventions, memory ownership, lifecycle, binary compatibility; verify signatures/offsets, never infer; no STL across ABI boundaries; minimal raw assembly/patching; use the existing UI hierarchy, event dispatch, resource loader, packet interfaces (§11.1) |
| `sro_devkit/` | `.clang-format`, `CONTRIBUTING.md`, `CMakeLists.txt`, `CMakePresets.json`, Doxyfile | follow its real formatting/includes/namespaces/callbacks/memory-lifetime/UI/logging/build conventions; preserve compiler/architecture and original-client compatibility; never borrow a different fork's style files (§11.2) |
| `ducksoup/` | `.editorconfig`; `net10.0` in csprojs (verified: `API/API.csproj`, `DuckSoup/DuckSoup.csproj`) | follow checked-out TFM/C# version; cancellation, bounded queues, safe disposal, packet validation, proper async; no blocking async, uncontrolled loops, unmeasured concurrency changes; unnecessary allocations/LINQ banned in hot paths (§11.3) |
| `ducksoup/plugins/` | no style files in-tree | follow the actual plugin lifecycle/API/dependency/config/logging/DB/test patterns; independent features stay plugins; no parallel loader (§11.4) |
| `vSRO-ServerAddon/` | README/README.CLIENT (injection + action-queue usage) | C++ conventions, compiler requirements, GameServer/ShardManager lifecycle, authoritative game-thread execution; verify concurrency/retries/transactions/ownership before any SQL queue operation (§11.5) |

## 3. Cross-repository contracts (§11.6)

Language/style stay local to each repo. Versioned contracts for packet/message schemas, feature IDs, configuration, authentication, command requests/results, runtime state, error codes, plugin APIs. Separate UI models / API contracts / domain models / persistence models. Parameterized SQL, explicit transactions, migration versioning, documented ownership.

## 4. Product repo conventions (`platform/`) — exercised by existing code

- file-scoped namespaces, `sealed` types, records for immutable snapshots (`Platform.Contracts/Persistence.cs`).
- Serilog structured templates with positional placeholders (`Log.Information("[{0}] …", Name, …)` — matches DuckSoup usage).
- `internal` members + `[assembly: InternalsVisibleTo("Platform.DuckSoup.Tests")]` (`src/Platform.DuckSoup/AssemblyInfo.cs`) — note ref-assembly caveat in `AGENT_STATUS.md` gotchas.
- SQL only as static constants + pure parameterized builders (`Platform.Database/FilterDbPersistence.cs`); injection-sentinel tests prove no caller text reaches SQL text.
- Activation-mode enum members SCREAMING_CASE (`Contracts.cs`) — binding.
- Plugin contract v1: `FeatureModuleBase` template method (`OnEnable → OnInitializeContract → OnEnabled`, `OnDisposing`, idempotent `Dispose`) — `platform/README.md` "Feature-module contract (v1)".
- Git identity for product commits: `platform-agent <agent@localhost>`.

## 5. Pre-edit checklist

1. Read the target repo's style inputs (table §2). 2. Confirm TFM/toolchain from project files. 3. Plan additive changes; no unrelated reformatting. 4. For contracts: version + document, never break silently. 5. After edit: build the affected repo (or record the B-1 blocker honestly) and run the test suites (`Testing/TEST_PLAN.md`).

## 6. Update log

- 2026-12-27: created; style-input table verified by direct filesystem probe of all four checkouts on 2026-12-27.
