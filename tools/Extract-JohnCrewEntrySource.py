"""Bounded MAIN-only crew entry evidence. Never executes original code.
Reads only DS AF8C six far pointers and 1FD9:5B8F entry/caller window.
No saves, MES, KAO, TRANSIT, blanket MAIN hash or unrelated export.
"""
from pathlib import Path
import hashlib
import struct

ROOT = Path('F:/test/DHH2/MAIN.EXE')
OUT = Path('Builds/PortEntryEvidence')
# Existing image/file and DS conventions; fixed explicit bounds, no scan.
WINDOWS = (
    ('crew-menu-af8c', 0x3D350 + 0xAF8C, 24),
    ('crew-entry-2591f', 0x5200 + 0x2591F, 0x25A1A - 0x2591F),
    # Direct 2591F calls:56F5 admission,57D8 hire,5A46 allocation.
    ('crew-admission-25485', 0x5200 + 0x25485, 0x2591F - 0x25485),
    # Admission56F5 directly calls5695 free-capacity builder.
    ('crew-capacity-25425', 0x5200 + 0x25425, 0x25485 - 0x25425),
    # FEA:5BD0 type7 configuration and actual per-row renderer pointer.
    ('crew-table7-10ee', 0x3D350 + 0x10EE, 10),
    ('crew-table7-a1f4', 0x3D350 + 0xA1F4, 4),
    # Independently resolved pointer 0FEA:4CBC, bounded row body.
    ('crew-table7-row4cbc', 0x5200 + 0x14B5C, 0x4D21 - 0x4CBC),
    # 4194 printf directly calls4D5F; before separately retained4D7C.
    ('crew-format-helper4d5f', 0x5200 + 0x4D5F, 0x4D76 - 0x4D5F),
)
EXPECTED_TABLE = bytes.fromhex('8f5bd91f3e5cd91f8661d91f6f6bd91fa775d91f0177d91f')

def main():
    captured = []
    with ROOT.open('rb') as source:
        for name, offset, length in WINDOWS:
            source.seek(offset)
            raw = source.read(length)
            if len(raw) != length:
                raise ValueError('Bounded MAIN extent: ' + name)
            captured.append((name, offset, raw))
    # Fail before publishing anything if existing reported dispatch differs.
    if captured[0][2] != EXPECTED_TABLE:
        raise ValueError('AF8C independently read bytes disagree with reported mapping')
    if captured[1][2][:3] != bytes.fromhex('558bec'):
        raise ValueError('2591F aligned prologue differs')
    OUT.mkdir(parents=True, exist_ok=True)
    for name, offset, raw in captured:
        (OUT / (name + '.bin')).write_bytes(raw)
        print(name, 'file=' + hex(offset), 'bytes=' + str(len(raw)),
              'sha256=' + hashlib.sha256(raw).hexdigest())
    for row in range(6):
        ip, cs = struct.unpack_from('<HH', captured[0][2], row * 4)
        print('AF8C row', row, 'CS:IP=%04X:%04X' % (cs, ip),
              'image=%05X' % (cs * 16 + ip))

if __name__ == '__main__':
    main()
