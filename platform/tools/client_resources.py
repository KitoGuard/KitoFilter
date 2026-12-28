#!/usr/bin/env python3
"""Product-owned, offline client resource validation/delta tooling; not a PK2 writer.

Formats are derived from the pinned DevKit examples and the DX9 DDS header. Never
invent 2DT bytecode, modify a customer's original Media.pk2, or claim client/ABI
acceptance from these checks. No network or third-party dependencies are used.
"""
from __future__ import annotations

import argparse
import codecs
import hashlib
import json
import math
import os
from pathlib import Path, PurePosixPath
import re
import struct
import sys
import tempfile
import zipfile

DDJ_MAGIC = b"JMXVDDJ 1000"
MAX_FILE_BYTES = 96 * 1024 * 1024
MAX_BUNDLE_BYTES = 512 * 1024 * 1024
MAX_FILES = 2048
KEY = re.compile(r"[A-Z][A-Z0-9_]{1,127}\Z")
HASH = re.compile(r"[a-f0-9]{64}\Z")


class ResourceError(ValueError):
    pass


def digest(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def read_bounded(path: Path, maximum: int = MAX_FILE_BYTES) -> bytes:
    if not path.is_file() or path.is_symlink():
        raise ResourceError("A regular, non-symlink input file is required")
    with path.open("rb") as source:
        data = source.read(maximum + 1)
    if len(data) > maximum:
        raise ResourceError("Resource exceeds the bounded file size")
    return data


def new_output(path: Path, data: bytes) -> None:
    """Atomic, exclusive creation; an existing output/baseline is NEVER replaced."""
    if path.exists() or path.is_symlink():
        raise ResourceError("Output already exists; choose a new path")
    path.parent.mkdir(parents=True, exist_ok=True)
    fd, temporary = tempfile.mkstemp(prefix=".kito-resource-", dir=path.parent)
    try:
        with os.fdopen(fd, "wb") as file:
            file.write(data)
            file.flush()
            os.fsync(file.fileno())
        os.link(temporary, path)  # atomically fails if an output appeared since preflight
    finally:
        os.unlink(temporary)


def inspect_dds(data: bytes) -> dict:
    if len(data) < 128 or len(data) > MAX_FILE_BYTES or data[:4] != b"DDS ":
        raise ResourceError("Invalid/bounded DX9 DDS file")
    h = struct.unpack_from("<31I", data, 4)
    size, flags, height, width, pitch, depth, raw_mips = h[:7]
    if size != 124 or h[18] != 32 or flags & 0x1007 != 0x1007 or not h[26] & 0x1000:
        raise ResourceError("Invalid DDS header/pixel format/required texture flags")
    if not 1 <= width <= 4096 or not 1 <= height <= 4096:
        raise ResourceError("DDS dimensions outside the bounded DX9 profile")
    if depth not in (0, 1) or h[27] or flags & 0x800000:
        raise ResourceError("Volume/cubemap textures are not supported for product UI assets")
    mips = max(1, raw_mips)
    if mips > int(math.log2(max(width, height))) + 1:
        raise ResourceError("Invalid DDS mip count")
    pf_flags, fourcc, bits = h[19:22]
    compressed = bool(pf_flags & 4)
    if compressed:
        if pf_flags & 0x40 or fourcc not in [int.from_bytes(c, "little") for c in (b"DXT1", b"DXT3", b"DXT5")]:
            raise ResourceError("Only DX9 DXT1/DXT3/DXT5 are supported; DX10/unknown formats are rejected")
        block = 8 if fourcc == int.from_bytes(b"DXT1", "little") else 16
        texture_format = fourcc.to_bytes(4, "little").decode("ascii")
        padded = False
    else:
        if not pf_flags & 0x40 or bits not in (16, 24, 32) or fourcc:
            raise ResourceError("Only non-indexed 16/24/32-bit RGB(A) DDS is supported")
        masks = h[22:26]
        if any(not mask for mask in masks[:3]) or any(mask >= (1 << bits) for mask in masks):
            raise ResourceError("Invalid DDS RGB(A) masks")
        for i, mask in enumerate(masks):
            if any(mask & other for other in masks[i + 1:]):
                raise ResourceError("Overlapping DDS channel masks")
        if pf_flags & 1 and not masks[3]:
            raise ResourceError("Alpha flag requires a valid alpha mask")
        packed = width * (bits // 8)
        aligned = (packed + 3) & ~3
        if flags & 8 and pitch not in (packed, aligned):
            raise ResourceError("Unsupported DDS row pitch")
        padded = bool(flags & 8 and pitch != packed)
        texture_format = f"RGB{bits}" + ("A" if masks[3] else "")
    expected = 0
    w, hgt = width, height
    for _ in range(mips):
        if compressed:
            expected += ((w + 3) // 4) * ((hgt + 3) // 4) * block
        else:
            row = w * (bits // 8)
            expected += (((row + 3) & ~3) if padded else row) * hgt
        w, hgt = max(1, w // 2), max(1, hgt // 2)
    if len(data) != 128 + expected:
        raise ResourceError("DDS payload/mip lengths do not match the header (truncated or trailing bytes)")
    return {"width": width, "height": height, "mipLevels": mips, "format": texture_format,
            "payloadBytes": expected, "sha256": digest(data), "validation": "DX9 format only; NOT client rendering"}


def wrap_dds(data: bytes) -> bytes:
    inspect_dds(data)
    # Both pinned examples use this 20-byte wrapper; one legacy sample has a stale length.
    # Newly generated output always stores the exact remaining length, version 3, then DDS.
    return DDJ_MAGIC + struct.pack("<II", 8 + len(data), 3) + data


def unwrap_ddj(data: bytes) -> bytes:
    if len(data) < 148 or len(data) > MAX_FILE_BYTES or data[:12] != DDJ_MAGIC:
        raise ResourceError("Invalid/bounded JMXVDDJ 1000 signature")
    size, version = struct.unpack_from("<II", data, 12)
    if size != len(data) - 12 or version != 3:
        raise ResourceError("DDJ wrapper length/version does not match the audited profile")
    inspect_dds(data[20:])
    return data[20:]


def inspect_ddj(data: bytes, *, diagnose_legacy: bool = False) -> dict:
    if not diagnose_legacy:
        dds = unwrap_ddj(data)
    else:
        if len(data) < 148 or len(data) > MAX_FILE_BYTES or data[:12] != DDJ_MAGIC or struct.unpack_from("<I", data, 16)[0] != 3:
            raise ResourceError("Unknown/bounded DDJ wrapper; diagnostics cannot bypass signature/version checks")
        dds = data[20:]
    result = inspect_dds(dds)
    declared = struct.unpack_from("<I", data, 12)[0]
    result.update({"wrapper": "JMXVDDJ 1000", "wrapperVersion": 3, "sha256": digest(data), "bytes": len(data),
                   "declaredRemainingBytes": declared, "actualRemainingBytes": len(data) - 12,
                   "status": "LEGACY_LENGTH_MISMATCH" if declared != len(data) - 12 else "FORMAT_VALIDATED_ONLY"})
    if declared != len(data) - 12:
        result["warning"] = "Diagnostic only: strict validation/packaging REJECTS this legacy length mismatch; original client behavior is unverified"
    return result


def decode_text(data: bytes, encoding: str = "utf-8") -> tuple[str, str, bytes]:
    if data.startswith(codecs.BOM_UTF8):
        encoding, bom = "utf-8", codecs.BOM_UTF8
    elif data.startswith(codecs.BOM_UTF16_LE):
        encoding, bom = "utf-16-le", codecs.BOM_UTF16_LE
    elif data.startswith(codecs.BOM_UTF16_BE):
        encoding, bom = "utf-16-be", codecs.BOM_UTF16_BE
    else:
        bom = b""
    if encoding.lower().replace("_", "-") == "utf-8-sig":
        encoding = "utf-8"
    try:
        text = data[len(bom):].decode(encoding, errors="strict")
    except (UnicodeError, LookupError) as error:
        raise ResourceError("Input encoding is not verified; specify the customer's actual encoding") from error
    if "\0" in text:
        raise ResourceError("NUL bytes are not valid text resources")
    return text, encoding, bom


def textdata_rows(text: str) -> dict[str, str]:
    """Supported textuisystem profile: 16 tab-separated columns; preserve every locale."""
    rows: dict[str, str] = {}
    for line in text.splitlines():
        if not line.strip() or line.lstrip().startswith(("#", "//")):
            continue
        fields = line.split("\t")
        if len(fields) != 16 or fields[0] not in ("0", "1") or not KEY.fullmatch(fields[1]):
            raise ResourceError("Invalid 16-column TextData row/key; no locale schema is invented")
        if fields[1] in rows:
            raise ResourceError("Duplicate TextData key")
        rows[fields[1]] = line
    return rows


def merge_textdata(baseline: bytes, delta: bytes, encoding: str = "utf-8") -> bytes:
    original, actual_encoding, bom = decode_text(baseline, encoding)
    addition, _, _ = decode_text(delta, actual_encoding)
    old, new = textdata_rows(original), textdata_rows(addition)
    append = []
    for key, row in new.items():
        if key in old:
            if old[key] != row:
                raise ResourceError("TextData key conflict; a delta may not replace existing locales")
        else:
            append.append(row)
    if not append:
        return baseline
    newline = "\r\n" if "\r\n" in original else "\n" if "\n" in original else "\r" if "\r" in original else "\r\n"
    suffix = ("" if not original or original.endswith(("\r", "\n")) else newline) + newline.join(append) + newline
    # Do NOT re-encode the baseline; preserve its BOM, comments, translations and bytes exactly.
    return baseline + suffix.encode(actual_encoding, errors="strict")


CONTROL = re.compile(r"\b([A-Za-z][A-Za-z0-9_]*):([A-Za-z][A-Za-z0-9_]*)\s*\{")
SECTION = re.compile(r"\bSection\s*=\s*([A-Za-z][A-Za-z0-9_]*)[^\n{]*\s*\{")
STRING = re.compile(r'"(?:\\.|[^"\\])*"')


def inspect_resinfo(text: str) -> dict:
    # Replace quoted contents with spaces, retaining offsets, so braces inside strings do not change the grammar.
    if '"' in STRING.sub("", text):
        raise ResourceError("Unterminated resinfo quoted string")
    masked = STRING.sub(lambda match: '"' + " " * (len(match.group()) - 2) + '"', text)
    stack, closing = [], {}
    for i, char in enumerate(masked):
        if char == "{":
            stack.append(i)
        elif char == "}":
            if not stack:
                raise ResourceError("Unbalanced resinfo closing brace")
            closing[stack.pop()] = i
    if stack:
        raise ResourceError("Unbalanced resinfo opening brace")
    sections = [(m.group(1), m.end() - 1, closing[m.end() - 1]) for m in SECTION.finditer(masked)]
    controls, identifiers, names = [], set(), set()
    for match in CONTROL.finditer(masked):
        opening = match.end() - 1
        body = text[opening + 1:closing[opening]]
        found = re.findall(r'\bID\s*=\s*INTEGER\s*,\s*"(\d+)"', body)
        if len(found) != 1 or int(found[0]) < 5:
            raise ResourceError("Each product control requires one ID >= 5; original reserved IDs are not reused")
        section = next((name for name, start, end in sections if start < opening < end), "<registration-fragment>")
        identity = (section, int(found[0]))
        name_identity = (section, match.group(1))
        if identity in identifiers or name_identity in names:
            raise ResourceError("Duplicate control ID/tag within one interface section")
        if not match.group(2).startswith("CIF"):
            raise ResourceError("Traditional resinfo requires CIF classes; NewInterface/2DT is a separate workflow")
        identifiers.add(identity); names.add(name_identity)
        ddj = re.findall(r'\bDDJ\s*=\s*STRING\s*,\s*"([^"\r\n]*)"', body)
        labels = re.findall(r'\bText\s*=\s*STRING\s*,\s*"([^"\r\n]*)"', body)
        controls.append({"tag": match.group(1), "class": match.group(2), "id": int(found[0]), "section": section,
                         "ddj": [v for v in ddj if v], "textKeys": [v for v in labels if KEY.fullmatch(v)]})
    if not controls:
        raise ResourceError("No traditional resinfo controls found")
    return {"controls": controls, "sections": [s[0] for s in sections],
            "fragment": not text.lstrip().startswith("Interface Text"),
            "validation": "syntax/IDs/references only; C++ class/handler/lifetime/client loading NOT verified"}


def media_path(value: str) -> str:
    if not isinstance(value, str) or not value or "\0" in value or ":" in value:
        raise ResourceError("Invalid Media-relative path")
    value = value.replace("\\", "/")
    if any(part in ("", ".", "..") for part in value.split("/")) or any(ord(c) < 32 for c in value):
        raise ResourceError("Unsafe/noncanonical Media-relative path")
    for part in value.split("/"):
        if part.endswith((".", " ")) or any(c in '<>"|?*' for c in part) or re.fullmatch(r"(?i)(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\..*)?", part):
            raise ResourceError("Unsafe Windows/PK2 filename")
    path = PurePosixPath(value)
    if path.is_absolute() or len(path.parts) < 2 or path.parts[0] != "Media":
        raise ResourceError("Bundle paths must be under Media/; no absolute, URL, drive or traversal paths")
    return str(path)


def rooted_file(root: Path, relative: str) -> Path:
    root = root.resolve()
    candidate = root / media_path(relative)
    if not candidate.resolve().is_relative_to(root) or any(part.is_symlink() for part in [candidate, *candidate.parents] if part != root and part.is_relative_to(root)):
        raise ResourceError("Symlink/escape in resource tree")
    return candidate


def resource_kind(relative: str) -> str:
    p = PurePosixPath(relative)
    if p.suffix.lower() == ".ddj":
        return "ddj"
    if "/resinfo/" in relative and p.suffix.lower() == ".txt":
        return "resinfo"
    if p.name.lower() == "textuisystem.txt":
        return "textdata"
    return "opaque"


def validate_resource(kind: str, data: bytes, encoding: str = "utf-8") -> dict:
    if kind == "ddj":
        return inspect_ddj(data)
    if kind == "resinfo":
        return inspect_resinfo(decode_text(data, encoding)[0])
    if kind == "textdata":
        return {"keys": list(textdata_rows(decode_text(data, encoding)[0])), "validation": "16-column syntax/key uniqueness; NOT in-client localization"}
    if kind == "opaque":
        return {"validation": "hash only; binary grammar/runtime NOT verified (including 2DT)"}
    raise ResourceError("Unknown manifest resource kind")


def create_manifest(root: Path, version: str, encoding: str = "utf-8") -> dict:
    if not re.fullmatch(r"[0-9A-Za-z][0-9A-Za-z._-]{0,63}", version):
        raise ResourceError("Invalid bounded resource version")
    media = root / "Media"
    if not media.is_dir() or media.is_symlink():
        raise ResourceError("A regular Media/ directory is required")
    files, seen, total = [], set(), 0
    for file in sorted(media.rglob("*")):
        if file.is_symlink():
            raise ResourceError("Symlinks cannot enter a resource bundle")
        if not file.is_file():
            continue
        if len(files) >= MAX_FILES:
            raise ResourceError("Bundle exceeds bounded file count")
        relative = media_path(file.relative_to(root).as_posix())
        if relative.casefold() in seen:
            raise ResourceError("Case-insensitive resource-path collision")
        seen.add(relative.casefold())
        data = read_bounded(rooted_file(root, relative)); total += len(data)
        if total > MAX_BUNDLE_BYTES:
            raise ResourceError("Bundle exceeds bounded total bytes")
        kind = resource_kind(relative); validate_resource(kind, data, encoding)
        files.append({"path": relative, "kind": kind, "sha256": digest(data)})
    if not files:
        raise ResourceError("An empty resource bundle is not a deliverable")
    return {"schema": "client-resource-delta-v1", "compatibility": "vSRO 1.188", "version": version,
            "encoding": encoding, "files": files}


def baseline_resource(baseline: Path, relative: str, cache: dict) -> Path | None:
    """Windows/PK2 case-insensitive lookup over a read-only extracted baseline; never ignore casing collisions."""
    current = baseline.resolve()
    for part in PurePosixPath(media_path(relative)).parts:
        if not current.is_dir():
            raise ResourceError("Baseline resource path conflicts with a non-directory")
        if current not in cache:
            index = {}
            with os.scandir(current) as entries:
                for entry in entries:
                    if len(index) >= 65536:
                        raise ResourceError("Baseline directory exceeds bounded metadata scan")
                    folded = entry.name.casefold()
                    if folded in index:
                        raise ResourceError("Case-insensitive collision in customer baseline")
                    index[folded] = Path(entry.path)
            cache[current] = index
        candidate = cache[current].get(part.casefold())
        if candidate is None:
            return None
        if candidate.is_symlink():
            raise ResourceError("Customer baseline resource may not be a symlink")
        current = candidate
    if not current.is_file():
        raise ResourceError("Baseline destination must be a regular resource, not a directory")
    return current


def verify_bundle(manifest: dict, root: Path, baseline: Path | None = None) -> dict:
    if not isinstance(manifest, dict) or manifest.get("schema") != "client-resource-delta-v1" or manifest.get("compatibility") != "vSRO 1.188":
        raise ResourceError("Unknown client resource schema/compatibility")
    if not re.fullmatch(r"[0-9A-Za-z][0-9A-Za-z._-]{0,63}", str(manifest.get("version", ""))):
        raise ResourceError("Invalid bounded resource version")
    if set(manifest) - {"schema", "compatibility", "version", "encoding", "files"}:
        raise ResourceError("Unknown manifest fields")
    files = manifest.get("files")
    if not isinstance(files, list) or not 1 <= len(files) <= MAX_FILES:
        raise ResourceError("Invalid/bounded manifest file list")
    if baseline is not None and (not baseline.is_dir() or baseline.is_symlink()):
        raise ResourceError("A real regular extracted customer baseline directory is required")
    baseline_cache = {}
    seen, results, total, warnings = set(), [], 0, []
    for entry in files:
        if not isinstance(entry, dict) or not HASH.fullmatch(str(entry.get("sha256", ""))):
            raise ResourceError("Each file requires an exact SHA-256")
        if set(entry) - {"path", "kind", "sha256", "baselineSha256"}:
            raise ResourceError("Unknown manifest file fields")
        relative = media_path(entry.get("path")); normalized = relative.casefold()
        if normalized in seen:
            raise ResourceError("Duplicate/case-insensitive manifest resource path")
        seen.add(normalized)
        data = read_bounded(rooted_file(root, relative)); total += len(data)
        if total > MAX_BUNDLE_BYTES or digest(data) != entry["sha256"]:
            raise ResourceError("Bounded bundle size/hash verification failed")
        kind = entry.get("kind")
        if kind != resource_kind(relative):
            raise ResourceError("Manifest kind cannot bypass extension/path validation")
        inspection = validate_resource(kind, data, manifest.get("encoding", "utf-8"))
        if baseline is not None:
            original = baseline_resource(baseline, relative, baseline_cache)
            expected = entry.get("baselineSha256")
            if original is not None:
                if not HASH.fullmatch(str(expected or "")) or digest(read_bounded(original)) != expected:
                    raise ResourceError("Existing baseline resource requires its exact declared hash; never silently overwrite it")
            elif expected is not None:
                raise ResourceError("Declared baseline resource is missing")
        if kind == "opaque":
            warnings.append(relative + ": binary grammar unverified")
        if inspection.get("fragment"):
            warnings.append(relative + ": registration fragment must be merged, never replace ginterface.txt")
        results.append({"path": relative, "kind": kind, "bytes": len(data), "inspection": inspection})
    if baseline is None:
        warnings.append("No customer baseline supplied; collision/merge checks remain BLOCKED")
    return {"schema": manifest["schema"], "version": manifest["version"], "files": results, "totalBytes": total,
            "warnings": warnings, "status": "FORMAT_VALIDATED_ONLY", "clientAndPk2Acceptance": "BLOCKED B-1/B-3; no PK2 writer or binary/ABI acceptance"}


def pack_delta(manifest: dict, root: Path, output: Path, baseline: Path | None = None) -> dict:
    result = verify_bundle(manifest, root, baseline)
    # This is an operator-reviewed OVERLAY archive, not an installer or a destructive PK2 patch.
    if output.exists() or output.is_symlink():
        raise ResourceError("Output already exists")
    for protected in [root, baseline] if baseline else [root]:
        if output.resolve().is_relative_to(protected.resolve()):
            raise ResourceError("Archive output must be outside source and customer baseline trees")
    output.parent.mkdir(parents=True, exist_ok=True)
    fd, temporary = tempfile.mkstemp(prefix=".kito-delta-", dir=output.parent); os.close(fd)
    try:
        with zipfile.ZipFile(temporary, "w", compression=zipfile.ZIP_DEFLATED) as archive:
            payloads = [(e["path"], e) for e in sorted(manifest["files"], key=lambda x: x["path"].casefold())]
            for relative, entry in payloads:
                data = read_bounded(rooted_file(root, relative))
                if digest(data) != entry["sha256"]:
                    raise ResourceError("Source changed after preflight")
                info = zipfile.ZipInfo(relative, date_time=(1980, 1, 1, 0, 0, 0)); info.compress_type = zipfile.ZIP_DEFLATED; info.external_attr = 0o100644 << 16
                archive.writestr(info, data)
            info = zipfile.ZipInfo("resource-manifest.json", date_time=(1980, 1, 1, 0, 0, 0)); info.external_attr = 0o100644 << 16
            archive.writestr(info, json.dumps(manifest, indent=2, sort_keys=True).encode("utf-8") + b"\n")
        os.link(temporary, output)
    finally:
        os.unlink(temporary)
    with output.open("rb") as archive_file:
        result["archiveSha256"] = hashlib.file_digest(archive_file, "sha256").hexdigest()
    return result


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("inspect-dds", "inspect-ddj"):
        p = commands.add_parser(name); p.add_argument("input", type=Path)
        if name == "inspect-ddj":
            p.add_argument("--diagnose-legacy", action="store_true", help="Report, not approve, an inconsistent legacy wrapper length")
    for name in ("wrap-dds", "extract-dds"):
        p = commands.add_parser(name); p.add_argument("input", type=Path); p.add_argument("output", type=Path)
    p = commands.add_parser("merge-textdata"); p.add_argument("baseline", type=Path); p.add_argument("delta", type=Path); p.add_argument("output", type=Path); p.add_argument("--encoding", default="utf-8")
    p = commands.add_parser("manifest"); p.add_argument("root", type=Path); p.add_argument("output", type=Path); p.add_argument("--version", required=True); p.add_argument("--encoding", default="utf-8")
    for name in ("verify-bundle", "pack-delta"):
        p = commands.add_parser(name); p.add_argument("manifest", type=Path); p.add_argument("root", type=Path); p.add_argument("--baseline", type=Path)
        if name == "pack-delta":
            p.add_argument("output", type=Path)
    args = parser.parse_args(argv)
    try:
        if args.command in ("inspect-dds", "inspect-ddj"):
            result = inspect_dds(read_bounded(args.input)) if args.command == "inspect-dds" else inspect_ddj(read_bounded(args.input), diagnose_legacy=args.diagnose_legacy)
        elif args.command in ("wrap-dds", "extract-dds"):
            data = (wrap_dds if args.command == "wrap-dds" else unwrap_ddj)(read_bounded(args.input)); new_output(args.output, data)
            result = {"output": str(args.output), "sha256": digest(data), "validation": "format only; NOT client acceptance"}
        elif args.command == "merge-textdata":
            data = merge_textdata(read_bounded(args.baseline), read_bounded(args.delta), args.encoding); new_output(args.output, data)
            result = {"output": str(args.output), "baselinePreserved": True, "sha256": digest(data), "clientLocalization": "NOT verified"}
        elif args.command == "manifest":
            result = create_manifest(args.root, args.version, args.encoding); new_output(args.output, json.dumps(result, indent=2).encode("utf-8") + b"\n")
        else:
            def unique_object(pairs):
                result = {}
                for key, value in pairs:
                    if key in result:
                        raise ResourceError("Duplicate JSON manifest field")
                    result[key] = value
                return result
            manifest = json.loads(read_bounded(args.manifest, 4 * 1024 * 1024), object_pairs_hook=unique_object)
            result = verify_bundle(manifest, args.root, args.baseline) if args.command == "verify-bundle" else pack_delta(manifest, args.root, args.output, args.baseline)
        print(json.dumps(result, indent=2)); return 0
    except (ResourceError, OSError, UnicodeError, json.JSONDecodeError, TypeError, RecursionError) as error:
        print("Resource operation rejected: " + str(error), file=sys.stderr); return 1


if __name__ == "__main__":
    raise SystemExit(main())
