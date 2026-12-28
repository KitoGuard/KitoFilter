# SRO_DEVKIT_EXTENSION_RULES.md

Status: **IMPLEMENTED as policy**; builds blocked by B-1 (no MSVC/VS2005+Wine toolchain in this environment).
Required artifact: AGENT.md §15. Evidence base: `docs/audit/SRO_DEVKIT_FULL_REPOSITORY_AUDIT.md` (+ BUILD_AND_TOOLCHAIN / SOURCE_CODE_MAP / NATIVE_UI_WORKFLOW / CLIENT_RESOURCES_INVENTORY), `docs/architecture/DEVKIT_INTEGRATION_STRATEGY.md`.

## 1. What SRO_DevKit is (audit summary)

Native client development framework (C++, x86, vSRO 1.188) providing: verified entry/initialization flow, a line-verified patch table (incl. `0x0084c9bf` `CNetProcessIn::RegisterPacketHandlers`), a native UI system with two worked examples (IFflorian0, NIFKyuubi09) and window-position persistence, network implementation locations, and imgui debug tooling. License DBAD (`LICENSE.txt`).

## 2. Reuse / extend / keep independent (§21.5, implemented as rules)

- **Reuse**: ABI verification discipline, patch table, UI workflow patterns, resource-loader knowledge, build presets.
- **Extend**: product client features live in product-owned sources following DevKit patterns (`docs/architecture/DEVKIT_INTEGRATION_STRATEGY.md` §3 "Where product client code lives") — product code is not scattered into upstream files.
- **Keep independent**: upstream `devel` branch stays pristine; no upstream pushes (binding decision); changes reach the product as documented integration, vendored snapshot untouched.

## 3. Formatting/build rules

- `.clang-format` is the formatting authority; `CONTRIBUTING.md` governs process; CMake presets define build configurations (`CMakePresets.json`); canonical build commands recorded in BUILD_AND_TOOLCHAIN §2 (Windows/VS2005-Wine CI equivalent; no-ImGui variant).
- Do not rely on a different fork's style files (AGENT.md §11.2).

## 4. ABI/compatibility rules

- Verify signatures/offsets from the checkout before any patch; never infer (§11.1; SOURCE_CODE_MAP §2.1 is the verified example of the discipline).
- Preserve required compiler/architecture and original-client compatibility; no STL across ABI boundaries; use existing UI hierarchy/event dispatch/resource loader/packet interfaces.

## 5. UI workflow rules

- Prefer **Path A (traditional resinfo)** — fully documented and example-verified; **Path B (NewInterface/2DT)** only with the partial-grammar caveat (NATIVE_UI_WORKFLOW).
- Every product window/feature carries the per-window testing checklist (NATIVE_UI_WORKFLOW) — steps beyond source-level require B-1/B-3 and are reported honestly until then.

## 6. Client resources

- Product features map to concrete client resources via `docs/architecture/FEATURE_TO_CLIENT_RESOURCE_MATRIX.md` (per-row resource contract, §21.3); DDJ/TextData/Media.pk2 are first-class deliverables (§16).
- Asset provenance: only product-owned or license-verified assets; OpenVSRO archive content is reference-only (B-5, `SILKROAD_NATIVE_COMPATIBILITY_RULES.md` §5).

## 7. Update log

- 2026-12-27: created from the completed DevKit audit set (§21 deepening pass, same date).
