"""Read-only bounded windows for the same-segment initial game helpers, not rounds."""
from pathlib import Path
import json, hashlib, subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5InitialHelpers')
assert not out.exists(), 'Reuse retained packet; do not reread originals'
records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for ip,size in ((0x00ab,384),(0x0b64,384),(0x0aa9,117)):
  offset=0x5200+16*0x2e09+ip
  f.seek(offset);data=f.read(size);assert len(data)==size
  records.append((ip,offset,data))
out.mkdir()
for ip,offset,data in records:
 p=out/f'{ip:04x}.bin';p.write_bytes(data)
 (out/f'{ip:04x}.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps([dict(segment=0x2e09,ip=ip,offset=offset,bytes=len(data),sha256=hashlib.sha256(data).hexdigest()) for ip,offset,data in records],indent=2)+'\n')
print('PASS read-only 2E09 initial helper windows 00AB384B/0B64384B/0AA9117B; not full helper or round certification')
