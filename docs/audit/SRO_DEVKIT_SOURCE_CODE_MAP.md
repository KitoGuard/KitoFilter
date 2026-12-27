# SRO_DEVKIT_SOURCE_CODE_MAP.md

> AGENT.md §21.4 deliverable. Checkout: `devel` @ `3766fcf`. Paths relative to repo root. Counts are .cpp/.h files.

## 1. Top-level layout

| Path | Role | Evidence |
|---|---|---|
| `source/libs/JMX_Library/BSLib` (16) | Foundation: runtime-class system, message maps, custom STL, mem pools, debug | `_BSDynamic.h`, `_BSMsg.h`, `BSLib.h`, `_internal/custom_stl.h` |
| `source/libs/JMX_Library/GFX/GFX3DFunction` (48) | D3D9 engine wrapper | `RStateMgr.h`, hooks target vtable `0x00E0963C` |
| `source/libs/JMX_Library/GFX/FM` (8) | File manager (PK2/media) | FM sources |
| `source/libs/JMX_Library/GFX/GFXMainFrame` (15) | Window framework core | `GWndBase.{h,cpp}`, `GWnd.{h,cpp}`, `Process.{h,cpp}`, `Controler.{h,cpp}`, `Camera`, `EntityManager`, `IEntity.h`, `GFXMainFrame.{h,cpp}` |
| `source/libs/JMX_Library/SROInterfaceLib` (28) | Client UI controls: `IF*` (traditional) + `NIF*` (NewInterface) + `SRIFLib` | `src/SRIFLib/NIF*.cpp/h`, `NInterfaceResource.{h,cpp}` |
| `source/libs/ClientLib` (252) | Reconstructed game/UI classes (largest lib) | `IFMainFrame.h`, `IRMManager.h`, `GInterface.{h,cpp}`, `Game.h`, `SRO_MSG_DEF.h`, `PS*` (login/select screens), `IC*` (entity wrappers) |
| `source/libs/ClientNet` (5) | Client networking surface | `IClientNet.h`, `ClientNet.{h,cpp}`, `MsgStreamBuffer.{h,cpp}` |
| `source/libs/NavMesh` (17) | Navigation mesh tooling | `scripts/gmwpfort2json.py` etc. at repo root feed it |
| `source/libs/SimpleViewer`, `MathHelpers`, `TypeId` (3+2+3) | Utilities | — |
| `source/support` (11) | Hook primitives + ABI fixtures | `include/support/{hook.h,AbiTest.h,Field.h,GlobalPtr.h,GlobalVar.h,ImmediateArgumentHook.h,MemberFunctionHook.h,StaticAddressHook.h,undefined.h}`, `src/hook.cpp`, `abitest.example.h` |
| `source/tests` (5) | VC80 STL ABI tests | `src/vc80-stl.{h,cpp}`, `main.cpp`, `ClientLib.{h,cpp}` |
| `source/DevKit_DLL` (51) | The injectable DLL (deliverable) | `CMakeLists.txt` target `DevKit_DLL SHARED`, links BSLib/SROInterfaceLIB/ClientLib/MathHelpers/support/winmm |
| `client-resources/` (8) | Resource examples | see inventory doc |
| `docs/`, `cmake/`, `docker/`, `helpers/`, `scripts/` | Docs, build, CI | see build doc |

## 2. Entry points and initialization flow (verified)

