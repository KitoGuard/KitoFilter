#!/usr/bin/env python3
"""Offline source/spec/runbook consistency only. No SQL/native/PowerShell execution."""
import hashlib
import json
from pathlib import Path
import re
import subprocess
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[3]
out = Path(__file__).resolve().parent
expected_branch = 'arena/aec9fceaf2cf4841b8d6082f540f8f99-A'
branch = subprocess.check_output(['git','-C',str(root),'branch','--show-current'],text=True).strip()
assert branch == expected_branch, branch
source_commit = subprocess.check_output(['git','-C',str(root),'rev-parse','687391e'],text=True).strip()
assert source_commit == '687391edf12f70c0742379fefe7d975f6bc8d371'
expected = json.loads((root/'reports/evidence/milestone3-final-2026-12-28/source-inputs-sha256.json').read_text())['files']
assert len(expected) == 1619
for item in expected:
    data = (root/item['path']).read_bytes()
    assert hashlib.sha256(data).hexdigest() == item['sha256'], item['path']
    committed = subprocess.check_output(['git','-C',str(root),'show',source_commit+':'+item['path']])
    assert hashlib.sha256(committed).hexdigest() == item['sha256'], ('source-commit',item['path'])
assert hashlib.sha256((root/'AGENT.md').read_bytes()).hexdigest() == '22b6e2d19513502535e3a604bd8a23f6392d142541a09eca7ffb2d2d0040174a'
assert len((root/'AGENT.md').read_bytes()) == 189821
# Match wc -l; the file viewer adds a terminal empty row when splitting on LF.
assert (root/'AGENT.md').read_bytes().count(b'\n') == 4728
assert len((root/'AGENT.md').read_text().split('\n')) == 4729
assert (root/'AGENT.md').read_bytes() == Path('/home/user/materials/spec/AGENT.remote.md').read_bytes()
assert hashlib.sha256((root/'platform/migrations/0001_initial_filter_db.sql').read_bytes()).hexdigest() == '18443c3612acbc6543b0e2c8498d8fb93e29cd815baa540e7b01a006fd957167'
report = (root/'Documentation/Engineering/EXECUTION_REPORT_2026-12-28.md').read_text()
for text in ('4c61478','687391e','512b6bc','246','41','## 9. B-2 runbook','## 10. B-1 runbook','## 11. Current-runner','Platform=x86','PlatformToolset=v142','10.0.19041.0','--clean-first','--confirm-product-data-rollback','RESTORE FILELISTONLY','NOT EXECUTED'):
    assert text in report,text
sql_dir = root/'Documentation/Testing/runbooks/sql'
assert len(list(sql_dir.glob('*.sql'))) == 8
for script in sql_dir.glob('*.sql'):
    assert script.name in report or script.name in (root/'Documentation/Testing/runbooks/README.md').read_text(),script.name
    assert 'KITOFILTER_STAGING' in script.read_text(),script.name
for project in sorted((root/'vSRO-ServerAddon').glob('*/*.vcxproj')):
    tree = ET.parse(project)
    assert {n.text for n in tree.iter() if n.tag.endswith('PlatformToolset')} == {'v142'},project
sln = (root/'vSRO-ServerAddon/vSRO-ServerAddon.sln').read_text()
assert 'Debug|x86 = Debug|x86' in sln and 'Release|x86 = Release|x86' in sln
assert 'Debug|x86.ActiveCfg = Debug|Win32' in sln and 'Release|x86.ActiveCfg = Release|Win32' in sln
presets = json.loads((root/'sro_devkit/CMakePresets.json').read_text());assert presets['version'] == 6
root_cmake = (root/'sro_devkit/CMakeLists.txt').read_text()
for pin in ('02cd5961f90b83b716e7238ae0133e6c22c59860efb770872c70f8683af43522','556712944dee7b3489706e19635acabc0b0192c8c99b936359af7fddd17b2c44','202d62c07822672138944db5fa8b7648d598836a88f213f09790fdbb221e2011'):
    assert len(pin)==64 and pin in root_cmake,pin
assert 'vc80_stl();' in (root/'sro_devkit/source/tests/src/main.cpp').read_text()
counts=[]
for file in sorted((out/'tests').glob('*.trx')):
    counters = ET.parse(file).getroot().find('.//{*}Counters')
    counts.append(dict(file=file.name,total=int(counters.attrib['total']),passed=int(counters.attrib['passed']),failed=int(counters.attrib['failed']),skipped=int(counters.attrib.get('notExecuted',0))))
assert len(counts)==4 and sorted(x['passed'] for x in counts)==[38,53,73,82]
assert sum(x['failed']+x['skipped'] for x in counts)==0
resource = (out/'resource-tests.log').read_text();assert re.search(r'Ran 41 tests',resource) and resource.rstrip().endswith('OK')
grammar = json.loads((out/'grammar-final.log').read_text())
assert grammar['parse_errors']==0 and grammar['sql_files']==8 and grammar['powershell_blocks']==10
current_changes = subprocess.check_output(['git','-C',str(root),'diff','--name-only'],text=True).splitlines()
assert all(p=='AGENT_STATUS.md' or p.startswith(('Documentation/','docs/audit/')) for p in current_changes),current_changes
result=dict(check='OFFLINE source/spec/runbook consistency',branch=branch,tested_source_commit=source_commit,verified_source_inputs=len(expected),source_mismatches=0,spec_and_0001='unchanged',managed_test_suites=counts,resource_tests=41,powershell_blocks=grammar['powershell_blocks'],sql_files=8,embedded_sql_literals=grammar['embedded_sql_literals'],parse_errors=0,product_foundation_source_changes='NONE',live_sql='NOT_EXECUTED',windows_native='NOT_EXECUTED')
print(json.dumps(result,indent=2))
