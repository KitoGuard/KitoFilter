#!/usr/bin/env python3
"""Check current release prose, links/fence syntax and unchanged package/source receipts."""
import ast
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
sys.path.insert(0, str(OUT))
from compile_summary import summary as current_summary


def main():
    checks = []
    def check(condition, label):
        if not condition:
            raise AssertionError(label)
        checks.append(label)
    files = ['Documentation/Release/RC1_PACKAGE_VERIFICATION.md', 'Documentation/Release/INSTALLER_UPDATER_ROLLBACK.md', 'Documentation/Release/RELEASE_CHECKLIST.md', 'Documentation/Engineering/DB_UNIFICATION_RC1_REPORT_2026-12-28.md', 'AGENT_STATUS.md', 'reports/IMPLEMENTATION_TRACKER.md']
    docs = {name: (ROOT / name).read_text() for name in files}
    recorded = json.loads((OUT / 'summary.json').read_text()); actual, commands = current_summary()
    check(recorded == actual, 'Recorded base integrity summary recomputes exactly from13core command receipts/logs/TRX')
    check(len(commands) == 13 and recorded['managed_tests_fresh_no_build'] == 265 and recorded['resource_tests_fresh'] == 41 and recorded['existing_release_tool_tests_fresh'] == 15 and recorded['independent_verifier_tests_fresh'] == 24, 'Fresh test counts remain separated265/41/15/24')
    release_docs = {name: text for name, text in docs.items() if name.startswith('Documentation/Release/')}
    for name, text in release_docs.items():
        check(recorded['archive_sha256'] in text and recorded['package_source_commit'] in text and recorded['baseline_head'] in text, 'Exact archive/source/baseline identity in ' + name)
        check(all(flag in text for flag in ('NOT_RELEASED', 'NOT_SIGNED', 'BLOCKED', '--no-build', 'main', 'working')), 'Integrity-vs-production and current Git/test scope in ' + name)
    guide = docs['Documentation/Release/RC1_PACKAGE_VERIFICATION.md']
    for value in ('53,032,542', '169,675,795', '458', '457', '456', '1,695', '309', '89', '24'):
        check(value in guide, 'Verified count/size in guide: ' + value)
    check('No source or artifact is pushed upstream.' not in docs['Documentation/Release/INSTALLER_UPDATER_ROLLBACK.md'] and 'No upstream push or customer SQL credentials/data' not in docs['Documentation/Release/RELEASE_CHECKLIST.md'], 'Superseded no-push/current-main restrictions removed from living release docs')
    links = []
    fences = []
    for name, text in release_docs.items():
        for match in re.finditer(r'\[[^\]]+\]\(([^)]+)\)', text):
            target = match[1].split('#', 1)[0]
            if not target or '://' in target or target.startswith('mailto:'):
                continue
            path = (ROOT / name).parent / target
            check(path.resolve().is_relative_to(ROOT) and path.exists(), 'Existing local release link: ' + name + ' -> ' + target)
            links.append(dict(document=name, target=target))
        for index, match in enumerate(re.finditer(r'```(?:bash|sh)\r?\n([\s\S]*?)```', text), 1):
            result = subprocess.run(['bash', '-n'], input=match[1], text=True, capture_output=True)
            check(result.returncode == 0, 'Bash fence syntax (NOT execution): ' + name + '/' + str(index))
            fences.append(dict(document=name, index=index))
    check(len(fences) == 3, 'All3release Bash fences parsed; no SQL/native/deploy command execution')
    pyfiles = []
    for file in sorted(OUT.glob('*.py')):
        ast.parse(file.read_text(), filename=str(file))
        pyfiles.append(file.name)
    check(len(pyfiles) == 5, 'All5new evidence helper/test Python files AST-compiled without cache writes')
    difference = subprocess.check_output(['git', '-C', str(ROOT), 'diff', recorded['package_source_commit'], 'HEAD', '--', 'platform', 'ducksoup', 'plugins', 'sro_devkit', 'vSRO-ServerAddon', 'AGENT.md'])
    worktree_diff = subprocess.check_output(['git', '-C', str(ROOT), 'diff', '--', 'platform', 'ducksoup', 'plugins', 'sro_devkit', 'vSRO-ServerAddon', 'AGENT.md', 'releases/0.3.0-rc.1'])
    check(not difference and not worktree_diff, 'Product/foundation/spec/package untouched by documentation milestone')
    for file in json.loads((OUT / 'preflight.json').read_text())['release_files_before']:
        path = ROOT / file['path']
        check(path.stat().st_size == file['bytes'] and hashlib.sha256(path.read_bytes()).hexdigest() == file['sha256'], 'Original release-file bytes unchanged: ' + file['path'])
    for label, expected_text in [('altered-copy-refusal', 'Trusted outer archive SHA256 mismatch'), ('evidence-reuse-refusal', 'no overwrite'), ('reconstruction-reuse-refusal', 'no overwrite')]:
        check(expected_text in (OUT / (label + '.log')).read_text(), 'Observed real negative refusal: ' + label)
    check((OUT / 'initial-aggregation-diagnostic.log').is_file(), 'Initial bookkeeping diagnostic retained, no test/evidence erasure')
    print(json.dumps({'status': 'PASS_RELEASE_DOCUMENTATION_AND_IMMUTABILITY', 'documents': files, 'local_link_count': len(links), 'bash_fences': len(fences), 'python_helper_files': pyfiles, 'checks': checks, 'scope': 'Current package/source/read-only docs integrity, no fresh source rebuild/advisory/SQL/native/game/license/signature/deploy acceptance'}, indent=2))


if __name__ == '__main__':
    main()
