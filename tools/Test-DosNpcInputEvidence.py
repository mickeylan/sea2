"""Static MAIN byte evidence only. Never executes original code or emulates BIOS."""
from pathlib import Path
import hashlib
import struct

b = Path('F:/test/DHH2/MAIN.EXE').read_bytes()
assert hashlib.sha256(b).hexdigest() == '16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806'
n = 1

def check(cs, ip, hex_bytes):
    global n
    expected = bytes.fromhex(hex_bytes)
    at = 0x5200 + 16 * cs + ip
    assert b[at:at + len(expected)] == expected, (hex(cs), hex(ip))
    n += 1

# The key entry polls event type, then captures translated keyboard input.
check(0x1fd9, 0x1367, '9a1233ea0f')
check(0x1fd9, 0x1385, '9a54400000')
# Space maps to Enter. No special "talk" opcode is introduced here.
check(0, 0x4047, '2d200074048bc65ecbb00d')
# BIOS arrow scans index this jump table (up48/right4D/down50/left4B).
for scan, target, key in [(0x48, 0x402b, 30), (0x4d, 0x4037, 28), (0x50, 0x403b, 31), (0x4b, 0x4033, 29)]:
    at = 0x5200 + 0x3fe5 + 2 * (scan - 0x3b)
    assert struct.unpack_from('<H', b, at)[0] == target
    check(0, target, bytes([0xb0, key]).hex())
# Old artifact VMA is MZ-image offset, NOT CS:IP. Bind it to source bytes.
p = Path('Builds/UserInteractionEvidence/local-city-key-owner.bin').read_bytes()
assert p == b[0x5200 + 0x1b8c3:0x5200 + 0x1b8c3 + len(p)]
n += 1
# 0FEA:BBCD = image1BA6D: nonzero key and direction ->66BE.
check(0xfea, 0x1ba6d - 16 * 0xfea, '807eff00741c0bff74188d45ff8946fc9abe660000')
# NPC found and shared counter>=10 ->64C6 ->counter0 ->early return.
# This is before the sprite-facing tail at69D6/6A44.
check(0, 0x6743, '0bc07415803e088b0a720e0ee874fdc606088b002bc0e90503')
check(0, 0x675c, '803e088b0a7304fe06088b')
check(0, 0x69d6, '0bf67c170bf67e05b80200')
check(0, 0x6a3b, '8bdea1b80c8b16ba0c0ee898f6')
# Key-equality OR mouse geometry is ordered; not a facing-NPC confirmation test.
check(0xfea, 0xba46, '8a46f63844087422')
rect = b[0x3d350 + 0xa59e:0x3d350 + 0xa59e + 108]
assert list(rect[8::9]) == [56, 54, 50, 52, 30, 28, 31, 29, 47, 42, 43, 61]
n += 1
print(f'PASS DOS NPC input {n} static byte/table seals; Space=Enter, arrows->direction->contact; contact precedes facing tail. No original execution/runtime certification.')