```
sro_client.exe loads DevKit_DLL
 └─ DllMain.cpp: DLL_PROCESS_ATTACH
     ├─ Util.cpp: Setup()
     │   ├─ vftableHook(0x00E0963C, 17/26/20)  → CGFXVideo3D_Hook::{CreateThingsHook, EndSceneHook, SetSizeHook}
     │   ├─ vftableHook(0x00db95a4, 10/5)      → CGInterface::{OnCreateIMPL, OnTimerIMPL}
     │   ├─ replaceAddr(0x00d71100+1, …)       → CGInterface::OnCharIMPL
     │   ├─ replaceOffset(0x00788183 / 0x0079f010 / 0x0078ca06) → SaveGWndsPostionData / LoadGWndsPostionData
     │   ├─ vftableHook(0x00dd811c, 10)        → CPSCharacterSelect::OnCreateIMPL
     │   ├─ vftableHook(0x00de2e7c/0x00de256c/0x00de2c24/0x00de26c4, 15) → CIC{User,Charactor,Player,Monster}::Func_15_impl
     │   ├─ replaceAddr(0x00831337+4, WndProcHook)
     │   ├─ placeHook(0x0065c6f0, CAlramGuideMgrWnd::CreateGuideIcon)   ← guide/side-icon insertion point
     │   ├─ replaceOffset(0x008491d1 → CGame_Hook::LoadGameOption; 0x00832a11 → InitGameAssets_Impl)
     │   ├─ replaceOffset RegisterPacketHandlers (CNetProcessIn 0x0084c9bf, CNetProcessSecond 0x00898656, CNetProcessThird 0x008a4876)
     │   ├─ optional CONFIG_* hooks (chat viewer, console, underbar 0x00D9841C, PutDump → DebugPrintCallback, translations)
     │   └─ quickstart.Setup()
     ├─ RegisterObject(&GFX_RUNTIME_CLASS(CIFflorian0 / CIFflorian0Guide / CNIFKyuubi09))
     ├─ OverrideObject<T, vtableAddr>() for CONFIG-gated replacements (CIFExtQuickSlot 0x00ee9a28, CIFChatOptionBoard 0x00eec128, CIFMainPopup 0x00eea6dc, CIFChatViewer 0x00EEC168, CIFWholeChat 0x00eec7a8, CIFPlayerInfo 0x00eea7e8)
     └─ OnPreInitGameAssets(InstallRuntimeClasses)
         └─ Util.cpp: for each registered CGfxRuntimeClass → client fn 0x00B9C9C0 (inject runtime class);
            then run override_fnPtr list. (Comment: client compares GFX_RUNTIME_CLASS by identity.)
```
Note: ~~`CNetProcessIn::RegisterPacketHandlers` patch point is `0x008491d1`~~ **Correction (deepening pass 2026-12-27):** `CNetProcessIn::RegisterPacketHandlers` uses **`0x0084c9bf`**; `0x008491d1` belongs solely to `CGame_Hook::LoadGameOption`. The earlier dual-address note was a transcription error and is retracted. Full line-verified patch table below.

## 2.1 Verified patch table (Util.cpp, line-verified 2026-12-27)

| Mechanism | Address | Target | Purpose |
|---|---|---|---|
| `vftableHook` | `0x00E0963C` slots 17/26/20 | `CGFXVideo3D_Hook::{CreateThings,EndScene,SetSize}` | D3D9 pipeline |
| `vftableHook` | `0x00db95a4` slots 10/5 | `CGInterface::{OnCreateIMPL,OnTimerIMPL}` | root UI lifecycle + autopotion timers |
| `replaceAddr` | `0x00d71100+1` | `CGInterface::OnCharIMPL` | keyboard input |
| `replaceOffset` | `0x00788183`, `0x0079f010` | `SaveGWndsPostionData` | window-position persistence (feature/wnd-save-custom) |
| `replaceOffset` | `0x0078ca06` | `LoadGWndsPostionData` | ditto (load) |
| `vftableHook` | `0x00dd811c` slot 10 | `CPSCharacterSelect::OnCreateIMPL` | character-select screen |
| `vftableHook` | `0x00de2e7c/0x00de256c/0x00de2c24/0x00de26c4` slot 15 | `CIC{User,Charactor,Player,Monster}::Func_15_impl` | entity wrappers |
| `replaceAddr` | `0x00831337+4` | `WndProcHook` | Win32 messages |
| `placeHook` | `0x0065c6f0` | `CAlramGuideMgrWnd::CreateGuideIcon` | **guide/side-icon insertion** |
| `replaceOffset` | `0x008491d1` | `CGame_Hook::LoadGameOption` | game options |
| `replaceOffset` | `0x00832a11` | `CGame_Hook::InitGameAssets_Impl` | asset init |
| `replaceOffset` | `0x0084c9bf` / `0x00898656` / `0x008a4876` | `CNetProcess{In,Second,Third}::RegisterPacketHandlers` | client packet-handler registration |
| `replaceOffset` | `0x009ded0d` | `CRStateMgr::FUN_00470060` | render state |
| `replaceOffset` | `0x0060bbbf` | `CNIFUnderMenuBar::UseSlot` | old-underbar quickslot use |
| `placeHook` | `0x0049d620` | `Put` | PutDump |
| optional | `0x00832927+1`, `0x008C9C30`, `0x008774f4`, `0x00877b5c`, `0x007a9bd0`, `0x00558618`, `0x0055a027`, `0x00D9841C` | debug/chat/console/underbar hooks | `CONFIG_*`-gated |

