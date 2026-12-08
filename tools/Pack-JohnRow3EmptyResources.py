"""Read only MSG26/27 pointer/body and missing PAT; never execute originals."""
from pathlib import Path
import struct,json,hashlib
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/Facility1Row3EmptyResources')
assert not out.exists(),'Reuse retained packet; do not reread originals'
base=Path('Assets/StreamingAssets/OriginalCity');glyphs={}
for name in ('john-port-chat.bytes','john-crew-resources.bytes','john-drink-resources.bytes'):
 b=(base/name).read_bytes();at=10
 for _ in range(struct.unpack_from('<H',b,8)[0]):
  k,i,n=struct.unpack_from('<BHH',b,at);at+=5+n
 count=struct.unpack_from('<H',b,at)[0];at+=2
 for _ in range(count):
  code=struct.unpack_from('<H',b,at)[0];at+=2;glyphs[code]=b[at:at+28];at+=28
 assert at==len(b)
records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for ident in (0x26,0x27):
  f.seek(ident*2);pointer=f.read(2);assert len(pointer)==2
  offset=int.from_bytes(pointer,'big');f.seek(offset);raw=bytearray()
  for _ in range(256):
   ch=f.read(1);assert ch
   if ch==b'\0':break
   raw+=ch
  else:raise ValueError('Unbounded row3 message')
  records.append((ident,pointer,offset,bytes(raw)))
codes=set()
for _,_,_,raw in records:codes.update(codes_in(raw))
missing=sorted(codes-glyphs.keys())
if missing:
 with Path('F:/test/DHH2/1.PAT').open('rb') as f:
  for code in missing:
   f.seek(font_offset(font_slot(code)));glyphs[code]=f.read(28);assert len(glyphs[code])==28
bank=bytearray(b'S2R3EMP1')+struct.pack('<H',2)
for ident,_,_,raw in records:bank+=struct.pack('<HH',ident,len(raw))+raw
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):bank+=struct.pack('<H',code)+glyphs[code]
out.mkdir();(out/'empty.bytes').write_bytes(bank)
manifest=dict(bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),messages=[dict(id=i,pointerAt=2*i,pointer=ptr.hex(),offset=o,raw=r.hex()) for i,ptr,o,r in records],glyphs=len(codes),newPAT=missing)
(out/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
print('PASS bounded MSG26/27 '+str(len(bank))+'B SHA='+manifest['sha256']+' glyphs='+str(len(codes))+' newPAT='+str(len(missing))+'; no original execution')
