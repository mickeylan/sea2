"""One-shot bounded static reads for native selector mouse ownership.
Never executes the original program; refuses an existing evidence directory.
"""
from pathlib import Path
import hashlib
import json
import struct
import subprocess

OUT = Path('Builds/PortEntryEvidence/NativeTrainingSelectorMouse')
MAIN = Path('F:/test/DHH2/MAIN.EXE')
SPANS = [('position338e', 0xFEA, 0x338E, 0x33D8),
         ('hit34d4', 0xFEA, 0x34D4, 0x3554),
         ('callback3e5b', 0xFEA, 0x3E5B, 0x3EE0)]

def main():
    if OUT.exists():
        raise RuntimeError('Evidence already exists; do not rerun successful original extraction')
    if MAIN.stat().st_size != 298561:
        raise ValueError('Original file size differs from retained evidence')
    records = []
    with MAIN.open('rb') as original:
        header = original.read(16)
        if header[:2] != b'MZ' or struct.unpack_from('<H', header, 8)[0] * 16 != 0x5200:
            raise ValueError('Original MZ header differs from retained evidence')
        # Authenticate the established input owner locally, using only that
        # exact 112-byte original fragment; no whole-file read or hash.
        known = Path('Builds/PortEntryEvidence/Facility1Row5DiceSelectionDependencies/input3ee0.bin').read_bytes()
        original.seek(0x5200 + 0xFEA * 16 + 0x3EE0)
        if original.read(len(known)) != known:
            raise ValueError('Retained input3EE0 bytes differ from original')
        for name, cs, start, end in SPANS:
            offset = 0x5200 + cs * 16 + start
            original.seek(offset)
            raw = original.read(end - start)
            if len(raw) != end - start:
                raise ValueError('Truncated code fragment')
            records.append((name, offset, start, raw, True))
        offset = 0x5200 + 0x38150 + 0xA170
        original.seek(offset)
        raw = original.read(12)
        if len(raw) != 12:
            raise ValueError('Truncated selector DS defaults')
        records.append(('DS-a170-a17c', offset, 0xA170, raw, False))
    OUT.mkdir()
    manifest = []
    for name, offset, start, raw, code in records:
        target = OUT / (name + '.bin')
        target.write_bytes(raw)
        item = dict(name=name, file_offset=hex(offset), address=hex(start),
                    bytes=len(raw), sha256=hashlib.sha256(raw).hexdigest(), rawHex=raw.hex())
        if code:
            args = ['objdump', '-D', '-b', 'binary', '-m', 'i8086', '-M', 'intel',
                    '--adjust-vma=' + str(start), str(target)]
            result = subprocess.run(args, capture_output=True, check=True)
            (OUT / (name + '.asm')).write_bytes(result.stdout)
            item['disassembler_exit'] = result.returncode
        manifest.append(item)
    (OUT / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n', encoding='utf-8')
    print('PASS bounded static selector source: 3 code fragments +12 DS bytes/'
          + str(sum(len(r[3]) for r in records)) + ' bytes; no original execution or whole-file hash')

if __name__ == '__main__':
    main()
