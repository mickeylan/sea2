"""Source67F7..6808 calls7399 entry5→DS:BD7E: required metadata only."""
from pathlib import Path
import json,struct,hashlib
out=Path('Builds/PortEntryEvidence/SleepRouteCountHeader');assert not out.exists();out.mkdir()
at=0x110+12*5
with Path('F:/test/DHH2/DATA1.LZW').open('rb') as f:f.seek(at);b=f.read(12)
assert len(b)==12;(out/'entry5.bin').write_bytes(b);a,n,p=struct.unpack('>III',b);(out/'manifest.json').write_text(json.dumps(dict(offset=at,bytes=12,sha256=hashlib.sha256(b).hexdigest(),compressed=a,decoded=n,payloadOffset=p),indent=2)+'\n');print('PASS required route metadataentry5 compressed='+str(a)+'/decoded='+str(n)+'/offset='+str(p)+'; payload NOT read')
