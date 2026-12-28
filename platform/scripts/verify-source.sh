#!/usr/bin/env bash
# Reproducible source-build/test/security gate. Does NOT attempt native/SQL/game-runtime acceptance.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
OUT="${1:-$ROOT/reports/evidence/source-verification-$(date -u +%Y-%m-%d-%H%M%S)}"
OUT="$(python3 -c 'import os,sys;print(os.path.abspath(sys.argv[1]))' "$OUT")"
[[ ! -e "$OUT" && ! -L "$OUT" ]] || { echo 'Evidence output already exists; choose a NEW directory. No previous run is overwritten or double-counted.' >&2; exit 1; }
mkdir -p "$(dirname "$OUT")"
mkdir "$OUT"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
command -v dotnet >/dev/null || { echo 'A .NET 10 SDK on PATH is required.' >&2; exit 1; }
dotnet --info > "$OUT/dotnet-info.log"
git -C "$ROOT" rev-parse HEAD > "$OUT/source-head.txt"
git -C "$ROOT" status --short > "$OUT/source-status.txt"
sha256sum "$ROOT/AGENT.md" > "$OUT/spec-sha256.txt"
(cd "$ROOT" && sha256sum -c reports/evidence/2026-12-28-migration0001-before.txt) > "$OUT/migration0001-immutable.log"
node --check "$ROOT/platform/src/Platform.ControlPlane.Web/ui/panel.js" > "$OUT/ui-syntax.log" 2>&1
bash -n "$ROOT/platform/scripts/verify-source.sh" "$ROOT/platform/scripts/build-rc.sh" > "$OUT/shell-syntax.log" 2>&1
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s "$ROOT/platform/release/tests" -v > "$OUT/release-tool-tests.log" 2>&1
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s "$ROOT/platform/tools/tests" -v > "$OUT/client-resource-tests.log" 2>&1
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
dotnet "$ROOT/platform/src/Platform.Tools/bin/Release/net10.0/Platform.Tools.dll" export-ducksoup "$OUT/ducksoup-source-generated.sql" > "$OUT/export-host-sql.log" 2>&1
dotnet "$ROOT/platform/tools/SqlGrammarVerifier/bin/Release/net10.0/SqlGrammarVerifier.dll" "$ROOT" "$OUT/ducksoup-source-generated.sql" > "$OUT/sql-grammar.json"
python3 - "$OUT" "$ROOT" <<'PY'
import json,sys,pathlib,xml.etree.ElementTree as ET
out=pathlib.Path(sys.argv[1]); total=failed=skipped=0; suites=[]; stores=set()
for trx in (out/'tests').glob('*.trx'):
    root=ET.parse(trx).getroot(); counts=root.find('.//{*}Counters')
    storage=next(root.iterfind('.//{*}UnitTest')).attrib['storage']
    assembly=pathlib.Path(storage.replace('\\','/')).name.casefold()
    if assembly in stores: raise SystemExit('Duplicate assembly evidence; do not double count')
    stores.add(assembly)
    t=int(counts.attrib['total']);f=int(counts.attrib['failed']);k=int(counts.attrib.get('notExecuted','0'))
    total+=t;failed+=f;skipped+=k
    suites.append(dict(assembly=assembly,total=t,passed=int(counts.attrib['passed']),failed=f,skipped=k,trx=trx.name))
if stores!={'platform.tests.dll','platform.controlplane.tests.dll','platform.ducksoup.tests.dll','platform.packetintegration.tests.dll'}: raise SystemExit('Missing/extra managed suite')
findings=[]
for file in out.glob('*-vulnerabilities.json'):
    data=json.loads(file.read_text())
    for project in data.get('projects',[]):
        for framework in project.get('frameworks',[]):
            for kind in ('topLevelPackages','transitivePackages'):
                for package in framework.get(kind,[]):
                    for vulnerability in package.get('vulnerabilities',[]):
                        findings.append(dict(project=project['path'],package=package['id'],version=package['resolvedVersion'],**vulnerability))
import re
resource_log=(out/'client-resource-tests.log').read_text()
resource_count=re.search(r'Ran (\d+) tests?',resource_log)
if not resource_count or not resource_log.rstrip().endswith('OK'): raise SystemExit('Resource verification did not complete successfully')
release_log=(out/'release-tool-tests.log').read_text();release_count=re.search(r'Ran (\d+) tests?',release_log)
if not release_count or not release_log.rstrip().endswith('OK'):raise SystemExit('Release tool tests did not complete')
grammar=json.loads((out/'sql-grammar.json').read_text())
summary=dict(managed_tests=total,managed_suites=suites,resource_tests=int(resource_count[1]),release_tool_tests=int(release_count[1]),failed=failed,skipped=skipped,vulnerability_findings=len(findings),sql_grammar_inputs=grammar['inputs'],sql_grammar_errors=grammar['sql_errors'],powershell_grammar_fences=grammar['powershell_fences'],powershell_grammar_errors=grammar['powershell_errors'],native_sql_game_runtime='BLOCKED / not executed')
import hashlib
root=pathlib.Path(sys.argv[2]); sources=[]
skip={'bin','obj','.git','TestResults','__pycache__','node_modules','feed'}
extensions={'.cs','.csproj','.sln','.slnx','.props','.targets','.py','.sql','.cpp','.h','.js','.html','.css','.sh','.json','.cmake','.ddj','.2dt','.md','.txt','.example'}
for directory in ('platform','ducksoup','plugins','sro_devkit','vSRO-ServerAddon'):
    for file in (root/directory).rglob('*'):
        if not file.is_file() or any(part in skip for part in file.parts) or file.suffix.lower() not in extensions: continue
        sources.append(dict(path=file.relative_to(root).as_posix(),sha256=hashlib.sha256(file.read_bytes()).hexdigest()))
(out/'source-inputs-sha256.json').write_text(json.dumps(dict(note='Includes current tracked AND untracked source inputs; base HEAD alone is not a snapshot of dirty/uncommitted work',files=sorted(sources,key=lambda x:x['path'])),indent=2)+'\n')
builds=[]
for file in sorted(out.glob('*-build.log')):
    text=file.read_text(); warnings=re.findall(r'(\d+) Warning\(s\)',text); errors=re.findall(r'(\d+) Error\(s\)',text)
    builds.append(dict(solution=file.name,warnings=int(warnings[-1]) if warnings else None,errors=int(errors[-1]) if errors else None,success='Build succeeded.' in text))
(out/'build-summary.json').write_text(json.dumps(builds,indent=2)+'\n')
config=json.loads((root/'platform/release/release.json').read_text());outputs=[]
for unit,project in {**config['units'],**config.get('build_tools',{})}.items():
    project=root/project
    for file in sorted((project.parent/'bin/Release/net10.0').rglob('*')):
        if file.is_file() and file.suffix.lower() in {'.dll','.json','.so'}:
            outputs.append(dict(unit=unit,path=file.relative_to(root).as_posix(),sha256=hashlib.sha256(file.read_bytes()).hexdigest()))
(out/'build-output-sha256.json').write_text(json.dumps(dict(source_head=(out/'source-head.txt').read_text().strip(),files=outputs),indent=2)+'\n')
(out/'summary.json').write_text(json.dumps(summary,indent=2)+'\n')
print(json.dumps(summary,indent=2))
if failed or skipped or not total or findings or grammar['errors'] or any(not b['success'] or b['errors'] for b in builds): raise SystemExit(1)
PY
