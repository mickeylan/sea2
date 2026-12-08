"""Bounded actual6710 ordinary port0 information refs, no other resources."""
from pathlib import Path
import struct,hashlib,json
from Facility1Resources import codes_in,font_slot,font_offset
R=Path('F:/test/DHH2');O=Path('Assets/StreamingAssets/OriginalCity')
def bounded(f,at):
 f.seek(at);b=bytearray()
 for _ in range(256):
  c=f.read(1)
  if not c:raise ValueError('EOF')
  if c==b'\0':return bytes(b)
  b+=c
 raise ValueError('NUL beyond256')
def build():
 records=[]
 with (R/'MESSAGE.DAT').open('rb') as f:
  for ident in (0x2f,0x23a,0x23b):
   f.seek(2*ident);at=struct.unpack('>H',f.read(2))[0];records.append((0,ident,at,bounded(f,at)))
 # Sourceinitial port0 destination is clamp(0+rand8,99)-min(rand4,dest), hence0..7.
 # Only first sourceactive matching actor surnames from retained initial template.
 b=Path('Builds/PortEntryEvidence/init-DS-template.bin').read_bytes()
 assert hashlib.sha256(b).hexdigest()=='2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c'
 ds=bytearray(65536);ds[0xca4:0xca4+len(b)]=b
 actors=sorted({a for p in range(8) for a in [next((a for a in range(120) if ds[0x12b6+50*a+45]==p and ds[0x12b6+50*a+49]&32),None)] if a is not None})
 with (R/'MAIN.EXE').open('rb') as f:
  for port in range(8):
   at=0x3d350+0x5f54+22*port+4;records.append((1,port,at,bounded(f,at)))
  for actor in actors:
   at=0x3d350+0x12b6+50*actor+13;records.append((2,actor,at,bounded(f,at)))
  assert ds[0x6a80+36]==0
  f.seek(0x3d350+0x7a2);pointer=struct.unpack('<H',f.read(2))[0]
  records.append((3,0,0x3d350+pointer,bounded(f,0x3d350+pointer)))
 codes=set();out=bytearray(b'S2CHINF1'+struct.pack('<H',len(records)))
 for kind,ident,at,raw in records:
  codes.update(codes_in(raw));out+=struct.pack('<BHH',kind,ident,len(raw))+raw
 out+=struct.pack('<H',len(codes))
 with (R/'1.PAT').open('rb') as f:
  for code in sorted(codes):
   f.seek(font_offset(font_slot(code)));g=f.read(28)
   assert len(g)==28
   out+=struct.pack('<H',code)+g
 sha=hashlib.sha256(out).hexdigest()
 (O/'john-port-chat-information.bytes').write_bytes(out)
 report=dict(bytes=len(out),sha256=sha,glyphs=len(codes),actors=actors,records=[dict(kind=k,id=i,offset=a,raw=b.hex()) for k,i,a,b in records])
 (O/'john-port-chat-information.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 print(json.dumps(report))
if __name__=='__main__':build()
