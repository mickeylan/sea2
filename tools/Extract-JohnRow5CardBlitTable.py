from pathlib import Path
import json,hashlib
out=Path('Builds/PortEntryEvidence/Facility1Row5CardBlitTable');assert not out.exists()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(0x5200+0x29d);data=f.read(10)
assert len(data)==10
out.mkdir();(out/'029d.bin').write_bytes(data)
m=dict(segment=0,ip=0x29d,bytes=10,offset=0x5200+0x29d,sha256=hashlib.sha256(data).hexdigest(),targets=[int.from_bytes(data[i:i+2],'little') for i in range(0,10,2)]);(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n');print(m)
