# AGENT.md — Commercial Silkroad Premium Filter Platform

## 1. Mission and final product

Build one cohesive, production-grade commercial Silkroad/vSRO Premium Filter platform by auditing, extending, integrating, testing, packaging, and releasing the four agreed source repositories listed below. The target compatibility baseline is **vSRO 1.188**. Verify the checked-out code, binaries, packet protocol, client resources, and database schema before relying on that baseline.

The goal is feature breadth comparable to publicly documented commercial platforms such as MaxiGuard, VSROPlus, and vSroMax, while implementing the product independently in the agreed source foundation. The objective is not to copy proprietary code, assets, or closed-source internals. Research public behavior, verify evidence, design compatible equivalents, and implement real end-to-end functionality.

The delivered product must include:

- A cohesive packet-filter/runtime foundation.
- A plugin/feature ecosystem.
- GameServer and ShardManager integration.
- Native Silkroad client integration and in-game UI.
- A product-owned Filter database integrated safely with the customer's original Silkroad databases.
- A per-customer Management Panel for server owners/operators.
- A Central Admin Panel for the product owner/operator to manage customers, licenses, packages, releases, service health, and platform operations.
- Installation, configuration, migration, asset-build, update, rollback, diagnostics, and release tooling.
- A complete native client menu, side/extra icons, windows, buttons, notifications, and required Media.pk2/TextData/DDJ assets.

This is a single integrated product, not four disconnected code samples and not a collection of superficial UI switches. Each feature must be implemented across every side it actually requires.

## 2. Non-negotiable source foundation

The following four repositories are the **actual development foundation**, not merely references:

1. **DuckSoup — Core Filter Runtime**: https://github.com/ducksoup-sro/ducksoup.git
2. **DuckSoup Plugins — Feature/Plugin Ecosystem**: https://github.com/ducksoup-sro/plugins.git
3. **SRO_DevKit — Native Client Integration**: https://gitlab.com/florian0/sro_devkit.git
4. **vSRO-ServerAddon — GameServer/ShardManager Integration**: https://github.com/JellyBitz/vSRO-ServerAddon.git

Clone or inspect the exact repositories and branches provided by the user/workspace. Record commit hashes, branch names, dirty state, submodules, and repository provenance before editing.

**OpenVSRO is not the development base and must not be modified or used as the product foundation.** Do not silently substitute OpenVSRO or another repository for any of the four agreed repositories. If an OpenVSRO checkout or archive is present, classify it as a research/reference input only unless the user explicitly changes this architecture.

Other materials—commercial-filter documentation, MaxiGuard/VSROPlus/vSroMax references, packet catalogs, DB mappings, screenshots, native-intelligence archives, PK2 tools, backups, and sample code—are research/technical references unless explicitly identified as one of the four source repositories above.

### 2.1 Repository responsibilities

**DuckSoup**
- C# packet-filter runtime for Silkroad v188.
- Packet processing/routing, sessions, handlers, security/filtering, runtime services, configuration, logging/diagnostics, and plugin loading/lifecycle.
- Inspect actual project files for target framework, language version, threading, packet pipeline, and extension contracts. The README has documented .NET 10/C# 14; the actual checkout and build environment are authoritative.
- Do not put every feature into core. Keep reusable platform primitives in core and independent systems in plugins where appropriate.

**DuckSoup Plugins**
- Existing plugin ecosystem and API examples, including the actual checked-out plugin projects such as AutoNotice, ClientlessLogin, DatabaseCommands, ExampleEvent, ExampleWebPlugin, IPLimit, ReplaceCaptcha, and Web/WebAPI where present.
- Audit plugin discovery, API contracts, lifecycle, dependencies, configuration, DB access, permissions, error handling, and compatibility.
- Extend the real plugin architecture; do not create a parallel plugin loader without a demonstrated limitation.

**SRO_DevKit**
- Native C++ client integration, original-client UI interaction, windows, menus, side icons, callbacks, client communication, and resource integration.
- Use its actual supported abstractions and build conventions. It is not permission to build an unrelated overlay or replace the native Silkroad UI.
- Audit actual framework capabilities before claiming a client feature is supported. Preserve the original client binary compatibility requirements.

**vSRO-ServerAddon**
- GameServer DLL, ShardManager DLL, client patch components, runtime actions, server configuration, gameplay/character operations, and existing SQL/action-queue integrations.
- README targets vSRO 1.188 and documents GameServer/ShardManager integration. Verify actual source and binaries.
- Audit existing mechanisms such as `SRO_VT_SHARD.dbo._ExeGameServer` if present. Reuse or improve them only after verifying ownership, concurrency, transaction behavior, execution context, and security. Do not assume SQL polling is the best final architecture.

### 2.2 Version and compatibility policy

- Target vSRO 1.188 unless the user explicitly changes the target.
- Verify client/server executable versions, architecture, compiler/runtime constraints, packet definitions, opcodes, and DB schema.
- Do not infer binary compatibility from repository names or README text alone.
- Record supported and unsupported client/server combinations in a compatibility matrix.
- Treat any mismatch as a documented blocker; never fake compatibility.

## 3. Product architecture and customer separation

Design the platform as one product with clearly separated responsibilities and trust boundaries.

### 3.1 Runtime and integration layer

- DuckSoup owns packet-filter runtime responsibilities.
- DuckSoup Plugins own independently deployable feature modules where appropriate.
- vSRO-ServerAddon owns authoritative GameServer/ShardManager operations that require server-side execution.
- SRO_DevKit owns native client integration and UI interactions.
- Shared contracts connect these parts: packet/message schemas, feature IDs, config schemas, command requests/results, runtime state, authentication, versioning, and error semantics.

Do not merge all repositories into one codebase or force a common language/style. Build explicit, versioned integration contracts.

### 3.2 Product-owned Filter database and original game databases

Create and maintain a product-owned Filter database for product configuration, customer/server registration as appropriate, feature state, schedules, audit records, runtime status, plugin metadata, licensing references, and other product-owned data.

Integrate safely with the customer's original game databases. At minimum inspect actual presence and usage of:
- `SRO_VT_ACCOUNT`
- `SRO_VT_SHARD`
- `SRO_VT_LOG` (optional/installation-dependent)

Never assume database names, schemas, or objects. Discover actual connection strings, database names, schemas, tables, procedures, functions, triggers, jobs, constraints, and permissions from source/configuration and the live or supplied database. Preserve original game data. Prefer additive, versioned migrations and document rollback.

Keep product-owned tables separate from original game tables unless a verified integration requirement justifies a narrowly scoped change. Do not modify original data destructively. Never execute arbitrary SQL from the client or expose raw database access to an untrusted UI.

### 3.3 Per-customer Management Panel

The customer Management Panel is the operational control plane for one customer's Silkroad installation. It must expose every implemented feature that genuinely needs customer/operator configuration or monitoring, including:
- Feature/system enablement and configuration.
- Effective runtime state versus saved/pending state.
- Server, filter, plugin, GameServer, and ShardManager health.
- Event, scheduler, trigger, and automation management.
- Player/account/character administration through authorized backend operations.
- Item/gold/silk/title/level and other supported live commands.
- Notices, logs, audit, analytics, alerts, and diagnostics.
- Permissions, operator roles, and action history.
- Media.pk2/TextData/DDJ/client asset deployment status where relevant.

A control must invoke a real backend operation. Do not add fake toggles, dummy charts, placeholder pages, or optimistic success messages.

### 3.4 Central Admin Panel

The product owner/operator requires a separate Central Admin Panel for multi-customer product operations:
- Customer and installation registration.
- License issuance, activation, renewal, expiry, revocation, and entitlement management.
- Product packages, feature tiers, and entitlement mapping.
- Release/version/channel management and update rollout.
- Installation and runtime health across customers, subject to access controls.
- License/device binding and secure validation where supported.
- Support diagnostics and customer-authorized troubleshooting.
- Central audit, operator RBAC, and sensitive-action approval.

Do not confuse the Central Admin Panel with a customer's Management Panel. Define tenant boundaries and prevent one customer from accessing another customer's data or runtime.

### 3.5 Existing SMC and external admin tools

The existing native Silkroad SMC is not automatically the product's primary Management Panel. Inspect it for operational compatibility and behavior only. Do not replace, delete, fork, embed, or depend on it unless the user explicitly authorizes that change. The new product Management Panel and Central Admin Panel must have their own documented architecture and supported workflows.

External projects such as `silkroad-smc` or VSRO admin utilities are references only unless separately approved. Do not silently make them runtime dependencies or copy code/assets without license review.

## 4. Mandatory audit before implementation

Do not begin feature implementation until the source and architecture audit is complete. Do not start coding before understanding all four repositories.

### 4.1 Repository and build audit

For each repository:
- Inspect the complete folder/file tree, submodules, project/solution files, build scripts, CI, tests, docs, examples, generated files, and licenses.
- Read repository-specific instructions and style guides.
- Record branch, commit hash, local modifications, compiler/SDK, target framework, architecture, dependencies, and build order.
- Identify executable/DLL outputs, expected host processes, deployment locations, runtime prerequisites, and service lifecycle.
- Build the untouched baseline where possible and record actual output and failures.
- Do not overwrite or discard user changes.

### 4.2 Server/runtime audit

Trace packet receive/parse/validate/dispatch/send paths, session lifecycle, threading model, queues, timeouts, reconnects, plugin lifecycle, command dispatch, configuration reload, logging, and shutdown. Identify hot paths and performance constraints.

### 4.3 Native client audit

Inspect the actual original `sro_client` integration points available through SRO_DevKit. Identify existing UI hierarchy, controls, callbacks, input routing, window ownership/lifetime, resource loading, packet communication, localization, and binary constraints. Record what is supported, partial, missing, or unknown. Do not confuse a DevKit example with a complete production UI feature.

### 4.4 Database audit

Inventory all actual customer game DBs and the product Filter DB. Include tables, columns, types, PK/FK, indexes, constraints, views, procedures, functions, triggers, jobs, permissions, and source-code call sites. Inspect backups and scripts if live DB access is unavailable. Clearly distinguish verified schema from assumptions.

### 4.5 Packet/protocol audit

Map existing opcodes, structures, serialization conventions, packet direction, session validation, and client/server/filter routing. Check opcode collisions and compatibility before proposing extensions. Document authentication, replay protection, authorization, rate limiting, payload validation, and error responses.

### 4.6 Assets and client data audit

Inspect available Media.pk2 and other relevant PK2 archives, TextData, DDJ, interface resources, icons, localization, and existing asset-generation tools. Identify existing reusable assets and exact missing assets. Do not claim a client feature complete without its required client-side resources and packet integration.

### 4.7 Commercial feature research audit

Research MaxiGuard, VSROPlus, vSroMax/VSROMAX, and other credible commercial references. Treat official documentation as stronger evidence than forum claims or screenshots. Separate integrated gameplay filters from security-only hosted services. Do not copy proprietary code or assets. Preserve source URLs and confidence labels.

## 5. Evidence and feature-status rules

For each candidate feature, record evidence across every relevant layer:
- DuckSoup Core.
- DuckSoup Plugin.
- GameServer Addon.
- ShardManager Addon.
- Native client/SRO_DevKit.
- Packet protocol.
- Original game DB.
- Product Filter DB.
- Stored procedures/triggers/jobs.
- Media.pk2/TextData/DDJ.
- Customer Management Panel.
- Central Admin Panel (if product-owner control is required).
- Scheduler, logging, analytics, permissions, installer/updater, and tests.

Use these evidence states:
- `EXISTS`: verified in the checked-out source/schema/assets and traced to a working path.
- `PARTIAL`: some implementation exists but gaps remain.
- `MISSING`: required work does not exist.
- `NOT_REQUIRED`: genuinely unnecessary, with technical justification.
- `UNKNOWN`: evidence unavailable; never treat as implemented.
- `BLOCKED`: required input/toolchain/access is missing.

Every `EXISTS` or `PARTIAL` claim must cite exact repository, file, symbol, SQL object, packet, resource, or test evidence. A comment, TODO, mock, UI control, table name, marketing claim, or declaration without a functioning path is not proof.

## 6. Mandatory Feature Catalog — complete before feature coding

Build a normalized, deduplicated catalog of all credible commercial-filter features and relevant capabilities already present in the four repositories. Target broad coverage (typically 150–250+ independently testable feature candidates where evidence supports that breadth), but never inflate the count with invented or duplicate features.

Every row must include:
- Stable Feature ID and normalized name.
- Domain/category and user-visible behavior.
- Commercial reference(s), exact evidence URL, confidence, and date checked.
- Current status in each of the four repositories.
- Required server/filter/client/DB/packet/asset/panel sides.
- Exact files, symbols, SQL objects, and protocol dependencies.
- Feature dependencies and shared infrastructure.
- Security/authorization and failure behavior.
- Runtime activation classification.
- Tests and acceptance evidence.
- Priority, complexity, implementation status, and blockers.

Use stable prefixes such as `SEC-`, `NET-`, `RULE-`, `JOB-`, `SOC-`, `ITEM-`, `EVT-`, `PLAYER-`, `CLIENT-`, `ADMIN-`, `AUTO-`, `DATA-`, and `DIAG-`. Never reuse an ID.

## 7. Mandatory Dependency Matrices — complete before feature coding

Create a Feature Dependency Matrix covering at least:
- DuckSoup Core.
- DuckSoup Plugins.
- SRO_DevKit/native client.
- GameServer Addon.
- ShardManager Addon.
- Original game DB.
- Product Filter DB.
- Stored procedures.
- Triggers.
- Packets.
- Native client UI.
- Media.pk2.
- TextData.
- DDJ.
- Customer Management Panel.
- Central Admin Panel.
- API/control contracts.
- SignalR/realtime transport if selected and justified.
- Scheduler/automation.
- Analytics/logging.
- Permissions/audit.
- Installer/updater.
- Tests.

Use `E` (verified existing), `P` (partial), `N` (new work), `—` (not required with reason), `?` (unknown), and `B` (blocked). Cite evidence for every `E`/`P`.

Also create:
1. Feature dependency graph.
2. Shared infrastructure matrix.
3. Build/runtime dependency matrix.
4. DevKit capability matrix.
5. Packet and message-flow matrix.
6. Database object dependency matrix.
7. Client UI/resource matrix.
8. Customer/Central Panel screen-to-feature matrix.

**Stop gate:** no feature implementation until the repository audit, DB/packet/client/assets audit, Feature Catalog, matrices, feasibility review, migration/rollback plan, and build/test plan are complete. Continue into actual implementation after the gate; do not stop at reports.

## 8. Mandatory native Main Menu, Extra Icons and player UI

The native in-game UI is a first-class deliverable, not an optional enhancement.

Research the documented MaxiGuard Main Menu and Extra Icons behavior. The product must support a configurable native menu and side/extra icons through the agreed SRO_DevKit/native client integration, with actual server/filter communication where required.

Investigate and implement, where supported:
- Main Menu layout, categories, entries, ordering, visibility, and state.
- Extra/side icons with normal, focus/hover, and pressed visuals.
- Custom DDJ icon assets and resource mappings.
- Buttons opening a native in-game window.
- Buttons opening a validated website URL through a safe client action.
- Buttons invoking authenticated server-side operations.
- Buttons invoking predefined, allowlisted SQL-backed actions through trusted backend services.
- Visibility conditions: level, world, region, event, character state, entitlement, and permissions.
- Localization, TextData, tooltips, shortcuts, and notification behavior.
- Management Panel configuration and deployment/version status.

A SQL Action button must never execute arbitrary SQL from the client. The client sends an authenticated action identifier and validated arguments. The backend resolves an allowlisted operation, checks authorization and target state, executes parameterized SQL or an authoritative GameServer action as appropriate, and records an audit event.

Trace every action end-to-end:
`Native Client UI → Client Action/Packet → DuckSoup or Authenticated Backend → GameServer/ShardManager (when authoritative game mutation is required) → Database (when required) → Result/Notification → Native Client UI`.

Do not implement a decorative button without its real handler and result path. Test opening/closing, focus, mouse input, repeated clicks, resource loading, window lifetime, disconnects, and malformed/unauthorized requests. A side icon click must not close or crash the client.

## 9. Mandatory VSROPlus Web Interface research

Before inventing a new Web Interface mechanism, investigate the documented VSROPlus integration through:
- Game Guides.
- `_RefGameGuides`.
- `_RefWebInterface`.

Inspect the actual target schema and client behavior. Determine table structures, relationships, identifiers, URL representation, registration/display behavior, client handling, TextData/resource requirements, and compatibility with vSRO 1.188.

If the original mechanism is suitable, reuse it through a controlled and versioned integration. If it is insufficient, document the exact limitation and design an alternative only after the investigation. Never execute arbitrary scripts, expose arbitrary SQL, or trust an unrestricted client-provided URL.

## 10. Runtime configuration and truthful activation behavior

A saved setting is not proof that a running component applied it. The Management Panel must distinguish persisted configuration from effective runtime state.

Every setting must declare one verified activation mode:
- `IMMEDIATE` — acknowledged by the active runtime.
- `NEXT_OPERATION` — applied on the next relevant operation.
- `NEXT_TELEPORT` — applied after teleport.
- `NEXT_LOGIN` — applied on next login.
- `CLIENT_RESTART` — client restart required.
- `CLIENT_UPDATE` — client binary/assets update required.
- `FILTER_RESTART` — filter restart required.
- `GAMESERVER_RESTART` — GameServer restart required.
- `SHARDMANAGER_RESTART` — ShardManager restart required.
- `DATABASE_MIGRATION` — migration required.
- `INFRASTRUCTURE_CHANGE` — external infrastructure change required.
- `UNSUPPORTED` — cannot currently be applied safely.

For each setting record owner, persistence, runtime consumer, refresh/acknowledgement mechanism, active-session impact, activation mode, rollback, and verification evidence. Show saved value, effective value, pending state, required action, last apply result, and timestamp. Never report success just because SQL save succeeded. Do not promise live toggling when restart or another boundary is required.

## 11. Coding style — preserve each repository's actual conventions

Do not force all components into modern C++ or C#. The original Silkroad client ABI, SRO_DevKit, DuckSoup, DuckSoup Plugins, and vSRO-ServerAddon have different constraints. Read the actual checked-out style files before editing and preserve each repository's style independently.

### 11.1 Original Silkroad client / legacy C++ constraints

- Preserve x86 ABI, structure/class layouts, vtables, calling conventions, memory ownership, lifecycle, and binary compatibility.
- Verify actual signatures and offsets; do not infer them.
- Follow surrounding source naming and class conventions.
- Avoid unsupported modern C++ features and incompatible runtime types across ABI boundaries.
- Do not pass STL objects across binary boundaries unless proven safe.
- Avoid unnecessary raw assembly, arbitrary memory patching, and undocumented hooks.
- Use the existing native UI hierarchy, event dispatch, resource loader, and packet interfaces.

### 11.2 SRO_DevKit

Before edits, read the actual checked-out `.clang-format`, `.editorconfig` if present, `CONTRIBUTING.md`, `docs/code-style.md`, CMake files/options, and examples. Follow its real formatting, include order, namespaces, class organization, callbacks, memory/lifetime, UI, logging, and build conventions. Preserve required compiler/architecture and original-client compatibility. Do not rely on a different fork's style files.

### 11.3 DuckSoup

Read `.editorconfig`, `.sln`, `.csproj`, `Directory.Build.props/targets` if present, README, handlers, sessions, plugin contracts, configuration, logging, async patterns, analyzers, and tests. Follow the actual checked-out target framework and C# version (README currently documents .NET 10/C# 14, but project files are authoritative). Use cancellation, bounded queues, safe disposal, packet validation, and proper async patterns. Avoid blocking async, uncontrolled loops, unnecessary allocations/LINQ in hot paths, and unmeasured concurrency changes.

### 11.4 DuckSoup Plugins

Follow the actual plugin lifecycle, API, dependency, configuration, logging, DB access, compatibility, and test patterns. Keep independent features in plugins when architecturally appropriate; do not pollute core or create a parallel loader.

### 11.5 vSRO-ServerAddon

Read its C++ conventions, project files, compiler requirements, build scripts, GameServer/ShardManager lifecycle, action dispatch, DB access, and runtime constraints. Preserve binary compatibility and authoritative game-thread execution. Do not assume a SQL queue operation is safe without verifying concurrency, retries, transaction semantics, and in-game object ownership.

### 11.6 Cross-repository contracts

Keep language/style local to each repository. Define versioned contracts for packet/message schemas, feature IDs, configuration, authentication, command requests/results, runtime state, error codes, and plugin APIs. Separate UI models, API contracts, domain models, and persistence models. Use parameterized SQL, explicit transactions, migration versioning, and documented ownership. Avoid unrelated reformatting and broad rewrites.

## 12. Security, data integrity and operational safety

