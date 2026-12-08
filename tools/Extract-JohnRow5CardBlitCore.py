"""Required03CA->02A7 masked blit; read-only missing core only."""
from pathlib import Path
import hashlib,subprocess,json
out=Path('Builds/PortEntryEvidence/Facility1Row5CardBlitCore');assert not out.exists()
off=0x5200+0x2a7
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(off);data=f.read(0x3ca-0x2a7)
assert len(data)==291
out.mkdir();p=out/'02a7.bin';p.write_bytes(data)
(out/'02a7.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x2a7',str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=0,ip=0x2a7,offset=off,bytes=len(data),sha256=hashlib.sha256(data).hexdigest()),indent=2)+'\n')
print('PASS required read-only0000:02A7291B no execution')
