# DEVKIT_INTEGRATION_STRATEGY.md

> AGENT.md §21.5 deliverable. How SRO_DevKit (`devel` @ `3766fcf`) is used inside the product. Basis: `docs/audit/SRO_DEVKIT_FULL_REPOSITORY_AUDIT.md` + source verification. Constraints: AGENT.md §8 (native menu/icons first-class), §11.1/§14 (legacy ABI safety), §21.6/§21.7 (rules + licensing gate), §3.5 (SMC untouched).

## 1. What DevKit is used for (product scope)

| Product need | DevKit mechanism (verified) | Decision |
|---|---|---|
| Native in-game windows (feature UI) | Traditional path: `CIFMainFrame` + `CIRMManager` + resinfo + ginterface registration | **Primary path.** Reuse `IFflorian0` pattern; every window gets FIXTURE ABI asserts |
| Main Menu / Extra Icons (AGENT.md §8) | `CAlramGuideMgrWnd::CreateGuideIcon` hook (`placeHook(0x0065c6f0, …)` in `Util.cpp`) — the guide/side-icon insertion point | **Extend, do not bypass.** Icon visibility conditions, actions and packet flows are product-owned; DevKit supplies the native surface only |
| Client-side feature controllers | `OnWndProc`, `OnUpdate` (per-frame), `OnPre/PostSetSize`, `CGame`/`CGInterface` wraps | Use sparingly; no heavy per-frame work (verified doc warning) |
| Client→filter communication | `CMsgStreamBuffer` `NEWMSG/SENDMSG` + `IsOpcodeSupported`; opcode space cross-checked vs DuckSoup PacketLibrary (177 matched / collisions checked in `CLIENT_SERVER_PACKET_FLOW.md`) | New authenticated action packets must pass the collision check and DuckSoup-side handlers |
| Client presentation features (colors, item links, HUD extras later) | `OverrideObject<T, vtable>` pattern + `CONFIG_*` build switches | Feature-by-feature decision with FIXTURE-based ABI work; each becomes a catalog row with DDJ/TextData evidence |
| Dev tooling | ImGui windows + InterfaceDebugger | Dev-only builds (`CONFIG_IMGUI` off for release) |

## 2. Reuse / extend / keep independent (§21.5)

- **Reuse as-is**: BSLib runtime-class + message-map system; `support` hook primitives + AbiTest fixtures; `CIRMManager`; `SRIFLib` NIF wrappers; ClientLib control classes; ClientNet send path; resource conventions (resinfo/ginterface/TextData/DDJ/2DT).
- **Extend (product code lives in DevKit repo or product-side DevKit plugin tree — decision below)**: new `CIF*` windows per feature, guide-icon entries, authenticated action senders, resource merge tooling.
- **Keep independent (never in DevKit)**: game-authoritative logic (ServerAddon), packet policy (DuckSoup/plugins), panel/licensing (platform tree), DB migrations (platform tree).

## 3. Where product client code lives

Decision: a **separate CMake target inside the SRO_DevKit repo tree** (new subfolder, e.g. `source/ProductDLL/`) that links the same libs — mirroring `DevKit_DLL` — so upstream hooks stay untouched and the product DLL is independently versioned. Product-specific `resinfo/2DT/TextData` files live under `client-resources/product/<feature>/` following the verified example layout. Alternative (product code outside the repo) was rejected: the hard-coded client addresses and FIXTURE macros demand in-tree consistency with the audited checkout.

## 4. Technical/legal constraints (§21.7)

1. **Address lock-in**: ~30 hard-coded 1.188 addresses — every release must pin the exact supported `sro_client.exe` build (hash recorded in compatibility matrix); mismatch = BLOCKED, no guessing offsets.
2. **ABI discipline**: FIXTURE (`ENSURE_SIZE/ENSURE_OFFSET`) on every touched class; no STL across boundaries (BSLib `n_*` types only); static CRT.
3. **License**: DevKit = DBAD (commercial-redistribution review pending, blocker B-6); build-time deps `dxsdk9b-minimal` (license unverified in-tree) and `imgui v1.67` (upstream MIT; verify vendored copy at build). No upstream contribution without authorization; no pushes (AGENT.md §7).
4. **No decorative UI**: every icon/window/button ships with its real handler, packet, server-side allowlist, and audit path (AGENT.md §8/§21.6).
5. **Runtime verification gate**: no client feature may pass `IMPLEMENTED` until load-tested in the pinned client per `SRO_DEVKIT_BUILD_AND_TOOLCHAIN.md` §5.

## 5. Execution order (after audit gate — this document)

1. `source/ProductDLL/` skeleton + first window (Main Menu "Events" entry → native window) behind `ONG_COMMAND`.
2. Guide-icon entries wired to product actions (validated URL + authenticated server ops).
3. Resource pipeline script: merge `client-resources/product/**` into a *copy* of Media.pk2 + ginterface/TextData merge (PK2 tooling selected/built then).
4. Per-feature client rows in `FEATURE_TO_CLIENT_RESOURCE_MATRIX.md` as they land.
