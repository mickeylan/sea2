"""One-shot continuation: exact callback from retained DS:A178 far pointer."""
from pathlib import Path
import hashlib
import json
import subprocess

out = Path('Builds/PortEntryEvidence/NativeTrainingChoiceLayout')
if out.exists():
    raise RuntimeError('Already extracted; never rerun successful original reads')
base = Path('Builds/PortEntryEvidence/NativeTrainingSelectorMouse')
table = (base / 'DS-a170-a17c.bin').read_bytes()
if table.hex() != 'e0015001f0015801a73bea0f':
    raise ValueError('Retained selector callback pointer changed')
spans = [('choice3ba7', 0x3BA7, 0x3C3C), ('input336c', 0x336C, 0x338E)]
records = []
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as source:
    source.seek(0x5200 + 0x38150 + 0xA170)
    if source.read(12) != table:
        raise ValueError('Original bounded table differs from retained bytes')
    for name, start, end in spans:
        source.seek(0x5200 + 0xFEA * 16 + start)
        raw = source.read(end - start)
        if len(raw) != end - start:
            raise ValueError('Truncated callback')
        records.append((name, start, raw))
out.mkdir()
manifest = []
for name, start, raw in records:
    target = out / (name + '.bin')
    target.write_bytes(raw)
    result = subprocess.run(['objdump', '-D', '-b', 'binary', '-m', 'i8086', '-M', 'intel', '--adjust-vma='+str(start), str(target)], capture_output=True, check=True)
    (out / (name + '.asm')).write_bytes(result.stdout)
    manifest.append(dict(name=name, cs='0xfea', ip=hex(start), bytes=len(raw), sha256=hashlib.sha256(raw).hexdigest(), rawHex=raw.hex(), disassembler_exit=result.returncode))
(out / 'manifest.json').write_text(json.dumps(manifest, indent=2)+'\n', encoding='utf-8')
print('PASS bounded choice callback/layout183B; authenticated12B DS pointer; no original execution/whole-file read/hash')
