# SRO_DEVKIT_NATIVE_UI_WORKFLOW.md

> AGENT.md §21.4 deliverable. The **verified end-to-end process** for creating native Silkroad interfaces with this DevKit checkout (`devel` @ `3766fcf`). Every symbol below was read in the checkout (docs cross-checked; discrepancies flagged). Runtime-in-client testing is pending (blocker B-1).

## Path A — Traditional resinfo workflow (fully documented + example-verified)

**Step 1 — Interface definition file** (`Media/resinfo/<name>.txt` inside Media.pk2)
- Text format, header `Interface Text`, one or more `Section = <name>,"<rect>","<flag>" { … }` blocks.
- Controls: `<TAG>:<ClassName>` blocks with properties `ClientRect, Color, DDJ, FontColor, FontIndex, HAlign, ID, Rect, Style, SubSection, Text, UV_LB/LT/RB/RT, VAlign` (format `Type,"value"`; `Rect` = `"x,y,width,height"`).
- Rules (from `docs/user-interface/creating-windows.md`, cross-checked against `client-resources/examples/ifflorian0/Media/resinfo/ifflorian0.txt`): IDs unique per window; IDs `1`,`2`,`3` (and possibly more) reserved — start at 5; `CIFFrame` for window chrome + `CIFNormalTile` to fill the frame hole; control class names must be classes the client can instantiate (CIFStatic, CIFButton, CIFFrame, CIFNormalTile, … — see `ClientLib/src/IF*.h`).

**Step 2 — Register the window** (`Media.pk2/resinfo/ginterface.txt`; `ps*.txt` for login/character-select screens)
- Entry: `<TAG>:<ClassName> { … ID=INTEGER,"<unique-per-file>" … DDJ=STRING,"interface\frame\mframe_wnd_" … Text=STRING,"UIIT_*" }` (verified fragment in `client-resources/examples/ifflorian0/Media/resinfo/ginterface.txt`, ID 1338).

**Step 3 — TextData rows** (`server_dep/silkroad/textdata/textuisystem.txt`)
- Add `1\t<KEY>\t0\t0\t…\t<localized text>\t0…` rows for every `UIIT_*` key used (verified example rows).

**Step 4 — C++ class**
```cpp
class CIF<Name> : public CIFMainFrame {
    GFX_DECLARE_DYNCREATE(CIF<Name>)          // enables client-side instantiation (BSLib _BSDynamic.h)
    GFX_DECLARE_MESSAGE_MAP(CIF<Name>)        // BSLib.h:208
public:
    bool OnCreate(long ln) override;          // resource load point
    void OnUpdate() override;                 // per-frame callback (perf-sensitive!)
};
// impl:
GFX_IMPLEMENT_DYNCREATE(CIF<Name>, CIFMainFrame)
GFX_BEGIN_MESSAGE_MAP(CIF<Name>, CIFMainFrame)
    ONG_COMMAND(<BTN_ID>, &On_BtnClick)       // _BSMsg.h:37
GFX_END_MESSAGE_MAP()
bool CIF<Name>::OnCreate(long ln) {
    CIFMainFrame::OnCreate(ln);               // populate inherited members FIRST
    m_IRM.LoadFromFile("resinfo\\<name>.txt");
    m_IRM.CreateInterfaceSection("Create", this);
    return true;
}
```
- `m_IRM` is `CIRMManager` (`ClientLib/src/IRMManager.h`): `LoadFromFile(const char*)` reads from PK2; `CreateInterfaceSection(std::string section, CObj* base)` instantiates all controls of the section; `GetResObj<T>(id, 1)` returns typed control pointers — **typed lookup thunks to client `0x008B51F0` and never validates T** (hazard documented in the header: "There is no parachute").
- Registration into the client: `RegisterObject(&GFX_RUNTIME_CLASS(CIF<Name>))` in `DllMain.cpp` → applied by `InstallRuntimeClasses(CGame*)` during `OnPreInitGameAssets` (`Util.cpp`, client fn `0x00B9C9C0`). Constraint from source comment: existing client classes must NOT be injected this way (client compares runtime-class identity) — use `OverrideObject<T, vtableAddr>` instead.

