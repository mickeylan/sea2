"""Required remainder4432 plus its heap lock7CB4, code fragments only."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepMovementTail');assert not out.exists();out.mkdir();records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,seg,ip,n in [('44b2',0x1fd9,0x44b2,64),('7cb4',0x2e09,0x7cb4,48)]:
  at=0x5200+16*seg+ip;f.seek(at);b=f.read(n);assert len(b)==n;(out/(name+'.bin')).write_bytes(b);records.append(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()))
  if name=='44b2':b=Path('Builds/PortEntryEvidence/SleepMovementGate/4432.bin').read_bytes()+b;ip=0x4432
  p=out/(name+'-aligned.bin');p.write_bytes(b);(out/(name+'-aligned.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(records,indent=2)+'\n');print('PASS required movement64B tail/heaplock48B locally aligned; no save/resource dereference or original execution')
