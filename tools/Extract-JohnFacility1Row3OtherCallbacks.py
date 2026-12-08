"""Read only row3 MENU0C callback entry windows; never execute original."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row3OtherCallbacks')
assert not out.exists(),'Reuse retained packet; do not reread originals'
items=[];out.mkdir()
# Stop at retained adjacent entries6710/6A9C; no whole-bank export.
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for ip,n in ((0x65ab,0x6710-0x65ab),(0x6a94,8)):
  at=0x5200+16*0x1fd9+ip;f.seek(at);b=f.read(n);assert len(b)==n
  p=out/(format(ip,'04x')+'.bin');p.write_bytes(b)
  (p.with_suffix('.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
  items.append(dict(segment=0x1fd9,ip=ip,bytes=n,offset=at,sha256=hashlib.sha256(b).hexdigest()))
(out/'manifest.json').write_text(json.dumps(items,indent=2)+'\n')
print('PASS row3 callback entry windows357+8B exact retained-adjacent bounds; readonly/no original execution; closure must inspect ASM')
