"""Only six initial D321 country+4 location names (5C9A) and needed PAT.
Do not confuse country+4 with the different country+10 capital gate.
"""
from pathlib import Path
import hashlib
import json
import struct
from Facility1Resources import codes_in, font_slot, font_offset

ROOT = Path('F:/test/DHH2')
OUT = Path('Assets/StreamingAssets/OriginalCity')
DS = 0x3D350


def build():
    records = []
    with (ROOT/'MAIN.EXE').open('rb') as f:
        f.seek(0x5200+0x5C9A)
        helper = f.read(16)
        assert helper.hex() == '558bec50b016f666fe05545f8be55dcb', '5C9A port stride22/base5F54'
        for country in range(6):
            f.seek(DS+0x117A+32*country+4)
            port, = f.read(1)
            assert port < 100
            address = 0x5F54+22*port+4
            f.seek(DS+address)
            name = bytearray()
            for _ in range(18):
                v = f.read(1)
                if v == b'\0':
                    break
                assert len(v) == 1
                name += v
            else:
                raise ValueError('Country+4 location name must NUL terminate inside22-byte port record')
            assert name and len(name) % 2 == 0 and all(name[i] >= 128 for i in range(0, len(name), 2)), 'Chinese leads; trail bytes may be below128'
            records.append(dict(country=country, port=port, address=address, raw=bytes(name)))
        # D321's report branch is leader<7, although its selector has six rows.
        # Read only the actually referenced seventh DS08DE pointer/string.
        f.seek(DS+0x8DE+12)
        report_pointer, = struct.unpack('<H', f.read(2))
        f.seek(DS+report_pointer)
        report_country = bytearray()
        for _ in range(256):
            v = f.read(1)
            if v == b'\0':
                break
            assert len(v) == 1
            report_country += v
        else:
            raise ValueError('D321 seventh report name requires bounded NUL')
        assert report_pointer == 0x267 and report_country.hex() == '9bbfa0f8'
    pat = (ROOT/'1.PAT').read_bytes()
    assert hashlib.sha256(pat).hexdigest() == 'c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
    data = bytearray(b'S2CTLOC2'+struct.pack('<H', 6))
    codes = set()
    for record in records:
        raw = record['raw']
        data += struct.pack('<BBH', record['country'], record['port'], len(raw))+raw
        codes.update(codes_in(raw))
    data += struct.pack('<H', len(report_country))+report_country
    codes.update(codes_in(report_country))
    data += struct.pack('<H', len(codes))
    for code in sorted(codes):
        at = font_offset(font_slot(code))
        glyph = pat[at:at+28]
        assert len(glyph) == 28
        data += struct.pack('<H', code)+glyph
    report = dict(sha256=hashlib.sha256(data).hexdigest(), bytes=len(data), glyphs=len(codes), helper5C9A=helper.hex(), reportCountry6=dict(pointer=report_pointer, raw=report_country.hex()), records=[dict(r, raw=r['raw'].hex()) for r in records])
    (OUT/'john-country-information-ports.bytes').write_bytes(data)
    (OUT/'john-country-information-ports.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print(json.dumps(report))


if __name__ == '__main__':
    build()
