"""Local serialized source bank invariants; no original reads or runtime claims."""
from pathlib import Path
import hashlib
import json
import struct

ROOT = Path(__file__).resolve().parents[1] / 'Assets/StreamingAssets/OriginalCity'
data = (ROOT/'john-country-information.bytes').read_bytes()
report = json.loads((ROOT/'john-country-information.json').read_text())
assert hashlib.sha256(data).hexdigest() == 'd42bd3789a03eeded14015b5c0fcdb355c073b6b65d6aa48312c2fe5d7b6e8fb'
assert report['sha256'] == hashlib.sha256(data).hexdigest()
assert len(data) == report['bytes'] == 2586
assert data[:8] == b'S2CTINF1'
count, = struct.unpack_from('<H', data, 8)
assert count == 24 == len(report['records'])
p = 10
seen = set()
records = {}
for rec in report['records']:
    kind, ident, n = struct.unpack_from('<BHH', data, p)
    p += 5
    assert 0 < n < 256
    raw = data[p:p+n]
    p += n
    assert len(raw) == n and b'\0' not in raw
    assert (kind, ident) not in seen
    seen.add((kind, ident))
    records[kind, ident] = raw
    assert (kind, ident, raw.hex()) == (rec['kind'], rec['id'], rec['raw'])
assert {ident for kind, ident in seen if kind == 0} == {0xA2, 0x56, 0x57, 0xA3, 0x58, 0x355, 0x59}
assert {ident for kind, ident in seen if kind == 2} == set(range(6))
assert records[0, 0x56].hex() == '9dbfa298985a82a182a082a097b69876a4dba1b89dc49fdda2598138'
assert records[1, 0xB437] == b'\x1bC0\x1bB7'
assert records[1, 0xB43E].count(b'%5d') == 1
assert records[1, 0xB473] == b'%-14s'
assert records[1, 0xB459] == records[1, 0xB47D] == b'%4d\x1bC0'
n, = struct.unpack_from('<H', data, p)
p += 2
assert n == report['glyphs'] == 74
codes = set()
for _ in range(n):
    code, = struct.unpack_from('<H', data, p)
    assert code not in codes
    codes.add(code)
    p += 30
assert p == len(data)
# Every original Chinese pair, including formatted strings, must have a PAT glyph.
for raw in records.values():
    i = 0
    while i < len(raw):
        if raw[i] >= 128:
            assert i+1 < len(raw)
            assert (raw[i] << 8 | raw[i+1]) in codes
            i += 2
        else:
            i += 1
print('PASS exact2586B bank/7 referencedMESSAGE+11D18E labels+6countries/74PATglyphs/all-pair coverage/control-format retention; resources ONLY not playable country service')
