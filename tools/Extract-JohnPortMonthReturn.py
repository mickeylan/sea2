"""Required outer63FC->FEA9155 monthly continuation prefix only; no original execution."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/PortMonthReturn')
assert not out.exists(), 'Do not repeat a successful original read'
seg,ip,n=0xfea,0x9155,384
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 at=0x5200+16*seg+ip;f.seek(at);b=f.read(n)
assert len(b)==n
out.mkdir();p=out/'9155.bin';p.write_bytes(b)
(out/'9155.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n')
print('PASS required FEA9155 month-return prefix384B read-only; no save or original execution')
