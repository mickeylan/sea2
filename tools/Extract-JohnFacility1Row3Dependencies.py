"""Required direct row3 callees6A9C/6B00/6B44 only; original read-only."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row3Dependencies');assert not out.exists()
seg,ip,n=0x1fd9,0x6a9c,211
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 at=0x5200+16*seg+ip;f.seek(at);b=f.read(n)
assert len(b)==n
out.mkdir();p=out/'6a9c.bin';p.write_bytes(b)
(out/'6a9c.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n')
print('PASS required row3 direct callees211B read-only/no original execution/save access')
