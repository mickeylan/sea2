"""Local-only row4 prerequisite audit. Not service/Player certification."""
from pathlib import Path
import hashlib
import struct
import Facility1Resources as facility

root = Path('Assets/StreamingAssets')
bank = (root / 'Facility1Resources/facility1-resources.bytes').read_bytes()
assert hashlib.sha256(bank).hexdigest() == '40ad60696768b6485ed734391d0aacdb1ad0eda7c2e6f75af975affc41cc5c7e'
parsed = facility.inspect_bank(bank)
# Use the project's canonical parser, not an independently guessed header offset.
records = {(r['source'], int(r['id'], 16)): bytes.fromhex(r['rawHex']) for r in parsed['records']}
assert all(('MESSAGE.DAT', i) in records for i in [0x92, 0x93, 0x141, 0x14a, 0x14b, 0x18e, 0x193, 0x194, 0x195, 0x196, 0x197, 0x198, 0x215, 0x216, 0x217, 0x218, 0x219, 0x21a])
assert b'%s' in records['MESSAGE.DAT', 0x92]
menu = records['MENU.DAT', 14]
assert menu[:2] == bytes([8, 4]) and menu[2:].count(0) == 4
assert ('MESSAGE.DAT', 0x138) not in records

entry = (root / 'OriginalCity/john-facility-entrances.bytes').read_bytes()
assert hashlib.sha256(entry).hexdigest() == '34c5433eaef4ee2d96f12bcc2b6d15bfc7aafefb4cc182b2b7a0da6b45578e5f'
p = 0
def take(n):
    global p
    assert 0 <= n <= len(entry)-p
    raw = entry[p:p+n]
    p += n
    return raw
def word():
    return struct.unpack('<H', take(2))[0]
assert take(8) == b'S2JFENT1'
for _ in range(word()):
    word(); take(15232)
for _ in range(word()):
    word(); take(word())
glyphs = {}
for _ in range(word()):
    code = word(); glyphs[code] = take(28)
portraits = {}
for _ in range(word()):
    code = word(); portraits[code] = take(5120)
assert p == len(entry)
assert hashlib.sha256(portraits[98]).hexdigest() == '9910c5e4c19537837cbd461c8fa1ee23440239af674bdd4975bc2c31de354952'
template = Path('Builds/PortEntryEvidence/init-DS-template.bin').read_bytes()
assert hashlib.sha256(template).hexdigest() == '2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c'
r = template[0x2bf1-0xca4:0x2bf1-0xca4+19]
name = r.split(b'\0', 1)[0]
assert name == bytes.fromhex('a3faa0dd968a')
assert all(int.from_bytes(name[i:i+2], 'big') in glyphs for i in range(0, len(name), 2))
assert r[15] == 0 and r[16:18] == b'\xff\xff' and (r[18]&0x30)>>4 == 3
header = Path('Builds/PortEntryEvidence/ServiceHeader/header8b6a.bin').read_bytes()
assert hashlib.sha256(header).hexdigest() == '859329501d8f83ec3e3dd9da1e3ef62d4e3f35de7c50f21f2408b9fdff05a58c'
assert header == bytes.fromhex('8162257381630a')
assert 0x8162 in glyphs and 0x8163 in glyphs
supplement = Path('Builds/PortEntryEvidence/ServicePresentation/message138.bytes').read_bytes()
assert hashlib.sha256(supplement).hexdigest() == '2304dbf54c7864d50a03601185461b09ecee0a6818a0d3c7b922271c81273199'
print('PASS local row4 template2BF1 name3PAT+portrait98+MENU0E4rows+18service messages; supplementalMSG138/header8B6A-quotes-existingPAT verified; template NOT live state/full callback/Player certification; no original access')
