"""Only MENU4 row1 8EC3 referenced MAIN DS labels and needed PAT glyphs."""
from pathlib import Path
import hashlib
import json
import struct
from Facility1Resources import codes_in, font_slot, font_offset
from importlib.util import spec_from_file_location, module_from_spec
spec = spec_from_file_location('country_pack', Path(__file__).with_name('Pack-JohnCountryInformation.py'))
module = module_from_spec(spec)
spec.loader.exec_module(module)
ROOT = Path('F:/test/DHH2')
OUT = Path('Assets/StreamingAssets/OriginalCity')


def build():
    records = []
    with (ROOT/'MAIN.EXE').open('rb') as f:
        for address in (0xB0AC, 0xB0B3, 0xB0BA, 0xB0C6):
            records.append((address, module.bounded(f, 0x3D350+address)))
    pat = (ROOT/'1.PAT').read_bytes()
    assert hashlib.sha256(pat).hexdigest() == 'c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
    codes = set()
    data = bytearray(b'S2PTSUP1'+struct.pack('<H',4))
    for address, raw in records:
        codes.update(codes_in(raw))
        data += struct.pack('<HH',address,len(raw))+raw
    data += struct.pack('<H',len(codes))
    for code in sorted(codes):
        at = font_offset(font_slot(code))
        glyph = pat[at:at+28]
        assert len(glyph) == 28
        data += struct.pack('<H',code)+glyph
    report = dict(bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),glyphs=len(codes),records=[dict(address=a,raw=b.hex()) for a,b in records])
    (OUT/'john-port-support.bytes').write_bytes(data)
    (OUT/'john-port-support.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report))


if __name__ == '__main__':
    build()
