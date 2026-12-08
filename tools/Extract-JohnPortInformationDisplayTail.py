"""Required continuation of retained FEA:D248 display, no overlapping reread/execution."""
from pathlib import Path
import hashlib
import json
import subprocess

out = Path('Builds/PortOperationEvidence/InformationDisplayTail')
assert not out.exists(), 'Do not repeat a successful original read'
seg, ip, size = 0x0fea, 0xd3c8, 928
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as source:
    offset = 0x5200 + 16 * seg + ip
    source.seek(offset)
    code = source.read(size)
assert len(code) == size
out.mkdir(parents=True)
fragment = out / 'd3c8-tail.bin'
fragment.write_bytes(code)
(out / 'd3c8-tail.asm').write_bytes(subprocess.check_output([
    'objdump', '-D', '-b', 'binary', '-m', 'i8086', '-M', 'intel',
    '--adjust-vma=' + hex(ip), str(fragment)]))
(out / 'manifest.json').write_text(json.dumps(dict(
    segment=seg, ip=ip, offset=offset, bytes=size,
    sha256=hashlib.sha256(code).hexdigest()), indent=2) + '\n')
print('PASS required928B D248 continuation retained once; no original execution; no callee/resource closure claim')
