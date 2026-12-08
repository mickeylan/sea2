"""Only source7EAC's referenced DS8B6A bounded header format; no saves/execution."""
from pathlib import Path
import hashlib,json
out=Path('Builds/PortEntryEvidence/ServiceHeader');assert not out.exists()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x3d350+0x8b6a);raw=bytearray()
 for _ in range(256):
  b=f.read(1);assert b
  if b==b'\0':break
  raw+=b
 else:raise ValueError('source bounded header format')
out.mkdir();(out/'header8b6a.bin').write_bytes(raw)
m=dict(sourceOffset=0x3d350+0x8b6a,bytes=len(raw),raw=bytes(raw).hex(),sha256=hashlib.sha256(raw).hexdigest())
(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n')
print('PASS required8B6A format bytes='+str(len(raw))+' raw='+m['raw']+' SHA='+m['sha256']+'; not renderer or Player proof')