- Server-authoritative validation for all game mutations.
- Strong authentication and granular RBAC for customer and central administration.
- Tenant isolation between customers.
- Secrets must not be hard-coded or logged.
- Validate packets, payloads, session state, permissions, target state, and rate limits.
- Use parameterized SQL and least-privilege DB accounts.
- Prevent duplicate item/currency/reward delivery with idempotency keys and transactional records.
- Use audit logs for administrative and sensitive actions.
- Protect queues from unbounded growth; implement backpressure, retry policy, dead-letter/error state, and shutdown behavior.
- Avoid direct database mutations that bypass authoritative GameServer logic for live character/world state.
- Do not modify live databases or player data during audit. Use backups/staging/test DBs for migration tests.
- Review licensing for all four repositories and every bundled dependency before commercial redistribution. In particular, verify the actual license text in each checkout; do not assume a repository's license from a web summary. No commercial release until legal compatibility is reviewed.

## 13. Implementation roadmap

After the audit and matrix gate, implement in dependency order:

1. Baseline build and compatibility validation for all four repositories.
2. Shared contracts, feature registry, configuration, authentication, RBAC, tenant model, logging/audit, and diagnostics.
3. Product Filter DB schema and safe migration framework.
4. DuckSoup core integration and plugin lifecycle extensions.
5. GameServer/ShardManager authoritative action and runtime services.
6. Native client/DevKit integration, menu, extra icons, windows, packet flows, TextData/DDJ/Media.pk2 asset pipeline.
7. Customer Management Panel and Central Admin Panel, each with real backend integration and role boundaries.
8. Commercial feature families in dependency order; complete every required side of each feature.
9. Installer, updater, release packaging, compatibility checks, rollback, and operator documentation.
10. Security, load, failure, regression, clean-build, and release verification.

Do not stop after architecture or dashboard scaffolding. Continue through real feature implementation, tests, packaging, and release unless blocked by a missing external input or an explicit approval gate.

## 14. Testing and Definition of Done

Every feature needs appropriate unit, integration, database, packet, client UI, permission, negative, retry/idempotency, disconnect/restart, concurrency, load, and regression tests.

A feature is complete only when:
1. Its requirement and evidence are documented.
2. Every required repository/component is implemented.
3. Every `NOT_REQUIRED` layer has a technical reason.
4. Client UI/assets/packets exist where required.
5. DB migrations are safe, versioned, tested, and reversible.
6. Server-side authorization and validation are enforced.
7. Runtime activation is verified and accurately reported.
8. Customer Panel controls perform real operations.
9. Central Admin controls only product-owner/customer/license/release functions and respect tenant isolation.
10. Tests pass and evidence is recorded.
11. Installation/update/rollback are documented and tested.
12. No placeholder, mock, TODO, fake response, or unimplemented branch is being represented as complete.

Use statuses `RESEARCH`, `DESIGNED`, `READY`, `IN_PROGRESS`, `IMPLEMENTED`, `TESTED`, `BLOCKED`. `IMPLEMENTED` means all required code paths exist; `TESTED` means acceptance evidence passes.

## 15. Required project reports and physical artifacts

Save reports inside the project; do not only display them in chat. Update existing documents rather than creating duplicate trees. At minimum maintain:

- `Documentation/Research/COMMERCIAL_FILTER_FEATURE_COMPARISON.md`
- `Documentation/Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md`
- `Documentation/Research/FEATURE_COVERAGE_GAP_ANALYSIS.md`
- `Documentation/Architecture/PRODUCT_ARCHITECTURE.md`
- `Documentation/Architecture/FEATURE_SIDE_DEPENDENCY_MATRIX.md`
- `Documentation/Architecture/CLIENT_SERVER_PACKET_FLOW.md`
- `Documentation/Architecture/NATIVE_CLIENT_UI_ARCHITECTURE.md`
- `Documentation/Architecture/WEB_INTERFACE_INTEGRATION.md`
- `Documentation/Architecture/RUNTIME_CONFIGURATION_ACTIVATION.md`
- `Documentation/Architecture/CUSTOMER_AND_CENTRAL_PANEL_BOUNDARIES.md`
- `Documentation/Engineering/REPOSITORY_AUDIT.md`
- `Documentation/Engineering/CODING_STANDARDS.md`
- `Documentation/Engineering/REPOSITORY_STYLE_AUDIT.md`
- `Documentation/Engineering/SILKROAD_NATIVE_COMPATIBILITY_RULES.md`
- `Documentation/Engineering/SRO_DEVKIT_EXTENSION_RULES.md`
- `Documentation/Engineering/DUCKSOUP_EXTENSION_RULES.md`
- `Documentation/Engineering/DUCKSOUP_PLUGIN_DEVELOPMENT_RULES.md`
- `Documentation/Engineering/SERVER_ADDON_DEVELOPMENT_RULES.md`
- `Documentation/Database/DATABASE_AUDIT.md`
- `Documentation/Database/DATABASE_MIGRATIONS.md`
- `Documentation/Testing/TEST_PLAN.md`
- `Documentation/Release/INSTALLER_UPDATER_ROLLBACK.md`
- `Documentation/Release/RELEASE_CHECKLIST.md`

Include exact source paths, symbols, SQL object names, packet IDs, asset IDs, commit hashes, build logs, and test results. Never invent evidence.

## 16. Final agent operating rules

- The four repositories in Section 2 are the only agreed source foundation.
- OpenVSRO is not the product base.
- vSRO 1.188 is the target baseline; verify actual binaries and schemas.
- Finish audits, Feature Catalog, and Dependency Matrices before feature coding.
- Implement each feature end-to-end across every required side.
- Native menu, extra icons, DDJ, TextData, and Media.pk2 are first-class deliverables.
- Study VSROPlus Game Guides / `_RefGameGuides` / `_RefWebInterface` before inventing a Web Interface alternative.
- Distinguish saved configuration from effective runtime state and report activation requirements honestly.
- Preserve each repository's own coding style and ABI/runtime constraints.
- Build, test, package, document, and verify release artifacts.
- Never claim success for a build, test, runtime action, DB migration, or feature unless it was actually executed and observed.
- Do not silently skip blockers; record them and continue with independent work.
- Prefer fewer complete, stable, tested features over many superficial or fake features.

---

# 15. Expanded public commercial feature inventory (research baseline: 2026-12-22)

## 15.1 Scope, completeness, and evidence rules

This appendix expands the commercial feature discovery scope from the three initial references to the broader publicly discoverable vSRO filter and management market. It is a **research baseline and candidate inventory**, not proof that every advertised feature is real, stable, maintained, included in every license tier, or present in the current four-repository product checkout.

The objective is to discover and normalize every publicly documented or credibly advertised feature that can be found, then map it onto the four-repository product architecture defined above. Do not claim to know closed-source internals. A marketing page, forum sale post, screenshot, video, source-code sale description, or customer report is evidence of a public claim or observed behavior only. It is not implementation proof for the product and does not establish quality, security, or current availability.

### Product classes

1. **Integrated vSRO filters / gameplay platforms:** MaxiGuard, VSROPlus, vSroMax/VSROMAX, X9 Filter Guard, Umbrella Guard, wFilter v3, and other documented paid filter packages. These may combine packet/security features, GameServer extensions, client-side features, game rules, events, and an administration interface.
2. **Legacy or availability-uncertain filter packages:** older vSRO GUI/Filter/GS Addon offers, older source-code bundles, and products whose seller states they are no longer maintained or rented. Use them as historical feature references only unless current support is independently verified.
3. **Security-only / hosted packet-filter services:** SROFort, ProjectHax/Hyperfilter, SROProt, and similar services. These focus on network filtering, packet validation, DDoS mitigation, proxying, and connection controls. They must be assessed separately from integrated gameplay platforms. The the product implementation target remains native and must not depend on an external filter service.
4. **Unverified, cracked, redistributed, or unclear-origin packages:** do not install, reuse, or treat these as legitimate commercial product references. They may be mentioned only to explain why a claim was excluded; never download or integrate pirated code or assets.

### Confidence labels for this appendix

- `VENDOR_DOCUMENTED`: listed in an official vendor feature page or product documentation.
- `VENDOR_CLAIM`: stated by a vendor in its own sales/announcement post, but not independently demonstrated in the available evidence.
- `COMMUNITY_LISTING`: listed by a third-party seller or community marketplace post; seller claims remain unverified.
- `HISTORICAL`: old listing or retired/unsupported product; useful for feature discovery, not proof of current availability.
- `SECURITY_SERVICE`: external/hosted infrastructure capability, not a complete native gameplay feature.
- `UNVERIFIED`: insufficient trustworthy evidence or ambiguous product identity.

For every resulting Feature Catalog row, preserve the exact product reference and assign a confidence level. If a feature is advertised by multiple vendors, create one normalized feature with multiple product references rather than duplicating it. Keep vendor-specific variants as subfeatures only when their behavior differs materially.

## 15.2 Commercial products and evidence register

| Product / reference | Class | Public evidence status | Scope notes |
|---|---|---|---|
| MaxiGuard | Integrated filter/platform | `VENDOR_DOCUMENTED` | Public feature documentation describes 62 named feature areas, multiple rule pages, a large configuration surface, and SQL trigger integration. Vendor claims such as 300+ settings, 35 settings pages, and 60 SQL triggers are vendor-published totals; do not treat them as a verified per-feature inventory until every page/setting/trigger is enumerated. |
| VSROPlus / VSROPlus Guard | Integrated filter/platform | `VENDOR_DOCUMENTED` plus older marketplace listing | Official features/help material describes player UI, security, gameplay restrictions, SQL hooks, events, and management tools. The marketplace post is supplementary historical evidence, not a second independent product. |
| vSroMax / VSROMAX | Integrated filter/platform | `VENDOR_CLAIM` | Public listing explicitly targets vSRO 1.188 and describes protection, a Manager, live custom scrolls, jobs, events, player features, and client improvements. Verify the seller's current release and supported files before relying on it. |
| X9 Filter Guard | Integrated filter/platform | `VENDOR_CLAIM` / `COMMUNITY_LISTING` | Public site and sale thread describe a desktop control panel, security, events, shops, rankings, live configuration, player utilities, and game/server configuration. Independently validate each capability. |
| Umbrella Guard | Integrated filter/platform | `COMMUNITY_LISTING` | Public sales listing advertises vSRO 1.188, lifetime licensing, protection, management, automation, macro/bot, auto-login, and 30 named event types. Treat the event list as seller claims. |
| wFilter v3 | Integrated filter, legacy | `HISTORICAL` / `COMMUNITY_LISTING` | An October 2024 source-code sale post lists vSRO 1.188, C#/.NET 8 filter, C++ GameServer library, and C++ client library. The seller explicitly said it was no longer maintained or rented and was used by existing lifetime-license customers. |
| Venom7x vSRO GUI & Filter & GS Addon | Integrated filter, legacy | `HISTORICAL` / `COMMUNITY_LISTING` | A July 2021 sale post lists GUI features, proxy filter, GameServer addon, PC/IP limits, opcode blocking, flood protection, automatic events, and live delivery. Do not assume current availability or support. |
| 2025 vSRO full-source bundle listing | Source bundle, unclear exact product identity | `COMMUNITY_LISTING` | Seller advertised full macro bot, pet filter, auto alchemy/login, instant actions, player UI, live chest, DPS, second slot, guild logs, and old TriJob. It may bundle multiple components; do not treat it as a distinct maintained filter vendor without verifying ownership and exact code provenance. |
| SROFort | Hosted security service | `SECURITY_SERVICE` | Public website describes hosted Gateway/Agent/Download filtering, packet validation, flood/connection controls, and monitoring; the public site has also described the service as testing/early access. It is not a native the product gameplay platform and conflicts with the no-external-filter requirement if adopted as a dependency. |
| ProjectHax / Hyperfilter | Hosted or remote network filtering reference | `SECURITY_SERVICE` / `HISTORICAL` | Older community references describe proxying, opcode controls, IP/HWID and connection limits, handshake controls, and DDoS mitigation. Current service availability and exact product ownership require verification. |
| SROProt | Packet-filter reference | `HISTORICAL` | Older public listing describes a gateway packet filter, extra password encryption, bot detection, custom text encoding, logging, multiple server endpoints, exchange/logout delays, and safe-region controls. Not evidence of current commercial support. |

## 15.3 MaxiGuard — public feature inventory

Primary reference: MaxiGuard official documentation and settings pages. The public documentation groups features under Events & PvP, Interface, Rankings & Stats, Quality of Life, Gameplay Rules, Items & Economy, Chat & Community, and Server Tools. Use its pages as the starting point for a page-by-page, setting-by-setting audit.

### A. Events and PvP

- Capture the Flag (CTF) support, registration, event controls, rewards, notices, and event-specific rules.
- Battle Arena (BA) support, registration, event controls, rewards, notices, and event-specific rules.
- Fortress War administration helpers and counters.
- Event registration interface and event schedule/calendar.
- Event zones with configurable solo, team, party, guild, and union modes.
- PvP areas and event privacy controls.
- Kill counters and event timers.
- Magic POP controls.
- Custom event rules by world/region, including event-specific item, skill, party, pet, and connection limits.

### B. Interface and player presentation

- Title Manager and custom titles.
- Icon Manager and custom character icons.
- Achievements interface.
- Attendance calendar.
- Character Chest supporting item delivery while online or offline, subject to the actual package behavior.
- In-game browser.
- Main menu and additional menu icons/actions.
- Custom charts.
- Additional/second quick-slot bar.
- Combat HUD extras, including monster HP percentage, unique target information, AFK bubbles, and item comparison.
- Oldschool/classic presentation options, including EXP bar, login screen, alchemy presentation, tooltips, sidebars, and capes where supported.
- Changelog window.
- Grant Name window/management.
- Account lock / PIN protection.
- Custom menu entries, web/social links, and configured actions.

### C. Rankings and statistics

- Dynamic ranking with configurable unique, job, honor, and custom ranking tabs.
- Unique history, recent kills, active uniques, kill timestamps, and killer names.
- DPS meter and live party/player damage statistics.
- Unique notices and points.
- Custom counters for players, guilds, job kills, and other configured statistics.
- Custom ranking sources and sorting, where backed by real data.

### D. Quality-of-life systems

- Auto Potion for character and pet HP/MP and supported status cures.
- Pick Filter / pet pickup filtering.
- Inventory and storage auto-sort.
- Auto stat and auto skill allocation.
- Live switchers for supported model, glow, gender, and item refresh options.
- Client options such as extended/unlimited zoom, client title, English text, and configurable chat restrictions.
- Item comparison.
- Item linking in chat.
- Tooltip adjustments and price formatting.
- Additional quickbar support.

### E. Gameplay rules and restrictions

- Character level cap and mastery caps, including separate Chinese and European mastery rules where supported.
- Job level and other progression caps.
- Unique-fight rules by level gap, STR/INT build, race, and job.
- Job rules and job-mode restrictions.
- Region and item restrictions.
- Cooldown rules for actions and items.
- Combat and battlefield restrictions.
- NPC and monster settings.
- PvP mode settings.
- Party restrictions.
- Pet restrictions.
- PK restrictions.
- Premium restrictions.
- Reverse/return restrictions.
- Resurrection restrictions.
- Trace restrictions.
- Berserk restrictions.
- Stall, exchange, and teleport restrictions.
- Per-world/per-region rule lists, including block lists, allow-only lists, job-mode rules, and event-specific exceptions.

### F. Items and economy

- Alchemy controls, plus caps, Devil Spirit plus caps, Astral fallback/effect rules, advanced elixir controls, material restrictions, and custom rates where supported.
- Stall and exchange limits, including commonly advertised 500B stall and 4B exchange limits; verify numeric ranges against the actual target database and game build.
- Stall Network and job-mode stall policies.
- Battlefield/combat restrictions for stalls and exchanges.
- Silk-per-hour rewards with configured conditions.
- Item/server-file limits such as plus, durability, blue, and NPC-related caps.
- Trade protection CAPTCHA for sensitive goods operations.
- NPC/monster controls and extension hooks for purchase, sale, or NPC interaction flows.
- Item and reward operations must be mapped to real inventory/currency persistence and transactional safeguards.

### G. Chat and community

- Colored global chat and supported global-message variants.
- Chat color customization and message styling.
- Item links in chat.
- Clickable URL or web links where supported.
- Global/chat level requirements and cooldowns.
- Abusive-word filtering and configurable text restrictions.
- Discord Rich Presence and community/social links.
- Mute, block, and anti-flood behavior where supported.

### H. Server tools and automation

- Conditional rules / if-this-then-that configuration.
- SQL triggers, SQL commands, and trigger queues.
- Login and server-list presentation settings, such as server name, capacity, image/code, and beta/login messaging.
- GM tools, including auto-invisible behavior, inspection mode, exemptions, and console command restrictions.
- IP and connection limits, including IP/PC/HWID controls, region limits, trusted or blocked addresses, and network exceptions.
- Scheduler and event automation.
- Runtime configuration reload where specifically supported; distinguish immediate changes from restart-required settings.
- Structured logs for logins, globals, unique activity, player actions, and administrative activity where supported.

### I. Additional MaxiGuard settings/behavior families to enumerate from documentation

The agent must open every available settings page and enumerate each setting rather than stopping at the category summary. Public documentation describes, among other things:

- Auto potion and pet recovery thresholds/behavior.
- Attendance/calendar stamp rules and per-character/per-day restrictions.
- Unique history details, including optional location/DPS extensions.
- DPS details such as per-unique/player/party damage, critical/ignore counts, heart damage, and proximity constraints.
- Job restrictions for trace, exchange, reverse, resurrection, zerk, suit equip, trade-goods buying/selling, NPC thief spawns, trade pets, job death/logout penalties, job EXP, job level loss, alias behavior, and job IP/HWID rules.
- GM inspection/invisibility/console exemptions and command limits.
- Server caps for character level, mastery, job level, number of characters per account, China-only creation, and other character progression constraints.
- Region/world restrictions for skills, items, pets, party actions, teleport, trace, PK, berserk, premium, reverse, resurrection, stalls, exchange, and battlefield actions.
- Unique combat restrictions by level difference, build, race, and job.
- Cooldowns for chat, global chat, exchange, stall, friend requests, teleport, reverse, resurrection, pets, exit/restart, and job-specific variants.
- IP/PC/HWID limits, net-cafe/shared-network exceptions, per-region limits, allowed/blocked IP lists, and per-IP/PC dungeon entry limits.
- Alchemy plus caps, instant alchemy options, Astral fallback, SOX/Immortal requirements, permanent materials, advanced-elixir restrictions, dismantle/element/stone rules, socket rules, material allow-lists, and custom rates.
- Stall/exchange creation, modification, and closure hooks; market rules; job-mode and battlefield policies.
- Combat restrictions for exit, teleport, stall, exchange, Avatar/Devil switching, and item/gold drops in selected zones.
- Main-menu branding and extra icons, including level/world restrictions and action bindings.
- Trade CAPTCHA and its result hook.
- Target-following cooldown and target restrictions by party/guild/union/event world.
- Trigger families for character load, startup, monster kills, NPC buy/sell, stall lifecycle, login, trade goods, item/skill actions, fortress registration, unique spawn/kill, event registration/cancellation, party matching, global messages, dungeon stones, titles, CTF/BA, alchemy success/failure, character kill/revive, reverse, custom actions, chat commands, job EXP/join/leave/suit, teleport, region changes, skill leveling, and attendance requests.

Do not copy SQL procedure names from a vendor's documentation into the original Silkroad game database. Treat them as behavior/event-hook examples; inspect the original database and source before designing native equivalents.

## 15.4 VSROPlus / VSROPlus Guard — public feature inventory

Primary references: official VSROPlus Features page and Help Center, plus an older public Guard v3 marketplace listing. The official material describes the following feature families.

### A. Security and anti-abuse

- Anti-DDoS and network flood mitigation claims.
- Exploit protection and spam/flood mitigation.
- Bot detection claims; algorithm and coverage must be verified independently.
- PC/HWID connection limits.
- IP limits, IP bans, custom IP limits, SOCKS4/SOCKS5 detection/blocking, and GM IP allow-lists.
- GM PC allow-lists and PC bans/custom PC limits.
- Opcode blacklists and opcode-specific cooldowns.
- Configurable protection and logs for security/error events.
- Session/account protection, including account lock/PIN.

### B. Account and player services

- Account lock with a secondary PIN/password for protecting account content from another PC/session.
- Player command/service interfaces.
- Character self-service features and character status displays where supported.
- Reverse return scroll to move to party members or configured/saved locations.
- Player preference/settings services.

### C. Player UI and visual customization

- Upcoming event schedules and event calendar.
- AFK bubbles.
- Character icons and custom main menu/icons.
- Colored globals and configurable notice channels/notification box.
- Static and per-character dynamic title colors.
- Live character-name color changes.
- Custom titles and title-related scroll/purchase behavior.
- Custom guild-name colors and event/winner-based guild presentation where supported.
- Chat colors.
- Custom counters for top players/guilds and job kill categories.
- Item comparison using ALT-hover.
- Pet filter.
- Chat item linking using CTRL-click.
- Tooltip resizing.
- Price separators/colors and item/name color adjustments.
- Social icon redirects and web/social links.
- Custom action buttons/menu entries that invoke authorized server-side procedures.
- In-game browser where supported.

### D. Progression and player reward systems

- Permanent buffs, including configured/default/new-skill buffs where the product supports them.
- Dynamic ranking.
- Title storage/management.
- Points UI with daily/weekly limits for configured unique/job/honor points.
- Achievements.
- Daily calendar/attendance with continuous-day or cumulative-day requirements.
- Quest delivery triggers and per-PC daily limits.
- Event registration and claim/reward flows.

