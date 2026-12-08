"""Required reachable MENU0F row3 body only; original MAIN read-only, never execute."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row3')
assert not out.exists(), 'Never repeat successful bounded original reads'
seg,ip,n=0x1fd9,0x6b6f,768
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 at=0x5200+16*seg+ip;f.seek(at);b=f.read(n)
assert len(b)==n
out.mkdir();p=out/'6b6f.bin';p.write_bytes(b)
(out/'6b6f.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n')
print('PASS required1FD9:6B6F 768B bounded read-only; no original execution/save access')
