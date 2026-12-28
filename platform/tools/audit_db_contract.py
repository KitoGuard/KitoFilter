#!/usr/bin/env python3
"""Source-only DuckSoup/Plugins DB inventory. Never connects or emits credential values."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET


def inventory(root):
    root = Path(root).resolve()
    records, migrations, refs = [], [], []
    pattern = re.compile(r'DatabaseHelper|ConnectionStrings|Database\.Migrate|SaveChanges|ExecuteSql|FromSql|SqlConnection|SqlCommand|new\s+(?:API\.Database\.Context\.)?DuckSoup\b|new\s+SRO_VT_|(?:context|db|_db|_context)\.\w+|\.(?:Users|GlobalSettings|Machines|Services|Events|AuditEntries|CorsOrigins)\b')
    for folder in ('ducksoup', 'plugins'):
        for file in sorted((root/folder).rglob('*.cs')):
            if any(p in ('bin','obj') for p in file.parts): continue
            lines=file.read_text(encoding='utf-8-sig').splitlines()
            for number,line in enumerate(lines,1):
                if not pattern.search(line): continue
                category='connection-registration' if 'ConnectionStrings' in line else 'legacy-settings' if 'DatabaseHelper' in line else 'migration' if 'Database.Migrate' in line else 'mutation' if any(p in line for p in ('SaveChanges','ExecuteSql')) else 'query-or-context'
                records.append(dict(path=file.relative_to(root).as_posix(),line=number,kind=category,markers=sorted(set(pattern.findall(line)))))
    for file in sorted((root/'ducksoup/API/Database/Migrations').glob('*.cs')):
        if file.name.endswith('.Designer.cs') or 'ModelSnapshot' in file.name:continue
        data=file.read_text(encoding='utf-8-sig');up=data.split('protected override void Up',1)[1].split('protected override void Down',1)[0]
        migrations.append(dict(path=file.relative_to(root).as_posix(),sha256=hashlib.sha256(file.read_bytes()).hexdigest(),migration_id=file.stem,operations=re.findall(r'migrationBuilder\.(\w+)(?:<[^>]+>)?\(',up),destructive_up=bool(re.search(r'migrationBuilder\.(Drop|Delete|Sql)',up))))
    for file in sorted((root/'plugins').rglob('*.csproj')):
        if any(p in ('bin','obj') for p in file.parts):continue
        for n in ET.parse(file).iter('PackageReference'):
            if n.get('Include','').startswith('DuckSoup.'):
                refs.append(dict(project=file.relative_to(root).as_posix(),package=n.get('Include'),version=n.get('Version')))
    contexts=[]
    for folder in ('SRO_VT_ACCOUNT','SRO_VT_SHARD','SRO_VT_LOG'):
        contexts.append(dict(database=folder,entity_files=len(list((root/'ducksoup/Database/VSRO188'/folder).glob('*.cs'))),status='SOURCE_MAPPING_ONLY; customer schema NOT verified'))
    return dict(scope='SOURCE_ONLY; no SQL/credential values/guessed schema',connection=dict(core_setting='ISettings.ProxyDb',default_catalog='DuckSoup',registry='DuckContext.ConnectionStrings[typeof(API.Database.Context.DuckSoup)]',legacy_tls='Encrypt=False in source; product override requires verified encrypted SQL',credentials='Settings Username/Password have unsafe defaults; VALUES INTENTIONALLY REDACTED; never release those config defaults',contexts=['ProxyDb','SRO_VT_ACCOUNT','SRO_VT_SHARD','optional SRO_VT_LOG']),core_tables=['dbo.Event','dbo.GlobalSetting','dbo.Machine','dbo.Service','dbo.User'],core_history='dbo.__EFMigrationsHistory',core_api='2.2.0-RELEASE',legacy_migrations=migrations,query_callsites=records,plugin_package_references=refs,game_mappings=contexts,conflicts=['legacy GlobalSetting is global and writes defaults on read; do not map to scoped product settings','legacy User uses HMACSHA512, not product PBKDF2 sessions/RBAC; no automatic import','202308 legacy migration drops Blacklist/Whitelist; manual isolated review required','WebAPI pins API2.4/Database2.3 and expects CorsOrigins absent from checked-out API2.2; B-4 BLOCKED','WebApiContext has a snapshot but no migration implementation in this checkout; cannot claim AuditEntry migration works','existing separate product DB data move is NOT implemented; reject mismatch, no silent empty switch'],status='SOURCE_AUDITED / LIVE_SQL_BLOCKED')


def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--root',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args()
    data=inventory(a.root);a.output.parent.mkdir(parents=True,exist_ok=True)
    with a.output.open('x',encoding='utf-8') as f:json.dump(data,f,indent=2);f.write('\n')
    print(f"Source audit: {len(data['query_callsites'])} callsites, {len(data['legacy_migrations'])} legacy migrations; no SQL executed or credential values emitted.")


if __name__=='__main__':main()
