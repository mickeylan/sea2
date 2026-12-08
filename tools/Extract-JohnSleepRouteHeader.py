"""Source6819..6827 loads DATA1.LZW entry4 into C96 route owner, metadata only."""
from pathlib import Path
import hashlib,json,struct
out=Path('Builds/PortEntryEvidence/SleepRouteHeader');assert not out.exists();out.mkdir();reads=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(0x3d350+0x9e4);name=f.read(12)
assert name==b'C:DATA1.LZW\0'
with Path('F:/test/DHH2/DATA1.LZW').open('rb') as f:
 for n,at,size in [('signature',0,16),('dictionary',16,256),('entry4',272+4*12,12)]:
  f.seek(at);b=f.read(size);assert len(b)==size;(out/(n+'.bin')).write_bytes(b);reads.append(dict(offset=at,bytes=size,sha256=hashlib.sha256(b).hexdigest()))
assert (out/'signature.bin').read_bytes()==b'LS11'+bytes(12)
a,b,c=struct.unpack('>III',(out/'entry4.bin').read_bytes());(out/'manifest.json').write_text(json.dumps(dict(reads=reads,compressed=a,decoded=b,offset=c,source='0000:6819..6827/2E09:7218..722C entry4'),indent=2)+'\n');print('PASS required DATA1 entry4 metadata compressed='+str(a)+'/decoded='+str(b)+'/offset='+str(c)+'; NO payload read or save access')
