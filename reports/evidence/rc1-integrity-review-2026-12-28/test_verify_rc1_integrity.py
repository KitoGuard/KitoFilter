"""Small synthetic archives test the independent read-only receipt verifier; no game/SQL mocks."""
import hashlib
import json
from pathlib import Path
import stat
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
import zipfile

sys.path.insert(0, str(Path(__file__).resolve().parent))
import verify_rc1_integrity as verify


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


class IndependentIntegrityTests(unittest.TestCase):
    def payload(self):
        body = b'INTERNAL REVIEW ONLY\n'
        manifest = {'version': '0.3.0-rc.1', 'source_commit': 'a' * 40, 'distribution_status': 'NOT_RELEASED', 'production_status': 'BLOCKED', 'signature_status': 'NOT_SIGNED', 'files': [{'path': 'note.txt', 'sha256': verify.sha(body), 'bytes': len(body)}]}
        payload = {'note.txt': body, 'build-manifest.json': json.dumps(manifest).encode()}
        return self.checksums(payload)

    def checksums(self, payload):
        payload['SHA256SUMS'] = ''.join(f'{verify.sha(body)}  {name}\n' for name, body in sorted(payload.items()) if name != 'SHA256SUMS').encode()
        return payload

    def change_manifest(self, payload, mutate):
        manifest = json.loads(payload['build-manifest.json'])
        mutate(manifest)
        payload['build-manifest.json'] = json.dumps(manifest).encode()
        return self.checksums(payload)

    def archive(self, path, payload, special=None):
        with zipfile.ZipFile(path, 'x', compression=zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
            for name, body in sorted(payload.items()):
                info = zipfile.ZipInfo(name, verify.FIXED_TIME)
                info.create_system = 3
                info.external_attr = ((special if special and name == 'note.txt' else stat.S_IFREG | 0o644)) << 16
                info.compress_type = zipfile.ZIP_DEFLATED
                archive.writestr(info, body, compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)

    def refuses(self, payload, message=None, special=None):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'candidate.zip'
            self.archive(path, payload, special)
            if message:
                with self.assertRaisesRegex(verify.IntegrityError, message):
                    verify.verify_archive(path, digest(path))
            else:
                with self.assertRaises(verify.IntegrityError):
                    verify.verify_archive(path, digest(path))

    def test_roundtrip_checks_crc_hashes_manifest_bytes_and_counts(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'candidate.zip'; self.archive(path, self.payload())
            result = verify.verify_archive(path, digest(path))
            self.assertEqual(result['entries'], 3); self.assertEqual(result['crc_verified_entries'], 3)
            self.assertEqual(result['checksum_rows'], 2); self.assertEqual(result['manifest_payload_files'], 1)
            self.assertEqual(result['archive_sha256'], digest(path))

    def test_wrong_trusted_outer_hash_refused_before_archive_content_trust(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'candidate.zip'; self.archive(path, self.payload())
            with self.assertRaisesRegex(verify.IntegrityError, 'outer archive SHA256 mismatch'):
                verify.verify_archive(path, '0' * 64)

    def test_mutated_payload_with_stale_checksum_refused(self):
        payload = self.payload(); payload['note.txt'] = b'altered payload'
        self.refuses(payload, 'checksum mismatch')

    def test_declared_bytes_checked_even_if_sha256_is_correct(self):
        payload = self.change_manifest(self.payload(), lambda m: m['files'][0].update(bytes=999))
        self.refuses(payload, 'byte-length mismatch')

    def test_boolean_is_not_an_integer_byte_count(self):
        payload = self.change_manifest(self.payload(), lambda m: m['files'][0].update(bytes=True))
        self.refuses(payload, 'byte-length mismatch')

    def test_wrong_manifest_hash_with_fresh_checksums_refused(self):
        payload = self.change_manifest(self.payload(), lambda m: m['files'][0].update(sha256='0' * 64))
        self.refuses(payload, 'Manifest SHA256 mismatch')

    def test_missing_checksum_row_refused(self):
        payload = self.payload(); payload['SHA256SUMS'] = f"{verify.sha(payload['build-manifest.json'])}  build-manifest.json\n".encode()
        self.refuses(payload, 'Checksum coverage')

    def test_duplicate_checksum_row_refused(self):
        payload = self.payload(); payload['SHA256SUMS'] += payload['SHA256SUMS'].splitlines(keepends=True)[0]
        self.refuses(payload, 'duplicate checksum')

    def test_extra_checksum_row_refused(self):
        payload = self.payload(); payload['SHA256SUMS'] += ('0' * 64 + '  extra.txt\n').encode()
        self.refuses(payload, 'Checksum coverage')

    def test_added_archive_payload_is_not_allowed_outside_manifest(self):
        payload = self.payload(); payload['extra.txt'] = b'not in manifest'; self.checksums(payload)
        self.refuses(payload, 'Manifest coverage')

    def test_manifest_omission_refused(self):
        payload = self.change_manifest(self.payload(), lambda m: m.update(files=[]))
        self.refuses(payload, 'Manifest coverage')

    def test_duplicate_manifest_paths_refused(self):
        payload = self.change_manifest(self.payload(), lambda m: m['files'].append(dict(m['files'][0])))
        self.refuses(payload, 'Manifest coverage')

    def test_case_colliding_archive_paths_refused(self):
        payload = self.payload(); payload['NOTE.TXT'] = b'collision'; self.checksums(payload)
        self.refuses(payload, 'case collision')

    def test_traversal_and_windows_device_paths_refused(self):
        for name in ('../outside', '/absolute', 'a\\b', 'x:stream', 'a//b', 'a/./b', 'CON.dll', 'a/NUL.txt', 'a/trailing.', 'a/space ', 'a/?name'):
            with self.subTest(name=name), self.assertRaises(verify.IntegrityError):
                verify.safe_path(name)

    def test_unapproved_artifact_cannot_promote_itself(self):
        for field, value in (('distribution_status', 'RELEASED'), ('production_status', 'ACCEPTED'), ('signature_status', 'SIGNED')):
            with self.subTest(field=field):
                payload = self.change_manifest(self.payload(), lambda m: m.update({field: value}))
                self.refuses(payload, 'Cannot promote')

    def test_duplicate_json_keys_cannot_hide_a_promotion(self):
        payload = self.payload()
        payload['build-manifest.json'] = payload['build-manifest.json'].replace(b'{', b'{"distribution_status":"RELEASED",', 1)
        self.checksums(payload); self.refuses(payload, 'Duplicate JSON key')

    def test_symlink_zip_entry_refused(self):
        self.refuses(self.payload(), 'special, symlink', stat.S_IFLNK | 0o777)

    def test_archive_expansion_budget_checked_before_payload_reads(self):
        with patch.object(verify, 'MAX_TOTAL', 1):
            self.refuses(self.payload(), 'expansion budget')

    def test_file_expansion_budget_checked_before_payload_reads(self):
        with patch.object(verify, 'MAX_FILE', 1):
            self.refuses(self.payload(), 'file/compression budget')

    def test_entry_count_budget_checked(self):
        with patch.object(verify, 'MAX_FILES', 1):
            self.refuses(self.payload(), 'count/case collision')

    def test_truncated_zip_is_refused(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'candidate.zip'; self.archive(path, self.payload())
            path.write_bytes(path.read_bytes()[:20])
            with self.assertRaises(zipfile.BadZipFile):
                verify.verify_archive(path, digest(path))

    def test_fresh_reconstruction_is_byte_identical_and_never_overwrites(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'candidate.zip'; rebuilt = Path(directory) / 'reconstructed.zip'
            self.archive(path, self.payload())
            result = verify.reconstruct(path, rebuilt)
            self.assertTrue(result['bytes_identical']); self.assertEqual(path.read_bytes(), rebuilt.read_bytes())
            with self.assertRaisesRegex(verify.IntegrityError, 'no overwrite'):
                verify.reconstruct(path, rebuilt)

    def test_cli_existing_json_output_is_not_overwritten(self):
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / 'existing.json'; output.write_text('preserve me')
            call = subprocess.run([sys.executable, str(Path(verify.__file__)), '--root', directory, '--output', str(output)], capture_output=True, text=True)
            self.assertEqual(call.returncode, 1); self.assertIn('no overwrite', call.stderr)
            self.assertEqual(output.read_text(), 'preserve me')

    def test_archive_symlink_input_refused(self):
        with tempfile.TemporaryDirectory() as directory:
            original = Path(directory) / 'original.zip'; link = Path(directory) / 'link.zip'
            self.archive(original, self.payload()); link.symlink_to(original)
            with self.assertRaises(verify.IntegrityError):
                verify.verify_archive(link, digest(original))


if __name__ == '__main__':
    unittest.main()
