# SRO_DEVKIT_FULL_REPOSITORY_AUDIT.md

> AGENT.md §21.4/§21.8 deliverable. Audited checkout: `sro_devkit` branch `devel` @ `3766fcfb85a02b03c653964bf698bfd7a7cbc6be` (remote: https://gitlab.com/florian0/sro_devkit.git). Audit date: 2026-12-27. No submodules (`.gitmodules` absent), no LFS pointers, clean working tree at audit time.
> Evidence policy: every claim cites a path/symbol in the checkout. Documentation-vs-source discrepancies are flagged explicitly.

## 1. What SRO_DevKit actually provides (§21.8 summary, item 1)

SRO_DevKit is a C++ framework that produces **`DevKit_DLL`** — a DLL loaded into the original `sro_client.exe` (vSRO 1.188, x86) which:

1. Installs hooks into the client (vtable hooks, address patches, trampolines) at `DLL_PROCESS_ATTACH` — `source/DevKit_DLL/src/Util.cpp` `Setup()`, `DllMain.cpp`.
2. Registers **new runtime classes** into the client's own RTTI-like class registry (`CGfxRuntimeClass`) so the client can instantiate custom UI windows from resinfo/2DT files — `Util.cpp` `InstallRuntimeClasses()` (thunk to client fn `0x00B9C9C0`), `DllMain.cpp` `RegisterObject(&GFX_RUNTIME_CLASS(...))`.
3. **Overrides existing client classes** by replacing vtables at hard-coded addresses (`OverrideObject<CIFChatOptionBoard, 0x00eec128>()` etc., `DllMain.cpp`) — this hard-codes compatibility to one specific client build.
4. Provides a **reconstructed client SDK**: `ClientLib` (252 files, UI/PS/game classes with ABI fixtures), `SROInterfaceLib` (28 files, `IF*` traditional + `NIF*` NewInterface controls), `GFXMainFrame`/`GFX3DFunction`/`FM` (engine-side window + 3D framework), `ClientNet` (networking surface), `BSLib` (foundation: runtime class system, message maps, custom STL `n_map`/`n_string` to avoid STL across ABI, memory pools), plus `NavMesh`, `MathHelpers`, `TypeId`, `support` (hook primitives + ABI fixtures), and an ImGui debug tooling layer (16 tool windows) gated by `CONFIG_IMGUI`.

## 2. Architecture overview (§21.8 item 2)

- **Entry**: `DevKit_DLL/src/DllMain.cpp` — `DLL_PROCESS_ATTACH` → `Setup()` (hooks) → `RegisterObject(...)` for example windows → `OverrideObject<...>` for selected replacements → ImGui handlers (optional) → `OnPreInitGameAssets(InstallRuntimeClasses)`.
- **Hook layers** (`DevKit_DLL/src/hooks/`): `Hooks.{h,cpp}` (multi-handler registration: OnEndScene/OnCreate/OnWndProc/OnPre|PostSetSize/OnPre|PostLoadGameOption/OnPre|PostInitGameAssets, `RESULT_PASS`/`RESULT_DISCARD`), `GFXVideo3d_Hook` (D3D9 pipeline: CreateThings/EndScene/SetSize via vtable `0x00E0963C` slots 17/26/20), `WndProc_Hook` (Win32 messages, patched at `0x00831337+4`), `CGame_Hook` (LoadGameOption `0x008491d1`, InitGameAssets `0x00832a11`).
- **Class registration**: `BSLib/_internal/_BSDynamic.h` — MFC-style `CGfxRuntimeClass` with `GFX_DECLARE_DYNCREATE` / `GFX_IMPLEMENT_DYNCREATE(class, base)` (factory `CreateObject`/`DeleteObject`, class chain); `GFX_DECLARE_DYNAMIC_EXISTING(class, vtableAddr)` binds runtime info of existing client classes via `GlobalVar<CGfxRuntimeClass, addr>`. Comment in `InstallRuntimeClasses`: Joysize's (`sic`) client uses `==` on `GFX_RUNTIME_CLASS`, so existing classes must not be injected, only overridden.
- **UI creation**: two verified paths — traditional `CIF*` via `CIRMManager` (see NATIVE_UI_WORKFLOW doc) and NewInterface `CNIF*` via 2DT resources + `ONG_SRO_INTERFACE_PARSE` (see §5 here and the workflow doc).
- **Network**: `ClientNet` (`CClientNet::get()` singleton at `0x0115B0C0`, `IClientNet` vtable incl. `Login`, `SendShardlistRequest`, `IBUV_confirm`); `CMsgStreamBuffer` with `NEWMSG(msgid)/SENDMSG()` macros, `IsOpcodeSupported`, client mem-pool binding `GlobalVar<CMemPool<'MSG'1>, 0x00EECD98>`; packet-handler registration intercepts via `CNetProcessIn/Second/Third::RegisterPacketHandlers` (verified patch points `0x0084c9bf`, `0x00898656`, `0x008a4876` in `Util.cpp Setup()`; full table in SOURCE_CODE_MAP §2.1).
- **Game integration**: `CGame`/`CGInterface` wraps (e.g. `CGInterface::OnCreateIMPL` thunk to `0x0078c910`, `OnTimerIMPL` autopotion timers then fallback `0x00789820`), entity wrappers `CICUser/CICharactor/CICPlayer/CICMonster` (`Func_15` hooks), `QuickStart` auto-login dev helper (INI `Setting/CPSQuickStart.ini`, disabled by default).

## 3. Native UI system (§21.8 item 3 — summary; full workflow in NATIVE_UI_WORKFLOW doc)

Traditional path (verified): class extends `CIFMainFrame` (`ClientLib/src/IFMainFrame.h`) with `GFX_DECLARE_DYNCREATE` + `GFX_DECLARE_MESSAGE_MAP`; `OnCreate(long)` calls `CIRMManager::LoadFromFile("resinfo\\<file>.txt")` + `CreateInterfaceSection("Create", this)`; controls looked up via `m_IRM.GetResObj<T>(id, 1)` (`IRMManager.h`; typed lookup **thunks to client `0x008B51F0`, type never validated** — documented hazard); interaction via `ONG_COMMAND(id, &handler)` (`BSLib/_internal/_BSMsg.h`); per-frame `OnUpdate()` runs synchronously once per frame (doc warning + `docs/user-interface/creating-windows.md`).

NewInterface path (verified): class extends `CNIFMainFrame` (`SROInterfaceLib/src/SRIFLib/NIFMainFrame.h`); 2DT resource embeds the class name (verified by hex inspection: `nifkyuubi09.2dt` begins `05 00 00 00` + `"CNIFKyuubi09"`; `nifundermenubar.2dt` begins `6f 00 00 00` + `"CNIFUnderMenuBar"`); message map uses `ONG_SRO_INTERFACE_PARSE()` routing `GFX_WM_SROIF_PARSE` to `OnSROInterfaceCreate(int,int)` (called at end of 2DT parse; "OnCreate is useless" per `NIFKyuubi09.h` comment); instantiation via `CNInterfaceManager::InstantiateDimensional(p2DFilePath, pParent, b)` thunk to client `0x00469140` (`NInterfaceResource.cpp`).

## 4. ABI verification discipline (critical asset)

Every reconstructed class carries compile-time layout assertions — `support/include/support/AbiTest.h` with `BEGIN_FIXTURE()/ENSURE_SIZE(0x…)/ENSURE_OFFSET(member, 0x…)/END_FIXTURE()/RUN_FIXTURE(class)`; e.g. `CIFMainFrame` (`ENSURE_SIZE(0x7bc)`, members at 0x7b0/0x7b4/0x7b8), `CNIFUnderMenuBar` (size 0x4a8, `m_pMySlots` at 0x3d4), `CIRMManager` (m_interfacemap 0x00, m_str 0x10). Original function addresses are annotated `/// \address 00816F20`. BSLib ships `custom_stl.h` (`n_map`, `n_string`) precisely to avoid STL objects crossing the ABI; `source/tests/vc80-stl.cpp` tests VC80 (VS2005) STL behavior. **Product rule: any DevKit-derived class must keep the FIXTURE pattern; never pass standard STL across client interfaces** (AGENT.md §11.1).

## 5. 2DT / NewInterface vs traditional resinfo (§21.8 item 5 — verified extent)

- Traditional: text resinfo (`Media/resinfo/*.txt`), controls instantiated by `CIRMManager::CreateInterfaceSection`; class resolved via DYNCREATE registry after `InstallRuntimeClasses`.
- NewInterface: binary 2DT (`Media/res_ui/*.2dt`) embedding the target class name + control tree parsed by the client's NewInterface engine; class must be registered via `GFX_DECLARE/IMPLEMENT_DYNCREATE` and handled with `ONG_SRO_INTERFACE_PARSE`. `SRIFLib` provides `CNIF*` control wrappers (NIFWnd, NIFButton, NIFStatic, NIFGauge, NIFTileWnd, NIFWorldMap, NIFCommunityWnd, NIFGuildWnd, NIFUnderMenuBar, NIFTextBoard, NIFDragableArea, NIFBlockWnd, NIFMainFrame, NIFFrame, IFSlotWithHelpEx, GNFontChar…).
- **Known unknowns (do not invent)**: full 2DT binary grammar (only header verified), whether 2DT requires `ps*.txt`/ginterface registration in 1.188, DDJ↔2DT texture binding details. `docs/networking/basic-concept.md` and `docs/extensions.md` are **empty stubs** (1 line each) — documentation gap flagged.

## 6. Resource architecture + build system (§21.8 items 4, 6 — details in dedicated docs)

`client-resources/` = 8 files (full inventory in CLIENT_RESOURCES_INVENTORY doc): traditional example (resinfo + ginterface + textuisystem), NewInterface examples (2×2dt), old-underbar feature assets (2 ddj + 1 2dt), QuickStart INI. Build: CMake ≥3.19 + presets (`default`, `no-imgui`), CPM fetches `dxsdk9b-minimal` (D3D9 headers/libs) + `imgui v1.67`; output `DevKit_DLL` SHARED + `tests` exe; CI builds under Wine+VS2005 (`docker/build`, `.gitlab-ci.yml`); `docs/ci.md` additionally describes a Hetzner Windows runner (two CI generations present — flag).

## 7. Verified examples (§21.8 item 8 partial)

- `IFflorian0` (traditional window: OnCreate/IRM/ONG_COMMAND/OnUpdate) — matches `docs/user-interface/creating-windows.md` step-by-step; resources present in `client-resources/examples/ifflorian0/`.
- `NIFKyuubi09` (NewInterface/2DT window) — resources `client-resources/examples/nifkyuubi09/`.
- `CIFflorian0Guide` (`ClientLib/src/IFflorian0Guide.cpp`) + `CAlramGuideMgrWnd::CreateGuideIcon` hook (`Util.cpp`, `placeHook(0x0065c6f0, ...)`) — **the closest verified mechanism to side/guide icons**; relevant to AGENT.md §8 Main Menu/Extra Icons.
- ImGui tool windows (InterfaceDebugger, EntityExplorer, Inventory, ItemData, …) — dev tooling pattern, not player-facing UI.
- Neither example has been run inside a real client in this environment (blocker B-1) — `EXISTS` at source level, runtime verification pending.

## 8. Limitations, compatibility and licensing

- **Client-build lock-in**: ~30 hard-coded addresses (vtables `0x00E0963C/0x00db95a4/0x00dd811c`, patch points, singletons) target one specific vSRO 1.188 client build. Any customer client differing in build breaks the kit. Compatibility matrix entry recorded in `FEATURE_TO_CLIENT_RESOURCE_MATRIX.md`.
- **Build lock-in**: official CI = Wine + Visual Studio 2005 (VC80), x86, static CRT (`/MD`→`/MT` via `cmake/DevKit.cmake`); IDE matrix claims CLion/VS2022/VSCode work (untested here); VS2008–2017 unsupported per `docs/getting-started/index.md`. **Not buildable in this Linux sandbox** — blocker B-1 (exact toolchain documented in BUILD_AND_TOOLCHAIN doc).
- **License**: project = DBAD (`LICENSE.txt`, `docs/license.md` — same text as DuckSoup; commercial-redistribution review pending, blocker B-6). Third-party at build time via CPM: `dxsdk9b-minimal` (florian0 GitLab, license **not verified in-tree**) and `imgui v1.67` (upstream MIT; license file not vendored in-tree — verify at build). `SimpleIni`, BSLib internals are in-tree (`Utils/IO/SimpleIni.h` is in ServerAddon; BSLib is DevKit's own). No third-party license file contradicts redistribution *at audit time* — full review still required before shipping.
- **Documentation gaps**: `docs/networking/basic-concept.md`, `docs/extensions.md` stubs; CI docs inconsistent; getting-started explicitly states "work in process".

## 9. What was built and tested vs what remains blocked (§21.8 item 10)

- **Built/tested here**: none (blocker B-1) — no build claimed, per AGENT.md honesty rules. Source-level verification completed: full tree inspection, key implementation files read (DllMain, Util/Setup, Hooks, IRMManager, BSLib dynamic/message-map macros, IFflorian0/NIFKyuubi09 examples, ClientNet, AbiTest/fixtures, client-resources), commit history for client-resources/examples examined (`c91cfd4` new-interface example, `cd30678` reorganization, `dd1298f` demo resources, …).
- **Blocked**: compile, client-runtime verification, DX9/CRT ABI confirmation, 2DT grammar beyond header, real-client UI interaction tests. These require a Windows/VS2005 (or per IDE-matrix VS2022 + MSVC x86) environment with the target `sro_client.exe` — see BUILD_AND_TOOLCHAIN doc §5 for the exact reproduction plan.

## 10. Branch and commit-history survey (§21.2.G deepening pass, 2026-12-27)

Remote branches: **28** (2020-07 → 2025-07); `devel` last commit 2025-07-10 (`3766fcf`, custom window position saving). Capability-relevant branches: `dev/itemlinking` (2022-08, item-link merge), `example/change-icon`, `example/custom-notification`, `examples/runtime-ui` (fetch runtime window from `CGInterface`), `feature/iflistctrl-highlighting`, `feature/spinbuttonctrl` + `example/ifspinbuttonctrl` (complete `CIFSpinButtonCtrl`), `feature/scrollmanager`, `feature/resolve-cifdecoratedstatic` (2025-05), `feature/entities/mob-party-icon` (CICMonster override), `fix/damagetext` (`CIDamageText::Func_9`), `dev/psmission` (2024-09), `feature/pathfinding`, `feature/directx-onreset` (`Reset3DEnvironment`), `feature/discord-rich-presence` (2021-04, stale), `feature/global-chatting` (stale 2021), `feature/multi-core-build`, `dev/python/resinfoparser` (2022-12, resinfo parser + tests — relevant to future resource tooling).

**Risk signals (verified, must inform integration):**
1. `fyll-stl-rewrite` (2023-10, unmerged): an in-progress STL rewrite — never assume its types/behavior; develop against `devel`.
2. `64f547d` "Fix incorrect hook causing game to no longer start" (2024-04-27): documented history of hook fragility — every product hook addition requires the runtime test checklist before any client release.
3. `dcc6d0a` "Rework CONFIG_IMGUI to actually exclude imgui from build" (2025-07): imgui gating had bugs; release builds must verify the ImGui exclusion.
4. `2024-04` history: `support` library rename + abi-testing relocation (`6458f06`, `e0850f4`) — FIXTURE macros live in `support/AbiTest.h` on current devel.
5. Recent lifecycle: `024899d`/`d2ad7ab`/`605e45e` (2025-06/07) switched deps to CPM-with-cache and deleted `.gitmodules` (`37d9f06`) — consistent with the no-submodule finding.

Discrepancy resolution: the previously flagged dual use of `0x008491d1` was a transcription error — `CNetProcessIn::RegisterPacketHandlers` patches `0x0084c9bf` (see SOURCE_CODE_MAP §2.1 correction note).

## 11. Integration verdict (feeds DEVKIT_INTEGRATION_STRATEGY doc)

SRO_DevKit **can** host: custom native windows (both paths), resinfo/2DT resource packaging, input/WndProc integration, per-frame UI updates, client-side feature controllers, and (via the guide-icon hook) menu/side-icon surfaces — subject to the address lock-in. It **cannot** (as-is) provide: server-side authority, cross-build client compatibility, or a player-facing release pipeline — those belong to ServerAddon/DuckSoup/platform respectively.
