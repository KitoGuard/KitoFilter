import datetime
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path('/home/user/repo')
OUT = ROOT / 'reports/evidence/rc1-integrity-review-2026-12-28'
label = sys.argv[1]
expected = int(sys.argv[2])
command = sys.argv[3:]
assert command and label and '/' not in label
log = OUT / (label + '.log')
result_file = OUT / (label + '.command.json')
assert not log.exists() and not result_file.exists(), 'New command evidence label required'
start = datetime.datetime.now(datetime.timezone.utc).isoformat()
with log.open('x', encoding='utf-8') as output:
    run = subprocess.run(command, cwd=ROOT, stdout=output, stderr=subprocess.STDOUT)
result = {'label': label, 'command': command, 'cwd': str(ROOT), 'start_utc': start, 'end_utc': datetime.datetime.now(datetime.timezone.utc).isoformat(), 'exit_code': run.returncode, 'expected_exit_code': expected, 'expected_result_observed': run.returncode == expected, 'log': log.name}
with result_file.open('x', encoding='utf-8') as output:
    json.dump(result, output, indent=2); output.write('\n')
print(json.dumps(result, indent=2))
raise SystemExit(0 if run.returncode == expected else 1)
