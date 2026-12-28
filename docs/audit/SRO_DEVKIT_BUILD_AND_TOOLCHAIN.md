# SRO_DEVKIT_BUILD_AND_TOOLCHAIN.md

> AGENT.md §21.4/§21.2.F deliverable. Pinned foundation `devel` @ `3766fcf`, retained inside the product checkout. **No native build was performed on the current Debian runner.** Updated 2026-12-28 with source-verified commands/prerequisites; the executable staging workflow and evidence layout are in `Documentation/Engineering/EXECUTION_REPORT_2026-12-28.md` §§9–11.

## 1. Supported toolchain (verified from checkout, not from a Windows build)

| Component | Exact requirement / correction | Source |
|---|---|---|
| DevKit compiler/ABI | **Visual Studio 2005 / VC80, x86**, VS2005 Professional-or-higher C++ installation and bundled Platform SDK; Express lacks the required Windows SDK. Legally supplied install/licensing, no arbitrary download/prefix. | `docs/getting-started/required-tools/visual-studio-2005/index.md`; `cmake/preset.json` |
| VS2022 | May be the IDE, **not a substitute compiler/STL**. Its guide explicitly requires installing VS2005 first. | `docs/getting-started/supported-ides/visual-studio/index.md` |
| CRT | Static CRT: **Debug `/MTd`, Release `/MT`** (the source replaces `/MD` with `/MT`, retaining the debug suffix). Preserve compiler/STL/layout/ownership conventions. | `cmake/DevKit.cmake` |
| CMake | **3.25+** to parse **preset schema v6**; staging profile pins **3.31.6**. `cmakeMinimumRequired` says 3.19 but does not make v6 readable by 3.19. Root non-preset minimum is 3.12. | `CMakePresets.json`, `cmake/preset.json`, root `CMakeLists.txt` |
| Generator | **Ninja**; separate fresh Debug/Release build directories, no `-A Win32` (Ninja does not accept generator platforms). x86 comes from VC80's environment/compiler; inspect PE machine `14C`. | `cmake/preset.json`, `helpers/ninja-build.cmd` |
| DirectX | **dxsdk9b-minimal v1**, `Include/` + `Lib/` with `d3d9.lib`/`d3dx9.lib`; SHA-256 `02cd5961f90b83b716e7238ae0133e6c22c59860efb770872c70f8683af43522`. Not an arbitrary modern/June2010 SDK replacement. | root `CMakeLists.txt` |
| ImGui | **v1.67**, SHA-256 `556712944dee7b3489706e19635acabc0b0192c8c99b936359af7fddd17b2c44`; default preset on, `no-imgui` off. | root `CMakeLists.txt`, presets |
| Tests | Enable `ENABLE_TESTING=ON`; Python 3 + **CxxTest 4.4** pinned SHA-256 `202d62c07822672138944db5fa8b7648d598836a88f213f09790fdbb221e2011`. Require `TestTypeId` in CTest discovery. Separate `tests.exe` checks eight VC80 sizes, but **its main ignores the return value**, and `check_size_tpl` returns success, so parse eight `[OK]` lines/no `[FAIL]`, not merely exit 0. | root `CMakeLists.txt`, `source/libs/TypeId/CMakeLists.txt`, `source/tests/src/`, `source/support/include/support/AbiTest.h` |
| Environment | Presets expect `C:/Program Files (x86)/Microsoft Visual Studio 8`; INCLUDE/LIB/LIBPATH must resolve to VC80 + its bundled Platform SDK. Never inherit another compiler's STL. | `cmake/preset.json`, `cmake/DevKit.cmake` |
| Historical CI | Wine + manually supplied VS2005 prefix; not provisioned here, not an excuse to use Linux GCC/Clang. Current Windows runbook is the chosen route. | `.gitlab-ci.yml`, `docker/build/README.md` |

## 2. Canonical default workflow and actual output

```bat
cd /d C:\src\KitoFilter\sro_devkit
cmake --preset default
cmake --build --preset default
```

Default is **RelWithDebInfo**, not both Debug and Release. For clean, separately logged Debug/Release builds, explicit feature switches, ABI-output checks and CTest, use the execution report §10. Output is `sro_devkit/BinOut/<CMAKE_BUILD_TYPE>/DevKit_DLL.dll`; tests normally reside in `<binaryDir>/source/tests/tests.exe`. `DevKit_DLL` links BSLib/SROInterfaceLIB/ClientLib/MathHelpers/support/winmm and optional ImGui/D3D9.

## 3. Feature switches

All source-verified in `cmake/Options.cmake`: `CONFIG_TRANSLATIONS_DEBUG`, `CONFIG_OLD_UNDERBAR`, `CONFIG_CHATVIEWER`, `CONFIG_CHATVIEWER_BADWORDFILTER`, `CONFIG_IMGUI`, `CONFIG_DEBUG_REDIRECT_PUTDUMP`, `CONFIG_DEBUG_CONSOLE`, `CONFIG_DEBUG_NET_RECEIVE`, `CONFIG_OLD_MAINPOPUP`, `CONFIG_WHOLE_CHAT`, `CONFIG_MAINPOP_PLAYERINFO`, `CONFIG_EXT_QUICK_SLOT`. The runbook pins them explicitly; compiling an example does not implement/accept the product menus/icons/windows.

## 4. Current blocker and adjacent ServerAddon requirement

**B-1 BLOCKED:** current runner is Debian 13, CMake 3.31.6 is present, but Windows, VC80, v142, MSBuild, Ninja, Windows/DirectX SDKs and an approved Wine prefix are absent. The offline probe records missing tools without attempting a foreign-ABI CMake build. No native success or ABI acceptance is claimed.

ServerAddon is a different build: its three `.vcxproj` files require **v142** and Windows SDK `10.0`; the chosen Windows staging profile pins VS2019 Build Tools 16.11 / MSVC 14.29 and SDK **10.0.19041.0**. Its `.sln` platform is **x86**, mapped to project **Win32**. Use MSBuild, not an invented CMake wrapper. GameServer uses Windows SDK ODBC headers/import libraries; missing `odbc32.lib` linkage is a source-build failure to preserve/review, not proof that native prerequisites alone guarantee success. See report §10.

**B-3 remains independent:** legally supplied pinned vSRO 1.188 client/GameServer/ShardManager binaries, actual native load/ABI/lifetime/menu/icon/resource/PK2/game-thread acceptance. **B-6 licensing remains open.** No injection, game mutation, whole-client copy or commercial release follows automatically from a successful DLL build.
