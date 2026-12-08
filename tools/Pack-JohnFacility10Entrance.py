"""Only SNR1 slot10 referenced initial/repeat messages59..5E and necessary PAT.
No later slot10 text, whole MES, portraits/KAO or saves. Source script is local.
"""
from pathlib import Path
import struct
import json
import hashlib
from Facility1Resources import font_slot, font_offset, codes_in

ROOT = Path('F:/test/DHH2')
OUT = Path('Assets/StreamingAssets/OriginalCity')
SCRIPT = Path('Builds/PortEntryEvidence/SNR1-slot10-414-591.bin')


def build():
    script = SCRIPT.read_bytes()
    assert len(script) == 381
    assert hashlib.sha256(script).hexdigest() == 'c2c9ef760f65477a23708eae20edaba27aa441b429a29eaae0c82f362803dbaf'
    prefix = bytes.fromhex('0c3f0001ac000420ad0703f4c000c80059c7ac07041fc000c8005ac7c002cc0000c8005bc7c000c8005cc7c000c8005dc7c002cc0000c8005ec72c0701f8')
    assert script[:len(prefix)] == prefix
    records = []
    codes = set()
    with (ROOT/'SNR1.MES').open('rb') as f:
        for mid in range(0x59, 0x5f):
            f.seek(mid*4)
            pointer = f.read(4)
            assert len(pointer) == 4
            offset = struct.unpack('>I', pointer)[0]
            f.seek(offset)
            raw = bytearray()
            for _ in range(256):
                v = f.read(1)
                if not v:
                    raise ValueError('EOF in bounded facility10 message')
                if v == b'\0':
                    break
                raw += v
            else:
                raise ValueError('No NUL within256 bytes')
            codes.update(codes_in(raw))
            records.append(dict(id=mid,pointer=pointer.hex(),offset=offset,raw=raw.hex()))
    pat = (ROOT/'1.PAT').read_bytes()
    assert hashlib.sha256(pat).hexdigest() == 'c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
    bank = bytearray(b'S2JF10E1'+struct.pack('<H',len(records)))
    for record in records:
        raw = bytes.fromhex(record['raw'])
        bank += struct.pack('<HH',record['id'],len(raw))+raw
    bank += struct.pack('<H',len(codes))
    for code in sorted(codes):
        at = font_offset(font_slot(code))
        glyph = pat[at:at+28]
        assert len(glyph) == 28
        bank += struct.pack('<H',code)+glyph
    (OUT/'john-facility10-entrance.bytes').write_bytes(bank)
    report = dict(bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),glyphs=len(codes),records=records,scope='Only referenced59..5E; not later scripts or KAO')
    (OUT/'john-facility10-entrance.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(dict(bytes=report['bytes'],sha256=report['sha256'],glyphs=report['glyphs'],messageBytes=[len(bytes.fromhex(r['raw'])) for r in records])))


if __name__ == '__main__':
    build()
