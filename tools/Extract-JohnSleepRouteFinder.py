"""Natural active fleets have+0D40: required3516 pathfinder tail and3437 lookup."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepRouteFinder');assert not out.exists();out.mkdir();items=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,ip,n in [('3616',0x3616,0x3a37-0x3616),('3437',0x3437,0x3516-0x3437)]:
  at=0x5200+16*0x1fd9+ip;f.seek(at);b=f.read(n);assert len(b)==n;p=out/(name+'.bin');p.write_bytes(b);items.append(dict(segment=0x1fd9,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()))
  if name=='3616':b=Path('Builds/PortEntryEvidence/SleepMovementBranches/3516-aligned.bin').read_bytes()+b;ip=0x3516
  p=out/(name+'-aligned.bin');p.write_bytes(b);(out/(name+'-aligned.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(items,indent=2)+'\n');print('PASS required natural3516 routefinder missingtail1057B+3437lookup223B retained/aligned; no original execution/save access')
