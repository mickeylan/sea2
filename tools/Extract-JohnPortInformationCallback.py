"""Required MENU1A row0 FEA:D7BE callback prefix; bounded read-only, no original execution."""
from pathlib import Path
import hashlib
import json
import subprocess

out = Path('Builds/PortOperationEvidence/InformationCallback')
assert not out.exists(), 'Do not repeat a successful original read'
seg, ip, size = 0x0fea, 0xd7be, 256
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as source:
    offset = 0x5200 + 16 * seg + ip
    source.seek(offset)
    code = source.read(size)
assert len(code) == size
out.mkdir(parents=True)
fragment = out / 'd7be-prefix.bin'
fragment.write_bytes(code)
(out / 'd7be-prefix.asm').write_bytes(subprocess.check_output([
    'objdump', '-D', '-b', 'binary', '-m', 'i8086', '-M', 'intel',
    '--adjust-vma=' + hex(ip), str(fragment)]))
(out / 'manifest.json').write_text(json.dumps(dict(
    segment=seg, ip=ip, offset=offset, bytes=size,
    sha256=hashlib.sha256(code).hexdigest()), indent=2) + '\n')
print('PASS bounded256B MENU1A-row0 FEA:D7BE prefix retained; not full callback closure; no original execution')