### E. Item and economy operations

- Live item chest/delivery.
- Instant/live item, gold, silk, title, level, skill-point, buff, EXP, weather, and related administrative delivery actions where listed by the vendor.
- Item and currency operations with transaction/duplicate prevention.
- Stall Network.
- Item and gold/silk administrative controls.
- Custom action execution through configured server-side procedures.

### F. Job system

- Job PC/HWID limits.
- Configurable job level.
- Job leave penalties.
- Reverse/return restrictions in and near towns.
- Trader goods drop restrictions.
- Guild name/job-mode presentation.
- Job berserk cooldown.
- Disable exchange, stall, trace, skill/mastery upgrades, and growth-pet ride in job mode when configured.
- Equip/unequip and job-suit triggers.
- Prevent job suit equip under configured punishment/character states.
- Buy/sell goods triggers.
- Job join/leave triggers.
- Hunter trace restrictions and cross-job-mode trace protection.

### G. Unique systems

- STR/INT unique restrictions.
- Custom unique spawn/death messages.
- Unique history and live alive/recent-kill lists, including killer names.
- Target effects on the unique target/character.
- Top-damage counter (including configurable top-N display).
- Unique spawn/death triggers.

### H. Guild, union, academy, and Fortress War

- Guild leave penalties.
- Guild member limits by guild level.
- Union guild-count caps.
- Union chat limits.
- Grant-name editing permissions for members.
- Disable or configure guild points from donation and monster kills.
- Fortress War registration requirements (guild level/member limits).
- Kill/death counters by union, guild, and player.
- Guild heart-damage counters and rankings.
- Academy establishment, invite, join, leave, ban, level, gold, and player-count rules.
- Academy invitation request triggers and configurable invite-level ranges.

### I. Item, skill, teleport, and world/region restrictions

- Custom item cooldowns, unbreakable cooldowns, persistent cooldowns across relog, overlapping/grouped cooldowns, and PC-wide cooldowns.
- Job-specific item cooldowns and item restrictions by combat/safezone/job state.
- Item use restrictions by world/region and event.
- Skill cooldowns, job cooldowns, overlap restrictions, unbreakable cooldowns, and skill restrictions by job/world/region.
- STR/INT validation and mastery/skill upgrade restrictions during job mode.
- Maximum mastery per mastery tree and separate Chinese mastery cap.
- Teleport restrictions by race, job, world, combat state, and cooldown; configured server-side procedure hooks may approve/deny.
- Per-region toggles for items, skills, party/party master, revive, resurrection, stall, exchange, trace, berserk, pets, growth pets, pet pickup, Fortress return, chat, PvP, item/gold drops, AFK disconnect, revive delay, PvP cap equip delay, names, camera angle, and resurrection destination/type.
- Job and combat-specific restrictions for teleport/reverse/trace and other actions.

### J. Miscellaneous world/game rules

- PK minimum level and item-drop minimum level.
- Party formation persistence/behavior when full.
- Growth-pet ride restrictions while berserk.
- GameServer startup triggers.
- Global message and login logging.
- Party monster spawn-rate controls and required party size.
- Character creation policy, including China-only creation and server-side rejection of unsupported race creation where applicable.
- Greenbook/character progression restrictions and original-client presentation switches.
- Configurable character/pet/party caps and classic/old-style UI options.
- Global mute duration and bad-word filtering toggles.
- Online-player and party tables/views.
- Zerk cooldown and job cooldown.
- Trace restrictions by level/job/PvP state.
- Exchange/stall restrictions by level, cooldown, job, PvP, and combat state.
- Exit/restart cooldown and combat restrictions; restart button restrictions.
- GM visibility settings.

### K. Automated events

- CTF and BA reward rules and win/lose/draw triggers.
- Event registration UI.
- Timed uniques and timed notices.
- Linked schedules with sequenced server-side commands.
- Trivia.
- Lucky Party Number.
- Kill the GM.
- Hide & Seek.
- Search & Destroy.
- Alchemy event.
- Last Man Standing.
- Survival Arena FFA with top-player and self-rank counters.
- PvP Matching 1v1 with configurable daily entry limits and timers.
- CTF/BA integration triggers and flag-pickup anti-cheat checks.

### L. Administration panel and operator tools

- Live item/gold/silk delivery.
- Live character teleport/revive and supported state changes.
- Spawn/remove monsters.
- Live titles and character-name colors.
- Scheduled events and staged notices.
- Online-player view and player logs.
- Administrative command/action execution with permissions and audit history.

## 15.5 vSroMax / VSROMAX — public feature inventory

Primary reference: public vSroMax product listing for vSRO 1.188. Treat this as a seller-published product scope, not independent technical verification. The listing presents a single Manager for protection, configuration, events, gameplay systems, and client features.

### A. Network and server protection

- Protect GatewayServer, DownloadServer, and AgentServer through public filtered listeners.
- Proxy redirection so client-visible service routes remain behind the filter.
- Hide backend service addresses from direct public exposure.
- Validate packet opcodes, packet size/structure, and allowed message types.
- Reject malformed, unexpected, or disallowed traffic.
- Block unwanted opcodes and add limits/cooldowns to sensitive requests.
- Exploit-pattern protection for supported request patterns.
- Per-connection packet-per-second and byte-per-second limits.
- Connection attempt rate limits per IP and time window.
- Simultaneous connection caps per IP and per listener.
- Temporary runtime IP bans.
- Optional Windows Firewall escalation for confirmed abusive addresses.
- IP whitelist and trusted operator bypasses.
- Multi-filter deployment/configuration support.

### B. IP, HWID, and bot controls

- Global IP and HWID limits.
- Separate HWID/IP limits by world/region.
- Exceptions for selected characters, trusted IPs/HWIDs, shared networks, and internet cafés.
- Bot/plugin restrictions by job mode, events, and Fortress War.
- Supported phBot/automation restrictions where explicitly configured; do not assume universal bot detection.

### C. Manager and administration

- Primary and secondary configuration pages.
- Network/proxy settings and database settings.
- Rewards, world restrictions, gameplay rules, and activity records.
- Event and scheduler management.
- World/region settings.
- Centralized item, skill, guild, party, job, and PvP rules.
- Client feature controls.
- Live configuration toggles and runtime changes where supported.
- Logs, action records, and system status.

### D. Game rules, character, and world controls

- Character level and mastery caps.
- Inventory, storage, and pet slot limits.
- World entry requirements.
- Teleport restrictions by time, world, region, or job/activity.
- Return/reverse, resurrection, and transport restrictions.
- Move-to-party restrictions.
- World/region/event-specific rule sets.
- Hide names and related player presentation.
- Remove selected buffs on world entry.
- Monster attack and interaction restrictions.
- Per-action delays and cooldowns.
- Fellow Pet restrictions.
- Configurable/infinite Berserk behavior in selected worlds.

### E. Items, skills, alchemy, and live custom scrolls

- Global and per-world item disable lists.
- Global and per-world skill disable lists.
- Conditional item/skill usage based on character state, equipment, job, activity, or world.
- Custom elixir and powder rates.
- Grant/configure magic options.
- Item chest.
- Equipment and job-suit rules.
- Old-school alchemy mode.
- Static/custom tooltip options.
- Auto Alchemy and Auto State Stone.
- Improved reinforcement/result messages and critical/ignore display.
- Per-item maximum plus values.
- Extra blue options from supported tickets.
- Live custom scrolls to switch avatar/job-suit/flag/Devil/Angel appearance or gender where the exact model/data mapping supports it.
- Scrolls to change item race (China/Europe), job-suit race/type, job type (Thief/Hunter/Trader), and armor type (Heavy/Light/Garment).
- Character race/model scaling changes where supported.
- Advanced-elixir upgrade/removal and blue/max-durability reset options.
- Flag blue upgrade/configuration.
- Scroll configuration with minimum plus, exchange/consumption, item display refresh, and persistence.
- Restrictions on scroll use during job mode; target/equipped-item validation; consume only after successful validation; persistence through relog/restart/transfer claims.
- Include the related SQL/data/text/icon/model/media resources in feature evidence, not just the server handler.

### F. Party, guild, Fortress, and social systems

- Party creation, join, and matching requirements.
- Party member information and role display.
- Party master appointment and controls.
- Party ping and party data logger.
- Move-to-party restrictions.
- Party unique information.
- Guild creation and membership restrictions/limits.
- Guild penalties and membership rules.
- Fortress registration requirements, rewards, history, kill counters, and guard-spawn fixes.
- Live party membership/leader/job-state data table or equivalent integration for external websites, only if verified in source/schema.

### G. Job system

- Job creation and level requirements.
- Alias requirements and alias changes.
- Job-suit equip/unequip rules.
- Trade limits and trade-goods restrictions.
- Transport, trade pets, and pet rules.
- Route-based gold rewards.
- Job-party gold rates.
- Drop goods on logout or specified illegal actions.
- Death, logout, and violation penalties.
- Movement restrictions and job/non-job relationships.
- Old TriJob mode.
- Job EXP gain/loss and job-level loss.
- Same-job attack rules.
- Job ranking corrections/controls.
- Alias change gold costs.
- Job-suit type scroll and teleport confirmation.

### H. PK, PvP, duel, and combat systems

- PK attack and penalty rules.
- PK drops and maximum PK points.
- PK movement restrictions.
- Automatic PvP worlds/regions.
- PvP monsters.
- Per-world/per-region PvP policies.
- Duel arenas with separate match, buff, skill, and item rules.
- Daily same-opponent limits.
- Rating, win/loss/draw, streak, and reward tracking.
- Interrupted-duel recovery.

### I. Event catalog advertised by vSroMax

- Defend Tower.
- Defend Castle.
- Survival LMS (Last Man Standing).
- Survival FFA.
- Madness Solo.
- Madness 4 Teams.
- Unique Slayer STR.
- Unique Slayer INT.
- Styria Clash.
- Battle Royale.
- Auto Caravan.
- Capture the Flag.
- Battle Arena.
- Roc Event.
- Roc killer-only drop ownership and FFA drop modes.
- Bone Roc script/event.
- Custom event registration and configuration.
- Event level/equipment/party/job requirements.
- Event world/region and exit positions.
- Event teleport/return rules.
- Configurable rewards and notices.
- Scheduled automatic events and temporary scheduled monsters.
- Client event schedule and registration window.
- CTF flag-pickup and revive-timing corrections.

### J. Attendance, battle pass, and unique monitoring

- Monthly attendance calendar.
- One-character-per-day check-in.
- Milestone rewards with configurable item, quantity, and day count.
- Duplicate-claim prevention.
- Normal and premium Battle Pass tracks.
- Battle Pass XP per level and per-character progress.
- Custom unique spawns by world/region/schedule.
- Live unique enable/disable controls and duplicate-spawn prevention.
- Unique notices, history, and location display.
- Unique target UI and drop preview.
- Unique kill logs.
- Live player/party damage information, critical/ignore stats, final damage results, and party records.
- Rare-drop notices with player, item, seal, plus, monster, minimum degree, unique-only option, custom wording, and localized item/monster names.

### K. Chat, stall, market, and currency

- Chat rules, item links, timestamps, emoji, and global colors.
- Protected global colors and anti-flood handling.
- Mute and personal blocking.
- Custom server/event/gameplay notices.
- Stall restrictions and Offline Stall.
- Classic Stall Network and Silk-priced stalls.
- Silk-per-hour while eligible stalls are open.
- Custom item/currency/market prices and market labels/colors.
- Lucky Spin with configurable reward pool and ticket currency.
- Item exchange interfaces and race exchanger.
- Old Item Mall flow.
- Price separators/colors.
- Trade-goods CAPTCHA.

### L. Client and utility features

- Secondary account password / character lock.
- Achievements and title manager.
- Character and party information panels.
- Event schedule and unique/damage information.
- Inventory extension (including multi-page inventory where supported).
- Pet inventory extension and safe item transfer.
- Pet/inventory/storage/guild-storage/stall sorting and best-slot placement.
- Target equipment view and item comparison.
- Account-bound and character-bound item support.
- Second skillbar.
- Party icons and role indicators.
- Monster HP percentage.
- Auto skill/mastery/stat systems.
- Auto vigor and potion automation.
- Macro/party automation where advertised; do not treat it as a safe or native requirement without a separate security review.
- Pick Filter.
- Magic POP automation.
- Fireworks and custom action buttons.
- Rare-item color/drop/pick presentation.
- Name/title colors and icons.
- Alternative login and level screens.
- Web rankings.
- Customizable login/loading screens or scenes, including Classic and named city-themed presentations where actually included.

### M. Built-in macro/bot and operational claims

- Character/pet potion automation.
- Auto-hunt, auto-party, auto-alchemy, and auto-login claims.
- Client automation and convenience features.
- Performance/optimizer claims.
- Crash dump/exception diagnostics, stack traces, packet/operation context, and GameServer/ShardManager crash coverage where actually shipped.
- Configuration validation, stale-state cleanup, multi-GameServer synchronization, duplicate-action prevention, bounded DB operations, rate limiting, and persistent return/duel recovery claims.

These macro/bot and auto-login features are listed for completeness of market research only. They are not automatically approved for implementation. Determine policy, security, game integrity, compatibility, and abuse implications before deciding whether to implement, limit, or explicitly exclude them.

## 15.6 X9 Filter Guard — public feature inventory

Primary references: public X9 Filter site and a June 2026 sales thread. Treat as vendor/community claims. The site describes an Avalonia desktop panel, real-time configuration editing, and numerous player/game systems.

### A. Security and protection

- DDoS/network flood protection claims.
- IP filtering and connection/rate limits.
- IP whitelist and blacklist.
- Handshake/session validation claims.
- Packet whitelist/blacklist and packet-size/behavior checks where supported.
- Gateway, Agent, and Download service protection claims.
- VM detection and bot-policy controls (verify exact behavior and false-positive risks).
- Ban management, including PC-limit bans and DDoS/IP bans.
- Guard/authentication configuration.

### B. Admin/control panel

- Desktop Avalonia GUI.
- 30+ configuration tabs claim; enumerate actual tabs/pages and individual settings.
- Live enable/disable or reload controls.
- JSON-backed configuration and auto-save claims.
- Bulk database editing, search/filter, validation, and path auto-detection claims.
- Event management and scheduling.
- Shop, ranking, security, server, and player-system configuration.
- Logs for achievements, colors, character lock, group chat, drop logs, and related systems.
- Ban switcher and operational status screens.
- Multi-language panel support.

### C. Events and rewards

- Survival Event.
- GM Killer Event.
- Survival rewards.
- Achievements.
- Lucky Wheel.
- Player Chest.
- Daily Reward.
- Global Prize.
- Event schedule/notifications.

### D. Shop, currency, and rankings

- Dynamic Shop.
- Custom title, title color, icon, and name-tag sales/configuration.
- X9 NPC Shop.
- Bank Shop / coin exchange.
- Unique ranking.
- PvP ranking.
- Honor ranking.
- Market and currency operations as shown in the product preview.

### E. Server settings and automation

- Connection settings.
- Server name and server configuration.
- Limits and delays.
- PC limits.
- Bot deletion/handling controls.
- Silk-per-hour.
- GUI settings.
- Teleport settings.
- Fortress, job, and guild ranking settings.
- Discord RPC.
- Logger.

### F. Player-facing/client features advertised

- Title Manager.
- Unique Status.
- Achievements.
- Short Name / name tags.
- Character Title and custom title.
- Character Lock.
- Ranking and Event Times.
- Grant Name.
- Main menu / custom icons for Panel, MarketShop, Event, Teleport, Player Box, Streaming, Game Asset, and Chest where present.
- Custom sound notifications.
- Item tooltip changes.
- Chat item linking.
- Auto sort.
- Character/pet HP/MP automation.
- Party/player teleport, town teleport, saved-location teleport, or other special teleport actions as shown in product material.
- Group Chat and MarketShop controls if included in the selected build.
- Character View, Monster Log, Lucky Wheel, Player Chest, DPS Monster, Daily Reward, Notify System, full ranking control, Achievements/Quests, Honor Buffer, PvP Killer Rank, Guild War/Rewards, NPC Shop Upgrade, Chat/MarketShop, Group Chat Room, Drop Logs, PIN/forgotten-PIN recovery, title/guild color customization, icon/name tags, title buyer, custom title, streamer settings, Macro Bot, server optimizer, live feature controls, Bank Exchange Coin, and language panel — all as listed in the vendor/community sale material; independently verify which items ship in the actual version.

## 15.7 Umbrella Guard — public feature inventory

Primary reference: public ElitePVPers sales listing advertising vSRO 1.188 and a lifetime license. This is a `COMMUNITY_LISTING`; it is not independent proof of working implementation. The listing says the product includes protection, automation, management, events, macro/bot, and auto-login.

### A. Event list advertised (30 named events)

1. Retype.
2. Trivia.
3. Lucky Staller.
4. Alchemy Event.
5. First Type.
6. Longest Online.
7. Math Event.
8. Lottery.
9. Lucky Party Number.
10. Unique Event.
11. Boss Job Event.
12. XSMB.
13. Drunk Event.
14. Battle Royale.
15. Defend The Tower.
16. Defend Tower Job.
17. Rules Of Survival.
18. Guild Survival.
19. Team Survival.
20. Job Survival.
21. Unique Matching.
22. Madness.
23. Timer Only.
24. Perennial.
25. Styria.
26. Last Man Standing.
27. Last Team Standing.
28. Cataclysm.
29. Tai Xiu.
30. Hide And Seek.

### B. Other advertised systems

- Automatic event scheduling and execution.
- Real-time event results/statistics.
- Event rewards through Silk, items, gold, honor, or configured reward types.
- Built-in macro/bot tools.
- Auto login.
- Protection/anti-abuse features (specific packet and security controls must be independently enumerated before assigning a detailed claim).
- Server management/control tools.
- Player utility systems.
- Automation and configuration convenience.
- Additional feature previews may be posted on official social channels; locate and date-stamp them during the audit instead of assuming undocumented features.

## 15.8 wFilter v3 — historical/maintenance-uncertain feature inventory

Primary reference: October 2024 source-code sale post for vSRO 1.188. The seller said the filter was no longer maintained or rented and was only used by existing lifetime-license customers. Preserve this historical status.

### A. Login and server control

- Custom server name.
- Maximum online-player setting.
- Fake-player count.
- CAPTCHA enable/disable.
- Clientless-client allow/block.
- Excluded-account bypass for selected limits.

### B. Delays and cooldowns

- Global chat.
- Reverse return scroll.
- Resurrection scroll.
- Stall.
- Exchange.
- Berserk.
- Restart/logout.

### C. In-game limits

- Maximum item plus.
- Maximum Devil plus.
- Maximum guild members.
- Maximum guilds in a union.
- Minimum Arena and CTF registration levels.
- Minimum level for global chat, Reverse, Stall, and Resurrection.

### D. Job controls

- Disable Reverse.
- Disable Resurrection.
- Disable Berserk.
- Disable Trace.
- Disable Premium Return and Premium Reverse scrolls.
- Disable pet ride.

### E. Academy and Fortress controls

- Academy create/invite/join/ban/leave enable/disable.
- Fortress restrictions for Resurrection, Berserk, Trace, pet ride, and selected scroll item IDs.

### F. PC/IP and region controls

- Maximum connections per IP and Hardware ID.
- Separate HWID limits for Battle Arena, CTF, Job Mode, Fortress War, and selected regions.
- Block players by HWID or IP.
- Scheduled teleport availability windows.
- Job-specific teleport permissions for Thief/Hunter/Trader.
- Block skills globally or in Job Mode, Fortress War, Forgotten World, Battle Arena, and CTF.
- Region-based blocks for Berserk, Reverse, Party, Skills, and scrolls.

### G. Economy, UI, and extra rules

- Silk-per-hour toggle, minimum level, reward interval, and amount.
- Seven named global color variants.
- Disable stall outside town.
- Disable item drops in town.
- Disable alchemy.
- Disable Berserk while riding Fellow Pet.
- Bad-word blocking.
- Disable scrolls outside town.
- Automatic cape by region.
- Disable Exchange, Stall, Restart, and Exit by region.
- GM login IP allow-list.
- Enable/disable selected GM console commands (example: make-item command).
- Title Manager, Unique Status, Event Times, Grant Name Changer, Custom Title, global item linking.
- Region-configurable kill counters.
- Character name/title/notice colors.
- Custom character icons, AFK bubbles, item comparison, Discord RPC, unique target, website/Facebook/Discord buttons.

### H. GameServer integration and live operations

- Character level cap.
- Pet level cap.
- Chinese and European mastery caps.
- Selected GameServer crash-fix toggle and quest-raised message toggle.
- Instant damage, item, gold, teleport, skill points, EXP, character reload, PvP state, stat points, Hwan level, monster spawn near player or at coordinates, buff, and Berserk operations.
- CTF kill/win reward configuration.
- Battle Arena rewards with different win/loss handling for job/guild/party/random modes.
- Maximum grab-pet inventory size.
- Astral stone minimum item level and post-Astral item-level configuration.
- Hide character name/title/guild in custom regions.
- Enable/disable job NPC spawns.
- PK minimum level.

