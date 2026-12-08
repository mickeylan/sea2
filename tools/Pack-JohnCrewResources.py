"""Only authenticated crew MESSAGE/DS formats/MENU2F row7 and referenced PAT.
No MES, KAO, TRANSIT, saves, original execution, or whole-file reads/hashes.
"""
from pathlib import Path
import hashlib
import json
import struct
from Facility1Resources import codes_in, font_slot, font_offset

ROOT = Path('F:/test/DHH2')
OUT = Path('Assets/StreamingAssets/OriginalCity')
IDS = (0x1d, 0x1e, 0x1f, 0x20, 0x21, 0x79, 0x7a, 0x7b,
       0x22, 0x7c, 0x7d, 0x23, 0x359, 0x35a)
FORMATS = (0xa1bb, 0xa1bd, 0xa22c, 0xaef2, 0xaef8, 0xaf07, 0xaf1d, 0xaf2f)

def bounded(f, at):
    f.seek(at)
    raw = bytearray()
    for _ in range(256):
        b = f.read(1)
        if not b:
            raise ValueError('Referenced string EOF')
        if b == b'\0':
            return bytes(raw)
        raw += b
    raise ValueError('Referenced string exceeds256 bytes')

def build():
    records = []
    with (ROOT / 'MESSAGE.DAT').open('rb') as f:
        for ident in IDS:
            f.seek(ident * 2)
            pointer = f.read(2)
            if len(pointer) != 2:
                raise ValueError('MESSAGE pointer extent')
            at = struct.unpack('>H', pointer)[0]
            records.append(dict(kind=0, id=ident, offset=at, raw=bounded(f, at)))
    with (ROOT / 'MAIN.EXE').open('rb') as f:
        for at in FORMATS:
            records.append(dict(kind=2, id=at, offset=0x3d350+at,
                                raw=bounded(f, 0x3d350+at)))
    # Actual generic TABLE title loader uses MENU2F type-indexed title.
    with (ROOT / 'MENU.DAT').open('rb') as f:
        f.seek(0x2f * 2)
        pointer = f.read(4)
        if len(pointer) != 4:
            raise ValueError('MENU2F pointer extent')
        start, end = struct.unpack('>HH', pointer)
        if not 2 < end-start < 256:
            raise ValueError('MENU2F bounded extent')
        f.seek(start)
        raw = f.read(end-start)
        if len(raw) != end-start or raw[-1] != 0:
            raise ValueError('MENU2F terminator')
        rows = raw[2:].split(b'\0')[:-1]
        if len(rows) <= 7:
            raise ValueError('MENU2F missing type7 title')
        records.append(dict(kind=1, id=0x2f, offset=start, raw=rows[7]))
    codes = set()
    data = bytearray(b'S2CREWR1' + struct.pack('<H', len(records)))
    for r in records:
        codes.update(codes_in(r['raw']))
        data += struct.pack('<BHH', r['kind'], r['id'], len(r['raw'])) + r['raw']
    with (ROOT / '1.PAT').open('rb') as f:
        data += struct.pack('<H', len(codes))
        for code in sorted(codes):
            f.seek(font_offset(font_slot(code)))
            glyph = f.read(28)
            if len(glyph) != 28:
                raise ValueError('Referenced PAT extent')
            data += struct.pack('<H', code) + glyph
    report = dict(bytes=len(data), sha256=hashlib.sha256(data).hexdigest(),
                  glyphs=len(codes), records=[dict(r, raw=r['raw'].hex()) for r in records])
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT/'john-crew-resources.bytes').write_bytes(data)
    (OUT/'john-crew-resources.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print(json.dumps(report))

if __name__ == '__main__':
    build()
