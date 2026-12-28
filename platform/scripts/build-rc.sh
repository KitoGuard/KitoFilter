#!/usr/bin/env bash
# Incremental internal RC only. New/exclusive work/output; full source gates before publish.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
WORK="${1:?Usage: build-rc.sh /absolute/NEW/work-dir /absolute/NEW/release-dir}"
RELEASE="${2:?Explicit NEW release output required}"
WORK="$(python3 -c 'import pathlib,sys;print(pathlib.Path(sys.argv[1]).absolute())' "$WORK")"
RELEASE="$(python3 -c 'import pathlib,sys;print(pathlib.Path(sys.argv[1]).absolute())' "$RELEASE")"
[[ ! -e "$WORK" && ! -L "$WORK" && ! -e "$RELEASE" && ! -L "$RELEASE" ]] || { echo 'New/exclusive work and release paths required.' >&2; exit 1; }
[[ -z "$(git -C "$ROOT" status --porcelain=v1)" ]] || { echo 'Clean committed source required; no dirty-source candidate.' >&2; exit 1; }
# Work/evidence MUST be outside the repository, otherwise new evidence dirties the input snapshot.
python3 - "$ROOT" "$WORK" <<'PY'
from pathlib import Path
import sys
if Path(sys.argv[2]).resolve().is_relative_to(Path(sys.argv[1]).resolve()): raise SystemExit('Choose work directory OUTSIDE the source repository')
PY
mkdir -p "$WORK"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
bash "$ROOT/platform/scripts/verify-source.sh" "$WORK/evidence"
mkdir "$WORK/publish"
# Sequential publish avoids races in shared foundation outputs; all were freshly built above.
python3 - "$ROOT" "$WORK" <<'PY'
from pathlib import Path
import json,subprocess,sys
root=Path(sys.argv[1]);work=Path(sys.argv[2]);config=json.loads((root/'platform/release/release.json').read_text());results=[]
for unit,project in config['units'].items():
    target=work/'publish'/unit;log=work/(unit+'-publish.log')
    with log.open('x')as f:
        code=subprocess.call(['dotnet','publish',str(root/project),'-c','Release','--no-build','--no-restore','--self-contained','false','-p:UseAppHost=false','-p:GeneratePackageOnBuild=false','-o',str(target)],stdout=f,stderr=subprocess.STDOUT)
    results.append(dict(unit=unit,project=project,exit_code=code,output=unit,framework_dependent=True))
    if code:raise SystemExit('Managed publish failed: '+unit)
(work/'publish-results.json').write_text(json.dumps(results,indent=2)+'\n')
PY
dotnet "$WORK/publish/tools/Platform.Tools.dll" export-ducksoup "$WORK/publish/ducksoup-source-generated.sql" > "$WORK/export-host.log" 2>&1
dotnet "$ROOT/platform/tools/SqlGrammarVerifier/bin/Release/net10.0/SqlGrammarVerifier.dll" "$ROOT" "$WORK/publish/ducksoup-source-generated.sql" > "$WORK/grammar-with-host.json"
python3 "$ROOT/platform/tools/build_release_candidate.py" build --root "$ROOT" --publish-root "$WORK/publish" --evidence "$WORK/evidence" --out "$RELEASE" | tee "$WORK/package-result.json"
python3 "$ROOT/platform/tools/build_release_candidate.py" verify "$RELEASE/$(python3 - "$ROOT" <<'PY'
from pathlib import Path
import json,sys
v=json.loads((Path(sys.argv[1])/'platform/release/release.json').read_text())['version'];print(f'KitoFilter-{v}-RC1-INTERNAL-NOT_RELEASED.zip')
PY
)" > "$WORK/archive-verification.json"
echo "Internal candidate created at $RELEASE — NOT_RELEASED / SQL+native+legal gates BLOCKED. No push."
