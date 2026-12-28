"""Offline source/format fixtures; no client binaries, real PK2 mutation, network or native ABI claim."""
import codecs
import contextlib
import copy
import io
import json
from pathlib import Path
import struct
import sys
import tempfile
import unittest
import zipfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import client_resources as resources


def dds(width=4, height=4, bits=32, mips=1, fourcc=None):
    h = [0] * 31
    h[0:7] = [124, 0x1007, height, width, 0, 0, mips]
    h[18] = 32; h[26] = 0x1000
    if fourcc:
        h[19] = 4; h[20] = int.from_bytes(fourcc, "little")
    else:
        h[19] = 0x41; h[21] = bits
        h[22:26] = [0xFF0000,0xFF00,0xFF,0xFF000000] if bits == 32 else [0x7C00,0x3E0,0x1F,0x8000]
    payload = 0; w, hgt = width, height
    for _ in range(mips):
        payload += ((w+3)//4)*((hgt+3)//4)*(8 if fourcc == b"DXT1" else 16) if fourcc else w*hgt*(bits//8)
        w, hgt = max(1,w//2), max(1,hgt//2)
    return b"DDS " + struct.pack("<31I",*h) + bytes(payload)


def row(key, text="test-only fixture"):
    fields = ["1",key] + ["0"]*14; fields[9] = text
    return "\t".join(fields)


def control(tag="GDR_TEST", index=5, cls="CIFButton"):
    return f'{tag}:{cls}\n{{\nID=INTEGER,"{index}"\nDDJ=STRING,"interface\\\\test.ddj"\nText=STRING,"UIIT_TEST"\n}}\n'


class DdsDdjTests(unittest.TestCase):
    def test_wrap_extract_round_trip_matches_observed_20_byte_prefix(self):
        original=dds(); wrapped=resources.wrap_dds(original)
        self.assertEqual(b"JMXVDDJ 1000",wrapped[:12]);self.assertEqual(len(wrapped)-12,struct.unpack_from("<I",wrapped,12)[0])
        self.assertEqual(3,struct.unpack_from("<I",wrapped,16)[0]);self.assertEqual(original,resources.unwrap_ddj(wrapped))
        self.assertEqual((4,4,"RGB32A"),tuple(resources.inspect_ddj(wrapped)[key] for key in ("width","height","format")))
    def test_actual_pinned_ddj_examples_validate_without_modification(self):
        root=Path(__file__).resolve().parents[3]
        expected={"ub_window_02.ddj":(112,92,"RGB16A"),"ub_new_mainbar2.ddj":(800,68,"DXT1")}
        for file in (root/"sro_devkit/client-resources").rglob("*.ddj"):
            before=file.read_bytes();report=resources.inspect_ddj(before,diagnose_legacy=True)
            self.assertEqual(expected.pop(file.name),tuple(report[key] for key in ("width","height","format")))
            self.assertEqual(before,file.read_bytes())
        self.assertFalse(expected)
    def test_legacy_sample_mismatch_is_diagnostic_only_and_strictly_rejected(self):
        root=Path(__file__).resolve().parents[3]
        data=(root/"sro_devkit/client-resources/feature/old_underbar/Media/interface/underbar/ub_new_mainbar2.ddj").read_bytes()
        with self.assertRaises(resources.ResourceError):resources.inspect_ddj(data)
        report=resources.inspect_ddj(data,diagnose_legacy=True)
        self.assertEqual("LEGACY_LENGTH_MISMATCH",report["status"]);self.assertEqual(27592,report["declaredRemainingBytes"]);self.assertEqual(27336,report["actualRemainingBytes"])
        self.assertIn("REJECTS",report["warning"])
    def test_legacy_diagnostic_cannot_bypass_other_header_validation(self):
        with self.assertRaises(resources.ResourceError):resources.inspect_ddj(b"bad",diagnose_legacy=True)
    def test_dxt_profiles_and_mips(self):
        for fourcc in (b"DXT1",b"DXT3",b"DXT5"):
            with self.subTest(fourcc=fourcc):
                result=resources.inspect_dds(dds(16,8,mips=4,fourcc=fourcc));self.assertEqual(4,result["mipLevels"]);self.assertEqual(fourcc.decode(),result["format"])
    def test_rejects_ddj_signature_length_and_wrapper_version(self):
        wrapped=resources.wrap_dds(dds())
        for bad in (b"bad"+wrapped[3:],wrapped[:-1],wrapped+b"x",wrapped[:16]+struct.pack("<I",4)+wrapped[20:]):
            with self.subTest(bad=bad[:20]),self.assertRaises(resources.ResourceError):resources.inspect_ddj(bad)
    def test_rejects_dds_truncation_and_trailing_payload(self):
        for bad in (dds()[:-1],dds()+b"x",b"DDS "):
            with self.assertRaises(resources.ResourceError):resources.inspect_dds(bad)
    def test_rejects_unsupported_dx10_and_dimension_mip_depth_headers(self):
        original=dds()
        for index,value in ((3,0),(3,4097),(6,4),(5,4),(27,0x200),(20,int.from_bytes(b"DX10","little")),(18,16)):
            bad=bytearray(original);struct.pack_into("<I",bad,4+index*4,value)
            with self.subTest(index=index,value=value),self.assertRaises(resources.ResourceError):resources.inspect_dds(bad)
    def test_rejects_overlapping_pixel_masks(self):
        bad=bytearray(dds());struct.pack_into("<I",bad,4+23*4,0xFF0000)
        with self.assertRaises(resources.ResourceError):resources.inspect_dds(bad)
    def test_dxt_short_last_blocks_are_counted(self):
        report=resources.inspect_dds(dds(3,5,fourcc=b"DXT1"));self.assertEqual(16,report["payloadBytes"])


class TextAndResinfoTests(unittest.TestCase):
    def test_append_preserves_original_bytes_bom_comments_locales_and_line_endings(self):
        for encoding,bom in (("utf-8",codecs.BOM_UTF8),("utf-16-le",codecs.BOM_UTF16_LE),("utf-16-be",codecs.BOM_UTF16_BE),("cp1252",b"")):
            with self.subTest(encoding=encoding):
                baseline=bom+("// original comment\r\n"+row("UIIT_OLD","café")+"\r\n").encode(encoding)
                delta=(row("UIIT_NEW","new translation")+"\n").encode(encoding)
                merged=resources.merge_textdata(baseline,delta,encoding)
                self.assertTrue(merged.startswith(baseline));self.assertEqual(baseline+(row("UIIT_NEW","new translation")+"\r\n").encode(encoding),merged)
    def test_identical_existing_keys_are_idempotent(self):
        baseline=(row("UIIT_OLD")+"\n").encode();self.assertEqual(baseline,resources.merge_textdata(baseline,baseline))
    def test_conflict_cannot_replace_any_existing_translation(self):
        with self.assertRaises(resources.ResourceError):resources.merge_textdata(row("UIIT_OLD","old").encode(),row("UIIT_OLD","new").encode())
    def test_duplicate_keys_and_wrong_column_count_are_rejected(self):
        for text in (row("UIIT_OLD")+"\n"+row("UIIT_OLD"),"1\tUIIT_OLD\ttext",row("UIIT_OLD").replace("UIIT_OLD","bad key")):
            with self.assertRaises(resources.ResourceError):resources.textdata_rows(text)
    def test_no_final_newline_does_not_concatenate_rows(self):
        baseline=row("UIIT_OLD").encode();merged=resources.merge_textdata(baseline,row("UIIT_NEW").encode());self.assertEqual(2,len(resources.textdata_rows(merged.decode())))
    def test_encoding_must_be_explicit_if_not_bom_or_utf8(self):
        with self.assertRaises(resources.ResourceError):resources.decode_text(b"\xffbad")
        self.assertEqual("ÿbad",resources.decode_text(b"\xffbad","cp1252")[0])
    def test_utf8_sig_alias_does_not_insert_a_second_bom(self):
        baseline=(row("UIIT_OLD")+"\n").encode();merged=resources.merge_textdata(baseline,row("UIIT_NEW").encode(),"utf-8-sig");self.assertNotIn(codecs.BOM_UTF8,merged)
    def test_resinfo_section_ids_and_references(self):
        text='Interface Text\nSection = Create,"0,0,0,0","0"\n{\n'+control()+"}\n"
        report=resources.inspect_resinfo(text);self.assertEqual(["Create"],report["sections"]);self.assertFalse(report["fragment"])
        self.assertEqual("CIFButton",report["controls"][0]["class"]);self.assertEqual(["UIIT_TEST"],report["controls"][0]["textKeys"])
    def test_resinfo_allows_same_id_only_in_different_sections(self):
        text='Interface Text\nSection = One,"",""\n{'+control()+ '}\nSection = Two,"",""\n{'+control()+'}\n'
        self.assertEqual(2,len(resources.inspect_resinfo(text)["controls"]))
    def test_resinfo_rejects_duplicate_and_reserved_ids(self):
        for text in (control()+control("GDR_OTHER"),control(index=1),control()+control(index=6)):
            with self.assertRaises(resources.ResourceError):resources.inspect_resinfo(text)
    def test_resinfo_rejects_unknown_grammar_and_newinterface_mix(self):
        for text in (control()[:-2],"}","Interface Text",control(cls="CNIFButton")):
            with self.assertRaises(resources.ResourceError):resources.inspect_resinfo(text)
    def test_unterminated_quoted_property_is_rejected(self):
        with self.assertRaises(resources.ResourceError):resources.inspect_resinfo(control().replace('"UIIT_TEST"','"UIIT_TEST'))
    def test_braces_in_quoted_resource_strings_do_not_change_scope(self):
        text=control().replace("UIIT_TEST","{literal}");self.assertEqual(1,len(resources.inspect_resinfo(text)["controls"]))
    def test_actual_pinned_resinfo_and_textdata_examples_validate(self):
        root=Path(__file__).resolve().parents[3]/"sro_devkit/client-resources/examples/ifflorian0/Media"
        self.assertEqual(5,len(resources.inspect_resinfo((root/"resinfo/ifflorian0.txt").read_text())["controls"]))
        self.assertTrue(resources.inspect_resinfo((root/"resinfo/ginterface.txt").read_text())["fragment"])
        self.assertEqual(2,len(resources.textdata_rows((root/"server_dep/silkroad/textdata/textuisystem.txt").read_text())))


class BundleAndIoTests(unittest.TestCase):
    def setUp(self):
        self.temporary=tempfile.TemporaryDirectory();self.base=Path(self.temporary.name);self.root=self.base/"source";self.media=self.root/"Media/interface/test";self.media.mkdir(parents=True)
        (self.media/"icon.ddj").write_bytes(resources.wrap_dds(dds()));self.manifest=resources.create_manifest(self.root,"0.1.0-test")
    def tearDown(self):self.temporary.cleanup()
    def test_manifest_and_bundle_verify_exact_hashes_and_honest_status(self):
        report=resources.verify_bundle(self.manifest,self.root);self.assertEqual("FORMAT_VALIDATED_ONLY",report["status"]);self.assertIn("BLOCKED",report["clientAndPk2Acceptance"]);self.assertEqual(1,len(report["files"]));self.assertTrue(report["warnings"])
    def test_changed_source_cannot_pass_hash_verification(self):
        (self.media/"icon.ddj").write_bytes(resources.wrap_dds(dds(8,4)))
        with self.assertRaises(resources.ResourceError):resources.verify_bundle(self.manifest,self.root)
    def test_unknown_fields_kind_and_compatibility_are_rejected(self):
        cases=[]
        for name,value in (("schema","other"),("compatibility","vSRO 193"),("version","../bad"),("extra",1)):
            manifest=copy.deepcopy(self.manifest);manifest[name]=value;cases.append(manifest)
        bad=copy.deepcopy(self.manifest);bad["files"][0]["kind"]="opaque";cases.append(bad)
        for manifest in cases:
            with self.assertRaises(resources.ResourceError):resources.verify_bundle(manifest,self.root)
    def test_absolute_traversal_drive_url_and_windows_device_paths_are_rejected(self):
        for value in ("../Media/x", "/Media/x", "Media/../x", "Media//x", "C:\\Media\\x", "https://server/x", "Media/x:ads", "Media/CON.ddj", "Media/x. ","Media/<x>.ddj",None):
            with self.subTest(path=value),self.assertRaises(resources.ResourceError):resources.media_path(value)
        self.assertEqual("Media/interface/x.ddj",resources.media_path("Media\\interface\\x.ddj"))
    def test_duplicate_case_insensitive_paths_are_rejected(self):
        (self.media/"ICON.ddj").write_bytes(resources.wrap_dds(dds()))
        with self.assertRaises(resources.ResourceError):resources.create_manifest(self.root,"test")
        manifest=copy.deepcopy(self.manifest);manifest["files"].append(copy.deepcopy(manifest["files"][0]))
        with self.assertRaises(resources.ResourceError):resources.verify_bundle(manifest,self.root)
    def test_symlinks_cannot_escape_or_enter_the_bundle(self):
        external=self.base/"outside.ddj";external.write_bytes(resources.wrap_dds(dds()));(self.media/"outside.ddj").symlink_to(external)
        with self.assertRaises(resources.ResourceError):resources.create_manifest(self.root,"test")
        with self.assertRaises(resources.ResourceError):resources.rooted_file(self.root,"Media/interface/test/outside.ddj")
    def test_baseline_collision_requires_exact_hash_and_never_modifies_original(self):
        baseline=self.base/"customer";original=baseline/"Media/interface/test/icon.ddj";original.parent.mkdir(parents=True);before=resources.wrap_dds(dds(8,4));original.write_bytes(before)
        with self.assertRaises(resources.ResourceError):resources.verify_bundle(self.manifest,self.root,baseline)
        manifest=copy.deepcopy(self.manifest);manifest["files"][0]["baselineSha256"]=resources.digest(before)
        resources.verify_bundle(manifest,self.root,baseline);self.assertEqual(before,original.read_bytes())
    def test_baseline_case_differences_do_not_hide_existing_customer_files(self):
        baseline=self.base/"customer";original=baseline/"media/INTERFACE/test/ICON.DDJ";original.parent.mkdir(parents=True);before=resources.wrap_dds(dds(8,4));original.write_bytes(before)
        with self.assertRaises(resources.ResourceError):resources.verify_bundle(self.manifest,self.root,baseline)
        manifest=copy.deepcopy(self.manifest);manifest["files"][0]["baselineSha256"]=resources.digest(before)
        resources.verify_bundle(manifest,self.root,baseline);self.assertEqual(before,original.read_bytes())
    def test_baseline_case_collision_or_missing_root_is_rejected(self):
        baseline=self.base/"customer";original=baseline/"Media/interface/test/icon.ddj";original.parent.mkdir(parents=True);original.write_bytes(resources.wrap_dds(dds()));(original.parent/"ICON.ddj").write_bytes(original.read_bytes())
        with self.assertRaises(resources.ResourceError):resources.verify_bundle(self.manifest,self.root,baseline)
        with self.assertRaises(resources.ResourceError):resources.verify_bundle(self.manifest,self.root,self.base/"missing")
    def test_declared_missing_baseline_resource_cannot_be_ignored(self):
        manifest=copy.deepcopy(self.manifest);manifest["files"][0]["baselineSha256"]="0"*64
        with self.assertRaises(resources.ResourceError):resources.verify_bundle(manifest,self.root,self.base/"customer")
    def test_output_cannot_overwrite_existing_customer_file(self):
        output=self.base/"keep.txt";output.write_bytes(b"customer data")
        with self.assertRaises(resources.ResourceError):resources.new_output(output,b"replacement")
        self.assertEqual(b"customer data",output.read_bytes())
    def test_atomic_new_output_and_bounded_file_reads(self):
        output=self.base/"new.txt";resources.new_output(output,b"new bytes");self.assertEqual(b"new bytes",resources.read_bounded(output))
        with self.assertRaises(resources.ResourceError):resources.read_bounded(output,2)
        self.assertFalse(list(self.base.glob(".kito-resource-*")))
    def test_deterministic_safe_overlay_zip_is_not_a_pk2_patch(self):
        one,two=self.base/"one.zip",self.base/"two.zip";before=(self.media/"icon.ddj").read_bytes()
        r1=resources.pack_delta(self.manifest,self.root,one);r2=resources.pack_delta(self.manifest,self.root,two)
        self.assertEqual(r1["archiveSha256"],r2["archiveSha256"]);self.assertEqual(one.read_bytes(),two.read_bytes());self.assertEqual(before,(self.media/"icon.ddj").read_bytes())
        with zipfile.ZipFile(one) as archive:self.assertEqual(["Media/interface/test/icon.ddj","resource-manifest.json"],archive.namelist())
        with self.assertRaises(resources.ResourceError):resources.pack_delta(self.manifest,self.root,one)
    def test_archive_output_cannot_pollute_source_or_baseline_tree(self):
        with self.assertRaises(resources.ResourceError):resources.pack_delta(self.manifest,self.root,self.root/"out.zip")
    def test_opaque_2dt_is_hash_only_never_claimed_compiled(self):
        (self.root/"Media/res_ui").mkdir();(self.root/"Media/res_ui/test.2dt").write_bytes(b"opaque fixture, not invented 2DT bytecode")
        manifest=resources.create_manifest(self.root,"test");report=resources.verify_bundle(manifest,self.root)
        self.assertTrue(any("binary grammar unverified" in warning for warning in report["warnings"]))
    def test_cli_wrap_and_inspect_succeed_but_existing_output_is_rejected(self):
        source=self.base/"input.dds";source.write_bytes(dds());output=self.base/"output.ddj"
        with contextlib.redirect_stdout(io.StringIO()),contextlib.redirect_stderr(io.StringIO()):
            self.assertEqual(0,resources.main(["wrap-dds",str(source),str(output)]));self.assertEqual(0,resources.main(["inspect-ddj",str(output)]))
            self.assertEqual(1,resources.main(["wrap-dds",str(source),str(output)]))
    def test_cli_duplicate_manifest_fields_are_rejected(self):
        manifest=self.base/"bad.json";manifest.write_text('{"schema":"client-resource-delta-v1","schema":"override"}')
        with contextlib.redirect_stdout(io.StringIO()),contextlib.redirect_stderr(io.StringIO()):self.assertEqual(1,resources.main(["verify-bundle",str(manifest),str(self.root)]))


if __name__ == "__main__":unittest.main()
