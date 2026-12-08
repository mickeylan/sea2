"""Bounded6270 ordinary greeting MSG29/2A/2B/89/8A and081C jobs0..6.
Reuses authenticated local country/NPC/PAT data; never executes originals.
"""
from pathlib import Path
import struct,json,hashlib
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/Facility1Row3GreetingResources');assert not out.exists(),'Reuse retained packet'
root=Path('Assets/StreamingAssets/OriginalCity');b=(root/'john-city-npc-remaining.bytes').read_bytes();assert hashlib.sha256(b).hexdigest()=='323f3faef9469ee0c859229b4c363f1ba6149e3f7bad4f9ef23da5b88220dbd5'
at=10
for _ in range(18):i,n=struct.unpack_from('<HH',b,at);at+=4+n
n=struct.unpack_from('<H',b,at)[0];at+=2;glyphs={}
for _ in range(n):c=struct.unpack_from('<H',b,at)[0];at+=2;glyphs[c]=b[at:at+28];at+=28
n=struct.unpack_from('<H',b,at)[0];at+=2;strings={}
for _ in range(n):p,n=struct.unpack_from('<HH',b,at);at+=4;strings[p]=b[at:at+n];at+=n
n=struct.unpack_from('<H',b,at)[0];at+=2;pointers={}
for _ in range(n):p,v=struct.unpack_from('<HH',b,at);at+=4;pointers[p]=v
assert at==len(b);countries=[strings[pointers[0x8de+2*i]]for i in range(6)]
# Reuse the newly retained paid51PAT as well.
b=(root/'john-row3-paid.bytes').read_bytes();assert hashlib.sha256(b).hexdigest()=='3b06ef5831f154a52ba2091189d2fb6b6ead85632c31dc6ec56022b75297d445';at=10
for _ in range(6):i,n=struct.unpack_from('<HH',b,at);at+=4+n
at+=2
for _ in range(5):n=struct.unpack_from('<H',b,at)[0];at+=2+n
n=struct.unpack_from('<H',b,at)[0];at+=2
for _ in range(n):c=struct.unpack_from('<H',b,at)[0];at+=2;g=b[at:at+28];at+=28;assert c not in glyphs or glyphs[c]==g;glyphs[c]=g
assert at==len(b)
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x3d350+0x81c);directory=f.read(14);assert len(directory)==14;jobs=[];newstrings=[]
 for p in struct.unpack('<7H',directory):
  if p not in strings:
   f.seek(0x3d350+p);raw=bytearray()
   for _ in range(64):
    c=f.read(1);assert c
    if c==b'\0':break
    raw+=c
   else:raise ValueError('job string exceeds64')
   strings[p]=bytes(raw);newstrings.append(p)
  jobs.append(strings[p])
ids=(0x29,0x2a,0x2b,0x89,0x8a);messages={};records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for i in ids:
  f.seek(2*i);ptr=f.read(2);assert len(ptr)==2;offset=int.from_bytes(ptr,'big');f.seek(offset);raw=bytearray()
  for _ in range(512):
   c=f.read(1);assert c
   if c==b'\0':break
   raw+=c
  else:raise ValueError('greeting message exceeds bound')
  messages[i]=bytes(raw);records.append(dict(id=i,pointerAt=2*i,pointer=ptr.hex(),offset=offset,raw=raw.hex()))
codes=set()
for raw in list(messages.values())+countries+jobs:codes.update(codes_in(raw))
missing=sorted(codes-glyphs.keys())
if missing:
 with Path('F:/test/DHH2/1.PAT').open('rb') as f:
  for c in missing:f.seek(font_offset(font_slot(c)));glyphs[c]=f.read(28);assert len(glyphs[c])==28
bank=bytearray(b'S2R3GRE1')+struct.pack('<H',5)
for i in ids:bank+=struct.pack('<HH',i,len(messages[i]))+messages[i]
for group in (countries,jobs):
 bank+=struct.pack('<H',len(group))
 for raw in group:bank+=struct.pack('<H',len(raw))+raw
bank+=struct.pack('<H',len(codes))
for c in sorted(codes):bank+=struct.pack('<H',c)+glyphs[c]
out.mkdir();(out/'greeting.bytes').write_bytes(bank)
(out/'manifest.json').write_text(json.dumps(dict(bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),messages=records,countries=[s.hex()for s in countries],jobs=[s.hex()for s in jobs],jobDirectoryAt='DS081C',jobDirectory=directory.hex(),newJobStrings=[hex(p)for p in newstrings],glyphs=len(codes),newPAT=missing),indent=2)+'\n')
print('PASS bounded6270 greeting',len(bank),'SHA',hashlib.sha256(bank).hexdigest(),'newPAT',len(missing),'newJobStrings',len(newstrings))