## 15.9 Legacy Venom7x GUI / Filter / GameServer Addon

Primary reference: July 2021 community sales post. `HISTORICAL` only.

- Grant Name without requiring the Guild Master (GameServer addon).
- Title Manager listing earned titles and enabling selection; live changes visible to other players with GameServer support.
- Character Lock using a four-digit password to protect character items.
- Unique History with active and killed uniques, time and killer.
- Event Schedule and Changelog windows.
- Job and Honor rankings; Unique ranking was described as incomplete in the listing.
- Character name color and title color changes.
- Fortress War kill counters.
- Survival Arena kill counters.
- Hide character names, pet names, and titles in configured regions.
- Automatic PvP status by region.
- Seven colored global-message variants.
- DPS meter for unique damage.
- ALT item comparison.
- Filter features: SR_Proxy infrastructure, region-adjustable PC limits, item PC limit, IP limit, opcode blocking, flood protection, Agent/Download/Gateway proxy forwarding, region-specific pet/Berserk/scroll/skill blocks, bot restrictions by Job/Fortress, teleport blocking, and automatic multiple events (listing says they may need organization).
- GameServer addon live actions: item, SP, title, PvP state, skill, stat, gold, and name-hiding changes; grant-name bypass; DPS meter.

## 15.10 Additional vSRO source-bundle feature claims (not a single verified product)

A 2025 community source-sale listing advertises a bundle containing multiple components. Treat each item as a candidate feature claim and do not infer that all came from one filter vendor or that the source code is legitimate/current.

- Full macro bot.
- Pet Filter.
- Auto Alchemy.
- Auto Login.
- Basic filter functions.
- Live/instant gold, skill, EXP, and item operations.
- Emoji chat.
- Character lock.
- Icons drawn on the map.
- Auto-sort inventory, storage, and pet inventory.
- Best-slot effect/placement.
- Registration window at login.
- Party member details from party matching.
- Other-player information GUI.
- Party-matching icons for Trader/Hunter roles.
- Expanded tooltips and gold separators.
- Assign party master.
- Monster-level display.
- Inventory pickup/organization helpers.
- Reverse to party members.
- Animated loading screen.
- Trader star display.
- Auto Magic POP.
- Four-page inventory.
- Live DPS meter.
- Main menu combining killer animation, auto stats/skills, character rank, daily reward, event schedule, title manager, market, and unique log.
- Live chest.
- Chat item linking.
- Silk-priced stall.
- Blocking controls for party, party matching, and friend requests.
- Job-mode title display.
- Custom/VIP icons, custom names/titles, and custom name/title colors.
- E-PIN code.
- Integrated second slot.
- Custom Grant Name.
- Jackpot.
- Auto equipment icon.
- Guild logs.
- Macro-use indicator on character.
- Old TriJob integration.

## 15.11 Security-only / hosted packet-filter references

These are useful to discover security requirements but are **not** substitutes for the requested native four-repository implementation.

### A. SROFort

Publicly described features include:

- Hosted Gateway/Agent/Download filtering before the GameServer.
- Public listener and backend route separation.
- Packet opcode, size, structure, and rate validation.
- Packet/byte flood mitigation.
- Per-IP connection and rate limits.
- Behavior/automation detection claims.
- Live traffic, player, block, and rule monitoring.
- Dashboard reasons for dropped, rate-limited, or disconnected traffic.
- Remote routing/hosting and subscription plans.

Classify as external network infrastructure. Do not integrate or depend on it under this project's native-only restrictions. Extract only the security behaviors that can be implemented and tested inside the available four-repository architecture.

### B. ProjectHax / Hyperfilter

Public/legacy references include:

- Hosted proxy/DDoS protection.
- Hidden backend server addresses.
- Handshake completion/timeout gating.
- Opcode allow/deny controls.
- Exchange/stall delays.
- Agent/handshake/backend timeouts.
- Packet forwarding to remote analysis services.
- Login CAPTCHA-related controls.
- Packets-per-second disconnect thresholds.
- IP/HWID/connection-rate limits and region allow-lists.

Current availability, product identity, and supported configurations must be checked. Remote packet forwarding and hosted dependencies are not allowed as implementation shortcuts.

### C. SROProt (legacy)

Older public material describes:

- Gateway packet-filter architecture.
- Additional password encryption.
- Bot detection.
- Custom in-game text encoding.
- Text-file logging with notification/warning/error levels.
- Multiple Download/Gateway/Agent endpoints and single-machine deployment.
- Exchange cooldown and safe-region restrictions.
- Logout cooldown.

Use only as historical security requirements; verify protocol relevance and current threat models before designing an implementation.

## 15.12 Consolidated normalized feature families (master discovery checklist)

The following is the cross-vendor deduplicated checklist. The Feature Catalog must split each family into independently testable features and subfeatures; do not keep these as one vague umbrella row.

### SEC — security, account safety, and anti-abuse

- Packet framing/length validation.
- Opcode allow-list/deny-list and opcode-specific rate/cooldown rules.
- Malformed, unexpected, duplicate, replayed, or out-of-state request rejection.
- Per-connection packet-rate, byte-rate, and request-rate limits.
- Per-IP connection count, connection burst, and temporary ban controls.
- Per-HWID/PC/account limits, including exceptions for trusted users and shared networks.
- World/region/event/job-specific connection limits.
- Gateway/Download/Agent service exposure and route validation.
- Handshake/session validation and timeout behavior.
- Exploit prevention for item movement, trade, skill use, movement, teleport, and state transitions.
- Bot/automation detection or policy enforcement, with false-positive analysis.
- Clientless client allow/block policy.
- VM/proxy/SOCKS detection only where technically reliable and legally/operationally acceptable.
- IP/HWID bans, allow-lists, trusted operator exceptions, and automatic escalation policy.
- GM login IP/PC restrictions and GM command authorization.
- Account lock, secondary PIN/password, recovery, and audit trail.
- Trade-goods CAPTCHA and duplicate-safe validation.
- Anti-flood for chat, global chat, login, event registration, and gameplay requests.
- Suspicious activity logging, alerts, and operator review workflow.

### RULE — gameplay configuration and restrictions

- Character, pet, job, and mastery caps.
- Account character-count and character-creation restrictions.
- Item plus, Devil plus, durability, blue, option, and inventory limits.
- Party, guild, union, academy, and Fortress membership/level constraints.
- Item and skill restrictions by world, region, event, job, PvP mode, combat state, and equipment state.
- Cooldowns by action, item, skill, job, world, region, event, and PC.
- Cooldown persistence across relog/restart where explicitly required.
- Overlapping/grouped cooldown semantics.
- Teleport/Reverse/Return/Trace restrictions and schedule windows.
- Resurrection/revive restrictions, delays, destination modes, and penalties.
- Berserk and pet ride restrictions.
- Stall/exchange restrictions by location, combat state, job, level, and cooldown.
- Exit/restart restrictions during combat, events, or protected zones.
- PK/PvP/duel restrictions, points, drops, penalties, and ranking.
- NPC, monster, spawn, attack, drop, and interaction controls.
- Buff removal, camera, name visibility, and region presentation rules.
- Premium, item mall, Avatar/Devil, and special item behavior controls.

### JOB — job/trade systems

- Job mode configuration and TriJob support where compatible.
- Job type and suit validation.
- Job creation and level requirements.
- Job EXP gain/loss and job level caps.
- Join/leave penalties, death/logout penalties, and violation penalties.
- Job PC/IP/HWID limits.
- Trader goods, purchase/sale, pickup, drop, and transport-pet validation.
- Job route rewards, party reward multipliers, and gold/EXP controls.
- Job NPC/thief spawn rules.
- Job-vs-job and job-vs-non-job attack/PvP rules.
- Job-specific teleport, trace, reverse, resurrection, stall, exchange, Berserk, skill, and suit restrictions.
- Alias/grant-name rules and job presentation.
- Job rankings, kill/death counters, and event integration.

### SOCIAL — party, guild, union, academy, and Fortress

- Party create/join/matching filters, level ranges, job/race/team restrictions, and event privacy.
- Party master appointment and permissions.
- Party member data, pings, roles, and logs.
- Party leave, autoleave, invitation, and matching protections.
- Guild create/join/leave, member caps, level requirements, and penalties.
- Union guild caps and chat restrictions.
- Grant Name editing and authorization.
- Academy create/invite/join/leave/ban controls, level/gold requirements, mentor/student limits, and invite windows.
- Fortress registration, requirements, rewards, kill/death counters, heart damage, and history.
- Guild war, guild survival, and guild ranking integrations.

### ITEM — items, alchemy, inventory, and economy

- Item grant/delivery/chest and claim workflows.
- Gold/Silk/coin/token transfer and reward operations.
- Item creation/editing, item identity/race/degree/plus/blue/durability validation.
- Duplicate prevention, transaction integrity, and idempotency.
- Stall, exchange, offline stall, stall network, Silk stall, and marketplace.
- Item mall, NPC shop, Bank Shop, race exchanger, dynamic shop, and market price controls.
- Silk-per-hour and time/activity eligibility.
- Lucky Spin/Wheel, Jackpot, Magic POP, and ticket/reward pools.
- Auto Alchemy, custom alchemy rates, Astral/Immortal rules, materials, elixirs, stones, sockets, and upgrade caps.
- Live custom scrolls for gender/race/job/armor/appearance/flag/item options, only when data/media/client support is proven.
- Inventory/storage/pet/guild storage sorting and expansion.
- Pet inventory transfer and pickup filtering.
- Best-slot placement and equipment management.
- Item binding to account/character.
- Item comparison and tooltip display.
- Trade CAPTCHA, anti-duplication, and purchase/sale event hooks.

### EVT — event and scheduler systems

- Event framework, registration, waiting room, check-in, participant validation, and cancellation.
- Schedule/recurrence/timezone support and event chaining.
- Timed unique/monster spawning and cleanup.
- Reward distribution and claim validation.
- CTF, BA, Fortress, Survival LMS/FFA, Team/Guild/Job Survival, Battle Royale, Defend Tower/Castle, Madness, Styria, Unique Slayer, Unique Matching, Auto Caravan, Roc/Bone Roc, Hide & Seek, Search & Destroy, Kill the GM, GM Killer, Trivia, Retype, Lucky Staller, Alchemy, First Type, Longest Online, Math, Lottery, Lucky Party Number, Unique Event, Boss Job, XSMB, Drunk Event, Cataclysm, Perennial, Timer Only, Last Team Standing, Tai Xiu, and other publicly advertised formats.
- Event privacy and world/region restrictions.
- Event-specific equipment, level, job, party, guild, union, and PC/HWID constraints.
- Event kill counters, leaderboards, rewards, notices, and audit history.
- Event registration/player-facing UI and client notification.

Do not implement gambling-like mechanics or paid random reward systems without a separate legal, fairness, and abuse review. Preserve names in the inventory as market discoveries only.

### PLAYER — native player services and UI

- Native main menu, side icons, custom icons, and action buttons.
- Event schedule, event registration, and upcoming event notifications.
- Character/account lock and PIN/recovery flow.
- Title manager, custom titles, title colors, name colors, guild colors, name tags, and Grant Name.
- Achievement system and reward claims.
- Daily/weekly/monthly attendance and daily rewards.
- Battle Pass progression and rewards.
- Character chest/live item chest and claim UI.
- Dynamic ranking, unique history, unique status, unique target, and DPS meter.
- Character, party, guild, and other-player information panels.
- Player commands and custom server actions with authorization.
- In-game browser/web links only if native client architecture supports a safe implementation.
- Notifications, custom notices, changelog, and message center.
- Character preferences and self-service operations.
- Chat item linking, emoji, timestamps, colors, mute/block, and anti-flood.

### CLIENT — client usability and presentation

- Auto Potion/HP/MP and supported cures.
- Pet potion and pet pickup filters.
- Auto stat/skill/mastery controls.
- Auto equipment and auto state changes, including equipment profiles/actions triggered by an icon, login, or teleport where the source product advertises the behavior.
- Auto alchemy and Magic POP automation (separate game-integrity review required).
- Macro/bot and auto-hunt features (not automatically approved; separate policy/security review required).
- Inventory pages, pet inventory, extended tooltips, auto-sort, best-slot effects, and additional quickbar.
- Item comparison, monster HP display, unique target UI, party role icons, and DPS visuals.
- AFK bubbles and macro indicators.
- Chat item linking, emoji, colored globals, custom sounds, and readable price formatting.
- Custom login/loading screens and supported client presentation modes.
- Map icons, name/title visibility, icons, and supported visual switchers.

Every player-facing item above must use native `sro_client` architecture, native resources, and compatible packet flow. Use the agreed SRO_DevKit native client integration where required; do not substitute an external overlay or unrelated injection framework.

### ADMIN — administration, live controls, and auditing

- Feature/system overview with real runtime state.
- Per-feature enable/disable with dependency checks and safe apply/reload behavior.
- Config pages, validation, versioning, rollback, and change previews.
- Event/scheduler CRUD and live event controls.
- Online player/session monitoring.
- Account/character inspection and permitted self-service actions.
- Authorized notices, GM commands, teleport/revive, spawn/remove monster, and other admin actions.
- Item/currency grant and correction with dual-control/confirmation where appropriate.
- Operator roles, permission scopes, session handling, and sensitive-action confirmation.
- Structured action audit logs.
- Security logs, error logs, player/gameplay logs, and historical reports.
- Server health, subsystem status, metrics, alerts, and crash diagnostics.
- Multi-server / multi-GameServer awareness where supported by current architecture.

### AUTO / DATA — triggers, scheduler, analytics, and observability

- Scheduled commands, recurring tasks, chained actions, and event automation.
- Conditional/if-this-then-that rules with bounded, validated execution.
- Server startup, character login/load, character create/delete, region change, teleport, revive, item use, skill use/leveling, trade, stall, NPC purchase/sale, party, guild, job, unique spawn/kill, monster kill, event registration, alchemy success/failure, attendance, and other event hooks where source evidence permits.
- Database trigger/procedure/function integration only when the actual schema and transaction semantics support it.
- Queue-based asynchronous command execution with idempotency, retries, dead-letter/error handling, and concurrency limits.
- Player/gameplay rankings and trend reports.
- Security/abuse analytics and alert thresholds.
- Structured logging, metrics, trace correlation, crash dumps, and health checks.
- Performance monitoring and bounded database work.

## 15.13 Feature Catalog IDs and normalized naming rules

Use stable, non-reused IDs and split features so each can be tested independently. Suggested prefixes:

| Prefix | Domain |
|---|---|
| `SEC-` | Security, anti-abuse, account/session protection |
| `NET-` | Network/proxy/packet protection |
| `RULE-` | Gameplay, world, region, cooldown, and cap rules |
| `JOB-` | Job/Trade/TriJob systems |
| `SOC-` | Party, guild, union, academy, Fortress |
| `ITEM-` | Items, alchemy, inventory, and economy |
| `EVT-` | Events, registration, rewards, scheduler |
| `PLAYER-` | Player services and in-game UI |
| `CLIENT-` | Native client usability/presentation |
| `ADMIN-` | CMP, permissions, live operations |
| `AUTO-` | Automation, triggers, queues, scheduled tasks |
| `DATA-` | Analytics, reporting, logging, metrics |
| `DIAG-` | Diagnostics, performance, crash reporting |

Examples:

- `SEC-001` — Account lock / secondary PIN.
- `NET-001` — Packet framing and length validation.
- `NET-002` — Opcode allow/deny and request-rate policy.
- `RULE-001` — Per-region item-use restrictions.
- `RULE-002` — Per-region skill restrictions.
- `RULE-003` — Persistent action cooldowns.
- `JOB-001` — Job-mode action restrictions.
- `SOC-001` — Party matching eligibility rules.
- `ITEM-001` — Safe live item delivery.
- `EVT-001` — Event scheduler and recurrence engine.
- `EVT-002` — Event participant eligibility and registration.
- `PLAYER-001` — Native event schedule UI.
- `CLIENT-001` — Native item-link rendering in chat.
- `ADMIN-001` — Live feature-state controls.
- `AUTO-001` — Validated asynchronous command queue.
- `DATA-001` — Auditable unique kill history.

These are examples only; create the full ID set after normalization and ensure each feature has exactly one canonical ID.

## 15.14 Required per-feature vendor comparison

For every normalized Feature Catalog entry, populate a vendor comparison field or companion matrix:

- `MaxiGuard`: documented / not listed / unknown.
- `VSROPlus`: documented / not listed / unknown.
- `vSroMax`: advertised / not listed / unknown.
- `X9 Filter Guard`: advertised / not listed / unknown.
- `Umbrella Guard`: advertised / not listed / unknown.
- `wFilter v3`: historical / not listed / unknown.
- `Legacy Venom7x`: historical / not listed / unknown.
- `Other source bundle`: community claim / not listed / unknown.
- `Security-only services`: security capability only / not applicable / unknown.

Do not infer that a feature is absent from a product merely because its current public page does not mention it. Use `UNKNOWN` where no evidence is available.

## 15.15 Mandatory source re-check before implementation

Before turning this research baseline into final scope:

1. Re-open each official vendor page and each relevant public feature page; record access date, publication/update date, supported vSRO version, license tier, and exact wording.
2. Find all linked subpages, settings pages, release notes, update logs, product videos, and help articles. For MaxiGuard, enumerate all available settings pages and the individual settings behind the vendor's published totals.
3. For VSROPlus, inspect its official Features page and Help Center sections for Instant Commands, SQL triggers/functions, Achievements, Daily Calendar, Region/Monster/Item configuration, Job Suit functions, and Web Interface.
4. For vSroMax, inspect the complete listing and available release/update posts; separate core product features from add-ons, custom work, and future plans.
5. For X9 and Umbrella Guard, search for dated release notes and screenshots/videos; separate current shipped features from planned or promotional features.
6. For legacy packages, preserve the original post date and seller's stated maintenance/availability status.
7. Search for additional paid vSRO 1.188/1.274 filters and commercial GameServer addons, but do not silently add unrelated iSRO/cSRO/R-versions without a compatibility note.
8. Do not use cracked/redistributed downloads or reverse-engineered illicit packages as the basis for implementation.
9. Add every discovered source to `COMMERCIAL_FEATURE_EVIDENCE.md` with its exact URL, source date, retrieval date, and confidence.
10. Update the normalized catalog and dependency matrix; do not start feature coding until the existing audit gate remains satisfied.

## 15.16 Native four-repository implementation interpretation

The commercial market inventory describes outcomes and user-visible behavior, not implementation instructions. Recreate supported behavior through the four agreed repositories: DuckSoup, DuckSoup Plugins, SRO_DevKit, and vSRO-ServerAddon, with the original Silkroad client/database/assets and the product-owned Filter DB.

- Use DuckSoup for packet-filter/runtime responsibilities and DuckSoup Plugins for independently managed feature modules where appropriate.
- Use vSRO-ServerAddon for authoritative GameServer/ShardManager operations where the feature requires game-server execution.
- Use SRO_DevKit for the agreed native client integration. Do not replace the native Silkroad UI with an external overlay or unrelated client process.
- Do not adopt an external paid filter or hosted filter service as a runtime dependency. Extract relevant security requirements and implement them within the agreed architecture where feasible.
- A commercial feature implemented with a DLL must be assessed against the actual DevKit and ServerAddon architecture; do not blindly copy a vendor's injection, hook, or memory-patching technique.
- Features that are purely server-side may not need a client change, but the Feature Catalog must justify `NOT_REQUIRED` for client/PK2/packet layers.
- Features that change player-visible client state require native UI, packet integration, resources/text/icons, and a reproducible end-to-end test.
- Customer/operator controls belong in the per-customer Management Panel; product-owner customer/license/release controls belong in the Central Admin Panel. Each must use authenticated services and enforce its own permissions.
- SQL-backed features must map to actual customer game databases and the product Filter DB. Never assume vendor-specific tables/procedures exist.
- All item, gold, Silk, reward, shop, and market operations require transaction-safe persistence, replay/duplicate prevention, and auditability.
- All security controls must be authoritative on the server/filter; client-side restrictions alone are never security.
- All scheduled/automated operations must define idempotency, restart recovery, execution bounds, concurrency behavior, time zone, and failure handling.

## 15.17 Special exclusions and decision gates

The following publicly advertised capabilities must be recorded but require explicit design review before implementation:

- Built-in macro bots, auto-hunt, auto-login, and automation that plays the game on behalf of users.
- Auto Magic POP, Lucky Wheel, Lottery, Jackpot, Tai Xiu, Lucky Staller, or other random/paid-reward mechanisms.
- Any feature involving real-money payment, Silk sale, gambling-like randomness, paid titles, or purchasable cosmetic items.
- External hosted network filters, remote packet-analysis forwarding, proxy dependencies, and third-party infrastructure.
- VM/SOCKS/proxy detection that may cause false positives or privacy/compatibility issues.
- Any client modification that requires undocumented hooks, unsafe memory patching, or an unsupported replacement executable. The supported SRO_DevKit integration is not categorically prohibited; it must be audited and used within its actual documented capabilities and binary constraints.
- Any database migration that alters, deletes, or rewrites original player/game records.

