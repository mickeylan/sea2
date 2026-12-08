"""Only source7701 DATA1 entry9. Reuse retained LS11 dictionary, no broad archive."""
from pathlib import Path
import struct,json,hashlib,importlib.util
out=Path('Builds/PortEntryEvidence/Facility1Row5Data');assert not out.exists()
with Path('F:/test/DHH2/DATA1.LZW').open('rb') as f:
 f.seek(272+9*12);header=f.read(12);assert len(header)==12
 n,size,at=struct.unpack('>III',header);assert 0<n<65536 and size==0x15c0 and at>272
 f.seek(at);payload=f.read(n);assert len(payload)==n
s=importlib.util.spec_from_file_location('codec','tools/Export-OriginalPorts.py');m=importlib.util.module_from_spec(s);s.loader.exec_module(m)
b=m.decode(payload,size,Path('Builds/PortEntryEvidence/SleepRouteHeader/dictionary.bin').read_bytes());assert len(b)==size
out.mkdir();(out/'entry9-header.bin').write_bytes(header);(out/'entry9-compressed.bin').write_bytes(payload);(out/'entry9.bin').write_bytes(b)
r=dict(entry=9,offset=at,compressed=n,decoded=size,compressedSha256=hashlib.sha256(payload).hexdigest(),decodedSha256=hashlib.sha256(b).hexdigest());(out/'manifest.json').write_text(json.dumps(r,indent=2)+'\n');print(json.dumps(r))
