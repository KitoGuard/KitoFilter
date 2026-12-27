#!/usr/bin/env python3
"""Cross-check DuckSoup PacketLibrary opcodes against the OpenVSRO
docs/native-intelligence opcode catalog (research/reference use only).

Usage: python3 opcode_crosscheck.py [--json OUT]
Reproducible evidence for Documentation/Architecture/CLIENT_SERVER_PACKET_FLOW.md.
"""
import json, re, pathlib, argparse, datetime

DS = pathlib.Path('/home/user/workspace/ducksoup/PacketLibrary')
OV = pathlib.Path('/home/user/workspace/research/OpenVSRO-native-intelligence/inventory/opcodes_gm_smc.json')

ds = {}
for f in DS.rglob('*.cs'):
    for m in re.finditer(r':\s*base\(\s*(0x[0-9A-Fa-f]+)\s*\)', f.read_text(errors='ignore')):
        ds.setdefault(int(m.group(1), 16), set()).add(f.stem)

ovraw = json.load(open(OV))
ovmap = {}
for hexv, entries in ovraw['enum_opcodes'].items():
    op = int(hexv.replace('0X', '0x'), 16)
    for e in entries:
        ovmap.setdefault(op, set()).add(e['name'])

both, ds_only, ov_only = sorted(set(ds) & set(ovmap)), sorted(set(ds) - set(ovmap)), sorted(set(ovmap) - set(ds))
out = {
    'generated_utc': datetime.datetime.utcnow().isoformat() + 'Z',
    'ducksoup_source': str(DS), 'catalog_source': str(OV),
    'ducksoup_opcode_count': len(ds), 'catalog_opcode_count': len(ovmap),
    'matched_count': len(both), 'ducksoup_only_count': len(ds_only), 'catalog_only_count': len(ov_only),
    'matched': {f'0x{o:04X}': {'ducksoup': sorted(ds[o]), 'catalog_symbols': sorted(ovmap[o])} for o in both},
    'ducksoup_only': {f'0x{o:04X}': sorted(ds[o]) for o in ds_only},
    'catalog_only': [f'0x{o:04X}' for o in ov_only],
}
print(f"DS={len(ds)} OV={len(ovmap)} matched={len(both)} ds_only={len(ds_only)} ov_only={len(ov_only)}")
ap = argparse.ArgumentParser(); ap.add_argument('--json', default=None); a = ap.parse_args()
if a.json:
    json.dump(out, open(a.json, 'w'), indent=1)
    print('written', a.json)
