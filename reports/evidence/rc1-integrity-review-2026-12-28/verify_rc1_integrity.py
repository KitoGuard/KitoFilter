#!/usr/bin/env python3
"""Independent, read-only RC-1 integrity review. No extraction, execution, SQL or deployment.

Expected SHA256 is pinned below, NOT learned from the archive or its adjacent checksum.
A matching digest is an integrity check relative to this reviewed source, NOT a signature.
Only the explicitly NEW JSON/reconstruction output paths may be created. Never modifies RC-1.
"""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import stat
import subprocess
import sys
import unicodedata
import zipfile
import zlib

SOURCE = '149165819f810af4efd50225a64e2c534a88d4b1'
DIGEST = '51e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf'
ARCHIVE_NAME = 'KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip'
FIXED_TIME = (1980, 1, 1, 0, 0, 0)
MAX_ARCHIVE = 90 * 1024 * 1024
MAX_FILE = 256 * 1024 * 1024
MAX_TOTAL = 1024 * 1024 * 1024
MAX_FILES = 4096


class IntegrityError(ValueError):
    pass


def require(condition, label):
    if not condition:
        raise IntegrityError(label)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def regular(path):
    require(not path.is_symlink() and path.is_file(), 'Regular, non-symlink file required')
    return path.read_bytes()


def safe_path(name):
    require(isinstance(name, str) and name and not PurePosixPath(name).is_absolute(), 'Unsafe archive path')
    require(not any(c in name for c in '\\<>:"|?*') and not any(ord(c) < 32 for c in name), 'Windows-unsafe archive path')
    devices = {'CON', 'PRN', 'AUX', 'NUL', *(f'COM{i}' for i in range(1, 10)), *(f'LPT{i}' for i in range(1, 10))}
    for part in name.split('/'):
        require(part not in ('', '.', '..') and part.rstrip(' .') == part, 'Traversal or noncanonical archive path')
        require(part.split('.')[0].upper() not in devices, 'Windows device archive path')
    require(unicodedata.normalize('NFC', name) == name, 'Noncanonical Unicode path')
    return name


def strict_json(data):
    def pairs(items):
        result = {}
        for key, value in items:
            require(key not in result, 'Duplicate JSON key')
            result[key] = value
        return result
    return json.loads(data.decode('utf-8'), object_pairs_hook=pairs)


