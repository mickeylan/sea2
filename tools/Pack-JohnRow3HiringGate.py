"""Read only missing MSG8D and uncovered PAT for original6A94 AX1 gate."""
from pathlib import Path
import struct,hashlib,json
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/Facility1Row3HiringGate');assert not out.exists(),'Reuse retained packet'
b=Path('Assets/StreamingAssets/OriginalCity/john-port-chat-hiring.bytes').read_bytes();at=10
for _ in range(struct.unpack_from('<H',b,8)[0]):i,n=struct.unpack_from('<HH',b,at);at+=4+n
n=struct.unpack_from('<H',b,at)[0];at+=2;glyphs={}
for _ in range(n):c=struct.unpack_from('<H',b,at)[0];at+=2;glyphs[c]=b[at:at+28];at+=28
assert at==len(b)
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 f.seek(0x8d*2);ptr=f.read(2);assert len(ptr)==2;offset=int.from_bytes(ptr,'big');f.seek(offset);raw=bytearray()
 for _ in range(256):
  c=f.read(1);assert c
  if c==b'\0':break
  raw+=c
 else:raise ValueError('MSG8D body limit')
codes=codes_in(raw);missing=sorted(set(codes)-glyphs.keys())
if missing:
 with Path('F:/test/DHH2/1.PAT').open('rb') as f:
  for c in missing:f.seek(font_offset(font_slot(c)));glyphs[c]=f.read(28);assert len(glyphs[c])==28
bank=bytearray(b'S2R3HIR1')+struct.pack('<HH',0x8d,len(raw))+raw+struct.pack('<H',len(codes))
for c in sorted(codes):bank+=struct.pack('<H',c)+glyphs[c]
out.mkdir();(out/'gate.bytes').write_bytes(bank)
(out/'manifest.json').write_text(json.dumps(dict(bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),id=0x8d,pointerAt=0x11a,pointer=ptr.hex(),offset=offset,raw=raw.hex(),glyphs=len(codes),newPAT=missing),indent=2)+'\n')
print('PASS scoped MSG8D '+str(len(bank))+'B SHA='+hashlib.sha256(bank).hexdigest()+' newPAT='+str(len(missing))+'; readonly no original execution')
