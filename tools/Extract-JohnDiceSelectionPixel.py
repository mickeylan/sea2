"""Read-only bounded clipping/pixel dependencies for retained dice frame1F9D."""
from pathlib import Path
import subprocess,hashlib,json
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceSelectionPixel');assert not out.exists()
out.mkdir();records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for ip,size in [(0x198e,0x1b24-0x198e)]:
  f.seek(0x5200+16*0x1fd9+ip);d=f.read(size);assert len(d)==size
  p=out/'198e.bin';p.write_bytes(d)
  (out/'198e.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x198e',str(p)]))
  records.append(dict(segment=0x1fd9,ip=ip,bytes=size,sha256=hashlib.sha256(d).hexdigest()))
(out/'manifest.json').write_text(json.dumps(records,indent=2)+'\n')
print('PASS bounded readonly406B clipping and pixel projection; no original execution')