def verify_archive(path, expected_digest):
    require(re.fullmatch('[0-9a-f]{64}', expected_digest) is not None, 'Trusted SHA256 required')
    require(not path.is_symlink() and path.is_file() and path.stat().st_size <= MAX_ARCHIVE, 'Archive input/size gate')
    actual_digest = sha(regular(path))
    require(actual_digest == expected_digest, 'Trusted outer archive SHA256 mismatch')
    with zipfile.ZipFile(path) as archive:
        infos = archive.infolist()
        names = [i.filename for i in infos]
        require(len(infos) <= MAX_FILES and len({n.casefold() for n in names}) == len(names), 'Archive count/case collision')
        require(sum(i.file_size for i in infos) <= MAX_TOTAL, 'Archive total expansion budget')
        for info in infos:
            safe_path(info.filename)
            mode = stat.S_IFMT(info.external_attr >> 16)
            require(not info.is_dir() and mode in (0, stat.S_IFREG) and not (info.flag_bits & 1), 'Directory, special, symlink or encrypted archive entry')
            require(info.file_size <= MAX_FILE and info.compress_type == zipfile.ZIP_DEFLATED, 'Archive file/compression budget')
        require({'build-manifest.json', 'SHA256SUMS'} <= set(names), 'Required manifest/checksum files missing')
        manifest = strict_json(archive.read('build-manifest.json'))
        require(manifest['distribution_status'] == 'NOT_RELEASED' and manifest['production_status'] == 'BLOCKED' and manifest['signature_status'] == 'NOT_SIGNED', 'Cannot promote unapproved RC')
        sums = {}
        for line in archive.read('SHA256SUMS').decode('utf-8').splitlines():
            parts = line.split('  ', 1)
            require(len(parts) == 2, 'Malformed checksum row')
            digest, name = parts
            safe_path(name)
            require(re.fullmatch('[0-9a-f]{64}', digest) is not None and name not in sums, 'Malformed/duplicate checksum')
            sums[name] = digest
        require(set(sums) == set(names) - {'SHA256SUMS'}, 'Checksum coverage differs from archive')
        declared = [f['path'] for f in manifest['files']]
        require(len({n.casefold() for n in declared}) == len(declared) and set(declared) == set(names) - {'build-manifest.json', 'SHA256SUMS'}, 'Manifest coverage differs from archive')
        actual_hashes, actual_sizes = {}, {}
        for info in infos:
            body = archive.read(info)
            require(len(body) == info.file_size and zlib.crc32(body) & 0xffffffff == info.CRC, 'ZIP CRC/size failure')
            actual_hashes[info.filename] = sha(body)
            actual_sizes[info.filename] = len(body)
            if info.filename in sums:
                require(actual_hashes[info.filename] == sums[info.filename], 'Payload checksum mismatch')
        for file in manifest['files']:
            name = safe_path(file['path'])
            require(file['sha256'] == actual_hashes[name], 'Manifest SHA256 mismatch')
            require(type(file['bytes']) is int and file['bytes'] == actual_sizes[name], 'Manifest byte-length mismatch')
        require(archive.testzip() is None, 'Independent ZIP CRC sweep failed')
        return {'archive_sha256': actual_digest, 'entries': len(infos), 'checksum_rows': len(sums), 'manifest_payload_files': len(declared), 'uncompressed_bytes': sum(actual_sizes.values()), 'crc_verified_entries': len(infos), 'manifest': manifest, 'entry_sha256': actual_hashes}


def reconstruct(archive_path, output):
    require(not output.exists() and not output.is_symlink(), 'Reconstruction output exists; no overwrite')
    output.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(archive_path) as original, zipfile.ZipFile(output, 'x', compression=zipfile.ZIP_DEFLATED, compresslevel=9) as rebuilt:
        for name in sorted(original.namelist()):
            safe_path(name)
            info = zipfile.ZipInfo(name, FIXED_TIME)
            info.create_system = 3
            info.external_attr = (stat.S_IFREG | 0o644) << 16
            info.compress_type = zipfile.ZIP_DEFLATED
            rebuilt.writestr(info, original.read(name), compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)
    digest = sha(regular(output))
    require(digest == sha(regular(archive_path)), 'Reconstructed payload ZIP differs; not a compiled-source rebuild')
    return {'sha256': digest, 'bytes_identical': True, 'method': 'Fresh complete-payload re-archive; NOT a source rebuild or runtime acceptance'}


