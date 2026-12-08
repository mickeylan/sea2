"""Source7701 labels+GRAPH1B+entry9; two callback entry/decline messages only."""
from pathlib import Path
import struct,json,hashlib
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/Facility1Row5Resources');assert not out.exists()
d=json.loads(Path('Builds/PortEntryEvidence/Facility1Row5Dispatch/manifest.json').read_text());labels=[bytes.fromhex(x) for x in d['labels']]
records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for ident in (0x3d3,0x3e9,0x3f2):
  f.seek(ident*2);p=f.read(2);assert len(p)==2;at=int.from_bytes(p,'big');f.seek(at);raw=bytearray()
  for _ in range(256):
   c=f.read(1);assert c
   if c==b'\0':break
   raw+=c
  else:raise ValueError('Unbounded message')
  records.append(dict(id=ident,offset=at,raw=bytes(raw)))
codes=set()
for raw in labels+[r['raw'] for r in records]:codes.update(codes_in(raw))
# Local PAT may already cover these; reuse all local authenticated resource manifests' binary formats only when parsed below.
glyphs={}
for name in ('john-port-chat.bytes','john-crew-resources.bytes','john-drink-resources.bytes'):
 p=Path('Assets/StreamingAssets/OriginalCity')/name
 if not p.exists():continue
 b=p.read_bytes();n=struct.unpack_from('<H',b,8)[0];at=10
 for _ in range(n):k,i,size=struct.unpack_from('<BHH',b,at);at+=5+size
 n=struct.unpack_from('<H',b,at)[0];at+=2
 for _ in range(n):code=struct.unpack_from('<H',b,at)[0];at+=2;glyphs[code]=b[at:at+28];at+=28
 assert at==len(b)
missing=sorted(codes-glyphs.keys())
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in missing:
  f.seek(font_offset(font_slot(code)));raw=f.read(28);assert len(raw)==28;glyphs[code]=raw
b=bytearray(b'S2ROW5R1')
for raw in labels:b+=struct.pack('<H',len(raw))+raw
b+=struct.pack('<H',len(records))
for r in records:b+=struct.pack('<HH',r['id'],len(r['raw']))+r['raw']
b+=struct.pack('<H',len(codes))
for code in sorted(codes):b+=struct.pack('<H',code)+glyphs[code]
pic=Path('Builds/PortEntryEvidence/Facility1Row5Picture/indices.bin').read_bytes();data=Path('Builds/PortEntryEvidence/Facility1Row5Data/entry9.bin').read_bytes();assert len(pic)==256000 and len(data)==5568
b+=pic+data
out.mkdir();(out/'row5.bytes').write_bytes(b);r=dict(bytes=len(b),sha256=hashlib.sha256(b).hexdigest(),glyphs=len(codes),newPAT=missing,records=[dict(r,raw=r['raw'].hex()) for r in records]);(out/'manifest.json').write_text(json.dumps(r,indent=2)+'\n');print(json.dumps(r))