## 3. UI implementation locations

- Base windows: `GFXMainFrame/src/GFXMainFrame/{GWndBase,GWnd}.{h,cpp}` (engine); `ClientLib/src/IF*` for concrete controls (252-file lib; `IFMainFrame.h`, `IFFrame.h`, `IFButton.{h,cpp}`, `IFStatic`, `IFEdit`, `IFListCtrl`, `IFCheckBox`, …).
- IRM: `ClientLib/src/IRMManager.h` (`CIRMManager::LoadFromFile / CreateInterfaceSection / GetResObj<T>` thunk `0x008B51F0`).
- NewInterface: `SROInterfaceLib/src/SRIFLib/` (`NIF*.h/cpp`, `NInterfaceResource.{h,cpp}` → `CNInterfaceManager::InstantiateDimensional` thunk `0x00469140`, `GetInterfaceObj` via `m_mapInterface`).
- Message maps: `BSLib/src/BSLib/BSLib.h` (`GFX_DECLARE_MESSAGE_MAP`, `GFX_BEGIN/END_MESSAGE_MAP`), `BSLib/_internal/_BSMsg.h` (`ONG_COMMAND`, `ONG_SRO_INTERFACE_PARSE` = `GFX_WM_SROIF_PARSE`).
- Manager/root UI: `ClientLib/src/GInterface.{h,cpp}` (`CGInterface` — OnCreate/OnTimer/OnChar IMPL thunks + autopotion timers).
- DevKit examples: `DevKit_DLL/src/examples/{IFflorian0,NIFKyuubi09}.{h,cpp}`; guide: `ClientLib/src/IFflorian0Guide.cpp`.
- ImGui debug layer: `DevKit_DLL/src/imgui_windows/*` (16 windows; enabled via `CONFIG_IMGUI`).

## 4. Network implementation locations

- `ClientNet/src/ClientNet/{IClientNet.h, ClientNet.{h,cpp}}` — singleton `0x0115B0C0`, login/shardlist/IBUV vtable.
- `ClientNet/src/ClientNet/MsgStreamBuffer.{h,cpp}` — `CMsgStreamBuffer`, `NEWMSG/SENDMSG` macros, `IsOpcodeSupported`, client mem-pool `0x00EECD98`.
- Handler registration: `ClientLib` `NetProcessIn/NetProcessSecond/NetProcessThird` classes; patch points in `Util.cpp Setup()` — **verified**: `CNetProcessIn::RegisterPacketHandlers` ← `0x0084c9bf`, `CNetProcessSecond` ← `0x00898656`, `CNetProcessThird` ← `0x008a4876`. (`CNetProcessIn` header notes the original class is "broken — no GFX_RUNTIME_CLASS or MESSAGEMAP override"; handlers are per-opcode methods with `\address` annotations, e.g. `OnMyCharacterData 0x008a8c00`, `OnObjectListBegin/Data/End 0x008ac0e0/170/3d0`, `OnChestData* 0x008a74f0/8c10/9100`.)
- Client opcode composition: `ClientLib/src/SRO_MSG_DEF.h` — `SAFE_DEFINE_MSGID(name, id, type)` with direction masks `MSG_FLAG_IDFIELD_REQMSG 0x7000` / `ACKMSG 0xB000` / `DUMMYMASK 0x3000`; verified defines: `SR_SPECIAL_COMMAND_REQ/ACK = 0x7010/0xB010`, `SR_CHAT_REQ/ACK = 0x7025/0xB025`. Cross-checked against DuckSoup PacketLibrary in `../../Documentation/Architecture/CLIENT_SERVER_PACKET_FLOW.md` §2.4.
- Patch mechanics (`support/src/hook.cpp`, verified): `placeHook` writes a 5-byte `E9 rel32` jump over the client instruction; `replaceOffset` patches only the operand at `addr+1` (implies those addresses point just past an existing `E8/E9` opcode — call/jmp retarget); `replaceAddr` writes a 4-byte value (vtable slot or data pointer); `vftableHook(addr, slot, fn)` = `replaceAddr(addr + slot*4, fn)`. No trampoline/reentry plumbing: replaced methods must fully reimplement or thunk the original (DevKit pattern: `CGInterface::OnCreateIMPL` calls original `0x0078c910` explicitly). `Setup()` executes under `DLL_PROCESS_ATTACH` (loader lock) with no synchronization — keep init work minimal there.
- Message IDs: `ClientLib/src/SRO_MSG_DEF.h` (client-side opcode names; cross-checked vs DuckSoup PacketLibrary in `Documentation/Architecture/CLIENT_SERVER_PACKET_FLOW.md`).