def review(root, reconstructed=None):
    release = root / 'releases/0.3.0-rc.1'
    path = release / ARCHIVE_NAME
    result = verify_archive(path, DIGEST)
    manifest = result['manifest']
    require(path.stat().st_size == 53032542 and result['entries'] == 458 and result['checksum_rows'] == 457 and result['manifest_payload_files'] == 456, 'Exact RC-1 size/catalog differs')
    require(manifest['manifest_schema'] == 'kito-release-v1' and manifest['version'] == '0.3.0-rc.1' and manifest['channel'] == 'internal-candidate' and manifest['source_commit'] == SOURCE, 'RC-1 source/version/channel differs')
    require(manifest['database_contract'] == 'ducksoup-proxy-v1' and manifest['product_migrations'] == [1, 2, 3, 4], 'Shared ProxyDb/four-migration contract differs')
    require(regular(release / (ARCHIVE_NAME + '.sha256')) == f'{DIGEST}  {ARCHIVE_NAME}\n'.encode(), 'Adjacent outer SHA256 differs')
    checks = ['Trusted outer SHA256', 'All458ZIP entries CRC/SHA256/safe-path/budget checks', 'All457checksum rows exact coverage', 'All456manifest payload SHA256 AND byte lengths', 'Exact source/version/channel/shared-DB/migration identity']
    with zipfile.ZipFile(path) as archive:
        for name in ('build-manifest.json', 'SHA256SUMS', 'RELEASE_NOTES.md'):
            require(archive.read(name) == regular(release / name), 'Adjacent release file differs: ' + name)
        prior = strict_json(regular(release / 'verification.json'))
        require(prior['archive_sha256'] == DIGEST and prior['source_commit'] == SOURCE and prior['entries'] == 458 and prior['status'] == 'INTEGRITY_VERIFIED_ONLY_NOT_RUNTIME_ACCEPTED', 'Original integrity receipt differs')
        checks.append('Adjacent manifest/checksums/notes byte-identical; original receipt matches')
        for file in sorted((root / 'platform/migrations').glob('*.sql')):
            require(archive.read('database/migrations/' + file.name) == regular(file), 'Migration/rollback differs from reviewed source')
        require(len(list((root / 'platform/migrations').glob('*.sql'))) == 8, 'Expected exactly four paired product migrations')
        for file in sorted((root / 'platform/installation').glob('*.sql')):
            require(archive.read('database/permissions-and-inspection/' + file.name) == regular(file), 'Permission/inspection script differs')
        checks.append('Eightpaired migration/rollback scripts and all threepermission/inspection scripts unchanged')
        for name in ('DATABASE_AUDIT', 'DATABASE_MIGRATIONS', 'SHARED_DATABASE_STAGING', 'INSTALLER_UPDATER_ROLLBACK', 'RELEASE_CHECKLIST'):
            directory = 'Database' if name in ('DATABASE_AUDIT', 'DATABASE_MIGRATIONS', 'SHARED_DATABASE_STAGING') else 'Release'
            source_path = f'Documentation/{directory}/{name}.md'
            original_doc = subprocess.check_output(['git', '-C', str(root), 'show', SOURCE + ':' + source_path])
            require(archive.read('docs/' + name + '.md') == original_doc, 'Embedded doc differs from packaged source commit')
        checks.append('Fiveembedded documents match1491658 source snapshot; living docs may evolve separately')
        inputs = strict_json(archive.read('evidence/source-inputs-sha256.json'))['files']
        require(len(inputs) == 1695, 'Source input count differs')
        for file in inputs:
            safe_path(file['path'])
            source_file = root / file['path']
            require(source_file.resolve().is_relative_to(root.resolve()) and sha(regular(source_file)) == file['sha256'], 'Source fingerprint mismatch')
        compiled = strict_json(archive.read('evidence/build-output-sha256.json'))
        require(compiled['source_head'] == SOURCE and len(compiled['files']) == 309, 'Original compiled-output receipt differs')
        units = manifest['units']
        require(set(units) == {'core', 'cap', 'tools', 'ManagementPanel', 'NoticeModule', 'ChatFloodModule'}, 'Six managed unit set differs')
        for unit, entry in units.items():
            name = entry['path'] + '/' + entry['primary_assembly']
            require(result['entry_sha256'][name] == entry['primary_sha256'], 'Primary DLL hash differs')
            proof = [f for f in compiled['files'] if f['unit'] == unit and PurePosixPath(f['path']).name == entry['primary_assembly']]
            require(len(proof) == 1 and proof[0]['sha256'] == entry['primary_sha256'], 'Primary DLL lacks matching source-build receipt')
        descriptors = [strict_json(archive.read(n)) for n in archive.namelist() if n.endswith('/plugin.json')]
        require(len(descriptors) == 3 and all(d['AutoStart'] is False for d in descriptors), 'Plugins must remain disabled')
        overrides = manifest['shared_assembly_overrides']
        require(len(overrides) == 24 and sum(r['published_sha256'] != r['current_core_sha256'] for r in overrides) == 12, 'Shared-copy replacement receipt differs')
        for row in overrides:
            root_dll = 'runtime/DuckSoup/' + row['assembly']
            unit_dll = units[row['unit']]['path'] + '/' + row['assembly']
            require(result['entry_sha256'][root_dll] == row['current_core_sha256'] == result['entry_sha256'][unit_dll], 'Shared foundation copy differs from core')
        checks.append('1695source fingerprints;6primary DLL provenance;24shared DLL copies;3AutoStart=false descriptors')
        ledger = strict_json(archive.read('audits/dependency-license-ledger.json'))
        require(len(ledger['dependencies']) == manifest['dependency_count'] == 89 and all(d['distribution_status'] == 'NOT_RELEASED' for d in ledger['dependencies']), 'Unapproved dependency ledger differs')
        unknown = [d for d in ledger['dependencies'] if d['license_status'] == 'UNKNOWN_OR_LICENSE_URL_ONLY_BLOCKED']
        require(len(unknown) == 4, 'Unknown foundation-package license metadata count differs')
        license_files = [d for d in ledger['dependencies'] if 'license_file' in d]
        require(len(license_files) == 9 and all(sha(archive.read(d['license_file'])) == d['license_sha256'] for d in license_files), 'Available dependency license texts differ')
        templates = [archive.read(n).decode('utf-8') for n in archive.namelist() if n.startswith('config/')]
        require(len(templates) == 2 and all('Password=' not in t and 'User ID=' not in t for t in templates), 'Template credential-default check failed; not a universal secret scan')
        require(not any(n.lower().endswith(('.nupkg', '.zip', '.pdb', '.exe', '.pk2', '.bak')) for n in archive.namelist()), 'Excluded archive/game/backup files present')
        checks.append('89unapproved dependency entries/9license texts/4unknown metadata;2placeholder templates; exclusions')
        require(all(i.date_time == FIXED_TIME for i in archive.infolist()), 'Deterministic ZIP timestamps differ')
    difference = subprocess.check_output(['git', '-C', str(root), 'diff', SOURCE, 'HEAD', '--', 'platform', 'ducksoup', 'plugins', 'sro_devkit', 'vSRO-ServerAddon', 'AGENT.md'])
    require(not difference, 'Product/foundation/spec changed after packaged source')
    checks.append('Current product/foundation/spec unchanged from packaged source; no release status promotion')
    return {'status': 'PASS_RC1_PACKAGE_INTEGRITY_ONLY', 'version': '0.3.0-rc.1', 'verification_head': subprocess.check_output(['git', '-C', str(root), 'rev-parse', 'HEAD'], text=True).strip(), 'package_source_commit': SOURCE, 'archive_sha256': DIGEST, 'archive_bytes': path.stat().st_size, **{k: result[k] for k in ('entries', 'checksum_rows', 'manifest_payload_files', 'uncompressed_bytes', 'crc_verified_entries')}, 'migration_forward': 4, 'migration_rollback': 4, 'managed_units': 6, 'dependency_entries': 89, 'license_text_files': 9, 'unknown_license_metadata': 4, 'source_inputs': 1695, 'original_built_file_receipt_count': 309, 'checks': checks, 'reconstruction': reconstruct(path, reconstructed) if reconstructed else {'status': 'NOT_REQUESTED'}, 'distribution_status': 'NOT_RELEASED', 'signature_status': 'NOT_SIGNED', 'production_status': 'BLOCKED', 'scope': 'Read-only package/source integrity. No fresh compiled-source rebuild, SQL/native/game/license/signature/deployment acceptance.'}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--reconstruct-to', type=Path)
    args = parser.parse_args()
    try:
        require(not args.output.exists() and not args.output.is_symlink(), 'JSON output exists; no overwrite')
        result = review(args.root.resolve(), args.reconstruct_to)
        args.output.parent.mkdir(parents=True, exist_ok=True)
        with args.output.open('x', encoding='utf-8') as output:
            json.dump(result, output, indent=2)
            output.write('\n')
        print(json.dumps({k: v for k, v in result.items() if k != 'checks'}, indent=2))
    except (IntegrityError, OSError, KeyError, json.JSONDecodeError, zipfile.BadZipFile, UnicodeDecodeError, subprocess.CalledProcessError) as error:
        parser.exit(1, f'Integrity review REFUSED: {type(error).__name__}: {error}\n')


if __name__ == '__main__':
    main()
