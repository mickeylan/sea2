"""Only reachable blackjack text/85B DS formats/missing24B bet-limit helper; read originals never execute."""
from pathlib import Path
import struct,json,hashlib,subprocess
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/Facility1Row5BlackjackResources');assert not out.exists(), 'Reuse retained packet'
records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for ident in (*range(0x3bf,0x3d3),*range(0x3d4,0x3d8),0x3e3):
  f.seek(ident*2);p=f.read(2);assert len(p)==2;at=int.from_bytes(p,'big');f.seek(at);raw=bytearray()
  for _ in range(256):
   ch=f.read(1);assert ch
   if ch==b'\0':break
   raw+=ch
  else:raise ValueError('Unbounded message')
  records.append((ident,at,bytes(raw)))
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x3d350+0xb4f6);formats=f.read(0xb54b-0xb4f6);assert len(formats)==85
 f.seek(0x5200+16*0x2e09+0xe);cap=f.read(24);assert len(cap)==24
codes=set()
for raw in [formats]+[r[2] for r in records]:codes.update(codes_in(raw))
glyphs={}
for name in ('john-port-chat.bytes','john-crew-resources.bytes','john-drink-resources.bytes'):
 b=(Path('Assets/StreamingAssets/OriginalCity')/name).read_bytes();n=struct.unpack_from('<H',b,8)[0];at=10
 for _ in range(n):k,i,size=struct.unpack_from('<BHH',b,at);at+=5+size
 n=struct.unpack_from('<H',b,at)[0];at+=2
 for _ in range(n):code=struct.unpack_from('<H',b,at)[0];at+=2;glyphs[code]=b[at:at+28];at+=28
 assert at==len(b)
missing=sorted(codes-glyphs.keys())
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in missing:f.seek(font_offset(font_slot(code)));glyphs[code]=f.read(28);assert len(glyphs[code])==28
b=bytearray(b'S2BJTXT1')+struct.pack('<H',len(records))
for ident,at,raw in records:b+=struct.pack('<HH',ident,len(raw))+raw
b+=formats+struct.pack('<H',len(codes))
for code in sorted(codes):b+=struct.pack('<H',code)+glyphs[code]
out.mkdir();(out/'blackjack.bytes').write_bytes(b);(out/'000e.bin').write_bytes(cap)
(out/'000e.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0xe',str(out/'000e.bin')]))
m=dict(bytes=len(b),sha256=hashlib.sha256(b).hexdigest(),formatsAt=0xb4f6,formatsHex=formats.hex(),capSha=hashlib.sha256(cap).hexdigest(),newPAT=missing,glyphs=len(codes),messages=[dict(id=i,offset=a,raw=r.hex()) for i,a,r in records]);(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n');print(json.dumps(m))
