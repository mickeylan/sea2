"""Bounded entry windows at the authenticated AF80 pointers; no execution."""
from pathlib import Path
import json,hashlib,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5Callbacks');assert not out.exists()
manifest=json.loads(Path('Builds/PortEntryEvidence/Facility1Row5Dispatch/manifest.json').read_text());records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for entry in manifest['callbacks']:
  seg,ip=entry['segment'],entry['ip'];assert seg==0x2e09 and ip in (0x85d,0x1bd0)
  at=0x5200+16*seg+ip;f.seek(at);b=f.read(384);assert len(b)==384
  records.append((seg,ip,at,b))
out.mkdir()
for seg,ip,at,b in records:
 p=out/(f'{ip:04x}.bin');p.write_bytes(b)
 (out/(f'{ip:04x}.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps([dict(segment=s,ip=i,offset=a,bytes=len(b),sha256=hashlib.sha256(b).hexdigest()) for s,i,a,b in records],indent=2)+'\n')
print('PASS authenticated2E09:085D/1BD0 bounded384B prefixes each read-only; coverage NOT fullcallbacks')
