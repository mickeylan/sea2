"""Required0000:03CA callback used by row5:0104; read-only bounded source."""
from pathlib import Path
import hashlib,subprocess,json
out=Path('Builds/PortEntryEvidence/Facility1Row5CardBlit');assert not out.exists()
off=0x5200+0x3ca
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(off);data=f.read(0x42f-0x3ca)
assert len(data)==101
out.mkdir();p=out/'03ca.bin';p.write_bytes(data)
(out/'03ca.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x3ca',str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=0,ip=0x3ca,offset=off,bytes=len(data),sha256=hashlib.sha256(data).hexdigest()),indent=2)+'\n')
print('PASS required read-only0000:03CA101B no execution')
