"""Precisely referenced681C wrapper's6710 owner, original read-only."""
from pathlib import Path
import hashlib,json,subprocess
root=Path('Builds/PortEntryEvidence/ServiceItemOwner');assert not root.exists()
cs=0x2e09;start=0x6710;end=0x6824;offset=0x5200+16*cs+start
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(offset);raw=f.read(end-start);assert len(raw)==276
root.mkdir();p=root/'owner6710.bin';p.write_bytes(raw)
(root/'owner6710.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(start),str(p)]))
m=dict(cs=cs,start=start,end=end,fileOffset=offset,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest())
(root/'manifest.json').write_text(json.dumps(m,indent=2)+'\n')
print('PASS precisely referenced item owner6710/wrapper681C276B SHA='+m['sha256']+'; no original execution/saves')
