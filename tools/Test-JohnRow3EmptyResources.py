"""Retained-only exact MSG26/27 and PAT bank validation; no original reads."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in
root=Path('Builds/PortEntryEvidence/Facility1Row3EmptyResources')
b=(root/'empty.bytes').read_bytes();m=json.loads((root/'manifest.json').read_text())
assert len(b)==698 and hashlib.sha256(b).hexdigest()==m['sha256']=='6d3645b8a4592d0c70e03198d27a29217b23a6d7c85500d65940b7813687c166'
assert b[:8]==b'S2R3EMP1' and struct.unpack_from('<H',b,8)[0]==2
at=10;codes=set()
for record,ident,offset,raw in zip(m['messages'],(0x26,0x27),(2797,2830),('9f71a3d295f394b394909371935981319490a49a9f88948498e9a09292a68134','95f399df965a92eea69c9c8592a88134')):
 i,n=struct.unpack_from('<HH',b,at);at+=4
 assert i==ident and b[at:at+n].hex()==record['raw']==raw
 assert record['pointerAt']==ident*2 and int(record['pointer'],16)==record['offset']==offset
 codes.update(codes_in(b[at:at+n]));at+=n
n=struct.unpack_from('<H',b,at)[0];at+=2
assert n==len(codes)==21
for code in sorted(codes):
 assert struct.unpack_from('<H',b,at)[0]==code;at+=30
assert at==len(b) and len(m['newPAT'])==6
print('PASS row3 MSG26/27 exact698B/hash/two bounded message pointers+raw bodies/21PAT codes/exact end; retained only, NOT business or Player')
