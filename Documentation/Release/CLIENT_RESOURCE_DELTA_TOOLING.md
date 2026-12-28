# Client resource delta tooling — native dependency work without fabricated ABI/UI acceptance

Status: **IN_PROGRESS**. Product-owned offline tooling lives in `platform/tools/client_resources.py`; Python standard library only. It follows the pinned SRO_DevKit **traditional resinfo** workflow, validates known DDJ/DX9 DDS formats and protects customer originals. It is **not a PK2 writer, a 2DT compiler, an installer, a native window implementation or a client-runtime acceptance substitute**.

## Evidence before implementation

`docs/audit/SRO_DEVKIT_NATIVE_UI_WORKFLOW.md` and `docs/architecture/FEATURE_TO_CLIENT_RESOURCE_MATRIX.md` describe the eight pinned examples. The two actual DDJ files have `JMXVDDJ 1000`, a 4-byte declared remaining length, version 3, then a DDS file at offset 20. **Only one has an internally consistent wrapper length**:

- `ub_window_02.ddj`: 112×92, 16-bit RGB(A) masks 0x7c00/0x3e0/0x1f/0x8000, payload 20,608 bytes, one mip (raw count 0).
- `ub_new_mainbar2.ddj`: 800×68, DXT1, payload 27,200 bytes, one mip. **Legacy mismatch:** declared 27,592 remaining bytes vs actual 27,336 (256-byte discrepancy). Strict validation/packaging rejects it. `inspect-ddj --diagnose-legacy` reports the intact DDS body and mismatch but does not approve/repair the source; original client length handling remains B-3 unverified.

The supported profile validates the 124-byte DDS header and 32-byte pixel format, dimensions 1..4096, DX9 DXT1/3/5 or non-indexed RGB(A)16/24/32, channel masks, no cube/volume/DX10, and exact block/mip payload lengths. Unsupported profiles are **rejected**, not silently converted. Wrapping preserves the caller's DDS bytes and never generates proprietary texture content.

## Operations (all outputs exclusive/new; no overwrite)

```sh
python3 platform/tools/client_resources.py inspect-ddj /path/to/authorized.ddj
python3 platform/tools/client_resources.py inspect-dds /path/to/authorized.dds
python3 platform/tools/client_resources.py wrap-dds /path/to/authorized.dds /new/path/icon.ddj
python3 platform/tools/client_resources.py extract-dds /path/to/authorized.ddj /new/path/debug.dds
python3 platform/tools/client_resources.py merge-textdata /customer-copy/textuisystem.txt /delta/textuisystem.txt /new/path/merged.txt --encoding utf-8
python3 platform/tools/client_resources.py manifest /delta/root /new/path/manifest.json --version 0.1.0-alpha1
python3 platform/tools/client_resources.py verify-bundle /new/path/manifest.json /delta/root --baseline /customer-extracted-copy
python3 platform/tools/client_resources.py pack-delta /new/path/manifest.json /delta/root /new/path/overlay.zip --baseline /customer-extracted-copy
python3 -m unittest discover -s platform/tools/tests -v
```

`merge-textdata` uses the verified **16-column textuisystem** profile, preserves original bytes/BOM/comments/all locales/newlines, appends only new unique keys, accepts identical repeated rows idempotently, and rejects conflicting rows. BOM detects UTF-8/UTF-16 LE/BE; a customer without BOM/non-UTF8 must supply its real encoding, never guess. It does not rewrite the original file or assume English is the correct customer locale.

Traditional resinfo validation checks balanced sections, CIF class names, one ID ≥5 per product control, unique IDs/tags within a section, DDJ/TextData references and registration-fragment warnings. It does not instantiate classes, prove callbacks, or merge a fragment over the entire `ginterface.txt`. C++/resource registration/lifetime stays a B-1/B-3 acceptance obligation.

## Manifest and baseline safety

`client-resource-delta-v1` fixes compatibility to **vSRO 1.188** and records resource version, kind and SHA-256. File count ≤2048, individual file ≤96 MiB and total ≤512 MiB. Every path must be under `Media/`: reject absolute/URL/drive/ADS/traversal paths, symlinks, Windows device/illegal names and case-insensitive collisions. A manifest cannot relabel a DDJ as opaque to skip format validation. JSON duplicate/unknown fields and changed hashes are rejected.

A supplied extracted customer baseline is read-only. An existing destination requires a manually reviewed exact `baselineSha256` in its manifest entry; absent hashes or changed originals block the plan. A new destination must not claim a nonexistent baseline. The zip is a deterministic **overlay for manual review**, not a destructive automatic PK2 patch. It is created outside source/baseline trees, contains only verified manifest paths + manifest, and is never substituted for Media.pk2. The tool does not copy/repackage an entire customer PK2 or game data.

`opaque` resources, including existing 2DT bytes, are hashed and explicitly labeled **grammar unverified**. The 2DT examples are not a license to invent a compiler or change native runtime class identity. Until the actual target Media.pk2/binaries are supplied, baseline merge, resource loading, focus/click/open/close/disconnect/lifetime/rendering and rollback rehearsal remain **B-1/B-3 blocked**. No new menu/side icon/window or client action is claimed implemented merely because an archive validates.
