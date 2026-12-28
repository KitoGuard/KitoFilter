#!/usr/bin/env bash
# Reproducible source-build/test/security gate. Does NOT attempt native/SQL/game-runtime acceptance.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
OUT="${1:-$ROOT/reports/evidence/source-verification-$(date -u +%Y-%m-%d)}"
mkdir -p "$OUT"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
command -v dotnet >/dev/null || { echo 'A .NET 10 SDK on PATH is required.' >&2; exit 1; }
dotnet --info > "$OUT/dotnet-info.log"
git -C "$ROOT" rev-parse HEAD > "$OUT/source-head.txt"
git -C "$ROOT" status --short > "$OUT/source-status.txt"
node --check "$ROOT/platform/src/Platform.ControlPlane.Web/ui/panel.js" > "$OUT/ui-syntax.log" 2>&1
for pair in 'platform platform.slnx' 'ducksoup DuckSoup.sln' 'plugins plugins.sln'; do
    read -r directory solution <<< "$pair"
    (
        cd "$ROOT/$directory"
        dotnet clean "$solution" -c Release > "$OUT/$directory-clean.log" 2>&1
        dotnet build "$solution" -c Release > "$OUT/$directory-build.log" 2>&1
        dotnet list "$solution" package --include-transitive --vulnerable --format json > "$OUT/$directory-vulnerabilities.json"
    )
done
(
    cd "$ROOT/platform"
    dotnet test platform.slnx -c Release --no-build --logger 'trx;LogFilePrefix=source-verification' --results-directory "$OUT/tests" > "$OUT/tests.log" 2>&1
)
python3 - "$OUT" <<'PY'
import json,sys,pathlib,xml.etree.ElementTree as ET
out=pathlib.Path(sys.argv[1]); total=failed=skipped=0
for trx in (out/'tests').glob('*.trx'):
    root=ET.parse(trx).getroot(); counts=root.find('.//{*}Counters')
    total+=int(counts.attrib['total']);failed+=int(counts.attrib['failed']);skipped+=int(counts.attrib.get('notExecuted','0'))
findings=[]
for file in out.glob('*-vulnerabilities.json'):
    data=json.loads(file.read_text())
    for project in data.get('projects',[]):
        for framework in project.get('frameworks',[]):
            for kind in ('topLevelPackages','transitivePackages'):
                for package in framework.get(kind,[]):
                    for vulnerability in package.get('vulnerabilities',[]):
                        findings.append(dict(project=project['path'],package=package['id'],version=package['resolvedVersion'],**vulnerability))
summary=dict(tests=total,failed=failed,skipped=skipped,vulnerability_findings=len(findings),native_sql_game_runtime='BLOCKED / not executed')
(out/'summary.json').write_text(json.dumps(summary,indent=2)+'\n')
print(json.dumps(summary,indent=2))
if failed or not total or findings: raise SystemExit(1)
PY
