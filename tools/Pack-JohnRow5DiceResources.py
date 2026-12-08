"""Bounded read-only missing dice text/formats/PAT, reuse all existing scoped bytes."""
from pathlib import Path
import struct,json,hashlib
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceResources');assert not out.exists(),'Reuse retained packet'
base=Path('Assets/StreamingAssets/OriginalCity')
bj=(base/'john-row5-blackjack.bytes').read_bytes();at=10;messages={};glyphs={}
for _ in range(struct.unpack_from('<H',bj,8)[0]):
 ident,size=struct.unpack_from('<HH',bj,at);at+=4;messages[ident]=bj[at:at+size];at+=size
bj_formats=bj[at:at+85];at+=85;n=struct.unpack_from('<H',bj,at)[0];at+=2
for _ in range(n):
 code=struct.unpack_from('<H',bj,at)[0];at+=2;glyphs[code]=bj[at:at+28];at+=28
assert at==len(bj)
# Reuse existing initial3E9 message and PAT rather than reread.
initial=(base/'john-row5-resources.bytes').read_bytes()
# Locate original initial resources through its retained raw manifest.
m=json.loads(Path('Builds/PortEntryEvidence/Facility1Row5Resources/manifest.json').read_text())
records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for ident in range(0x3d8,0x3f2):
  if ident==0x3e3:continue
  if ident==0x3e9:continue
  f.seek(ident*2);ptr=f.read(2);assert len(ptr)==2;offset=int.from_bytes(ptr,'big');f.seek(offset);raw=bytearray()
  for _ in range(256):
   ch=f.read(1);assert ch
   if ch==b'\0':break
   raw+=ch
  else:raise ValueError('Unbounded dice message')
  records.append((ident,offset,bytes(raw)));messages[ident]=bytes(raw)
prefix=Path('Builds/PortEntryEvidence/Facility1Row5DeclineDependencies/b54b.bin').read_bytes()
start=0xb54b+len(prefix);end=0xb5db
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x3d350+start);tail=f.read(end-start);assert len(tail)==end-start
formats=bj_formats[0xb548-0xb4f6:]+prefix+tail
assert len(formats)==end-0xb548
pointers=[0xb548,0xb54b,0xb552,0xb557,0xb566,0xb56b,0xb570,0xb5a8,0xb5c6,0xb5cb,0xb5d0,0xb5d5]
labels=list(struct.unpack_from('<7H',formats,0xb5b8-0xb548));pointers+=labels
strings={}
for p in pointers:
 at=p-0xb548;assert 0<=at<len(formats);stop=formats.index(0,at);strings[p]=formats[at:stop]
needed=[0x3bf,0x3c0,0x3c2,0x3e3]+[i for i in range(0x3d8,0x3f2) if i!=0x3e9 and i!=0x3e3]
codes=set()
for raw in [messages[i] for i in needed]+list(strings.values()):codes.update(codes_in(raw))
for name in ('john-port-chat.bytes','john-crew-resources.bytes','john-drink-resources.bytes'):
 b=(base/name).read_bytes();at=10
 for _ in range(struct.unpack_from('<H',b,8)[0]):k,i,size=struct.unpack_from('<BHH',b,at);at+=5+size
 n=struct.unpack_from('<H',b,at)[0];at+=2
 for _ in range(n):code=struct.unpack_from('<H',b,at)[0];at+=2;glyphs[code]=b[at:at+28];at+=28
 assert at==len(b)
missing=sorted(codes-glyphs.keys())
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in missing:f.seek(font_offset(font_slot(code)));glyphs[code]=f.read(28);assert len(glyphs[code])==28
b=bytearray(b'S2DICET1')+struct.pack('<H',len(needed))
for ident in needed:b+=struct.pack('<HH',ident,len(messages[ident]))+messages[ident]
b+=struct.pack('<H',len(formats))+formats+struct.pack('<H',len(codes))
for code in sorted(codes):b+=struct.pack('<H',code)+glyphs[code]
out.mkdir();(out/'dice.bytes').write_bytes(b)
manifest=dict(bytes=len(b),sha256=hashlib.sha256(b).hexdigest(),messages=[dict(id=i,raw=messages[i].hex()) for i in needed],newMessageReads=[dict(id=i,offset=o,bytes=len(r)) for i,o,r in records],formatsAt=0xb548,formatsHex=formats.hex(),newDSStart=start,newDSBytes=len(tail),labels=labels,strings={str(p):v.hex() for p,v in strings.items()},glyphs=len(codes),newPAT=missing)
(out/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
print('PASS bounded dice resources '+str(len(b))+'B SHA='+manifest['sha256']+' messages='+str(len(needed))+' glyphs='+str(len(codes))+' newPAT='+str(len(missing))+'; no original execution or round certification')
