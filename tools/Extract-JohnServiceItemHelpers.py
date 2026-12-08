"""Only6710-referenced item metadata helpers66D1..6710, original read-only."""
from pathlib import Path
import hashlib,json,subprocess
root=Path('Builds/PortEntryEvidence/ServiceItemHelpers');assert not root.exists()
start=0x66d1;end=0x6710;cs=0x2e09;offset=0x5200+16*cs+start
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(offset);raw=f.read(end-start);assert len(raw)==63
root.mkdir();p=root/'helpers66d1.bin';p.write_bytes(raw)
(root/'helpers66d1.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(start),str(p)]))
(root/'manifest.json').write_text(json.dumps(dict(cs=cs,start=start,end=end,fileOffset=offset,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest()),indent=2)+'\n')
print('PASS required item helper63B SHA='+hashlib.sha256(raw).hexdigest()+'; local disassembly only/no execution/saves')