Record each as `IN_SCOPE`, `CONDITIONAL`, `OUT_OF_SCOPE`, or `BLOCKED`, with a technical and operational rationale. Do not silently implement a risky capability because a commercial product advertises it.

## 15.18 Research references (public URLs)

Use these as starting references, not as proof of the product implementation:

### Official product pages / documentation

- MaxiGuard Features: https://www.maxiguard.org/docs-site/index.php?lang=en&page=features
- MaxiGuard documentation home/settings pages: https://www.maxiguard.org/docs-site/
- VSROPlus Features: https://vsroplus.com/features
- VSROPlus Help Center: https://vsroplus.com/help-center
- vSroMax product listing (vSRO 1.188): https://sroway.com/threads/vsromax-filter-protection-management-events-and-custom-systems-vsro-1-188.1334/
- vSroMax mirror/community listing: https://www.silkroad4arab.com/vb/showthread.php?p=5493196&s=12844baca332e7674d392ec272ba9e48
- X9 Filter Guard public site/article: https://www.x9filter.online/2026/06/vsro-control-panel-x9filter.html
- SROFort: https://srofort.com/

### Commercial/community listings and historical references

- Umbrella Guard — vSRO 1.188 / 30+ auto events: https://www.elitepvpers.com/forum/silkroad-online-trading/5378454-umbrella-guard-vsro-188-advanced-filter-lifetime-license-30-auto-events.html
- wFilter v3 — full source code sale / vSRO 1.188: https://www.elitepvpers.com/forum/silkroad-online-trading/5245250-wfilter-v3-full-source-code-vsro-188-version.html
- Venom7x GUI / Filter / GameServer Addon: https://www.elitepvpers.com/forum/silkroad-online-trading/4928566-vsro-gui-filter-gs-addon-selling.html
- 2025 vSRO full-source bundle listing: https://www.elitepvpers.com/forum/silkroad-online-trading/5312563-vsro-full-sources.html
- 2024 vSRO 1.188 filter/DevKit/Shard/GameServer source sale: https://www.elitepvpers.com/forum/silkroad-online-trading/5221132-vsro-1-188-selling-devkit-filter-shard-gs-source-code.html
- Historical SROProt advanced packet filter listing: https://www.elitepvpers.com/forum/silkroad-online-trading/3806202-sroprot-advanced-silkroad-packet-filter.html
- VSROPlus Guard v3 marketplace overview: https://www.elitepvpers.com/forum/silkroad-online-trading/4938357-vsroplus-guard-v3-boost-your-server-quality-control-from-anywhere.html

### Research exclusions / warnings

- Cracked/redistributed NaviFilter posts are not legitimate paid-product evidence and must not be used to obtain or integrate software.
- A marketplace post can be outdated, sold by a reseller, incomplete, or inaccurate. Verify the product owner, exact release, and supported files.
- A public feature list does not imply the feature is included in every license or that it is currently maintained.

---


# 17. Mandatory implementation notes from commercial-filter research

## 17.1 Main Menu and Extra Icons are functional systems

Commercial references show that Main Menu and Extra Icons are configurable UI systems, not merely static images. Support website navigation, native in-game windows, and safe server-side/SQL-backed actions where justified. Implement normal/focus/pressed icon assets, conditions, visibility, permissions, and the complete action/response path. The native client must never execute arbitrary SQL.

## 17.2 VSROPlus Web Interface must be investigated first

Before designing an alternative, inspect Game Guides, `_RefGameGuides`, and `_RefWebInterface` against the actual target DB/client. Document schema, relationships, client behavior, resource dependencies, URL handling, and compatibility. Reuse the mechanism if appropriate; otherwise document the precise limitation and justify the replacement.

## 17.3 Runtime activation is setting-specific

Commercial filter behavior demonstrates that different settings can apply immediately or only after a game operation, teleport, login, client restart, Filter restart, GameServer restart, or other boundary. Every setting must declare and verify its activation mode. The customer panel must show saved value, effective runtime value, pending state, required action, and last acknowledgement. Saving to SQL is not proof of activation.

## 17.4 Repository-specific style is mandatory

Before editing SRO_DevKit, inspect the actual `.clang-format`, `CONTRIBUTING.md`, `docs/code-style.md`, CMake files, and examples. Before editing DuckSoup, inspect `.editorconfig`, `.sln`, `.csproj`, build props/targets, and existing runtime patterns. Inspect plugin and ServerAddon conventions independently. Original Silkroad client code has ABI, memory-layout, calling-convention, and legacy compiler constraints. Never force one modern C++/C# style across all components.

## 17.5 Cross-side completeness

Use the feature catalog and matrices to identify features requiring Client + Server + Filter + SQL + UI + assets + panels together. Do not mark a feature complete until every required side is implemented and tested. For every side marked not required, record a technical reason. A visible control, database row, packet declaration, or isolated server handler is not end-to-end completion.

---

<!-- BEGIN VERBATIM MERGED SOURCE: Pasted text(2).txt; preserved without removing or rewriting its contents -->

# 8. RESEARCH-BASED COMMERCIAL PREMIUM FILTER FEATURE CATALOG

## 8.1 Research Objective

Perform a comprehensive feature and system study of commercial Silkroad filters, using the following products as primary research references:

1. MaxiGuard — https://www.maxiguard.org/docs-site/?lang=en
2. VSROPlus — https://vsroplus.com/features
3. vSroMax — https://sroway.com/threads/vsromax-filter-protection-management-events-and-custom-systems-vsro-1-188.1334/

Also inspect:

- Their public documentation.
- Developer handbooks.
- Feature pages.
- SQL integration documentation.
- Trigger catalogs.
- Screenshots.
- In-game UI examples.
- Management interfaces.
- Public technical discussions.
- Available integration documentation.

These products are research references, NOT development source repositories.

Do not copy proprietary code, artwork, branding, or protected implementation details.

The objective is to identify their publicly documented functionality and independently implement equivalent or improved capabilities using the four actual development repositories.

### Research accuracy rules

For every discovered feature:

- Record the product that documents it.
- Record the source URL.
- Record the exact documented behavior.
- Identify whether it is a standalone feature or part of a larger system.
- Identify its dependencies.
- Identify whether another product documents an equivalent feature.
- Identify additional requirements not documented publicly.
- Do not assume that a feature is available in every commercial filter.
- Do not treat marketing descriptions as implementation evidence.
- Do not claim that a feature is implemented until it has been tested.

MaxiGuard publicly advertises 300+ panel settings, 35+ dedicated setting pages, and 60+ SQL triggers. These numbers are research indicators, not a requirement to fabricate 300 features.

Create a cross-product feature comparison.

---

# 9. COMPLETE FEATURE CATALOG — DOMAIN BY DOMAIN

The following is the initial research-derived feature inventory. Expand it through actual source and documentation investigation.

## 9.1 Network Protection and Filter Infrastructure

### Features

- Gateway protection.
- AgentServer protection.
- DownloadServer protection.
- Protected public listeners.
- Proxy redirection.
- Gateway-to-Agent redirection.
- Gateway-to-Download redirection.
- Real server IP protection.
- Packet validation.
- Malformed packet rejection.
- Invalid packet rejection.
- Unexpected packet rejection.
- Opcode blacklist.
- Opcode restrictions.
- Opcode cooldown.
- Packet flood protection.
- Packet-rate limits.
- Byte-rate limits.
- Connection-rate limits.
- Maximum concurrent connections.
- Per-IP connection limits.
- Temporary IP bans.
- Permanent IP bans.
- IP whitelist.
- Runtime ban management.
- Windows Firewall integration.
- Multi-filter deployment.
- Connection health monitoring.
- Network traffic statistics.
- Network diagnostics.
- Exploit protection.
- Session validation.
- Connection abuse detection.
- Safe packet forwarding.
- Protocol compatibility checks.

### Required implementation sides

**DuckSoup Core**

- Listener architecture.
- TCP connection handling.
- Packet parsing.
- Packet validation.
- Opcode dispatch.
- Rate limiting.
- Session lifecycle.
- Connection tracking.
- Logging.
- Runtime configuration.
- Abuse detection.
- Safe forwarding.

**DuckSoup Plugins**

- Independent protection policies.
- Configurable security rules.
- IP restriction modules.
- Opcode restriction modules.
- Runtime ban modules.
- Monitoring integrations.

**Database**

- Security configuration.
- IP blocklists.
- IP allowlists.
- Ban history.
- Connection logs.
- Security event history.
- Rate-limit configuration.
- Administrative audit records.

**Management Panel**

- Listener configuration.
- Network status.
- Connection limits.
- Security rules.
- IP management.
- Ban management.
- Runtime statistics.
- Security logs.
- Live configuration where supported.

**Infrastructure**

- Firewall rules.
- Network routing.
- Public and private addresses.
- Port configuration.
- DDoS mitigation strategy.

Important: Application-level packet filtering is not equivalent to upstream volumetric DDoS mitigation. Design these as separate protection layers.

---

## 9.2 HWID, IP and Account Protection

### Features

- Global HWID limit.
- Global IP limit.
- World-specific HWID limit.
- Region-specific HWID limit.
- Character-specific bypass.
- Trusted HWID list.
- Trusted IP list.
- Shared-network exceptions.
- Internet café exceptions.
- Per-PC custom limits.
- Per-IP custom limits.
- PC block.
- IP block.
- Secure GM IP.
- Secure GM PC.
- GM login restrictions.
- Account lock.
- Secondary password.
- Account PIN.
- PC-change verification.
- Protected item access.
- Protected Silk access.
- Protected account content.
- Login history.
- Account activity history.
- Suspicious login detection.
- Account security notifications.

### Required implementation sides

**DuckSoup**

- Connection identity tracking.
- Session-to-account association.
- IP validation.
- HWID-related protocol integration where available.
- Login checks.
- Security event handling.

**Plugins**

- IP Limit.
- Account Lock.
- Secondary Password.
- Login Security.
- Trusted Device Management.

Audit existing IPLimit functionality before implementing another version.

**ServerAddon**

- Server-side enforcement.
- Character/account action validation.
- Protected operation handling.
- Security-sensitive gameplay validation.

**Database**

- Account security settings.
- Device registration.
- Trusted IPs.
- Trusted devices.
- PIN metadata.
- Account lock state.
- Login history.
- Security audit logs.

Never store plaintext PINs or passwords.

**Native Client**

- PIN entry interface.
- Account security windows.
- Verification prompts.
- Security notifications.
- Protected action confirmation.

**Management Panel**

- IP/HWID configuration.
- Trusted devices.
- Account restrictions.
- GM security.
- Login history.
- Security reports.

---

## 9.3 Gameplay Limits and Global Configuration

### Features

- Maximum character level.
- Maximum pet level.
- Maximum mastery level.
- Chinese mastery maximum.
- Skill level restrictions.
- Skill point restrictions.
- Inventory slot limits.
- Storage slot limits.
- Pet inventory limits.
- Guild storage limits.
- Character creation restrictions.
- Chinese-only server mode.
- Character race restrictions.
- World-entry restrictions.
- Region-entry restrictions.
- Teleport restrictions.
- Return-scroll restrictions.
- Resurrection restrictions.
- Move-to-party restrictions.
- World-specific gameplay rules.
- Region-specific gameplay rules.
- Hidden-name regions.
- Buff removal by world.
- Mob attack restrictions.
- Delay restrictions.
- Fellow Pet restrictions.
- Infinite Berserk worlds.
- Camera-state restrictions.
- Weather controls.
- Client feature patches.
- Server configuration patches.
- Greenbook disable.
- Old underbar interface.
- Stall gold limit.
- Server-specific level configuration.

### Required implementation sides

**DuckSoup**

- Configuration distribution.
- Relevant packet validation.
- Runtime rules where the filter is the correct enforcement point.

**ServerAddon**

- GameServer caps.
- Character progression limits.
- Inventory and storage limits.
- Gameplay validation.
- World and region restrictions.
- Server-side enforcement.

**SRO_DevKit**

- Client-side level and interface compatibility.
- Native UI changes where required.
- Display updates.
- Client resource and behavior changes.

**Database**

- Configuration tables.
- World/region mappings.
- Character rules.
- Item/skill restrictions.
- Configuration versioning.

**Management Panel**

- Level and cap configuration.
- World settings.
- Region rules.
- Character restrictions.
- Client patch controls.
- Server patch status.

Any configuration requiring executable patching or a client rebuild must be clearly identified.

---

## 9.4 Item and Inventory Systems

### Features

- Item usage restrictions.
- Item cooldown.
- Job-specific item cooldown.
- Combat-specific item restrictions.
- Safezone restrictions.
- Region-specific item restrictions.
- Cooldown overlap groups.
- Persistent item cooldown.
- PC-shared cooldown.
- Item lifetime cooldown.
- Item usage triggers.
- Reverse usage triggers.
- FGW pillar usage triggers.
- Item chest.
- Item reward configuration.
- Character-bound items.
- Account-bound items.
- Item ownership rules.
- Item Mall purchase validation.
- NPC purchase validation.
- NPC sale validation.
- Item sending.
- Item removal.
- Live item modification.
- Live item refresh.
- Live custom scrolls.
- Item gender switching.
- Item race switching.
- Job suit conversion.
- Job suit type switching.
- Armor set switching.
- Advanced Elixir upgrades.
- Item magic-option granting.
- Ticket-based extra blues.
- Item tooltip improvements.
- Item comparison.
- Target equipment inspection.
- Inventory sorting.
- Inventory reordering.
- Best-slot placement.
- Extended inventory pages.
- Pet inventory expansion.
- Pet inventory safety.
- Pet item transfer.
- Grab Pet sorting.
- Item pickup filtering.
- Rare-item notifications.
- Item drop notifications.
- Item exchange interfaces.

### Required implementation sides

**DuckSoup**

- Item-related packet recognition.
- Packet validation.
- Request routing.
- Relevant client/server message processing.

**Plugins**

- Item management modules.
- Item restrictions.
- Cooldown management.
- Item chest.
- Custom item actions.
- Item-related events.

**ServerAddon**

- Inventory operations.
- Item creation and removal.
- Item property updates.
- Item binding.
- Item conversion.
- Item validation.
- Server-side cooldown enforcement.
- Item transaction safety.

**SRO_DevKit**

- Inventory UI modifications.
- Pet inventory UI.
- Item comparison.
- Tooltip changes.
- Item transfer controls.
- Native scroll interactions.
- Additional inventory pages where technically supported.

**Database**

- Item configuration.
- Item restriction lists.
- Cooldown records.
- Item ownership.
- Item chest rewards.
- Item transaction history.
- Custom scroll configuration.

**Management Panel**

- Item restrictions.
- Cooldown groups.
- Item rewards.
- Item chest configuration.
- Custom scroll configuration.
- Item audit history.

Important: Inventory expansion must be implemented consistently on the client and server. Never increase visible slots without validating actual server inventory capacity and packet behavior.

---

## 9.5 Alchemy and Enhancement Systems

### Features

- Custom Elixir success rates.
- Custom powder rates.
- Different rates by item type.
- Different rates by degree.
- Different rates by enhancement level.
- Maximum item Plus.
- Maximum Devil Plus.
- Astral recovery level.
- Astral effect level.
- Immortal requirement.
- Disable advanced Elixir creation.
- Disable advanced Elixir usage.
- Disable element production.
- Disable stone production.
- Alchemy fuse-time configuration.
- Old-school alchemy.
- Static alchemy tooltip.
- Auto Alchemy.
- Auto State Stone.
- Advanced Elixir upgrade.
- Alchemy result notifications.
- Plus achievement notices.
- Successful alchemy trigger.
- Failed alchemy trigger.
- Alchemy history.
- Alchemy statistics.
- Item-specific enhancement restrictions.
- Alchemy rewards and custom conditions.

### Required implementation sides

**DuckSoup**

- Alchemy packet identification.
- Request validation where appropriate.
- Packet routing.
- Relevant event notifications.

**ServerAddon**

- Authoritative enhancement validation.
- Enhancement probability logic where the server owns it.
- Plus limits.
- Item state changes.
- Alchemy result handling.
- Anti-abuse enforcement.

**SRO_DevKit**

- Auto Alchemy interface.
- Alchemy tooltip changes.
- Enhancement status display.
- Progress and result notifications.
- Client controls where needed.

**Database**

- Alchemy configuration.
- Item groups.
- Degree and Plus ranges.
- Rate configuration.
- Enhancement history.
- Reward configuration.

**Management Panel**

- Rate editor.
- Item group editor.
- Maximum Plus settings.
- Astral settings.
- Alchemy feature switches.
- Alchemy logs and statistics.

Never implement an auto-alchemy UI that sends unverified or unsafe item operations.

---

## 9.6 Skill and Mastery Systems

### Features

- Skill restrictions.
- Global skill restrictions.
- Region-specific skill restrictions.
- Skill cooldowns.
- Job-specific skill cooldowns.
- Cooldown overlap.
- Skill action overlap.
- STR/INT skill requirements.
- Skill/mastery upgrade restrictions.
- Maximum mastery level.
- Chinese mastery maximum.
- Berserker cooldown.
- Job Berserker cooldown.
- Skill usage validation.
- Skill usage triggers.
- Skill point operations.
- Auto skill upgrades.
- Auto mastery progression.
- Skill-related anti-abuse protection.

### Required implementation sides

**DuckSoup**

- Skill-related packet processing.
- Relevant opcode handlers.
- Packet validation.
- Rule routing.

**ServerAddon**

- Authoritative skill checks.
- Mastery limits.
- Skill restrictions.
- Cooldown enforcement where required.
- Skill point operations.

**SRO_DevKit**

- Native skill interface changes where required.
- Additional skill bar.
- Skill display.
- Auto upgrade controls.
- Client-side presentation.

**Database**

- Skill restriction records.
- Cooldown rules.
- Mastery configuration.
- Skill requirement configuration.
- Skill action groups.

**Management Panel**

- Skill list editor.
- Skill restrictions.
- Mastery limits.
- Cooldown configuration.
- STR/INT rules.

---

## 9.7 Teleport, Return and Movement Systems

### Features

- Teleport cooldown.
- Job teleport cooldown.
- Teleport cooldown overlap.
- Teleport restrictions.
- Race restrictions.
- Region restrictions.
- Combat restrictions.
- Job restrictions.
- Live teleport enable/disable.
- Procedure-based teleport validation.
- Reverse Return Scroll.
- Move to party member.
- Saved locations.
- Return-scroll restrictions.
- Resurrection type.
- Resurrection delay.
- Resurrection skill restrictions.
- Teleport confirmation.
- Teleport history.
- Teleport administrative operations.
- Self teleport.
- Town teleport.
- Character warp.

### Required implementation sides

**DuckSoup**

- Teleport packet handling.
- Request validation.
- Procedure-trigger integration where appropriate.

**ServerAddon**

- Actual movement and teleport execution.
- Destination validation.
- Region validation.
- Character state validation.
- Return position management.
- Resurrection handling.

**SRO_DevKit**

- Teleport windows.
- Saved location interface.
- Reverse scroll interaction.
- Confirmation windows.
- UI state updates.

**Database**

- Teleport configuration.
- Cooldowns.
- Saved locations where required.
- Destination rules.
- Teleport audit history.

**Management Panel**

- Teleport configuration.
- Cooldowns.
- Region restrictions.
- Live controls.
- Trigger configuration.

---

## 9.8 Region and World Rule Engine

### Features

- Per-world configuration.
- Per-region configuration.
- Disable item usage.
- Item cooldown by region.
- Item cooldown overlap by region.
- Disable skill usage.
- Skill cooldown by region.
- Skill cooldown overlap by region.
- On-spawn triggers.
- Disable party.
- Disable party banish.
- Disable revive.
- Disable resurrection skills.
- Disable stall.
- Disable exchange.
- Disable trace.
- Disable Berserker.
- Disable pet riding.
- Disable growth pets.
- Disable ability pets.
- Disable Fortress War return.
- Disable chatting.
- Disable PvP mode.
- Force PvP state.
- Disable item dropping.
- Disable gold dropping.
- AFK disconnection.
- Revive delay.
- PvP cape equip delay.
- Hide names.
- Region-specific HWID limits.
- Force camera state.
- Region-specific resurrection behavior.
- Buff removal.
- Region-specific mob rules.

### Required implementation sides

**DuckSoup**

- World and region state tracking.
- Packet validation.
- Relevant rule dispatch.
- Event and state notifications.

**ServerAddon**

- Authoritative gameplay enforcement.
- World and region detection.
- Spawn and teleport integration.
- Restrictions on gameplay operations.

**Database**

- World definitions.
- Region definitions.
- Rule mappings.
- Item/skill lists.
- Cooldown groups.
- Region schedules.

**SRO_DevKit**

- Hide names.
- Client-side region presentation.
- Camera changes.
- Player-facing restriction notifications.
- UI feedback.

**Management Panel**

- Region editor.
- World editor.
- Rule assignments.
- Item/skill restrictions.
- Region testing.
- Runtime state.

---

## 9.9 Job and Trade Systems

### Features

