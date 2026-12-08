"""Only MENU1 row1 D321/D18E referenced MESSAGE records and MAIN DS strings.
No SNR MES, portraits, saves, execution or whole MAIN exporter.
"""
from pathlib import Path
import hashlib
import json
import struct
from Facility1Resources import codes_in, font_slot, font_offset

ROOT = Path('F:/test/DHH2')
OUT = Path('Assets/StreamingAssets/OriginalCity')
IDS = (0xA2, 0x56, 0x57, 0xA3, 0x58, 0x355, 0x59)
LABELS = (0xB437, 0xB43E, 0xB455, 0xB459, 0xB460, 0xB469, 0xB473, 0xB479, 0xB47D, 0xB484, 0xB487)

def bounded(f, offset):
    f.seek(offset)
    data = bytearray()
    for _ in range(256):
        value = f.read(1)
        if not value:
            raise ValueError('EOF in bounded source string')
        if value == b'\0':
            return bytes(data)
        data += value
    raise ValueError('Missing NUL within256 bytes')

def build():
    records = []
    with (ROOT / 'MESSAGE.DAT').open('rb') as f:
        for ident in IDS:
            f.seek(2 * ident)
            ptr = f.read(2)
            if len(ptr) != 2:
                raise ValueError('MESSAGE pointer bounds')
            offset = struct.unpack('>H', ptr)[0]
            records.append(dict(kind=0, id=ident, offset=offset, raw=bounded(f, offset)))
    with (ROOT / 'MAIN.EXE').open('rb') as f:
        for address in LABELS:
            records.append(dict(kind=1, id=address, offset=0x3D350+address, raw=bounded(f, 0x3D350+address)))
        f.seek(0x3D350+0x8DE)
        pointers = f.read(12)
        if len(pointers) != 12:
            raise ValueError('six country pointers')
        for index, address in enumerate(struct.unpack('<6H', pointers)):
            records.append(dict(kind=2, id=index, offset=0x3D350+address, raw=bounded(f, 0x3D350+address)))
    pat = (ROOT / '1.PAT').read_bytes()
    if hashlib.sha256(pat).hexdigest() != 'c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c':
        raise ValueError('PAT identity')
    codes = set()
    data = bytearray(b'S2CTINF1'+struct.pack('<H', len(records)))
    for record in records:
        raw = record['raw']
        codes.update(codes_in(raw))
        data += struct.pack('<BHH', record['kind'], record['id'], len(raw)) + raw
    data += struct.pack('<H', len(codes))
    for code in sorted(codes):
        offset = font_offset(font_slot(code))
        glyph = pat[offset:offset+28]
        if len(glyph) != 28:
            raise ValueError('PAT bounds')
        data += struct.pack('<H', code)+glyph
    report = dict(bytes=len(data), sha256=hashlib.sha256(data).hexdigest(), glyphs=len(codes), countryPointers=pointers.hex(), records=[dict(r, raw=r['raw'].hex()) for r in records])
    (OUT/'john-country-information.bytes').write_bytes(data)
    (OUT/'john-country-information.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print(json.dumps(report))

if __name__ == '__main__':
    build()
