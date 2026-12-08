"""Offline integrity/format/PAT closure for authenticated crew records only."""
from pathlib import Path
import hashlib
import struct
from Facility1Resources import codes_in

p = Path('Assets/StreamingAssets/OriginalCity/john-crew-resources.bytes')
b = p.read_bytes()
assert len(b) == 2619
assert hashlib.sha256(b).hexdigest() == 'aa8f528c7b7a76d0088e2764cecf1a109245b4a2cdf58239b6a977efac9e9675'
assert b[:8] == b'S2CREWR1'
assert struct.unpack_from('<H', b, 8)[0] == 23
at = 10
records = {}
for _ in range(23):
    kind, ident, n = struct.unpack_from('<BHH', b, at)
    at += 5
    assert 0 < n < 256 and (kind, ident) not in records
    records[kind, ident] = b[at:at+n]
    assert len(records[kind, ident]) == n
    at += n
assert {i for k, i in records if k == 0} == {0x1d,0x1e,0x1f,0x20,0x21,0x79,0x7a,0x7b,0x22,0x7c,0x7d,0x23,0x359,0x35a}
assert records[2,0xa1bb] == b' '
assert records[2,0xa1bd] == b'%4d/%4d'
assert records[2,0xa22c] == b'\x1bC0\x1bB7%s'
assert records[2,0xaef2] == b'%s\xa3\xbf\n'
assert records[2,0xaf1d] == b'%3d%\x94\x74%3d\x94\x74%3d\x94\x74\n'
# Preserve the original percent byte before the doublebyte glyph. Complete
# 4D5F leaves94 unchanged;4194's4381 fallback emits94 without '%' or a vararg.
# Thus %94 74 renders9474, NOT a literal percent and NOT an extra conversion.
assert records[0,0x21].count(b'%s') == 2
assert records[0,0x359].startswith(b'%s') and b'%d' in records[0,0x359]
assert records[1,0x2f] == bytes.fromhex('adaf20209ef220209474202020937120209359')
assert struct.unpack_from('<H', b, at)[0] == 70
at += 2
glyphs = {}
for _ in range(70):
    code = struct.unpack_from('<H', b, at)[0]
    assert code not in glyphs
    glyphs[code] = b[at+2:at+30]
    assert len(glyphs[code]) == 28
    at += 30
assert at == len(b)
assert set(glyphs) == set().union(*(codes_in(v) for v in records.values()))
print('PASS crew resource2619B/SHA/23exactrecords/14messages/8sourceformats/type7title19B/70referencedPAT/completebounds; no rendered UI or Player certification')