- Job PC limit.
- Job maximum level.
- Job leave penalty.
- Job security.
- Job suit restrictions.
- Job suit equip trigger.
- Job suit removal trigger.
- Join/leave job trigger.
- Job goods purchase trigger.
- Job goods sale trigger.
- Job goods pricing.
- Job reward customization.
- Job EXP rules.
- Job EXP loss.
- Job level loss.
- Job alias requirements.
- Job alias change cost.
- Job suit type switching.
- Job teleport confirmation.
- Job teleport restrictions.
- Job return restrictions.
- Job movement rules.
- Job party gold rates.
- Trade count limits.
- Trade goods configuration.
- Transport pet restrictions.
- Trade route rewards.
- Drop goods after logout.
- Same-job attack restrictions.
- Job ranking fixes.
- Disable exchange during job.
- Disable stall during job.
- Disable trace during job.
- Disable skill/mastery upgrade during job.
- Disable Growth Pet ride during job.
- Disable hunter tracing.
- Disable cross-mode tracing.
- Berserker job cooldown.
- Guild name under job suit.
- Job character punishment.
- Old TriJob system.
- Auto Caravan event.

### Required implementation sides

**DuckSoup**

- Job-related packet handling.
- Job action validation.
- Event integration.
- Security rules.

**ServerAddon**

- Job state management.
- Job suit operations.
- Job EXP.
- Trade goods.
- Trade route rewards.
- Job restrictions.
- Job penalties.
- Job progression.

**Database**

- Job settings.
- Job rewards.
- Job routes.
- Trade goods.
- Job history.
- Job limits.
- Job event data.

**SRO_DevKit**

- Job-related UI.
- Job counters.
- Job notifications.
- Custom player presentation.

**Management Panel**

- Job configuration.
- Job rewards.
- Job restrictions.
- Trade route management.
- Job history.
- Job analytics.

---

## 9.10 Guild, Union and Academy Systems

### Guild Features

- Guild leave penalty.
- Maximum guild members by guild level.
- Guild name colors.
- Colored guild names.
- Guild points configuration.
- Guild grant name customization.
- Guild administration.
- Guild-related event integration.
- Guild activity history.

### Union Features

- Maximum guilds per union.
- Union chat restrictions.
- Union administration.
- Union event counters.

### Academy Features

- Disable academy establishment.
- Academy minimum establishment level.
- Academy establishment gold fee.
- Disable invitations.
- Minimum invited-player level.
- Maximum invited-player level.
- Maximum guardian assistants.
- Maximum normal academy members.
- Academy leave penalty.
- Academy invitation triggers.

### Required implementation sides

**DuckSoup**

- Guild and academy packet handling.
- Request validation.
- Relevant event notifications.

**ServerAddon**

- Guild and union limits.
- Academy validation.
- Membership operations.
- Grant name operations.
- Authoritative enforcement.

**Database**

- Guild configuration.
- Union configuration.
- Academy configuration.
- Membership history.
- Guild rewards.
- Guild points.

**SRO_DevKit**

- Guild presentation.
- Custom icons.
- Guild counters.
- Grant name UI where needed.
- Native notifications.

**Management Panel**

- Guild/Union settings.
- Academy settings.
- Membership limits.
- Penalties.
- Logs and analytics.

---

## 9.11 Unique and Monster Systems

### Features

- Unique spawn scheduling.
- Timed unique spawns.
- Random-position unique spawns.
- Custom unique messages.
- Custom appear messages.
- Custom death messages.
- Unique history.
- Alive unique tracking.
- Last unique kills.
- Killer name history.
- Unique target effect.
- Unique target interface.
- Unique damage meter.
- Top damage players.
- Party damage statistics.
- Critical-hit statistics.
- Ignore-defense statistics.
- Final damage ranking.
- Unique drop preview.
- Unique drop history.
- Unique kill logger.
- Unique spawn trigger.
- Unique death trigger.
- STR/INT unique restrictions.
- Mob attack restrictions.
- Party monster spawn rules.
- Party monster minimum member count.
- Temporary scheduled monsters.
- Search and Destroy event.
- Unique Slayer STR.
- Unique Slayer INT.
- Roc event.
- Bone Roc event.
- Roc drop ownership.

### Required implementation sides

**DuckSoup**

- Spawn/death event observation where available.
- Event coordination.
- Notifications.
- Runtime processing.

**ServerAddon**

- Monster spawning.
- Monster removal.
- Spawn scheduling integration.
- Damage and kill information.
- Reward execution.
- Server-side event control.

**Database**

- Unique definitions.
- Spawn schedules.
- Spawn positions.
- Damage records.
- Kill history.
- Drop configuration.
- Event rewards.

**SRO_DevKit**

- Unique history window.
- Damage meter.
- Target effect.
- Unique target interface.
- Spawn notifications.
- Drop preview.

**Management Panel**

- Unique configuration.
- Spawn schedules.
- Position editor.
- Rewards.
- Damage statistics.
- Live spawn controls.

---

## 9.12 Events and Automatic Event Engine

### Competitive and Survival Events

- Capture the Flag.
- Battle Arena.
- Last Man Standing.
- Survival Free For All.
- PvP Matching.
- Duel System.
- Duel Arena.
- Battle Royale.
- Styria Clash.
- Madness Solo.
- Madness Four Teams.
- Defend the Tower.
- Defend the Castle.
- Kill the GM.
- Unique Slayer STR.
- Unique Slayer INT.
- Search and Destroy.

### Activity and Special Events

- Hide and Seek.
- Trivia.
- Lucky Party Number.
- Alchemy Event.
- Auto Caravan.
- Roc Event.
- Bone Roc Event.
- Party Monster Event.
- Timed Unique Event.
- Custom Monster Event.
- Custom Registration Event.

### Event Engine Capabilities

- Event creation.
- Event scheduling.
- Event registration.
- Event registration window.
- Player eligibility validation.
- Level restrictions.
- Equipment restrictions.
- Job restrictions.
- Party restrictions.
- Character restrictions.
- Region configuration.
- Event teleportation.
- Return position handling.
- Event preparation.
- Countdown.
- Start and stop.
- Team assignment.
- Score tracking.
- Kill tracking.
- Damage tracking.
- Rewards.
- Win/lose/draw handling.
- Event cancellation.
- Event recovery.
- Event history.
- Event analytics.
- Automatic notices.
- Event timers.
- Linked schedules.
- Temporary event monsters.
- Event-specific gameplay rules.

### Required implementation sides

**DuckSoup**

- Event scheduling.
- Event orchestration.
- Registration message handling.
- Notifications.
- Event state coordination.
- SQL trigger integration.

**DuckSoup Plugins**

- Independent event modules.
- Event lifecycle.
- Event configuration.
- Event-specific handlers.

**ServerAddon**

- Event teleportation.
- Monster spawning.
- Character state management.
- Rewards.
- Match validation.
- Server-side event restrictions.
- Event completion.

**Database**

- Event definitions.
- Event schedules.
- Registration.
- Participants.
- Teams.
- Scores.
- Rewards.
- History.
- Return positions.
- Event configuration.

**SRO_DevKit**

- Event registration UI.
- Event schedule window.
- Countdown.
- Event status.
- Scoreboards.
- Player participation display.
- Damage counters.

**Management Panel**

- Event designer.
- Event schedules.
- Registration settings.
- Rewards.
- Locations.
- Event runtime controls.
- Event logs.
- Statistics.

---

## 9.13 Attendance, Battle Pass and Progression

### Features

- Daily attendance.
- Monthly attendance calendar.
- Daily check-in.
- Attendance milestones.
- Attendance rewards.
- Claim protection.
- Character attendance history.
- Battle Pass.
- Normal Battle Pass.
- Premium Battle Pass.
- Battle Pass EXP.
- Battle Pass levels.
- Battle Pass rewards.
- Reward claiming.
- Premium entitlement.
- Season management.
- Progression history.
- Achievement system.
- Achievement categories.
- Achievement progress.
- Achievement rewards.
- Titles from achievements.
- Player progression statistics.

### Required implementation sides

**DuckSoup / Plugins**

- Progression event processing.
- Reward orchestration.
- Eligibility validation.
- Scheduled resets.

**ServerAddon**

- Authoritative reward delivery.
- Character progression updates.
- Item and title operations.
- Reward validation.

**Database**

- Attendance records.
- Battle Pass seasons.
- Progression EXP.
- Levels.
- Reward definitions.
- Claim history.
- Achievement definitions.
- Achievement progress.

**SRO_DevKit**

- Attendance calendar.
- Battle Pass window.
- Achievement window.
- Progress indicators.
- Reward claiming UI.
- Season information.

**Management Panel**

- Attendance configuration.
- Battle Pass designer.
- Season management.
- Reward configuration.
- Achievement designer.
- Player progress inspection.

---

## 9.14 Unique Counters, Rankings and Statistics

### Features

- Dynamic rankings.
- Custom rankings.
- Player rankings.
- Guild rankings.
- Job rankings.
- PvP rankings.
- Event rankings.
- Unique rankings.
- Damage rankings.
- Top player counters.
- Top guild counters.
- Job counters.
- Fortress War kill/death counters.
- Fortress heart damage counter.
- Custom counters.
- Custom job counters.
- Live scoreboard.
- Historical statistics.
- Web rankings.
- Player statistics.
- Guild statistics.
- Party statistics.

### Required implementation sides

**DuckSoup**

- Data collection where appropriate.
- Event updates.
- Notifications.
- Real-time distribution.

**ServerAddon**

- Authoritative kill and damage events.
- Gameplay statistics.
- Relevant event results.

**Database**

- Ranking sources.
- Statistics.
- Aggregates.
- Historical records.
- Ranking refresh configuration.

**SRO_DevKit**

- Ranking windows.
- Counters.
- Scoreboards.
- Damage meter.
- In-game statistics.

**Management Panel**

- Ranking definitions.
- Ranking refresh.
- Counter configuration.
- Historical analytics.

---

## 9.15 Chat and Community Systems

### Features

- Global chat colors.
- Chat colors by channel.
- Colored globals.
- Protected global colors.
- Custom titles.
- Colored titles.
- Dynamic title colors.
- Character name colors.
- Guild name colors.
- Custom notifications.
- Custom announcements.
- Multilingual messages.
- Text management.
- Abuse filter.
- Badword filter control.
- Chat flood protection.
- Global chat punishment.
- Temporary mute.
- Player mute.
- Personal blocking.
- Chat item linking.
- Clickable item details.
- Chat timestamps.
- Chat emojis.
- Clickable URLs.
- Chat commands.
- GM chat commands.
- Player chat commands.
- Globals logger.
- Login logs.
- Discord notifications.
- Discord bot integration.
- Discord Rich Presence.
- Social icons.

### Required implementation sides

**DuckSoup**

- Chat packet processing.
- Message validation.
- Spam prevention.
- Chat command dispatch.
- Message routing.

**Plugins**

- AutoNotice.
- Chat command modules.
- Discord integration.
- Abuse filtering.
- Notification modules.

**ServerAddon**

- Server-side punishment.
- Character title/name changes.
- Relevant character state operations.

**Database**

- Chat configuration.
- Message templates.
- Languages.
- Mute records.
- Command definitions.
- Audit history.
- Social links.

**SRO_DevKit**

- Chat UI improvements.
- Item links.
- Timestamps.
- Emojis.
- Custom titles.
- Name colors.
- Notifications.
- Social icons.

**Management Panel**

- Chat configuration.
- Text editor.
- Languages.
- Abuse rules.
- Mute management.
- Command configuration.
- Discord configuration.

---

## 9.16 Player Quality-of-Life Systems

### Features

- Auto Equipment.
- Equipment switching.
- Auto Potion.
- Character Auto Potion.
- Pet Auto Potion.
- Auto Vigor.
- Auto Skill Upgrade.
- Auto Mastery.
- Auto STR/INT.
- Auto Hunt where permitted.
- Auto Party.
- In-game Macro.
- Macro configuration.
- Pet picking filter.
- Pet inventory sorting.
- Auto Magic Pop.
- Auto Alchemy.
- Auto State Stone.
- Second Skill Bar.
- Additional action buttons.
- Custom Action buttons.
- Item comparison.
- Target equipment view.
- Monster HP percentage.
- Missing party icons.
- Custom character icons.
- AFK bubbles.
- AFK detection.
- AFK disconnection.
- Custom fireworks.
- Rare item presentation.
- Custom login screens.
- Alternative character-select screens.
- Custom character presentation.
- Custom title storage.
- Points UI.
- Social icons.

### Required implementation sides

**SRO_DevKit**

- Primary implementation for native visual features.
- UI controls.
- Input handling.
- Client-side automation only where permitted.
- Character presentation.
- Inventory and equipment interfaces.
- HUD elements.
- Native resource integration.

**DuckSoup**

- Relevant protocol handling.
- Server communication.
- Validation of requests.
- Runtime integration.

**ServerAddon**

- Authoritative operations.
- Item and equipment validation.
- Character state.
- Server-side restrictions.

**Database**

- Player preferences.
- Auto-equipment configuration.
- Item filter rules.
- Player-specific settings.
- Feature entitlements.

**Management Panel**

- Feature availability.
- Global defaults.
- Player restrictions.
- Server-wide configuration.

Do not implement unauthorized bot-like behavior or automation that violates the server's intended gameplay rules. Every automation capability must be configurable and subject to server policy.

---

## 9.17 Stall, Market and Economy Systems

### Features

- Stall restrictions.
- Stall cooldown.
- Stall level limits.
- Job stall restrictions.
- PvP stall restrictions.
- Combat stall restrictions.
- Offline Stall.
- Classic Stall Network.
- Stall Network search.
- Stall item lookup.
- Silk-priced stalls.
- Stall price formatting.
- Market prices.
- Custom market currencies.
- Market appearance.
- Market titles.
- Item chest.
- Item exchange.
- Race exchanger.
- Old Item Mall.
- Goods captcha.
- Item Mall purchase triggers.
- NPC purchase triggers.
- NPC sale triggers.
- Silk per Hour.
- Silk while stalling.
- Economy logs.
- Trade activity logs.
- Gold limits.
- High-value stall support.

### Required implementation sides

**DuckSoup**

- Stall packet handling.
- Market-related communication.
- Request validation.
- Security checks.

**ServerAddon**

- Stall operations.
- Market validation.
- Item transaction handling.
- Offline stall behavior where supported.
- Economy operations.

**Database**

- Stall records.
- Market definitions.
- Currency definitions.
- Transaction history.
- Item exchange configuration.
- Silk reward records.

**SRO_DevKit**

- Stall Network interface.
- Search UI.
- Market windows.
- Item exchange windows.
- Price presentation.
- Offline stall display.

**Management Panel**

- Stall rules.
- Market configuration.
- Currency configuration.
- Offline stall settings.
- Exchange configuration.
- Economy statistics.

---

## 9.18 Account and Character Information

### Features

- Online players table.
- Character inspection.
- Account login history.
- Character select trigger.
- Character information.
- Party information.
- Party table.
- Guild information.
- Character equipment inspection.
- Character title management.
- Character icon management.
- Character points.
- Player-specific notifications.
- Character history.
- Account security.
- GM visibility.
- Character punishment.
- Character restrictions.
- Character recovery.
- Character administrative actions.

### Required implementation sides

**DuckSoup**

- Session tracking.
- Online connection state.
- Relevant packet events.

**ServerAddon**

- Character state.
- Character operations.
- Account-related validation.
- Online state integration.

**Database**

- Character records.
- Account records.
- Login history.
- Player state.
- Administrative audit records.

**SRO_DevKit**

- Character information windows.
- Equipment view.
- Party and guild presentation.
- Player notifications.

**Management Panel**

- Online players.
- Character lookup.
- Account lookup.
- Login history.
- Administrative tools.
- Character audit history.

---

## 9.19 Live Administrative Commands and Instant Delivery

### Features

- Send item.
- Remove item where supported.
- Give gold.
- Give Silk where supported.
- Give experience.
- Give skill points.
- Apply buffs.
- Remove buffs.
- Change titles.
- Change name colors.
- Change PvP cape state.
- Teleport character.
- Teleport to town.
- Revive character.
- Disconnect character.
- Disconnect without message.
- Spawn monster.
- Remove monster.
- Change weather.
- Decrease HP.
- Send notices.
- Start event.
- Stop event.
- Execute custom actions.
- Execute stored-procedure-backed actions.
- Live character modifications.
- Live player commands.

### Required implementation sides

**DuckSoup**

- Secure command routing.
- Command transport.
- Session identification.
- Command result handling.

**DuckSoup Plugins**

- Command modules.
- Command validation.
- Feature-specific operations.

**ServerAddon**

- Actual GameServer operations.
- Character actions.
- Item operations.
- Monster operations.
- Teleport and revive.
- Server-side validation.

**Database**

- Command queue if required.
- Command history.
- Command parameters.
- Execution status.
- Audit records.

**Customer Management Panel**

- Command interface.
- Target selection.
- Permission checks.
- Execution feedback.
- Command history.

**Native Client**

Only expose player-authorized operations. Never expose GM or server-owner operations through ordinary player UI.

---

## 9.20 SQL Triggers, Procedures and Developer Integration

### Features

- Editable SQL triggers.
- Character login trigger.
- Character selection trigger.
- Character spawn trigger.
- Character death trigger.
- Character body-state trigger.
- Character live-data trigger.
- Character region-change trigger.
- Character revival trigger.
- Mob kill trigger.
- Unique spawn trigger.
- Unique death trigger.
- Unique kill trigger.
- Alchemy success trigger.
- Alchemy failure trigger.
- Item Mall purchase trigger.
- NPC purchase trigger.
- NPC sale trigger.
- Trade purchase trigger.
- Trade sale trigger.
- Job join trigger.
- Job leave trigger.
- Job suit equip trigger.
- Job suit removal trigger.
- Party join trigger.
- Party leave trigger.
- Party matching trigger.
- Event registration trigger.
- Event cancellation trigger.
- CTF win/lose/draw triggers.
- BA win/lose/draw triggers.
- Quest delivery trigger.
- Quest acceptance trigger.
- Attendance trigger.
- Reverse scroll trigger.
- Pillar usage trigger.
- Custom CAPTCHA trigger.
- Custom action trigger.
- Chat command trigger.
- Global message trigger.
- Server startup trigger.
- ShardManager startup trigger.
- Custom button trigger.
- Silk-per-Hour trigger.
- Login logging.
- Global logging.
- Command queues.
- Helper stored procedures.
- Database-backed automation.

### Required implementation sides

**DuckSoup**

- Trigger invocation where appropriate.
- Filter-to-SQL integration.
- Command queue processing.
- Error reporting.

**ServerAddon**

- GameServer events.
- ShardManager events.
- Server-side trigger integration.
- Live command execution.

**Database**

- Versioned stored procedures.
- Triggers.
- Helper procedures.
- Command queues.
- Execution history.
- Permissions.
- Migration scripts.

**Management Panel**

- Trigger enable/disable.
- Trigger documentation.
- Procedure parameters.
- Execution logs.
- Command queue status.
- Database diagnostics.

Every trigger must have a documented contract, parameter types, transaction behavior, and execution context.

Do not assume SQL triggers are appropriate for every event. Prefer explicit application-level event dispatch when it provides safer and more maintainable behavior.

---

## 9.21 Scheduling and Automation

### Features

- Scheduled notices.
- Timed notifications.
- Scheduled events.
- Timed unique spawns.
- Temporary monster spawns.
- Linked schedules.
- Sequential commands.
- Recurring tasks.
- Conditional tasks.
- Automated event lifecycle.
- Scheduled maintenance.
- Silk-per-Hour.
- Automatic rewards.
- Automatic event registration handling.
- Automatic event announcements.
- Scheduled resets.
- Event timers.
- Task history.
- Retry handling.
- Failure recovery.

### Required implementation sides

**DuckSoup**

- Runtime scheduling where appropriate.
- Event orchestration.
- Background workers.
- Task execution and diagnostics.

**Plugins**

- Independent scheduled feature modules.
- Event scheduling contracts.
- Safe task lifecycle.

**ServerAddon**

- Server operations initiated by scheduled tasks.
- Spawn, teleport, reward, and other supported actions.

**Database**

- Schedules.
- Recurrence rules.
- Task state.
- Execution history.
- Retry records.

**Management Panel**

- Schedule editor.
- Task management.
- Enable/disable.
- Execution history.
- Failure monitoring.

Prevent duplicate execution across multiple filter instances and multiple GameServers.

---

## 9.22 Web Interface, Discord and External Integrations

### Features

- Web Interface inside the game client.
- Game Guide integration.
- Web Interface authentication.
- Player-specific web sessions.
- Web rankings.
- Customer management API.
- Discord bot.
- Discord notifications.
- Discord Rich Presence.
- Social media shortcuts.
- External website links.
- Server status integrations.
- Web-based event registration.
- Account and character information integration.

### Required implementation sides

**DuckSoup**

- Authenticated communication.
- Session integration.
- API integration where appropriate.

**Plugins**

- Web API.
- Discord integration.
- External integration modules.

**SRO_DevKit**

- Native web interface entry point where supported.
- Game Guide integration.
- In-game browser integration.
- Social icons.

**Database**

- Integration settings.
- API metadata.
- Player session references.
- Integration logs.

