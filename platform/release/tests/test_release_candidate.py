import hashlib
import json
from pathlib import Path
import sys
import tempfile
import unittest
import zipfile

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools'))
import build_release_candidate as rc
import audit_db_contract as db


class ReleaseCandidateTests(unittest.TestCase):
    def payload(self):
        p={'notes.txt':b'INTERNAL / NOT_RELEASED\n'}
        manifest={'version':'0.3.0-rc.1','source_commit':'a'*40,'distribution_status':'NOT_RELEASED','production_status':'BLOCKED','signature_status':'NOT_SIGNED','files':[{'path':'notes.txt','sha256':rc.sha(p['notes.txt']),'bytes':len(p['notes.txt'])}]}
        p['build-manifest.json']=rc.json_bytes(manifest)
        p['SHA256SUMS']=''.join(f'{rc.sha(v)}  {k}\n'for k,v in sorted(p.items())).encode()
        return p
    def test_internal_archive_roundtrip(self):
        with tempfile.TemporaryDirectory() as d:
            path=Path(d)/'rc.zip';rc.payload_archive(self.payload(),path);result=rc.verify(path)
            self.assertEqual(result['entries'],3);self.assertEqual(result['distribution_status'],'NOT_RELEASED')
            self.assertEqual(result['archive_sha256'],hashlib.sha256(path.read_bytes()).hexdigest())
    def test_archive_deterministic_and_exclusive(self):
        with tempfile.TemporaryDirectory() as d:
            a=Path(d)/'a.zip';b=Path(d)/'b.zip';rc.payload_archive(self.payload(),a);rc.payload_archive(self.payload(),b)
            self.assertEqual(a.read_bytes(),b.read_bytes())
            with self.assertRaises(FileExistsError):rc.payload_archive(self.payload(),a)
    def test_windows_and_traversal_paths_refused(self):
        for name in ('../secret','/absolute','a\\b','a//b','a/./b','x:stream','CON.dll','a/NUL.txt','a/trailing.','a/space ','a/\x00x'):
            with self.subTest(name=name), self.assertRaises(ValueError):rc.safe_name(name)
    def test_case_collision_refused(self):
        p={};rc.add(p,'plugins/Module.dll',b'one')
        with self.assertRaises(ValueError):rc.add(p,'plugins/module.DLL',b'two')
    def test_tampering_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p=self.payload();p['notes.txt']=b'changed';path=Path(d)/'rc.zip';rc.payload_archive(p,path)
            with self.assertRaises(ValueError):rc.verify(path)
    def test_added_entry_rejected_even_if_manifest_does_not_mention_it(self):
        with tempfile.TemporaryDirectory() as d:
            p=self.payload();p['extra.txt']=b'extra';path=Path(d)/'rc.zip';rc.payload_archive(p,path)
            with self.assertRaises(ValueError):rc.verify(path)
    def test_manifest_missing_payload_entry_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p=self.payload();m=json.loads(p['build-manifest.json']);m['files']=[];p['build-manifest.json']=rc.json_bytes(m)
            p['SHA256SUMS']=''.join(f'{rc.sha(v)}  {k}\n'for k,v in sorted(p.items())if k!='SHA256SUMS').encode();path=Path(d)/'rc.zip';rc.payload_archive(p,path)
            with self.assertRaises(ValueError):rc.verify(path)
    def test_unsigned_blocked_artifact_cannot_claim_released(self):
        with tempfile.TemporaryDirectory() as d:
            for field,value in (('distribution_status','RELEASED'),('production_status','ACCEPTED'),('signature_status','SIGNED')):
                p=self.payload();m=json.loads(p['build-manifest.json']);m[field]=value;p['build-manifest.json']=rc.json_bytes(m)
                p['SHA256SUMS']=''.join(f'{rc.sha(v)}  {k}\n'for k,v in sorted(p.items())if k!='SHA256SUMS').encode();path=Path(d)/(field+'.zip');rc.payload_archive(p,path)
                with self.assertRaises(ValueError):rc.verify(path)
    def test_duplicate_zip_names_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/'rc.zip'
            with zipfile.ZipFile(p,'w')as z:
                z.writestr('Name.dll',b'a');z.writestr('name.DLL',b'b')
            with self.assertRaises(ValueError):rc.verify(p)
    def test_zip_symlink_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/'rc.zip'
            with zipfile.ZipFile(p,'w')as z:
                i=zipfile.ZipInfo('link');i.create_system=3;i.external_attr=0o120777<<16;z.writestr(i,'/etc/passwd')
            with self.assertRaises(ValueError):rc.verify(p)
    def test_build_never_overwrites_existing_output(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)
            with self.assertRaisesRegex(ValueError,'no overwrite'):rc.build(p,p,p,p)
    def test_symbolic_input_refused(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d);(p/'source').write_bytes(b'test');(p/'link').symlink_to(p/'source')
            with self.assertRaises(ValueError):rc.read_regular(p/'link')
    def test_source_inventory_has_actual_current_four_legacy_ids_and_plugin_drift(self):
        root=Path(__file__).resolve().parents[3];data=db.inventory(root)
        self.assertEqual(len(data['legacy_migrations']),4)
        self.assertIn('AddColumn',data['legacy_migrations'][2]['operations']);self.assertTrue(data['legacy_migrations'][3]['destructive_up'])
        self.assertIn('DropTable',data['legacy_migrations'][3]['operations'])
        self.assertEqual(data['game_mappings'][0]['entity_files'],49);self.assertEqual(data['game_mappings'][1]['entity_files'],211)
        self.assertTrue(any(p['version']=='2.4.0-RELEASE'for p in data['plugin_package_references']))
    def test_inventory_does_not_emit_connection_credential_values(self):
        root=Path(__file__).resolve().parents[3];text=json.dumps(db.inventory(root))
        self.assertNotIn('Password=',text);self.assertNotIn('User Id=',text);self.assertIn('REDACTED',text)
    def test_release_version_and_config_are_blocked_not_native(self):
        root=Path(__file__).resolve().parents[3];config=json.loads((root/'platform/release/release.json').read_text())
        self.assertTrue(rc.VERSION.fullmatch(config['version']));self.assertEqual(config['product_migrations'],[1,2,3,4])
        self.assertEqual(config['distribution_status'],'NOT_RELEASED');self.assertEqual(config['production_status'],'BLOCKED')
        self.assertEqual(len(config['units']),6)


if __name__=='__main__':unittest.main()
