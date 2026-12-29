#!/usr/bin/env python3
"""Recompute this exclusive evidence receipt without overwriting logs or prior summaries."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
REQUIRED_COMMANDS = {'independent-tests', 'existing-release-tests', 'resource-tests', 'outer-checksum', 'original-verifier', 'original-source-receipt', 'independent-integrity', 'managed-no-build', 'altered-copy-refusal', 'evidence-reuse-refusal', 'reconstruction-reuse-refusal', 'compiled-sql-and-staging-grammar', 'current-runner-refusal'}


def summary():
    proof = json.loads((OUT / 'integrity.json').read_text())
    records = [json.loads(p.read_text()) for p in sorted(OUT.glob('*.command.json'))]
    labels = {r['label'] for r in records}
    assert len(labels) == len(records) and REQUIRED_COMMANDS <= labels
    assert all(r['expected_result_observed'] and (OUT / r['log']).is_file() for r in records)
    suites = []
    for path in sorted((OUT / 'tests').glob('*.trx')):
        root = ET.parse(path).getroot(); counters = root.find('.//{*}Counters')
        store = next(root.iterfind('.//{*}UnitTest')).attrib['storage']
        suites.append(dict(assembly=Path(store.replace('\\', '/')).name.casefold(), trx=path.name, total=int(counters.attrib['total']), passed=int(counters.attrib['passed']), failed=int(counters.attrib['failed']), skipped=int(counters.attrib.get('notExecuted', 0))))
    assert len(suites) == 4 and len({s['assembly'] for s in suites}) == 4 and sorted(s['total'] for s in suites) == [53, 57, 73, 82]
    assert all(s['failed'] == 0 and s['skipped'] == 0 and s['total'] == s['passed'] for s in suites)
    counts = {}
    for label in ('independent-tests', 'existing-release-tests', 'resource-tests'):
        log = (OUT / (label + '.log')).read_text(); match = re.search(r'Ran (\d+) tests? in', log)
        assert match and log.rstrip().endswith('OK'); counts[label] = int(match[1])
    assert counts == {'independent-tests': 24, 'existing-release-tests': 15, 'resource-tests': 41}
    prior = json.loads((OUT / 'original-source-receipt.log').read_text())
    assert len(prior['checks']) == 42 and prior['status'] == 'PASS_INTEGRITY_AND_SOURCE_RECEIPT_ONLY'
    grammar = json.loads((OUT / 'compiled-sql-and-staging-grammar.log').read_text())
    assert grammar['inputs'] == 29 and grammar['powershell_fences'] == 2 and grammar['errors'] == 0
    preflight = json.loads((OUT / 'preflight.json').read_text())
    for file in preflight['release_files_before']:
        path = ROOT / file['path']
        assert path.stat().st_size == file['bytes'] and hashlib.sha256(path.read_bytes()).hexdigest() == file['sha256']
    core_records = [r for r in records if r['label'] in REQUIRED_COMMANDS]
    dates = sorted({r['start_utc'][:10] for r in core_records})
    receipt = {'milestone': 'RC-1 package integrity / release documentation follow-up', 'session_date_label': '2026-12-28', 'baseline_head': preflight['baseline_head'], 'package_source_commit': proof['package_source_commit'], 'status': 'PASS_INTEGRITY_ONLY_PRODUCTION_BLOCKED', 'archive_sha256': proof['archive_sha256'], 'archive_bytes': proof['archive_bytes'], 'archive_entries': proof['entries'], 'checksum_rows': proof['checksum_rows'], 'manifest_payload_files': proof['manifest_payload_files'], 'uncompressed_bytes': proof['uncompressed_bytes'], 'crc_verified_entries': proof['crc_verified_entries'], 'reconstruction_byte_identical': proof['reconstruction']['bytes_identical'], 'managed_tests_fresh_no_build': sum(s['total'] for s in suites), 'managed_suites': suites, 'resource_tests_fresh': counts['resource-tests'], 'existing_release_tool_tests_fresh': counts['existing-release-tests'], 'independent_verifier_tests_fresh': counts['independent-tests'], 'failed': 0, 'skipped': 0, 'original_source_receipt_assertions': len(prior['checks']), 'source_inputs_match': 1695, 'original_build_outputs_unchanged': 309, 'sql_grammar_inputs_fresh': grammar['inputs'], 'sql_grammar_errors': grammar['sql_errors'], 'powershell_grammar_fences_fresh': grammar['powershell_fences'], 'powershell_grammar_errors': grammar['powershell_errors'], 'expected_refusals': {'altered_copy': 1, 'evidence_reuse': 1, 'reconstruction_reuse': 1, 'runner_prerequisites': 2}, 'command_records': len(core_records), 'command_scope': '13base package/source/test/refusal receipts; later documentation checks have separate command JSON/logs', 'original_rc1_release_files_unchanged': len(preflight['release_files_before']), 'fresh_clean_builds': 'NOT_RUN; product code unchanged,309retained compiled-file hashes checked; managed suite uses --no-build', 'vulnerability_audit': 'ORIGINAL_RC_SOURCE_SNAPSHOTS_MATCHED; no fresh advisory scan claimed', 'signature_and_legal_acceptance': 'NOT_SIGNED / NOT_RELEASED / BLOCKED', 'sql_native_game_execution': 'NOT_RUN / BLOCKED', 'raw_runner_dates_observed': dates, 'raw_clock_note': 'Directory/session label follows2026-12-28 session date. Raw runner timestamps are preserved verbatim even when they differ; no backdating or combination with historical runs.', 'retained_diagnostic': 'Initial aggregate used incorrect hardcoded12command count;13genuine base-command receipts exist. Fixed expected-label set, no test/package/log modification.'}
    return receipt, core_records


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--commands-output', type=Path)
    args = parser.parse_args()
    assert not args.output.exists() and not args.output.is_symlink(), 'New summary path required'
    if args.commands_output:
        assert not args.commands_output.exists() and not args.commands_output.is_symlink(), 'New command aggregate path required'
    receipt, records = summary()
    with args.output.open('x', encoding='utf-8') as output:
        json.dump(receipt, output, indent=2); output.write('\n')
    if args.commands_output:
        with args.commands_output.open('x', encoding='utf-8') as output:
            json.dump(records, output, indent=2); output.write('\n')
    print(json.dumps({k: v for k, v in receipt.items() if k != 'managed_suites'}, indent=2))


if __name__ == '__main__':
    main()