**Management Panel**

- API configuration.
- Discord settings.
- Web integration settings.
- Integration health.

Never trust client-supplied identity without server-side session verification.

---

# 10. COMPLETE CROSS-SIDE DEPENDENCY MATRIX

Every feature must be analyzed across the following layers.

| Layer | Responsibility |
|---|---|
| DuckSoup Core | Packet processing, sessions, filtering, runtime, security |
| DuckSoup Plugins | Modular feature implementation and plugin lifecycle |
| SRO_DevKit | Native client behavior and UI |
| GameServer Addon | Authoritative gameplay and character operations |
| ShardManager Addon | Shard-wide and account-wide server behavior |
| Filter Database | Product-owned configuration, state, queues and history |
| Original Game DB | Existing Silkroad game data and supported integration |
| Stored Procedures | Database operations and explicit SQL contracts |
| Triggers | Verified game/database event integration |
| Media.pk2 | Native client resources |
| TextData | UI text and resource definitions |
| DDJ | Client-compatible icon and texture resources |
| Customer Panel | Customer configuration and management |
| Central Admin Panel | Product owner, licensing, customers and releases |
| API | Authenticated communication contracts |
| Scheduler | Timed and recurring tasks |
| Analytics | Statistics, monitoring and reporting |
| Permissions | Authorization and feature access |
| Installer | Installation and environment validation |
| Updater | Versioned and safe customer updates |

## Required per-feature mapping

For every Feature ID, create a dependency record containing:

- Feature ID.
- Required backend.
- Required packet handlers.
- Required plugin.
- Required GameServer changes.
- Required ShardManager changes.
- Required database objects.
- Required stored procedures.
- Required triggers.
- Required client-side code.
- Required native UI.
- Required DDJ icons.
- Required TextData entries.
- Required Media.pk2 assets.
- Required customer panel pages.
- Required central panel configuration.
- Required permissions.
- Required API endpoints.
- Required scheduled jobs.
- Required logs and analytics.
- Required installer changes.
- Required tests.

Use these implementation classifications:

- Core Runtime Only.
- Plugin Only.
- Client Only.
- GameServer Only.
- ShardManager Only.
- Database Only.
- Client + Server.
- Filter + Database.
- Client + Filter + Server.
- Full Stack.
- Requires External Infrastructure.

Do not force every feature into every component.

Only implement a component when its responsibility is technically justified.

---

# 11. COMMERCIAL FEATURE COMPARISON AND PRIORITIZATION

Create:

`Documentation/Research/COMMERCIAL_FILTER_FEATURE_COMPARISON.md`

Compare MaxiGuard, VSROPlus, and vSroMax by feature domain.

For each row record:

- Feature.
- MaxiGuard evidence.
- VSROPlus evidence.
- vSroMax evidence.
- Our existing source support.
- Required implementation.
- Required components.
- Priority.
- Technical risk.
- Estimated complexity.
- Acceptance criteria.

Create:

`Documentation/Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md`

Record all research URLs and the exact information obtained from each source.

Create:

`Documentation/Research/FEATURE_COVERAGE_GAP_ANALYSIS.md`

Identify:

- Features supported by all researched products.
- Features supported by multiple products.
- Features unique to one documented product.
- Features not confirmed by public documentation.
- Existing reusable source functionality.
- Missing engineering components.
- Features requiring client modifications.
- Features requiring server modifications.
- Features requiring database modifications.

Prioritize features by:

1. Security and stability.
2. Core runtime integration.
3. Essential management operations.
4. Core gameplay rules.
5. Native client UI foundation.
6. Events and automation.
7. Player quality-of-life.
8. Advanced gameplay systems.
9. Analytics and external integrations.

---

# 12. MANDATORY CODING STANDARDS — THREE DISTINCT ENGINEERING ECOSYSTEMS

## Critical Objective

The implementation must preserve and follow the actual coding conventions of:

1. Original Silkroad source and vSRO server/client integration code.
2. SRO_DevKit.
3. DuckSoup and DuckSoup Plugins.

Do not force one universal coding style onto all three ecosystems.

Each codebase has its own language, architecture, conventions, build requirements, and compatibility constraints.

Create:

`Documentation/Engineering/CODING_STANDARDS.md`

And:

`Documentation/Engineering/REPOSITORY_STYLE_AUDIT.md`

Before writing new code, inspect the actual source and document its conventions.

---

# 13. ORIGINAL SILKROAD AND vSRO CODING STYLE

The original Silkroad client and server are legacy native codebases with strict binary and runtime compatibility requirements.

When modifying or integrating original Silkroad functionality, follow the conventions of the actual target source and binaries.

## 13.1 Native C++ Compatibility

- Preserve existing compiler compatibility.
- Preserve existing architecture requirements.
- Preserve x86 ABI requirements where applicable.
- Preserve class layouts.
- Preserve structure layouts.
- Preserve calling conventions.
- Preserve vtables and virtual method behavior.
- Preserve memory ownership expectations.
- Preserve original initialization and shutdown behavior.
- Preserve the original resource lifecycle.
- Avoid introducing modern C++ features unsupported by the required compiler.
- Do not assume a modern C++ standard is available.
- Do not introduce STL types across binary boundaries unless proven safe.
- Avoid ABI changes to existing game classes.
- Use verified function signatures and data structures.
- Verify packet structures and serialization behavior.

## 13.2 Original Naming and Structure Conventions

Inspect actual Silkroad source files, headers, class names, member names, enums, and function naming patterns.

Preserve the conventions already used by the target subsystem.

Where the existing source uses conventions such as:

- `C`-prefixed class names.
- `I`-prefixed interfaces.
- `m_` member prefixes.
- Existing enum naming.
- Existing typedef conventions.
- Existing function naming patterns.

Continue using those conventions within that subsystem.

Do not impose these prefixes blindly if the actual source does not use them.

## 13.3 Client and Server Architecture

Understand the original architecture before extending it.

Inspect:

- Client UI framework.
- UI object hierarchy.
- UI event dispatch.
- Client network interfaces.
- Character and object management.
- Global data managers.
- Resource loading.
- Media.pk2 integration.
- TextData mappings.
- GameServer operations.
- ShardManager operations.
- Database communication.
- Packet processing.
- Existing server lifecycle.

New functionality must integrate through verified extension points.

Do not randomly patch memory addresses or overwrite original behavior.

## 13.4 Legacy Binary Safety

For every native modification:

- Record the target executable version.
- Record architecture.
- Verify the target function or structure.
- Verify calling conventions.
- Verify memory ownership.
- Verify thread assumptions.
- Verify initialization order.
- Verify shutdown order.
- Test under the actual client or server executable.

Document any binary-level modification.

Never claim compatibility based only on successful compilation.

---

# 14. SRO_DEVKIT CODING STYLE AND ENGINEERING RULES

The actual development source is:

https://gitlab.com/florian0/sro_devkit.git

SRO_DevKit is a C++ framework designed to interact with Silkroad components while maintaining compatibility with the original client.

Its actual repository includes documentation, CMake configuration, source files, a `.clang-format` file, and contribution documentation.

## 14.1 Mandatory First Step

Read the actual files in the checked-out repository:

- `.clang-format`
- `.editorconfig`, if present.
- `CONTRIBUTING.md`
- `docs/code-style.md`, if present.
- `CMakeLists.txt`
- `options.cmake`
- Existing source headers.
- Existing source implementation files.
- Existing UI examples.
- Existing extension examples.
- Existing networking examples.

The checked-out repository files are authoritative.

Do not invent formatting rules.

## 14.2 C++ Style

- Follow the repository's `.clang-format`.
- Follow its naming conventions.
- Preserve its include organization.
- Preserve namespace conventions.
- Preserve class organization.
- Preserve header/source separation.
- Follow existing constructor and destructor patterns.
- Follow existing memory-management conventions.
- Follow existing callback and event conventions.
- Follow existing logging patterns.
- Follow existing exception and error-handling conventions.
- Follow existing CMake target conventions.

Do not reformat unrelated files.

Do not run a repository-wide formatter unless explicitly required and the resulting diff is reviewed.

## 14.3 Binary Compatibility

SRO_DevKit is designed around compatibility with the original game client.

Therefore:

- Prefer existing DevKit abstractions.
- Use verified interfaces.
- Preserve original binary layouts.
- Avoid unnecessary raw assembly.
- Avoid unsafe hooks where framework-supported interfaces exist.
- Avoid incompatible compiler assumptions.
- Preserve required target architecture.
- Verify client function signatures.
- Verify UI object lifetime.
- Verify memory ownership.
- Verify thread behavior.

Do not replace an existing DevKit mechanism with an unrelated implementation without documenting why.

## 14.4 Native UI Development

Follow the actual DevKit UI architecture.

Before implementing new windows:

1. Study existing UI classes.
2. Study existing interface creation methods.
3. Study event handling.
4. Study window lifecycle.
5. Study input handling.
6. Study existing resource loading.
7. Study client communication.
8. Build a reusable UI component layer.

Every new UI component must follow the existing framework's patterns.

## 14.5 CMake and Build Rules

- Preserve existing CMake architecture.
- Use existing target definitions.
- Follow current compiler options.
- Respect required DirectX SDK dependencies.
- Respect legacy compiler requirements.
- Preserve architecture-specific build settings.
- Keep build options explicit.
- Avoid hardcoded local paths.
- Keep external dependencies controlled.
- Validate Debug and Release builds.

---

# 15. DUCKSOUP CODING STYLE AND ENGINEERING RULES

Actual source:

https://github.com/ducksoup-sro/ducksoup.git

Plugin source:

https://github.com/ducksoup-sro/plugins.git

DuckSoup is a C# packet filter for vSRO v188.

Its public README identifies quality, maintainability, and stability as core priorities and documents its current .NET 10 / C# 14 target.

The checked-out repository's actual project files remain authoritative.

## 15.1 Mandatory First Step

Inspect:

- `.editorconfig`
- `.csproj`
- `.sln`
- `Directory.Build.props`, if present.
- `Directory.Build.targets`, if present.
- Existing namespaces.
- Existing classes.
- Interfaces.
- Packet handlers.
- Session implementation.
- Plugin APIs.
- Configuration models.
- Dependency injection patterns, if present.
- Logging patterns.
- Async patterns.
- Existing tests.

Do not create an unrelated architecture before understanding the existing one.

## 15.2 C# Coding Standards

- Follow `.editorconfig`.
- Follow existing namespace organization.
- Follow existing class and method naming.
- Follow existing access modifier conventions.
- Follow existing nullable reference type settings.
- Follow the actual target framework.
- Follow the actual C# language version.
- Preserve project-specific analyzers and warnings.
- Follow existing dependency injection patterns.
- Follow existing configuration patterns.
- Follow existing logging abstractions.

Use modern C# features only when supported by the actual project target and existing architecture.

Do not downgrade or upgrade the target framework without an explicit compatibility analysis.

## 15.3 Async and Runtime Engineering

Use asynchronous operations appropriately.

- Avoid blocking async code.
- Avoid unnecessary thread creation.
- Avoid uncontrolled background loops.
- Support cancellation.
- Dispose resources correctly.
- Handle socket failures.
- Handle connection shutdown.
- Avoid unbounded queues.
- Avoid unbounded memory allocation.
- Protect shared state.
- Prevent duplicate processing.
- Keep packet processing efficient.
- Measure performance before optimizing.

Do not use `async void` except for framework-required event handlers.

## 15.4 Packet Processing

Follow the existing PacketHandler architecture.

- Use verified opcode definitions.
- Validate packet structure.
- Validate packet length.
- Validate session state.
- Avoid unnecessary allocations.
- Avoid unnecessary LINQ in hot paths.
- Avoid repeated database lookups per packet.
- Use appropriate collections.
- Use safe buffer management.
- Avoid blocking database calls in packet processing.
- Preserve packet ordering where required.
- Handle malformed packets safely.
- Log security events without flooding logs.

Do not blindly replace an existing collection or packet dispatch mechanism without profiling and compatibility testing.

## 15.5 Plugin Standards

Follow the actual DuckSoup plugin contracts.

Every plugin must have:

- Clear responsibility.
- Explicit dependencies.
- Defined initialization.
- Defined shutdown.
- Configuration.
- Error handling.
- Logging.
- Version compatibility.
- Permission requirements.
- Runtime status.
- Tests where practical.

Avoid circular dependencies between plugins.

Avoid placing feature-specific business logic directly into core packet processing unless required by the architecture.

## 15.6 Database and Configuration

- Use existing database abstractions.
- Use parameterized SQL.
- Avoid SQL injection.
- Avoid blocking database work.
- Use explicit transactions where required.
- Respect connection lifetimes.
- Validate configuration at startup.
- Support configuration reload only where safe.
- Never silently ignore invalid settings.

## 15.7 Performance and Stability

DuckSoup's stated philosophy emphasizes quality, maintainability, and stability.

Maintain that philosophy.

Do not prioritize the number of features over the reliability of the runtime.

Every major performance change must have measurable evidence.

---

# 16. DUCKSOUP PLUGINS CODING RULES

Treat DuckSoup Plugins as a real extension ecosystem.

Before adding modules:

- Understand the existing plugin discovery mechanism.
- Understand the plugin interface.
- Understand plugin initialization.
- Understand configuration loading.
- Understand shared APIs.
- Understand WebAPI integration.
- Understand database access.
- Understand dependency relationships.
- Understand error isolation.

Keep modules independent where practical.

Do not duplicate AutoNotice, IPLimit, DatabaseCommands, or existing functionality without first auditing the current implementation.

Refactor existing plugins only when there is a clear technical reason.

Maintain plugin compatibility with the selected DuckSoup runtime version.

---

# 17. CODING STYLE FOR CROSS-REPOSITORY INTEGRATION

The product contains multiple programming languages and separate codebases.

Do not attempt to force the same coding style on all of them.

Use explicit integration contracts.

## C++ Native Client

Follow SRO_DevKit conventions and verified original Silkroad compatibility.

## C# Filter

Follow DuckSoup conventions and actual .NET project configuration.

## C++ Server Addons

Follow the actual vSRO-ServerAddon conventions, compiler requirements, project structure, and binary integration constraints.

## SQL

Follow the existing target SQL Server conventions and the original database schema.

Use:

- Consistent object naming.
- Explicit schemas.
- Parameterized queries.
- Versioned migrations.
- Documented procedures.
- Safe transactions.
- Explicit error handling.
- Appropriate indexes.
- Non-destructive upgrades.

Do not assume that original Silkroad stored procedures can be freely renamed or rewritten.

## Web Management Platforms

Use one documented architecture and consistent contracts.

Keep:

- API models.
- Runtime models.
- Database models.
- UI models.

Clearly separated.

Never make browser UI state the authoritative runtime state.

---

# 18. CODING STYLE AUDIT AND VALIDATION

Before development, create:

`Documentation/Engineering/REPOSITORY_STYLE_AUDIT.md`

For each repository record:

- Language.
- Target framework.
- Compiler.
- Build system.
- Formatting rules.
- Naming conventions.
- Namespace conventions.
- Class organization.
- Memory-management conventions.
- Error-handling conventions.
- Logging conventions.
- Testing conventions.
- Dependency management.
- Existing architecture.
- Binary compatibility constraints.

Create:

`Documentation/Engineering/CODING_STANDARDS.md`

Include:

- Original Silkroad C++ standards.
- SRO_DevKit C++ standards.
- DuckSoup C# standards.
- DuckSoup Plugins standards.
- ServerAddon C++ standards.
- SQL standards.
- Cross-repository integration standards.

## Style validation

Before submitting changes:

1. Build the affected projects.
2. Run available formatters.
3. Run existing analyzers.
4. Run static checks where available.
5. Review the diff.
6. Confirm unrelated files were not reformatted.
7. Verify naming and architecture consistency.
8. Confirm no binary compatibility assumptions were broken.

Do not create new formatting rules that conflict with the existing repository configuration.

---

# 19. ADDITIONAL REQUIRED DOCUMENTATION

Create these files:

`Documentation/Research/COMMERCIAL_FILTER_FEATURE_COMPARISON.md`

`Documentation/Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md`

`Documentation/Research/FEATURE_COVERAGE_GAP_ANALYSIS.md`

`Documentation/Architecture/FEATURE_SIDE_DEPENDENCY_MATRIX.md`

`Documentation/Engineering/CODING_STANDARDS.md`

`Documentation/Engineering/REPOSITORY_STYLE_AUDIT.md`

`Documentation/Engineering/SILKROAD_NATIVE_COMPATIBILITY_RULES.md`

`Documentation/Engineering/SRO_DEVKIT_EXTENSION_RULES.md`

`Documentation/Engineering/DUCKSOUP_EXTENSION_RULES.md`

`Documentation/Engineering/DUCKSOUP_PLUGIN_DEVELOPMENT_RULES.md`

`Documentation/Engineering/SERVER_ADDON_DEVELOPMENT_RULES.md`

These documents must be based on actual checked-out source code and documented evidence.

Do not fill them with invented conventions.

---

# 20. FINAL IMPLEMENTATION REQUIREMENT

The final product must cover the researched commercial feature domains through independently implemented and tested functionality.

For every feature, the agent must answer:

1. What does the feature do?
2. Which commercial reference documents it?
3. Which existing repository component can support it?
4. Does DuckSoup need modification?
5. Does a DuckSoup plugin need to be created or extended?
6. Does SRO_DevKit need modification?
7. Does the GameServer need modification?
8. Does the ShardManager need modification?
9. Which original game database objects are involved?
10. Which product-owned database objects are required?
11. Which stored procedures or triggers are justified?
12. Which packets or opcodes are required?
13. Which native UI windows are required?
14. Which DDJ icons and client resources are required?
15. Which customer panel controls are required?
16. Which central administration controls are required?
17. Which permissions are required?
18. Can the feature be enabled or disabled live?
19. Does it require a restart, client update, or migration?
20. How will it be tested?
21. What proves that it works?

No feature should exist only as a title in the catalog.

The objective is to deliver a commercial-quality product with the broad functionality of established paid Silkroad filters, implemented using the actual four source repositories and respecting the engineering conventions of original Silkroad, SRO_DevKit, DuckSoup, DuckSoup Plugins, and vSRO-ServerAddon.

**Do not sacrifice compatibility, security, maintainability, or stability to increase the feature count.**

<!-- END VERBATIM MERGED SOURCE: Pasted text(2).txt -->

---

# 21. MANDATORY: COMPLETE SRO_DEVKIT REPOSITORY AUDIT AND TECHNICAL UNDERSTANDING

## 21.1 Objective and Repository

Before implementing or modifying any Silkroad client-side functionality, perform a complete technical audit of the entire SRO_DevKit repository:

`https://gitlab.com/florian0/sro_devkit.git`

Do not limit the investigation to `client-resources`. The objective is to understand how SRO_DevKit works internally, how it communicates with and extends the original Silkroad client, how its native UI system works, how client resources are organized and loaded, and how its components can be integrated into this product.

Treat SRO_DevKit as a technical reference and potential integration foundation, not merely a collection of example files. Do not begin client implementation until the audit is completed and documented. This requirement supplements the existing SRO_DevKit coding and integration rules; it does not replace or weaken them.

## 21.2 Complete Repository Inspection

Clone the repository and inspect the complete source tree recursively. Inspect every relevant directory, project, source file, configuration file, documentation file, build script, helper, example, and submodule. Record the exact checked-out commit and any submodule revisions used for the audit.

### A. Core Framework and Native Client Architecture

Inspect the complete source tree, including (where present):
- All C++ headers and implementation files.
- DevKit DLL architecture, initialization, entry points, and lifecycle.
- Client integration and binary compatibility mechanisms.
- Existing Silkroad class extensions and wrappers.
- Native memory structures and object representations.
- Client functions, interfaces, and internal components.
- Hooking and event integration mechanisms.
- Callback and message-processing systems.
- Threading, synchronization, error handling, logging, and debugging.
- Network message handling and packet processing.
- Extension, registration, and plugin mechanisms.

Identify exactly how the framework interacts with the original `sro_client.exe`. Distinguish verified implementation from comments, assumptions, and undocumented behavior.

### B. Native Interface and UI System

Inspect all UI-related classes, declarations, implementations, and working examples. Pay particular attention to the following classes and mechanisms where they exist:
- `CIFMainFrame`.
- `CIFWnd` and related window classes.
- `CIFButton`.
- `CIFStatic`.
- `CIFFrame`.
- `CIFNormalTile`.
- Interface Resource Manager (IRM).
- Interface registration, resource loading, creation, and destruction.
- Native window lifecycle, visibility, positioning, and rendering.
- Message maps and button callbacks/event handlers.
- Keyboard and mouse handling.
- Native Silkroad menu integration, side icons, and additional menu entries.
- Existing client UI modifications and examples.

Document how to create, register, load, display, update, interact with, and destroy a native Silkroad interface. Verify actual class names, macros, method signatures, and call sequences from source code rather than assuming that documentation examples match the checked-out revision.

### C. Complete `client-resources` Directory

Inspect `client-resources/` recursively, including every subdirectory and file. Do not assume its contents are limited to images or that every resource is used by the same UI system.

