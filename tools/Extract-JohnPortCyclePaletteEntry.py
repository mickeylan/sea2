"""Required B332->FEA9914 code only. Read original MAIN, never execute it."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/PortCyclePaletteEntry')
assert not out.exists(), 'Successful bounded reads must not be repeated'
seg,ip,n=0xfea,0x9914,176
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 at=0x5200+16*seg+ip;f.seek(at);b=f.read(n)
assert len(b)==n
out.mkdir();p=out/'9914.bin';p.write_bytes(b)
(out/'9914.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n')
print('PASS required B332 palette-entry FEA9914 176B read-only; no original execution/save access')
