"""Only7701's two label strings and two authenticated callback pointers."""
from pathlib import Path
import struct,json,hashlib
out=Path('Builds/PortEntryEvidence/Facility1Row5Dispatch');assert not out.exists()
at=0x3d350+0xaf72
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(at);b=f.read(22)
assert len(b)==22
labels=[b[:9],b[9:14]]
assert all(x[-1]==0 for x in labels)
pointers=[dict(segment=s,ip=i) for i,s in struct.iter_unpack('<HH',b[14:])]
out.mkdir();(out/'af72.bin').write_bytes(b)
r=dict(offset=at,bytes=22,sha256=hashlib.sha256(b).hexdigest(),labels=[x[:-1].hex() for x in labels],callbacks=pointers)
(out/'manifest.json').write_text(json.dumps(r,indent=2)+'\n');print(json.dumps(r))
