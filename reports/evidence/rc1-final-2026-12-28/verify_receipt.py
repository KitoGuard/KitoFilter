#!/usr/bin/env python3
"""Verify the retained RC-1 receipt vs its committed source. Not SQL/native/license acceptance."""
from pathlib import Path
import hashlib
import json
import subprocess
import sys
import xml.etree.ElementTree as ET
import zipfile

ROOT=Path(__file__).resolve().parents[3]
EVIDENCE=Path(__file__).resolve().parent
SOURCE='149165819f810af4efd50225a64e2c534a88d4b1'
ARCHIVE=ROOT/'releases/0.3.0-rc.1/KitoFilter-0.3.0-rc.1-RC1-INTERNAL-NOT_RELEASED.zip'
DIGEST='51e9c7042236ab255c84c7418fb36b75f1c92f187fc2cae5e234d80b57dee6cf'
sys.path.insert(0,str(ROOT/'platform/tools'))
import build_release_candidate as rc


def main():
    checks=[]
    def check(condition,label):
        if not condition:raise AssertionError(label)
        checks.append(label)
    check(rc.sha(ARCHIVE.read_bytes())==DIGEST,'Exact outer archive SHA256')
    result=rc.verify(ARCHIVE)
    check(result['source_commit']==SOURCE and result['entries']==458,'Every ZIP entry/manifest/checksum verified; exact source/458 entries')
    check((EVIDENCE/'source-verification/source-head.txt').read_text().strip()==SOURCE,'Evidence source HEAD matches package source')
    diff=subprocess.check_output(['git','-C',str(ROOT),'diff',SOURCE,'HEAD','--','platform','ducksoup','plugins','sro_devkit','vSRO-ServerAddon','AGENT.md'])
    check(not diff,'Current product/foundation/spec bytes unchanged from packaged commit')
    inputs=json.loads((EVIDENCE/'source-verification/source-inputs-sha256.json').read_text())['files']
    check(len(inputs)==1695 and all(rc.sha((ROOT/f['path']).read_bytes())==f['sha256']for f in inputs),'All1695 source fingerprints match')
    summary=json.loads((EVIDENCE/'source-verification/summary.json').read_text())
    suites=[]
    for path in (EVIDENCE/'source-verification/tests').glob('*.trx'):
        r=ET.parse(path).getroot();c=r.find('.//{*}Counters');storage=next(r.iterfind('.//{*}UnitTest')).attrib['storage']
        suites.append((Path(storage).name.casefold(),int(c.attrib['total']),int(c.attrib['failed']),int(c.attrib.get('notExecuted',0))))
    check(len(suites)==4 and sorted(t[1]for t in suites)==[53,57,73,82] and sum(t[1]for t in suites)==265 and all(not t[2]and not t[3]for t in suites),'Four unique retained TRX:265 managed,0failed/skip')
    check(summary['managed_tests']==265 and summary['resource_tests']==41 and summary['release_tool_tests']==15 and not summary['failed'] and not summary['skipped'] and not summary['vulnerability_findings'],'Managed/resource/release-tool counts separated and current vulnerabilities0')
    builds=json.loads((EVIDENCE/'source-verification/build-summary.json').read_text())
    check({b['solution']:b['warnings']for b in builds}=={'platform-build.log':465,'ducksoup-build.log':613,'plugins-build.log':8} and all(b['success'] and not b['errors']for b in builds),'Three clean builds0errors, exact inherited warnings465/613/8')
    grammar=json.loads((EVIDENCE/'source-verification/sql-grammar.json').read_text())
    check(grammar['inputs']==29 and grammar['powershell_fences']==2 and grammar['errors']==0,'29SQL inputs/2PowerShell fences grammar0errors (not execution)')
    check(rc.sha((ROOT/'AGENT.md').read_bytes())=='22b6e2d19513502535e3a604bd8a23f6392d142541a09eca7ffb2d2d0040174a' and rc.sha((ROOT/'platform/migrations/0001_initial_filter_db.sql').read_bytes())=='18443c3612acbc6543b0e2c8498d8fb93e29cd815baa540e7b01a006fd957167','Full spec and immutable0001 unchanged')
    with zipfile.ZipFile(ARCHIVE)as z:
        manifest=json.loads(z.read('build-manifest.json'))
        check(manifest==json.loads((ROOT/'releases/0.3.0-rc.1/build-manifest.json').read_text()),'External and archived manifest identical')
        check(manifest['distribution_status']=='NOT_RELEASED' and manifest['production_status']=='BLOCKED' and manifest['signature_status']=='NOT_SIGNED','No production/release/signature acceptance claim')
        descriptors=[json.loads(z.read(n))for n in z.namelist()if n.endswith('/plugin.json')]
        check(len(descriptors)==3 and all(p['AutoStart']is False for p in descriptors),'All three packaged plugins AutoStart=false')
        check(not any(n.lower().endswith(('.nupkg','.zip','.pdb','.exe','.pk2','.bak'))for n in z.namelist()),'No historical archive/PDB/EXE/client/backup artifacts')
        overrides=manifest['shared_assembly_overrides']
        check(len(overrides)==24 and sum(r['published_sha256']!=r['current_core_sha256']for r in overrides)==12,'24shared-copy checks,12differing cached SDK DLLs replaced')
        for r in overrides:
            core=z.read('runtime/DuckSoup/'+r['assembly']);unit=manifest['units'][r['unit']]['path'];check(z.read(unit+'/'+r['assembly'])==core,'Current core shared DLL: '+r['unit']+'/'+r['assembly'])
        ledger=json.loads(z.read('audits/dependency-license-ledger.json'))
        check(len(ledger['dependencies'])==89 and all(r['distribution_status']=='NOT_RELEASED'for r in ledger['dependencies']) and sum(r['license_status']=='UNKNOWN_OR_LICENSE_URL_ONLY_BLOCKED'for r in ledger['dependencies'])==4,'89dependency versions, all legal compatibility unapproved;4unknown-metadata BLOCKED')
        templates=[z.read(n).decode()for n in z.namelist()if n.startswith('config/')]
        check(len(templates)==2 and all('Password='not in t and 'User ID='not in t for t in templates),'Two placeholder-only templates; no password/login defaults')
    deterministic=json.loads((EVIDENCE/'determinism.json').read_text())
    check(deterministic['bytes_identical'] and deterministic['original_sha256']==DIGEST and deterministic['reconstructed_sha256']==DIGEST,'Complete archive reconstructed byte-identically')
    report=dict(status='PASS_INTEGRITY_AND_SOURCE_RECEIPT_ONLY',source_commit=SOURCE,archive_sha256=DIGEST,managed_tests=265,resource_tests=41,release_tool_tests=15,native_sql_game_legal='BLOCKED_NOT_ACCEPTED',checks=checks)
    print(json.dumps(report,indent=2))


if __name__=='__main__':main()