## 5. Resource loading locations

- resinfo text loading: `CIRMManager::LoadFromFile` (PK2 path `"resinfo\\…"`) + `CreateInterfaceSection`.
- 2DT loading: client NewInterface engine via `CNInterfaceManager::InstantiateDimensional`; files under `Media/res_ui/*.2dt`.
- Texture/DDJ references: `DDJ=STRING,"interface\\…" keys in resinfo sections (see workflow doc).
- TextData: `Text=STRING,"UIIT_*"` keys resolved from `server_dep/silkroad/textdata/textuisystem.txt` (verified example rows in `client-resources/examples/ifflorian0/`).
- File manager: `GFX/FM` (8 files) — PK2 access layer used by the engine.

## 6. Class relationship quick-map (UI traditional path)

```
CObj (BSLib)
 └─ CGWndBase (GWndBase.h)
     └─ CIFFrame → CIFMainFrame (ClientLib)         ← product windows extend here (traditional)
         ├─ m_IRM : CIRMManager (IRMManager.h)
         │    ├─ LoadFromFile(resinfo) / CreateInterfaceSection("Create", this)
         │    └─ GetResObj<T>(id, 1) → 0x008B51F0
     └─ CNIFWnd → CNIFMainFrame (SRIFLib)           ← product windows extend here (NewInterface/2DT)
          └─ OnSROInterfaceCreate via ONG_SRO_INTERFACE_PARSE
Runtime classes: CGfxRuntimeClass (BSLib) + RegisterObject/InstallRuntimeClasses (Util.cpp)
```

## 7. Message-map system internals (verified, `_BSMsg.h` + `BSLib.h:190-260`)

- `GFX_MSGMAP { lpBaseMsgMap, lpEntries }` — MFC-style base-chain lookup; `GFX_DECLARE_MESSAGE_MAP` declares `GetThisMessageEntries()` + virtual `GetMessageMap()`; `GFX_BEGIN/END_MESSAGE_MAP` emit a static entry array terminated by a zero row. (`GFX_EMPTY_MESSAGE_MAP` in BSLib.h mixes `BS_MSGMAP`/`GFX_MSGMAP` names — cosmetic inconsistency, harmless.)
- `GFX_MSGMAP_ENTRY`: `{cmd, code, ID, LastID, nSig, nU0, pfn, nU1, nU2, nU3}` — `ONG_COMMAND(Id, Func)` matches a single `ID` in range `[Id,Id]` with signature `BSSig_u12`.
- Signature enum `BSSig`: `end=0`, `u10=int(int,int)`, `u12=void()`, `u16=int(UINT,UINT,UINT)`, `u38=void(int,int)` — handler signatures are enforced only by the macro cast ("no parachute" applies here too).
- Message IDs observed: `GFX_WM_COMMAND 0x0001`, `GFX_WM_KEYUP 0x101`, `GFX_WM_CHAR 0x102`, `GFX_WM_CREATE 0x4001`, custom `0x4002/3/4(VisibleStateChange)/5/8(Focus?)`, `GFX_WM_MOVE 0x4006`, `GFX_WM_MOUSEHOVER_DOWN/UP 0x4009/0x400A`, `GFX_WM_STYLE_CHANGE 0x400B`, `GFX_WM_FADERELEASING 0x8064`, `GFX_WM_SROIF_PARSE 0x8065` (NewInterface parse-complete; routes to `OnSROInterfaceCreate`).
