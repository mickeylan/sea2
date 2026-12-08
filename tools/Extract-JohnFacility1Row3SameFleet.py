"""Only three6270 same-fleet messages and missing referenced PAT; names from retained DS."""
from pathlib import Path
import struct,json,hashlib
from Facility1Resources import codes_in,font_slot,font_offset
ROOT=Path('F:/test/DHH2');OUT=Path('Builds/PortEntryEvidence/Facility1Row3SameFleet')
def local_bank(path):
 b=Path(path).read_bytes(); n=struct.unpack_from('<H',b,8)[0]; at=10
 for _ in range(n):
  k,i,size=struct.unpack_from('<BHH',b,at);at+=5+size
 count=struct.unpack_from('<H',b,at)[0];at+=2
 g={}
 for _ in range(count):
  code=struct.unpack_from('<H',b,at)[0];at+=2;g[code]=b[at:at+28];at+=28
 assert at==len(b);return g
assert not OUT.exists()
glyphs={}
for f in ('john-port-chat.bytes','john-crew-resources.bytes','john-drink-resources.bytes'):
 p=Path('Assets/StreamingAssets/OriginalCity')/f
 if p.exists():glyphs.update(local_bank(p))
records=[]
with (ROOT/'MESSAGE.DAT').open('rb') as f:
 for ident in (0x86,0x87,0x88):
  f.seek(2*ident);at=int.from_bytes(f.read(2),'big');f.seek(at);raw=bytearray()
  for _ in range(256):
   c=f.read(1);assert c
   if c==b'\0':break
   raw+=c
  else:raise ValueError('Unbounded message')
  records.append(dict(id=ident,offset=at,raw=bytes(raw)))
t=Path('Builds/PortEntryEvidence/init-DS-template.bin').read_bytes();actor=0x12b6+50*69-0xca4
names=[t[actor+f:actor+f+13].split(b'\0')[0] for f in (0,13)]
chat=json.loads(Path('Assets/StreamingAssets/OriginalCity/john-port-chat.json').read_text())
source=[bytes.fromhex(r['raw']) for r in chat['records'] if r['kind'] in (1,5)]
codes=set()
for raw in names+source+[r['raw'] for r in records]:codes.update(codes_in(raw))
missing=sorted(codes-glyphs.keys())
with (ROOT/'1.PAT').open('rb') as f:
 for code in missing:
  f.seek(font_offset(font_slot(code)));g=f.read(28);assert len(g)==28;glyphs[code]=g
b=bytearray(b'S2ROW3F1'+struct.pack('<H',3))
for r in records:b+=struct.pack('<HH',r['id'],len(r['raw']))+r['raw']
b+=struct.pack('<H',len(codes))
for code in sorted(codes):b+=struct.pack('<H',code)+glyphs[code]
OUT.mkdir();(OUT/'samefleet.bytes').write_bytes(b)
report=dict(bytes=len(b),sha256=hashlib.sha256(b).hexdigest(),glyphs=len(codes),newPAT=missing,names=[n.hex() for n in names],records=[dict(r,raw=r['raw'].hex()) for r in records])
(OUT/'manifest.json').write_text(json.dumps(report,indent=2)+'\n');print(json.dumps(report))
