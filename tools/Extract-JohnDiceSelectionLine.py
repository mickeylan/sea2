"""Retain only source1DD3..1F9D line primitive used by dice selector frame."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceSelectionLine');assert not out.exists()
ip=0x1dd3;size=0x1f9d-ip
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+16*0x1fd9+ip);data=f.read(size)
assert len(data)==size
out.mkdir();p=out/'1dd3.bin';p.write_bytes(data)
(out/'1dd3.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x1dd3',str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=0x1fd9,ip=ip,bytes=size,sha256=hashlib.sha256(data).hexdigest()),indent=2)+'\n')
print('PASS readonly bounded line primitive '+str(size)+'B; no original execution')
