"""Bounded readonly65AB MSG/PAT and fifth08F6 skill pointer. Never execute originals.
Output-absent guard: reuse retained resources after the first successful extraction.
"""
from pathlib import Path
import struct,hashlib,json
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/Facility1Row3PaidResources');assert not out.exists(),'Reuse retained packet'
root=Path('Assets/StreamingAssets/OriginalCity')
b=(root/'john-city-npc-remaining.bytes').read_bytes();assert hashlib.sha256(b).hexdigest()=='323f3faef9469ee0c859229b4c363f1ba6149e3f7bad4f9ef23da5b88220dbd5'
at=10
for _ in range(18):i,n=struct.unpack_from('<HH',b,at);at+=4+n
n=struct.unpack_from('<H',b,at)[0];at+=2;glyphs={}
for _ in range(n):c=struct.unpack_from('<H',b,at)[0];at+=2;glyphs[c]=b[at:at+28];at+=28
n=struct.unpack_from('<H',b,at)[0];at+=2;strings={}
for _ in range(n):p,n=struct.unpack_from('<HH',b,at);at+=4;strings[p]=b[at:at+n];at+=n
n=struct.unpack_from('<H',b,at)[0];at+=2;pointers={}
for _ in range(n):p,v=struct.unpack_from('<HH',b,at);at+=4;pointers[p]=v
assert at==len(b)
for name,sha in [('john-port-chat.bytes','5f9f630dde89815043e540cb4efff98e41fb29cd8f4294c183f546566509e806')]:
 b=(root/name).read_bytes();assert hashlib.sha256(b).hexdigest()==sha;at=10
 for _ in range(struct.unpack_from('<H',b,8)[0]):k,i,n=struct.unpack_from('<BHH',b,at);at+=5+n
 n=struct.unpack_from('<H',b,at)[0];at+=2
 for _ in range(n):c=struct.unpack_from('<H',b,at)[0];at+=2;g=b[at:at+28];at+=28;assert c not in glyphs or glyphs[c]==g;glyphs[c]=g
 assert at==len(b)
# First four08F6 entries are already in the authenticated local NPC packet.
skills=[strings[pointers[0x8f6+2*i]] for i in range(4)]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x3d350+0x8fe);pointer=f.read(2);assert len(pointer)==2;p=int.from_bytes(pointer,'little')
 if p in strings:skill5=strings[p];newskill=False
 else:
  f.seek(0x3d350+p);skill5=bytearray()
  for _ in range(64):
   c=f.read(1);assert c
   if c==b'\0':break
   skill5+=c
  else:raise ValueError('Fifth skill string exceeds bound')
  newskill=True
skills.append(bytes(skill5));ids=(0x2c,0x2d,0x2e,0x4c,0x8b,0x35d);messages={};records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for i in ids:
  f.seek(2*i);ptr=f.read(2);assert len(ptr)==2;offset=int.from_bytes(ptr,'big');f.seek(offset);raw=bytearray()
  for _ in range(512):
   c=f.read(1);assert c
   if c==b'\0':break
   raw+=c
  else:raise ValueError('65AB message exceeds bound')
  messages[i]=bytes(raw);records.append(dict(id=i,pointerAt=2*i,pointer=ptr.hex(),offset=offset,raw=raw.hex()))
codes=set()
for raw in list(messages.values())+skills:codes.update(codes_in(raw))
missing=sorted(codes-glyphs.keys())
if missing:
 with Path('F:/test/DHH2/1.PAT').open('rb') as f:
  for c in missing:f.seek(font_offset(font_slot(c)));glyphs[c]=f.read(28);assert len(glyphs[c])==28
bank=bytearray(b'S2R3PAY1')+struct.pack('<H',len(ids))
for i in ids:bank+=struct.pack('<HH',i,len(messages[i]))+messages[i]
bank+=struct.pack('<H',5)
for raw in skills:bank+=struct.pack('<H',len(raw))+raw
bank+=struct.pack('<H',len(codes))
for c in sorted(codes):bank+=struct.pack('<H',c)+glyphs[c]
assert all(skills) and all(messages.values());out.mkdir();(out/'paid.bytes').write_bytes(bank)
(out/'manifest.json').write_text(json.dumps(dict(bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),messages=records,skillPointers=[hex(pointers[0x8f6+2*i])for i in range(4)]+[hex(p)],fifthPointerAt='DS08FE',fifthPointer=pointer.hex(),fifthStringNew=newskill,skills=[s.hex()for s in skills],glyphs=len(codes),newPAT=missing),indent=2)+'\n')
print('PASS bounded65AB packet',len(bank),'SHA',hashlib.sha256(bank).hexdigest(),'newPAT',len(missing),'fifthSkillNew',newskill)
