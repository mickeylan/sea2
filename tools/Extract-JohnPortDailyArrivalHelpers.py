"""Read-only source called by already retained status0 arrival owner5C24."""
from pathlib import Path
import json,hashlib,subprocess
out=Path('Builds/PortEntryEvidence/PortDailyArrivalHelpers');assert not out.exists();out.mkdir();items=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,ip,n in [('5c0d',0x5c0d,0x17),('5b9d',0x5b9d,0x70),('5a7b',0x5a7b,0x100)]:
  at=0x5200+0x2e090+ip;f.seek(at);b=f.read(n);assert len(b)==n;p=out/(name+'.bin');p.write_bytes(b);(out/(name+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]));items.append(dict(segment=0x2e09,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()))
(out/'manifest.json').write_text(json.dumps(items,indent=2)+'\n');print('PASS required2E09 arrival helper source '+str(sum(i['bytes'] for i in items))+'B; nooriginalexecution/save/fullbank')