Investigate, where present:
- Media.pk2 resource structures and paths.
- TextData and localization resources.
- DDJ files.
- 2DT files.
- SRIFLib and NewInterface resources.
- Interface definitions and registration files.
- Main Menu resources.
- Side Icon resources.
- Window backgrounds, buttons, button states, icons, textures, fonts, and text definitions.
- Resource identifiers, naming conventions, dependencies, and references.
- Existing working interface examples.
- Resource generation, conversion, validation, and packaging tools.

For every example, trace the relationship between its resource files, interface definition, registration entry, C++ class, and actual client behavior. Identify exact paths and explain which files are inputs, generated outputs, or runtime resources.

### D. 2DT and NewInterface Architecture

Investigate the NewInterface implementation separately from the traditional interface workflow. Inspect SRIFLib, 2DT resource examples, NewInterface examples, resource structures and definitions, resource loading and registration, conversion/generation tools, and compatibility with the target Silkroad client version.

Determine which implementation path is appropriate for each type of feature. Never assume that traditional `resinfo` interfaces and NewInterface resources are interchangeable. If the checked-out repository does not contain enough evidence to establish a format or workflow, state that limitation explicitly rather than inventing an explanation.

### E. Documentation

Read all relevant documentation, including README files, CONTRIBUTING files, documentation under `docs/`, getting-started instructions, API/class documentation, interface development guides, debugging documentation, build instructions, architecture explanations, and code-style guidelines.

Cross-check documentation against actual implementation. If documentation and source code disagree, document the discrepancy and treat verified implementation as authoritative. Record the source paths and relevant symbols supporting each important conclusion.

### F. Build System and Development Tools

Inspect all relevant build and tooling files, including:
- `CMakeLists.txt`, CMake presets, `options.cmake`, and `cmake/`.
- `helpers/` and `scripts/`.
- `.gitmodules` and submodule configuration.
- CI/CD configuration.
- Compiler and linker configuration.
- DirectX and other external dependencies.
- Build targets and Debug/Release configurations.
- Resource processing, generation, conversion, and validation tools.
- Packaging and output structure.

Determine the actual supported build workflow and required toolchain for the target client. Do not silently change compiler settings, calling conventions, ABI assumptions, architecture, or binary compatibility requirements. Where the available environment permits, perform a clean build and preserve the exact commands and results. If a build cannot be performed, state the blocker and do not report it as successful.

### G. Repository History and Examples

Inspect relevant commit history, especially commits concerning:
- `client-resources` organization.
- Main Menu and Side Icons.
- Native interface implementation.
- NewInterface and SRIFLib.
- 2DT examples.
- Client resource loading.
- Client hooks and extensions.
- Network processing.
- Client compatibility.

Study working examples from their original commits where necessary. In particular, inspect the referenced history and examples around the `client-resources` tree and the NewInterface example commit. Do not base implementation decisions on a filename or commit title alone; inspect the changed files and trace how they are used.

## 21.3 Mandatory Client Resource Workflow Understanding

The `SRO_DevKit/client-resources` directory is a mandatory source of practical examples for the native Silkroad client UI and feature assets. Before any client-facing implementation, inspect this directory recursively and explain the actual workflow found in the checked-out repository.

For each relevant example, identify:
1. Its exact directory and file paths.
2. The purpose and format of each resource.
3. Whether it is a source asset, generated asset, registration/configuration file, or runtime resource.
4. How Media.pk2 paths and entries are organized and referenced.
5. How TextData keys and localized strings are defined and consumed.
6. How DDJ assets are referenced and what tools/workflow create or validate them.
7. How 2DT/NewInterface resources are structured and loaded, where applicable.
8. How interface definitions and registration entries connect to the resources.
9. Which native C++ class loads and uses the resources.
10. How the resulting interface is opened, updated, and interacted with in the actual client.

Do not assume that all resource formats or workflows are used by every example. Preserve the distinctions found in the repository.

### Verified Workflow Investigation Checklist

Investigate and verify the following documented patterns against the checked-out source and examples where applicable:
- Interface definition files under `Media/resinfo/`.
- Interface registration through `Media.pk2/resinfo/ginterface.txt` or the appropriate screen-specific registration files such as `ps*.txt`.
- Native C++ interface classes and their inheritance, including `CIFMainFrame` where applicable.
- Dynamic creation and message-map macros, including `GFX_DECLARE_DYNCREATE` and `GFX_DECLARE_MESSAGE_MAP`, if present in the target revision.
- Lifecycle methods such as `OnCreate` and the actual resource-loading sequence.
- IRM methods such as `LoadFromFile` and `CreateInterfaceSection`, if present and applicable.
- Native control IDs, resource object lookup such as `GetResObj`, and button/event handlers such as `ONG_COMMAND`, using the actual signatures in source.
- `OnUpdate` or equivalent per-frame callbacks and their performance implications.

These are investigation targets, not permission to assume a method or macro exists. Confirm every symbol and signature before documenting or using it.

### Feature-to-Resource Mapping

For every feature requiring a client UI, maintain a mapping that includes:
- Feature name and identifier.
- Main Menu or Side Icon entry.
- Native window/interface.
- Interface definition and registration files.
- DDJ assets and resource references.
- 2DT/NewInterface resources, if applicable.
- TextData keys and translations.
- Media.pk2 paths and required entries.
- Native C++ class and relevant source files.
- Button and interaction handlers.
- Client-to-server communication.
- Server-side implementation.
- Database/configuration dependencies.
- Build/package inclusion and client test evidence.

A visible icon alone does not constitute a completed feature.

## 21.4 Required Technical Audit Deliverables

Save all reports inside the product repository. Do not merely print findings in the agent conversation. Create and maintain:

`docs/audit/SRO_DEVKIT_FULL_REPOSITORY_AUDIT.md`

Include repository structure, audited commit, architecture overview, core framework components, native client integration, important classes and responsibilities, initialization and lifecycle, UI architecture, resource architecture, build system, dependencies, verified examples, limitations, and compatibility issues.

`docs/audit/SRO_DEVKIT_SOURCE_CODE_MAP.md`

Include important source directories and exact header/implementation paths, class relationships, entry points, initialization flow, UI implementation locations, network implementation locations, and resource-loading implementation.

`docs/audit/SRO_DEVKIT_CLIENT_RESOURCES_INVENTORY.md`

Include a complete inventory of `client-resources/` with exact paths, filenames, extensions, resource types, purpose, dependencies, referencing interface/feature, loading and registration mechanism, related C++ implementation, and whether each resource is a verified working example or an unverified asset.

`docs/audit/SRO_DEVKIT_NATIVE_UI_WORKFLOW.md`

Document the verified end-to-end process for creating native Silkroad interfaces, including resource definitions, registration, C++ classes, event handlers, loading, rendering, interaction, and actual client testing.

`docs/audit/SRO_DEVKIT_BUILD_AND_TOOLCHAIN.md`

Document the complete build environment, dependencies, CMake configuration, build commands, supported compilers, architecture constraints, and successful build verification (or exact blockers).

`docs/architecture/DEVKIT_INTEGRATION_STRATEGY.md`

Explain exactly how DevKit will be used within this product, which parts can be reused, which parts require extensions, which parts must remain independent, and the technical/legal constraints affecting each decision.

Also create or update:

`docs/architecture/FEATURE_TO_CLIENT_RESOURCE_MATRIX.md`

Map every client-facing feature to its Main Menu/Side Icon entry, interface, DDJ, 2DT, TextData, Media.pk2 resources, native code, packet/network dependencies, server implementation, database dependencies, and test evidence. Mark genuinely inapplicable resource types as N/A with a reason; do not leave unexplained blanks.

## 21.5 Integration With This Product

After completing the audit, map DevKit capabilities to the existing product architecture. The product includes native Silkroad client UI, Main Menu, Side Icons, feature windows and panels, client-side feature controllers, server-side functionality, packet communication, database integration, customer Management Panel, and Central Product Administration.

For every proposed client feature, determine:
1. Can existing DevKit functionality implement it?
2. Which existing classes and methods are relevant?
3. Which resource files and registration entries are required?
4. Which client hooks or callbacks are needed?
5. Does it require a new native C++ class or an extension to an existing class?
6. Does it require Media.pk2 changes?
7. Does it require TextData changes?
8. Does it require DDJ or 2DT resources?
9. Does it require new packets, opcodes, or network handlers?
10. What server and database dependencies exist?
11. How will the feature be configured and administered?
12. How will it be tested inside the actual target client?

Do not force every feature into DevKit if the source shows that another agreed component owns that responsibility. Use DevKit for the client responsibilities it actually supports and preserve the established DuckSoup, DuckSoup Plugins, ServerAddon, database, and management-panel boundaries.

## 21.6 Mandatory Implementation Rules

- Use the original Silkroad client UI, not an external replacement UI or unrelated overlay.
- Preserve native client behavior and compatibility.
- Follow actual DevKit implementation patterns and the checked-out repository's code style.
- Reuse existing verified resources and examples when appropriate.
- Do not create duplicate resource-loading systems without a documented technical justification.
- Do not invent resource formats, file paths, APIs, macros, or unsupported capabilities.
- Do not create placeholder interfaces or decorative icons without working functionality.
- Do not leave buttons without real event handlers.
- Do not place server-authoritative logic exclusively inside the client.
- Do not perform heavy operations every frame in `OnUpdate()` or equivalent callbacks.
- Preserve existing functionality and isolate changes.
- Include all required resource files and registration changes in the correct build/package workflow.
- Test actual resource loading and interaction inside the target Silkroad client, not only in a source-level mock or screenshot.
- Record test results and known limitations.

## 21.7 Compatibility and Licensing Gate

The product's target baseline is vSRO 1.188. Verify all relevant DevKit assumptions against the actual target client binaries, source availability, packet protocol, and resource formats. Document binary compatibility, compiler and ABI requirements, memory structure assumptions, calling conventions, hook compatibility, client-version dependencies, DirectX dependencies, and resource-format compatibility.

Read and review the repository's `LICENSE`/`LICENSE.txt` and all relevant third-party dependency licenses before copying, modifying, incorporating, or redistributing DevKit code or assets in a commercial product. Clearly distinguish:
- Code that can legally be incorporated.
- Code that may only be used as a reference.
- Dependencies with separate licenses.
- Components requiring replacement or independent implementation.

Do not assume that public source availability grants commercial redistribution rights. Escalate unclear licensing questions rather than making unsupported legal conclusions.

## 21.8 Audit Completion Gate

The audit is NOT complete merely because the repository was cloned or the README was read. Completion requires:
- Full source-tree and relevant submodule inspection.
- Relevant implementation files read and mapped.
- `client-resources` inventoried recursively.
- Working resource examples traced from assets to client behavior.
- Native UI architecture understood and documented.
- 2DT/NewInterface investigated separately.
- Build process and toolchain verified or blockers documented.
- Relevant commit history examined.
- Compatibility issues documented against vSRO 1.188.
- Licensing and third-party dependencies reviewed.
- All required reports saved inside the project.

At the end, provide a technical summary identifying:
1. What SRO_DevKit actually provides.
2. How its internal architecture works.
3. How its native UI system works.
4. How client resources are structured and loaded.
5. How 2DT/NewInterface works, to the extent verified.
6. Which components can be integrated.
7. Which components need extensions.
8. Which components cannot safely or legally be reused.
9. The exact implementation strategy for this product.
10. What was built and tested, and what remains blocked.

Only after these deliverables are complete may client-side implementation proceed. Once the audit is complete, use its findings to implement and test the approved integration within the product, following all existing AGENT.md requirements. Do not stop at analysis, but do not bypass the audit or compatibility/licensing gates.

---

# 22. MANDATORY CLIENT-RESOURCES EXAMPLE REUSE AND FEATURE ASSET RULES

The DevKit's `client-resources` directory contains practical examples and establishes the resource locations and conventions that the agent must investigate and follow. It is not sufficient to know that the directory exists: inspect its real contents and trace the complete example workflow before creating or changing client assets.

Before any client-facing implementation:
1. Locate and inspect the entire `SRO_DevKit/client-resources` tree recursively.
2. Identify the exact locations, file formats, naming conventions, dependencies, and examples for Media.pk2 resources, TextData, DDJ, 2DT, Main Menu, Side Icons, windows, buttons, and feature UI assets.
3. Identify any scripts, generators, converters, editors, packers, or build tools used to create or package these resources.
4. For each relevant example, inspect how its menu entry or side icon opens a native interface or triggers an action, and trace the implementation into the client code and any server/network integration.
5. Reuse the established DevKit workflow and compatible existing assets when appropriate. Do not invent new paths or duplicate existing assets without a documented reason.

For every feature, create a feature-to-resource mapping containing at least: Feature, Main Menu Entry, Side Icon, Native Window, Interface Definition, Registration Entry, DDJ, 2DT, TextData, Media.pk2 Path, Native Client Code, Network/Packet Integration, Server Logic, Database Dependencies, Packaging, and Test Evidence. Mark an item N/A only when it is genuinely not required and explain why.

Every new or modified resource must be included in the appropriate build and delivery package, preserve target-client compatibility, and be tested in the actual client. Verify that icons and windows load, text resolves, controls respond, and actions reach the correct authoritative server-side implementation. Avoid unrelated Media.pk2 changes and preserve existing customer resources wherever possible.

Before implementation, document the exact `client-resources` tree and explain at least one complete existing example from resource files through registration and native C++ behavior. A feature is not complete because an icon is visible: its assets, UI, interaction, network communication, server behavior, database dependencies, configuration, and tests must all be accounted for.

---

# 23. FINAL EXECUTION DIRECTIVE — START WORK IMMEDIATELY

## 23.1 Objective

You are now required to begin actual product engineering work. The goal is to deliver a fully working, tested, production-ready commercial Silkroad Online filter and management platform—not merely research, architecture proposals, audit reports, or unfinished modules.

Read and follow the entire `AGENT.md`. All earlier architecture, compatibility, licensing, security, quality, and implementation requirements remain in force. This directive adds execution urgency; it does not waive any mandatory audit, safety, compatibility, or licensing gate.

## 23.2 Establish the Workspace Baseline Immediately

1. Inspect the current workspace and identify the actual checked-out locations and versions of the four foundation repositories:
   - DuckSoup.
   - DuckSoup Plugins.
   - SRO_DevKit.
   - vSRO-ServerAddon.
2. Verify repository remotes, branches, commits, uncommitted changes, submodules, project files, and existing build outputs.
3. Read the complete project instructions and inspect the existing implementation before changing files.
4. Preserve existing working functionality and user changes. Never overwrite, reset, clean, or replace user work without explicit authorization.
5. Establish a reproducible baseline: record current build results, test results, known errors, target binaries, database assumptions, and environmental limitations.
6. Create or update the required audit and status documents inside the project, using verified facts and exact repository paths.

Do not assume a repository is present merely because it is named in this document. If a foundation repository is missing, identify the precise missing dependency and continue all independent work that can safely proceed.

## 23.3 Move From Analysis to Implementation

Perform the mandatory initial inspection and dependency analysis needed to make safe engineering decisions, then start implementation immediately. Do not wait for the user to approve routine technical decisions or repeatedly ask what to do next.

The audit is an engineering input, not the final deliverable. Do not spend the entire task producing reports while leaving the product unchanged. Work in small, verifiable implementation milestones and keep the documentation synchronized with the actual code.

If a required gate genuinely blocks one implementation path—for example, an unverified binary layout, incompatible target version, unresolved license condition, or unavailable toolchain—document the exact evidence and blocker, do not guess, and continue with independent work or a compliant alternative.

## 23.4 Implementation Workstreams and Priority

Use the following priority as the default. Adjust ordering only when the verified dependency graph requires it, and document the reason:

1. Product architecture, repository integration, shared contracts, build infrastructure, and reproducible development workflow.
2. DuckSoup packet-filter runtime integration and lifecycle.
3. DuckSoup Plugins integration, plugin contracts, feature registration, configuration, and isolation.
4. vSRO GameServer and ShardManager integration.
5. Product-owned database schema, migrations, stored procedures, triggers, runtime data access, and safe integration with customer game databases.
6. SRO_DevKit native Silkroad client integration, after its source, binary compatibility, resource workflow, and licensing have been verified.
7. Native Main Menu, Side Icons, windows, controls, DDJ, 2DT, TextData, Media.pk2 resources, packaging, and actual-client validation.
8. Customer Management Panel with real backend/runtime integration.
9. Central Product Administration for customers, licenses, packages, releases, and platform operations.
10. Security, permissions, audit logs, monitoring, analytics, automation, installer, updater, recovery, rollback, and release engineering.

Do not build disconnected demonstrations. Implement vertical feature slices that connect the required client, packet, server, database, and management layers.

## 23.5 Definition of a Real Feature

For every feature, identify and implement all applicable layers:

- Actual domain logic and runtime behavior.
- Database tables, indexes, constraints, stored procedures, triggers, and migrations where required.
- Packet definitions, validation, dispatch, and client/server communication where required.
- Native Silkroad client UI, resources, controls, and interaction where required.
- Server-side authoritative behavior and permission checks.
- Customer Management Panel configuration and operational controls.
- Central administration or licensing integration where required.
- Configuration validation, defaults, persistence, and effective runtime state.
- Logging, error handling, observability, and auditability.
- Automated tests, integration tests, and runtime acceptance evidence.
- Installation, upgrade, compatibility, and rollback handling where applicable.

A visible toggle is not an implementation. A database table without working application logic is not a completed feature. A client icon without a functional interaction is not a completed feature. A successful compilation alone is not proof of runtime correctness.

Never allow the client to execute arbitrary SQL or become the authority for privileged game operations. Validate requests and enforce authorization and game rules on the trusted server side.

## 23.6 Continuous Build and Verification

After each meaningful milestone:

1. Build every affected project in the relevant supported configuration.
2. Run the focused unit and integration tests.
3. Run database migration and schema validation against isolated test databases, never an active customer database unless explicitly authorized.
4. Verify packet serialization, dispatch, validation, and compatibility where applicable.
5. Verify native client resource loading and interactions in the actual target client where the environment permits.
6. Check logs, error paths, permissions, concurrency, and failure recovery.
7. Fix regressions before marking the milestone complete.
8. Record exact commands, environment, results, and remaining limitations.

Do not postpone all testing until the end. Do not claim a test passed unless it was actually executed and its result was observed. Distinguish compile-verified, unit-tested, integration-tested, and runtime-verified behavior.

## 23.7 Independent Engineering Decisions and Blockers

Make ordinary engineering decisions independently, using the existing architecture, verified source behavior, compatibility requirements, and established code style. Do not repeatedly interrupt implementation for routine approvals.

Never fabricate completed functionality, test results, compatibility, or release readiness. Never silently replace a difficult requirement with a mock, placeholder, fake toggle, hardcoded success response, or superficial implementation.

When blocked:
- Record the exact blocker, evidence, affected files/components, and why it prevents the intended implementation.
- Identify whether the blocker is environmental, technical, compatibility-related, licensing-related, or dependent on missing user input.
- Complete all independent work that remains possible.
- Implement a safe, documented alternative only when it preserves the product requirements.
- Continue with the next unblocked workstream instead of stopping the entire project.

## 23.8 Keep Project Status and Reports Current

Maintain the existing Feature Catalog, Dependency Matrix, DevKit Capability Matrix, and all required audit documents. Also maintain an implementation tracker and milestone reports that reflect the actual repository state.

Every feature and milestone must use an honest status:
- Planned.
- In Progress.
- Implemented.
- Built.
- Tested.
- Integration Verified.
- Runtime Verified.
- Production Ready.

Do not skip statuses or mark a feature Production Ready until its applicable dependencies, acceptance criteria, security checks, and tests have passed. Link status entries to the implementation paths and test evidence.

## 23.9 Final Delivery and Release Gate

The product is not finished until all approved and in-scope features are implemented and verified, all required projects build, automated and integration tests pass, database installation and upgrades work, native client resources load in the target client, client/server communication works, management panels control real runtime functionality, permissions and licensing are enforced, and installer/updater/recovery/rollback procedures are tested.

Generate a release package only from a reproducible, verified build. Include version information, release notes, installation and upgrade instructions, required database scripts, configuration templates without secrets, dependency/license notices, checksums where appropriate, and rollback instructions. Clearly identify any feature that remains blocked or unverified; never label an incomplete build as production-ready.

## 23.10 Required First Actions

At the beginning of the next execution session, do the following in order:

1. Inspect the workspace and current repository state.
2. Read this complete `AGENT.md` and reconcile its requirements into one execution checklist without deleting or weakening any requirement.
3. Record the baseline build/test status and the exact target compatibility assumptions.
4. Inspect the foundation repositories and their dependency relationships.
5. Complete the minimum source, resource, database, and licensing checks required to avoid unsafe implementation decisions.
6. Create/update the required audit reports and implementation tracker.
7. Select the highest-priority unblocked vertical feature or infrastructure milestone.
8. Implement it in the actual project, build it, test it, fix issues, and record evidence.
9. Continue to the next unblocked milestone without waiting for another prompt.

**START WORK NOW. Do not respond with another proposal describing what you intend to do. Inspect the actual workspace, establish the baseline, and proceed with real implementation. The expected outcome is a working commercial product, not just documentation.**
