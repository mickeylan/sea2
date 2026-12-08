"""Required ready-status0 callback dependencies; bounded read-only fragments."""
from pathlib import Path
import json,hashlib,subprocess
out=Path('Builds/PortEntryEvidence/PortDailyReadyDependencies');assert not out.exists();out.mkdir();items=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,seg,ip,n in [('83f9',0xfea,0x83f9,155),('5a7b-tail',0x2e09,0x5b7b,34),('5bde-selector',0,0x5bde,10),('b89c',None,0xb89c,18)]:
  at=(0x3d350+ip) if seg is None else 0x5200+16*seg+ip;f.seek(at);b=f.read(n);assert len(b)==n;p=out/(name+'.bin');p.write_bytes(b)
  if seg is not None:(out/(name+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
  items.append(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()))
(out/'manifest.json').write_text(json.dumps(items,indent=2)+'\n');print('PASS required ready-status0 dependency'+str(sum(i['bytes'] for i in items))+'B source/data; nooriginalexecution/save/unrelatedbank')
