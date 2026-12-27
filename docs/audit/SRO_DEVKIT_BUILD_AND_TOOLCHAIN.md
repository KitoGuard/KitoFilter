# SRO_DEVKIT_BUILD_AND_TOOLCHAIN.md

> AGENT.md §21.4/§21.2.F deliverable. Checkout `devel` @ `3766fcf`. **No build was performed here (Linux sandbox) — this document records the exact supported workflow and the precise blocker.** No fake success is claimed.

## 1. Supported toolchain (verified from checkout)

| Component | Requirement | Evidence |
|---|---|---|
| Compiler | Visual Studio 2005 (VC80), x86, MSVC ABI | `docs/getting-started/required-tools/visual-studio-2005/index.md`; `source/tests/vc80-stl.{h,cpp}` (VC80 STL ABI tests); static CRT enforced |
| CRT | static `/MT` (all configs) | `cmake/DevKit.cmake` `devkit_enforce_static_linking` (replaces `/MD` → `/MT`) |
| IDE | CMake-based; per `docs/getting-started/index.md`: CLion ✅, VS2022 ✅ (compile+debug), VSCode ✅; VS2008–2017 ❌; VS2019 ❗ | IDE matrix doc |
| CMake | ≥ 3.19 (presets v6) | `CMakePresets.json` `cmakeMinimumRequired` |
| Generator | Ninja recommended | `helpers/ninja-build.cmd` |
| D3D9 SDK | `dxsdk9b-minimal` v1 (SHA256 `02cd59…43522`) fetched by CPM from GitLab; provides `d3d9.lib`, `d3dx9.lib` + headers | root `CMakeLists.txt` `CPMAddPackage` |
| ImGui | v1.67 (SHA256-pinned zip) gated by `CONFIG_IMGUI` | root `CMakeLists.txt`; presets `default` (on) / `no-imgui` (off) |
| Env | MSVC environment variables must be visible to CMake (`include_directories($ENV{INCLUDE})` via `devkit_enforce_include_path`) | `cmake/DevKit.cmake` |
| CI | Two generations present: `.gitlab-ci.yml` = Docker image with **Wine + VS2005** (`xvfb-run wine cmd /c helpers/ninja-build.cmd`, artifacts `BinOut/`); `docs/ci.md` describes a Hetzner-hosted Windows gitlab-runner (older). Dockerfile builds winehq-staging + winetricks prefix (VS2005 must be manually installed — README admits automation fails: ".NET 2.0 fails") | `.gitlab-ci.yml`, `docker/build/{Dockerfile,README.md}`, `docs/ci.md` |

## 2. Build commands (canonical)

```
# Windows / Wine-VS2005 CI equivalent:
cmake --preset default            # configure (downloads dxsdk9b-minimal, imgui)
cmake --build --preset default    # build (targets: DevKit_DLL SHARED, tests, libs)
# no-ImGui variant:
cmake --preset no-imgui && cmake --build --preset no-imgui
```
Output deliverable: `DevKit_DLL` shared library (target in `source/DevKit_DLL/CMakeLists.txt`), linked against `BSLib, SROInterfaceLIB, ClientLib, MathHelpers, support, winmm`; artifacts under `BinOut/` per CI.

## 3. Feature/config switches (all verified in `cmake/Options.cmake`)

`CONFIG_TRANSLATIONS_DEBUG, CONFIG_OLD_UNDERBAR, CONFIG_CHATVIEWER(+_BADWORDFILTER), CONFIG_IMGUI, CONFIG_DEBUG_REDIRECT_PUTDUMP, CONFIG_DEBUG_CONSOLE, CONFIG_DEBUG_NET_RECEIVE, CONFIG_OLD_MAINPOPUP, CONFIG_WHOLE_CHAT, CONFIG_MAINPOP_PLAYERINFO, CONFIG_EXT_QUICK_SLOT` — product builds should set these explicitly (keep build options explicit, no hardcoded local paths).

## 4. Exact blocker in this environment (AGENT.md honesty rule)

| Missing | Why it blocks |
|---|---|
| Windows x86 MSVC (VC80 cl.exe or supported MSVC per IDE matrix) | All targets are Win32/D3D9/SEH-dependent; GCC/Clang on Linux cannot produce the required MSVC ABI/DLL |
| Wine + VS2005 prefix (CI route) | Official reproducible path; prefix image requires manual VS2005 install |
| `dxsdk9b-minimal` fetch works on Linux in theory (CPM zip), but without MSVC the build cannot link/run | — |
| Target `sro_client.exe` (vSRO 1.188) | Load-testing `DevKit_DLL` and resource merging require the real client |

Classification: **BLOCKED (environmental, B-1)** — documented in `Documentation/Engineering/REPOSITORY_AUDIT.md` §7. Nothing else in the pipeline depends on faking it: all product DevKit work proceeds at source level with FIXTURE-guarded classes until a Windows builder is provided.

## 5. Reproduction plan for the Windows staging builder (ready to execute when available)

1. Windows 10/11 x64 VM with VS2005 (VC80) x86 toolset + Ninja + CMake ≥3.19 (or VS2022 with the IDE-matrix caveat, verifying ABI via `tests/vc80-stl`).
2. `git clone` + checkout `devel` @ `3766fcf` + `git submodule` check (none).
3. `cmake --preset default && cmake --build --preset default` (record warnings; expect zero ABI fixture failures).
4. Build `tests` and run (VC80 STL behavior).
5. Load `DevKit_DLL` into a *copy* of the target client; verify example windows (`CIFflorian0`, `CNIFKyuubi09`) open with merged resources.
6. Record hashes + full log in `build/logs/` for the compatibility matrix.
