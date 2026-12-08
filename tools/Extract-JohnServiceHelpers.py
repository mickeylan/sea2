"""Only required positive MENU0E helper owner fragments; original read-only."""
from pathlib import Path
import hashlib,json,subprocess
root=Path('Builds/PortEntryEvidence/ServiceHelpers');assert not root.exists()
spans=[('appointment-positive',0x1fd9,0x6e4c,0x713e),('item-display681c',0x2e09,0x681c,0x691c)]
data=[];records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,cs,start,end in spans:
  offset=0x5200+cs*16+start;f.seek(offset);raw=f.read(end-start);assert len(raw)==end-start
  data.append((name,start,raw));records.append(dict(name=name,cs=cs,start=start,end=end,fileOffset=offset,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest()))
root.mkdir()
for name,start,raw in data:
 p=root/(name+'.bin');p.write_bytes(raw)
 (root/(name+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(start),str(p)]))
(root/'manifest.json').write_text(json.dumps(records,indent=2)+'\n')
print('PASS required2 row4 helper windows1010B retained/hash/localASM; bounded owner windows not all transitive dependencies; no original execution/saves')
