"""One-shot CD71's exact MENU2A/MSG38E..394/A798 and referenced PAT only."""
from pathlib import Path
import hashlib
import json
from Facility1Resources import codes_in, font_slot, font_offset

out = Path('Builds/PortOperationEvidence/ProtagonistResources')
assert not out.exists(), 'Never rerun a successful original read'
owner = Path('Builds/PortOperationEvidence/ProtagonistInformation/cd71-prefix.bin').read_bytes()
assert len(owner) == 384 and hashlib.sha256(owner).hexdigest() == 'd004920db49c0c469da6568d0e134e158e3e04fe7c88ee3721146cc39b6161b7'
assert owner[0xcec6-0xcd71:0xcecc-0xcd71] == bytes.fromhex('5e5f8be55dcb')
records = []
with Path('F:/test/DHH2/MENU.DAT').open('rb') as f:
    f.seek(2*0x2a)
    ptr = f.read(4)
    assert len(ptr) == 4
    start, end = int.from_bytes(ptr[:2], 'big'), int.from_bytes(ptr[2:], 'big')
    assert 2 < end-start <= 256
    f.seek(start)
    raw = f.read(end-start)
    assert len(raw) == end-start and raw[-1] == 0
    records.append(dict(kind='menu', id=0x2a, offset=start, raw=raw.hex()))
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
    for mid in range(0x38e, 0x395):
        f.seek(2*mid)
        ptr = f.read(2)
        assert len(ptr) == 2
        start = int.from_bytes(ptr, 'big')
        f.seek(start)
        raw = bytearray()
        for _ in range(256):
            b = f.read(1)
            assert b
            if b == b'\0':
                break
            raw += b
        else:
            raise ValueError('Required message exceeds256B')
        assert raw
        records.append(dict(kind='message', id=mid, offset=start, raw=raw.hex()))
# Existing DS source origin is pinned in the retained operation manifest.
manifest = json.loads(Path('Builds/PortOperationEvidence/manifest.json').read_text())
assert any(s.get('domain') == 'DS' and int(s['image'],16)-int(s['start'],16) == 0x38150 for s in manifest['spans'])
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
    start = 0x5200 + 0x38150 + 0xa798
    f.seek(start)
    raw = bytearray()
    for _ in range(32):
        b = f.read(1)
        assert b
        if b == b'\0':
            break
        raw += b
    else:
        raise ValueError('A798 format exceeds32B')
    records.append(dict(kind='ds-format', id=0xa798, offset=start, raw=raw.hex()))
codes = set()
for r in records:
    raw = bytes.fromhex(r['raw'])
    codes.update(codes_in(raw[2:] if r['kind'] == 'menu' else raw))
glyphs = []
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
    for code in sorted(codes):
        offset = font_offset(font_slot(code))
        f.seek(offset)
        raw = f.read(28)
        assert len(raw) == 28
        glyphs.append(dict(code=code, offset=offset, raw=raw.hex(), sha256=hashlib.sha256(raw).hexdigest()))
out.mkdir(parents=True)
payload = dict(ownerSHA=hashlib.sha256(owner).hexdigest(), records=records, glyphs=glyphs)
(out/'resources.json').write_text(json.dumps(payload,indent=2)+'\n')
print('PASS bounded protagonist resources MENU2A/7MSG/A798/'+str(len(glyphs))+'PAT retained once; no whole bank read or original execution')
