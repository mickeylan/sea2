"""Required FEA:D248 own-fleet information display prefix; bounded read-only."""
from pathlib import Path
import hashlib
import json
import subprocess

out = Path('Builds/PortOperationEvidence/InformationDisplay')
assert not out.exists(), 'Do not repeat a successful original read'
seg, ip, size = 0x0fea, 0xd248, 384
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as source:
    offset = 0x5200 + 16 * seg + ip
    source.seek(offset)
    code = source.read(size)
assert len(code) == size
out.mkdir(parents=True)
fragment = out / 'd248-prefix.bin'
fragment.write_bytes(code)
(out / 'd248-prefix.asm').write_bytes(subprocess.check_output([
    'objdump', '-D', '-b', 'binary', '-m', 'i8086', '-M', 'intel',
    '--adjust-vma=' + hex(ip), str(fragment)]))
(out / 'manifest.json').write_text(json.dumps(dict(
    segment=seg, ip=ip, offset=offset, bytes=size,
    sha256=hashlib.sha256(code).hexdigest()), indent=2) + '\n')
print('PASS required384B D248 information display prefix retained once; not resource closure; no original execution')
