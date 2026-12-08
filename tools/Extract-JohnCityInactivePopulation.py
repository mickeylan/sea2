"""Required live tick60 blocker: 0000:8B3B owner only, read original MAIN without execution."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/CityInactivePopulation0000')
assert not out.exists(), 'Do not repeat successful bounded original reads'
seg,ip,n=0,0x8b3b,384
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 at=0x5200+16*seg+ip;f.seek(at);b=f.read(n)
assert len(b)==n
out.mkdir();p=out/'8b3b.bin';p.write_bytes(b)
(out/'8b3b.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n')
print('PASS required 0000:8B3B 384B bounded read-only, no original execution/save access')
