#!/usr/bin/env python3
"""Build/verify an exclusive deterministic INTERNAL RC, never a public/signed/production release.

Publish managed units separately with scripts/build-rc.sh. Inputs must match the clean
source/evidence. Never connects to SQL, executes game actions, bundles historical feed,
legacy plugin/native/client assets, or accepts unverified licenses as approved.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import stat
import subprocess
import tempfile
import xml.etree.ElementTree as ET
import zipfile

import audit_db_contract

MAX_FILE = 256 * 1024 * 1024
MAX_TOTAL = 1024 * 1024 * 1024
MAX_FILES = 4096
FIXED_TIME = (1980, 1, 1, 0, 0, 0)
VERSION = re.compile(r'^0\.\d+\.\d+-rc\.\d+$')


def sha(data): return hashlib.sha256(data).hexdigest()


def safe_name(name):
    p=PurePosixPath(name)
    if not name or p.is_absolute() or '\\' in name or ':' in name or any(ord(c)<32 for c in name) or any(x in ('','.', '..') for x in name.split('/')):
        raise ValueError('Unsafe package path')
    for part in p.parts:
        stem=part.split('.')[0].upper()
        if part.rstrip(' .')!=part or stem in {'CON','PRN','AUX','NUL',*(f'COM{i}' for i in range(1,10)),*(f'LPT{i}' for i in range(1,10))}:raise ValueError('Windows-unsafe path')
    return name


def add(payload,name,data):
    safe_name(name)
    if any(n.casefold()==name.casefold() for n in payload):raise ValueError('Case/duplicate collision')
    if len(data)>MAX_FILE or len(payload)>=MAX_FILES or sum(map(len,payload.values()))+len(data)>MAX_TOTAL:raise ValueError('Package budget exceeded')
    payload[name]=data


def read_regular(file):
    if file.is_symlink() or not file.is_file():raise ValueError('Regular input file required')
    if file.stat().st_size>MAX_FILE:raise ValueError('Oversized input')
    return file.read_bytes()


def json_bytes(data):return (json.dumps(data,indent=2,sort_keys=True)+'\n').encode()


def package_license_inventory(root,config,payload):
    result=[];seen=set()
    for unit,project in {**config['units'],**config.get('build_tools',{})}.items():
        assets=json.loads((root/Path(project).parent/'obj/project.assets.json').read_text())
        folders=[Path(p) for p in assets.get('packageFolders',{})]
        for key,lib in sorted(assets['libraries'].items()):
            if lib.get('type')!='package' or key.lower() in seen:continue
            seen.add(key.lower());package,version=key.split('/',1)
            record=dict(package=package,version=version,license_status='METADATA_UNVERIFIED_LEGAL_COMPATIBILITY',distribution_status='NOT_RELEASED')
            folder=next((base/package.lower()/version.lower() for base in folders if (base/package.lower()/version.lower()).is_dir()),None)
            if folder:
                files=list(folder.glob('*.nuspec'))
                if len(files)==1:
                    xml=ET.parse(files[0]);node=next((n for n in xml.iter() if n.tag.split('}')[-1]=='license'),None)
                    if node is not None:
                        record['license_type']=node.get('type');record['license_metadata']=node.text or ''
                        if node.get('type')=='file' and node.text:
                            relative=PurePosixPath(node.text.replace('\\','/'))
                            candidate=folder.joinpath(*relative.parts)
                            if not relative.is_absolute() and '..' not in relative.parts and candidate.resolve().is_relative_to(folder.resolve()) and candidate.is_file() and not candidate.is_symlink() and candidate.stat().st_size<1024*1024:
                                body=read_regular(candidate);name=f'audits/dependency-licenses/{package}-{version}.txt';add(payload,name,body);record['license_file']=name;record['license_sha256']=sha(body)
                    else:record['license_status']='UNKNOWN_OR_LICENSE_URL_ONLY_BLOCKED'
            result.append(record)
    return result


def payload_archive(payload,path):
    with zipfile.ZipFile(path,'x',compression=zipfile.ZIP_DEFLATED,compresslevel=9) as archive:
        for name,data in sorted(payload.items()):
            info=zipfile.ZipInfo(safe_name(name),FIXED_TIME);info.create_system=3;info.external_attr=(stat.S_IFREG|0o644)<<16;info.compress_type=zipfile.ZIP_DEFLATED
            archive.writestr(info,data,compress_type=zipfile.ZIP_DEFLATED,compresslevel=9)


def verify(path):
    with zipfile.ZipFile(path) as archive:
        infos=archive.infolist();names=[i.filename for i in infos]
        if len(infos)>MAX_FILES or len(set(n.casefold() for n in names))!=len(names) or sum(i.file_size for i in infos)>MAX_TOTAL:raise ValueError('Archive collision/budget')
        for i in infos:
            safe_name(i.filename)
            if i.file_size>MAX_FILE or stat.S_ISLNK(i.external_attr>>16) or i.is_dir():raise ValueError('Bad archive entry')
        manifest=json.loads(archive.read('build-manifest.json'))
        if manifest['distribution_status']!='NOT_RELEASED' or manifest['production_status']!='BLOCKED' or manifest['signature_status']!='NOT_SIGNED':raise ValueError('Cannot promote blocked internal RC')
        sums={}
        for line in archive.read('SHA256SUMS').decode().splitlines():
            digest,name=line.split('  ',1);safe_name(name)
            if not re.fullmatch('[0-9a-f]{64}',digest) or name in sums:raise ValueError('Bad checksums')
            sums[name]=digest
        if set(sums)!=set(names)-{'SHA256SUMS'}:raise ValueError('Uncovered/extra archive entry')
        for name,digest in sums.items():
            if sha(archive.read(name))!=digest:raise ValueError('Checksum mismatch')
        declared=[f['path'] for f in manifest['files']]
        if len(set(n.casefold() for n in declared))!=len(declared) or set(declared)!=set(names)-{'build-manifest.json','SHA256SUMS'}:raise ValueError('Manifest file coverage mismatch')
        for file in manifest['files']:
            if file['path'] not in sums or sums[file['path']]!=file['sha256']:raise ValueError('Manifest mismatch')
        return dict(version=manifest['version'],source_commit=manifest['source_commit'],entries=len(names),distribution_status='NOT_RELEASED',production_status='BLOCKED',archive_sha256=sha(path.read_bytes()),status='INTEGRITY_VERIFIED_ONLY_NOT_RUNTIME_ACCEPTED')


def build(root,publish,evidence,out):
    root=root.resolve();publish=publish.resolve();evidence=evidence.resolve();out=out.resolve()
    if out.exists():raise ValueError('Release output exists; no overwrite')
    if not publish.is_dir() or publish.is_symlink() or not evidence.is_dir():raise ValueError('Published/evidence inputs missing')
    config=json.loads((root/'platform/release/release.json').read_text());version=config['version']
    if not VERSION.fullmatch(version) or config['distribution_status']!='NOT_RELEASED' or config['production_status']!='BLOCKED':raise ValueError('Only internal blocked RC versions supported')
    head=subprocess.check_output(['git','-C',str(root),'rev-parse','HEAD'],text=True).strip()
    if subprocess.check_output(['git','-C',str(root),'status','--porcelain=v1'],text=True):raise ValueError('Clean committed source required before packaging')
    if (evidence/'source-head.txt').read_text().strip()!=head:raise ValueError('Evidence belongs to different source')
    summary=json.loads((evidence/'summary.json').read_text())
    if summary['managed_tests']<config['minimum_source_tests']['managed'] or summary['resource_tests']<config['minimum_source_tests']['resource'] or summary['failed'] or summary['skipped'] or summary['vulnerability_findings'] or summary['sql_grammar_errors'] or summary['powershell_grammar_errors'] or summary['release_tool_tests']<config['minimum_source_tests']['release_tools']:raise ValueError('Source gates failed')
    builds=json.loads((evidence/'build-summary.json').read_text())
    if len(builds)!=3 or any(not b['success'] or b['errors'] for b in builds):raise ValueError('Fresh clean builds missing')
    compiled=json.loads((evidence/'build-output-sha256.json').read_text())
    if compiled['source_head']!=head:raise ValueError('Compiled output source mismatch')
    for file in compiled['files']:
        safe_name(file['path'])
        if not (root/file['path']).resolve().is_relative_to(root):raise ValueError('Evidence input escaped source')
        if sha(read_regular(root/file['path']))!=file['sha256']:raise ValueError('Compiled output changed after verification')
    for file in json.loads((evidence/'source-inputs-sha256.json').read_text())['files']:
        safe_name(file['path'])
        if not (root/file['path']).resolve().is_relative_to(root):raise ValueError('Evidence input escaped source')
        if sha(read_regular(root/file['path']))!=file['sha256']:raise ValueError('Source changed after verification')
    if sha(read_regular(root/'platform/migrations/0001_initial_filter_db.sql'))!='18443c3612acbc6543b0e2c8498d8fb93e29cd815baa540e7b01a006fd957167':raise ValueError('Immutable 0001 changed')
    props=ET.parse(root/'platform/Directory.Build.props')
    if props.find('.//Version').text!=version:raise ValueError('Build/manifest version mismatch')
    payload={};units={};overrides=[]
    core=publish/'core';core_dlls={f.name.casefold():f for f in core.glob('*.dll')}
    if not core_dlls:raise ValueError('Current-source core not published')
    current_foundations={'API.dll':'ducksoup/API','Database.dll':'ducksoup/Database','PacketLibrary.dll':'ducksoup/PacketLibrary','SilkroadSecurityAPI.dll':'ducksoup/SilkroadSecurityAPI','Platform.Contracts.dll':'platform/src/Platform.Contracts','Platform.Database.dll':'platform/src/Platform.Database'}
    for name,project_folder in current_foundations.items():
        if sha(read_regular(core/name))!=sha(read_regular(root/project_folder/'bin/Release/net10.0'/name)):raise ValueError('Stale/non-source core foundation DLL')
    # Exact root shared assemblies come from freshly published core, NEVER old feed/package copies.
    shared={'api.dll','database.dll','packetlibrary.dll','silkroadsecurityapi.dll','platform.contracts.dll','platform.database.dll'}
    for unit in config['units']:
        folder=publish/unit
        if not folder.is_dir() or folder.is_symlink():raise ValueError('Missing published unit')
        project=root/config['units'][unit];tree=ET.parse(project);assembly=tree.find('.//AssemblyName');name=assembly.text if assembly is not None else project.stem
        if sha(read_regular(folder/(name+'.dll')))!=sha(read_regular(project.parent/'bin/Release/net10.0'/(name+'.dll'))):raise ValueError('Stale primary publish output')
        explicit_version=tree.find('.//Version');unit_version=explicit_version.text if explicit_version is not None else version
        destination='runtime/DuckSoup' if unit=='core' else f'runtime/DuckSoup/plugins/{unit}' if unit in ('ManagementPanel','NoticeModule','ChatFloodModule') else f'runtime/{unit}'
        count=0
        for file in sorted(folder.rglob('*')):
            if file.is_symlink():raise ValueError('Publish symlink forbidden')
            if not file.is_file():continue
            relative=file.relative_to(folder).as_posix()
            if file.suffix.lower() not in ('.dll','.json','.so'):continue
            if file.name in ('plugin.json',):continue
            data=read_regular(file)
            if unit!='core' and file.name.casefold() in shared and file.name.casefold() in core_dlls:
                current=read_regular(core_dlls[file.name.casefold()]);overrides.append(dict(unit=unit,assembly=file.name,published_sha256=sha(data),current_core_sha256=sha(current)))
                data=current
            add(payload,f'{destination}/{relative}',data);count+=1
        if not count:raise ValueError('Empty managed unit')
        if unit in ('ManagementPanel','NoticeModule','ChatFloodModule'):
            plugin=json.loads((root/Path(config['units'][unit]).parent/'deploy/plugin.json').read_text());plugin['AutoStart']=False
            add(payload,f'{destination}/plugin.json',json_bytes(plugin))
        units[unit]=dict(path=destination,declared_project_version=unit_version,primary_assembly=name+'.dll',primary_sha256=sha(read_regular(folder/(name+'.dll'))),file_count=count,status='QUARANTINED_NOT_RELEASED',kind='FRAMEWORK_DEPENDENT_MANAGED_NOT_WINDOWS_NATIVE')
    migrations=[]
    for f in sorted((root/'platform/migrations').glob('*.sql')):
        add(payload,f'database/migrations/{f.name}',read_regular(f))
        if not f.name.endswith('.rollback.sql'):
            if not (f.parent/(f.stem+'.rollback.sql')).is_file():raise ValueError('Missing rollback')
            migrations.append(int(f.name[:4]))
    if migrations!=config['product_migrations']:raise ValueError('Catalog/manifest mismatch')
    for f in sorted((root/'platform/installation').glob('*.sql')):add(payload,f'database/permissions-and-inspection/{f.name}',read_regular(f))
    add(payload,'database/ducksoup-source-generated.sql',read_regular(publish/'ducksoup-source-generated.sql'))
    for f in sorted((root/'platform/release/templates').iterdir()):add(payload,'config/'+f.name,read_regular(f))
    add(payload,'RELEASE_NOTES.md',read_regular(root/'platform/release/RELEASE_NOTES_RC1.md'))
    for path in ('Documentation/Database/DATABASE_AUDIT.md','Documentation/Database/DATABASE_MIGRATIONS.md','Documentation/Database/SHARED_DATABASE_STAGING.md','Documentation/Release/INSTALLER_UPDATER_ROLLBACK.md','Documentation/Release/RELEASE_CHECKLIST.md'):
        add(payload,'docs/'+Path(path).name,read_regular(root/path))
    for name in ('summary.json','build-summary.json','platform-vulnerabilities.json','ducksoup-vulnerabilities.json','plugins-vulnerabilities.json','sql-grammar.json','source-inputs-sha256.json','build-output-sha256.json'):
        add(payload,'evidence/'+name,read_regular(evidence/name))
    add(payload,'audits/source-database-contract.json',json_bytes(audit_db_contract.inventory(root)))
    foundations=[]
    for name,file,status in [('DuckSoup','ducksoup/LICENSE.txt','DBAD_COMPATIBILITY_UNVERIFIED_BLOCKED'),('SRO_DevKit','sro_devkit/LICENSE.txt','DBAD_COMPATIBILITY_UNVERIFIED_NOT_BUNDLED'),('vSRO-ServerAddon','vSRO-ServerAddon/LICENSE','MIT_TEXT_PRESENT_NATIVE_NOT_BUNDLED')]:
        body=read_regular(root/file);add(payload,f'audits/foundation-licenses/{name}.txt',body);foundations.append(dict(foundation=name,license_sha256=sha(body),status=status))
    foundations.append(dict(foundation='DuckSoup Plugins',status='NO_IN_TREE_LICENSE_BLOCKED_LEGACY_BINARIES_NOT_BUNDLED'))
    licenses=package_license_inventory(root,config,payload)
    add(payload,'audits/dependency-license-ledger.json',json_bytes(dict(status='NOT_RELEASED_LEGAL_COMPATIBILITY_UNVERIFIED',dependencies=licenses,foundations=foundations)))
    add(payload,'audits/EXCLUSIONS_AND_BLOCKERS.md',b'# INTERNAL ONLY / NOT_RELEASED\n\nNo commercial/legal approval, signature, SQL/native/client/release acceptance. Historical platform/feed archives, legacy plugin binaries, OpenVSRO, native DevKit/ServerAddon, original game executables, Media.pk2/assets, secrets and backups are excluded. Runtime DLLs are quarantined review inputs; published source gates do not close B-1/B-2/B-3/B-4/B-6. Do not auto-enable plugins or replay uncertain actions.\n')
    manifest=dict(config,source_commit=head,source_branch=subprocess.check_output(['git','-C',str(root),'branch','--show-current'],text=True).strip(),source_evidence=summary,units=units,shared_assembly_overrides=overrides,dependency_count=len(licenses),legal_status='NOT_RELEASED_UNVERIFIED',excluded=['historical feed','legacy plugins','OpenVSRO','native binaries','game/client/Media assets','secrets/backups'],files=[dict(path=n,sha256=sha(data),bytes=len(data)) for n,data in sorted(payload.items())])
    add(payload,'build-manifest.json',json_bytes(manifest))
    add(payload,'SHA256SUMS',(''.join(f'{sha(data)}  {name}\n' for name,data in sorted(payload.items()))).encode())
    out.parent.mkdir(parents=True,exist_ok=True)
    temp=Path(tempfile.mkdtemp(prefix='.rc-build-',dir=out.parent))
    try:
        archive=temp/f'KitoFilter-{version}-RC1-INTERNAL-NOT_RELEASED.zip';payload_archive(payload,archive)
        if archive.stat().st_size>90*1024*1024:raise ValueError('Archive exceeds safe repository budget')
        result=verify(archive)
        (temp/'build-manifest.json').write_bytes(payload['build-manifest.json']);(temp/'SHA256SUMS').write_bytes(payload['SHA256SUMS'])
        (temp/(archive.name+'.sha256')).write_text(f"{result['archive_sha256']}  {archive.name}\n")
        (temp/'verification.json').write_bytes(json_bytes(result));(temp/'RELEASE_NOTES.md').write_bytes(payload['RELEASE_NOTES.md'])
        if out.exists():raise ValueError('Release output collision')
        os.rename(temp,out)
    finally:
        if temp.exists():shutil.rmtree(temp)
    return result


def main():
    p=argparse.ArgumentParser(description=__doc__);sub=p.add_subparsers(dest='command',required=True)
    b=sub.add_parser('build');b.add_argument('--root',type=Path,required=True);b.add_argument('--publish-root',type=Path,required=True);b.add_argument('--evidence',type=Path,required=True);b.add_argument('--out',type=Path,required=True)
    v=sub.add_parser('verify');v.add_argument('archive',type=Path)
    a=p.parse_args()
    try: result=build(a.root,a.publish_root,a.evidence,a.out) if a.command=='build' else verify(a.archive);print(json.dumps(result,indent=2))
    except (ValueError,KeyError,OSError,zipfile.BadZipFile,ET.ParseError) as e:p.exit(1,f'RC operation failed: {type(e).__name__}: {e}\n')


if __name__=='__main__':main()