**Step 5 — Build & load**
- Build `DevKit_DLL` (see BUILD_AND_TOOLCHAIN doc), load into `sro_client.exe`, resources merged into Media.pk2, then open the window (e.g. via a menu entry / guide icon hook `CAlramGuideMgrWnd::CreateGuideIcon` at `0x0065c6f0`).

## Path B — NewInterface / 2DT workflow (example-verified; grammar partially unknown)

1. Extend `CNIFMainFrame` (`SROInterfaceLib/src/SRIFLib/NIFMainFrame.h`), declare `GFX_DECLARE_DYNCREATE` + `GFX_DECLARE_MESSAGE_MAP`.
2. Message map must contain **`ONG_SRO_INTERFACE_PARSE()`** (`_BSMsg.h:111`, routes client message `GFX_WM_SROIF_PARSE` to `int OnSROInterfaceCreate(int,int)`) — per `NIFKyuubi09.h` comment, `OnCreate` is not used when the class is created from a 2DT file; `OnSROInterfaceCreate` runs at end of 2DT parse.
3. Place the 2DT under `Media/res_ui/<name>.2dt`. Verified header layout: `<u32 length> + NUL-padded class name` (e.g. `05 00 00 00` + `"CNIFKyuubi09"`). Rest of grammar UNKNOWN — derive by extending examples, never by inventing bytes.
4. `GFX_IMPLEMENT_DYNCREATE(CNIF<Name>, CNIFMainFrame)`; controls fetched with `GetResObj<CNIFStatic>(ID)` inside `OnSROInterfaceCreate` (verified in `NIFKyuubi09.cpp`).
5. Loading path: `CNInterfaceManager::InstantiateDimensional(p2DFilePath, pParent, b)` → client `0x00469140`; lookup via `GetInterfaceObj(nId)`/`m_mapInterface` (`NInterfaceResource.cpp`).

## When to choose which path (AGENT.md §21.2.D)

- Traditional resinfo: full control of layout from text, documented end-to-end, required tooling = text merge into PK2 → **default choice for product windows**.
- NewInterface/2DT: matches newer client windows (and the old-underbar feature example); needed only when replicating/extending native NewInterface surfaces; blocked on decoding the 2DT grammar. Not interchangeable (verified: different base classes, different lifecycle messages, different resource formats).

## Testing checklist per window (until a runtime environment exists, steps 1–6 are source-level)

1. Compiles with fixtures (ABI asserts) green. 2. Registered via `RegisterObject`; class name appears in 2DT/ginterface exactly. 3. Resources merged into a *copy* of a customer Media.pk2 (never mutate originals). 4. Window opens/closes; focus + mouse input; repeated clicks. 5. Disconnect/malformed/unauthorized paths for any action behind buttons. 6. `OnUpdate()` contains no heavy work (doc warning: synchronous per-frame). 7. Client exits cleanly (no leak of created sections; `DeleteCreatedSection` available on `CIRMManager`).

## Product-owned offline workflow update (2026-12-28)

`platform/tools/client_resources.py` implements actual strict DDS/DDJ format inspection/wrap/extract, original-preserving 16-column TextData merge, resinfo section/ID checks and safe hash/baseline overlay packaging (41 tests). **Not native window/PK2 writer/2DT compiler or runtime ABI acceptance**. The pinned `ub_new_mainbar2.ddj` declares27592 remaining bytes vs actual27336 (256 mismatch), while DDS body is valid800×68DXT1; strict packaging rejects it and diagnostic mode does not approve/repair it. Original untouched. Updated exact source report/evidence in `Documentation/Release/CLIENT_RESOURCE_DELTA_TOOLING.md` and `reports/evidence/2026-12-28-devkit-ddj-wrapper-inspection.json`.
