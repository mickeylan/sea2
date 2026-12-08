"""One-shot bounded static continuation for FEA3C3C popup relocation."""
from pathlib import Path
import hashlib
import json
import subprocess

out=Path('Builds/PortEntryEvidence/NativeChoiceDragOwner')
if out.exists():
    raise RuntimeError('Evidence exists; do not rerun successful extraction')
known=Path('Builds/PortEntryEvidence/NativeTrainingChoiceLayout/choice3ba7.bin').read_bytes()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
    f.seek(0x5200+0xFEA*16+0x3BA7)
    if f.read(len(known))!=known:
        raise ValueError('Bounded original callback identity mismatch')
    f.seek(0x5200+0xFEA*16+0x3C3C)
    raw=f.read(0x3E5B-0x3C3C)
    if len(raw)!=543:
        raise ValueError('Truncated drag owner')
out.mkdir()
p=out/'drag3c3c.bin'
p.write_bytes(raw)
r=subprocess.run(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=15420',str(p)],capture_output=True,check=True)
(out/'drag3c3c.asm').write_bytes(r.stdout)
(out/'manifest.json').write_text(json.dumps(dict(cs='0xfea',start='0x3c3c',end='0x3e5b',bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest(),rawHex=raw.hex(),disassembler_exit=r.returncode),indent=2)+'\n',encoding='utf-8')
print('PASS bounded static drag owner543B/authenticated retained callback/no original execution or whole-file hash')
