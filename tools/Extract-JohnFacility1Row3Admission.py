"""Required row3 admission and three callback pointers; original MAIN read-only."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row3Admission');assert not out.exists()
out.mkdir();items=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,seg,ip,n in [('3048',0xfea,0x3048,90),('6270',0x1fd9,0x6270,128),('af46',None,0xaf46,12)]:
  at=0x3d350+ip if seg is None else 0x5200+16*seg+ip
  f.seek(at);b=f.read(n);assert len(b)==n
  p=out/(name+'.bin');p.write_bytes(b)
  if seg is not None:(out/(name+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
  items.append(dict(name=name,segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()))
(out/'manifest.json').write_text(json.dumps(items,indent=2)+'\n')
print('PASS required row3 admission90+128B/AF46threepointers12B read-only/no original execution/save access')
