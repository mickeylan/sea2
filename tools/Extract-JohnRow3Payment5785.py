"""Required65AB payment callee entry window; read-only original, no execution."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row3Payment5785');assert not out.exists(),'Reuse retained packet'
ip=0x5785;seg=0x1fd9;n=64;at=0x5200+16*seg+ip
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(at);b=f.read(n);assert len(b)==n
out.mkdir();p=out/'5785.bin';p.write_bytes(b)
(out/'5785.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n')
print('PASS required65AB->1FD9:5785 64B bounded readonly entry window; inspect routine closure before use')
