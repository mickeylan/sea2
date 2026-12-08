"""Only actual6978/682D/6898 referenced MESSAGE strings and PAT glyphs."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
R=Path('F:/test/DHH2');O=Path('Assets/StreamingAssets/OriginalCity')
def build():
 records=[]
 with (R/'MESSAGE.DAT').open('rb') as f:
  for ident in (0x30,0x31,0x8c,0x8e,0x8f,0x90,0x91):
   f.seek(ident*2);at=struct.unpack('>H',f.read(2))[0];f.seek(at);raw=bytearray()
   for _ in range(256):
    b=f.read(1)
    if not b:raise ValueError('EOF')
    if b==b'\0':break
    raw+=b
   else:raise ValueError('NoNUL256')
   records.append(dict(id=ident,offset=at,raw=bytes(raw)))
 # 7A28 AX0: optional682D MSG8D is NOT referenced on this caller.
 codes=set();out=bytearray(b'S2CHHIR1'+struct.pack('<H',len(records)))
 for r in records:codes.update(codes_in(r['raw']));out+=struct.pack('<HH',r['id'],len(r['raw']))+r['raw']
 out+=struct.pack('<H',len(codes))
 with (R/'1.PAT').open('rb') as f:
  for code in sorted(codes):
   f.seek(font_offset(font_slot(code)));g=f.read(28)
   if len(g)!=28:raise ValueError('PAT bounds')
   out+=struct.pack('<H',code)+g
 report=dict(bytes=len(out),sha256=hashlib.sha256(out).hexdigest(),glyphs=len(codes),records=[dict(r,raw=r['raw'].hex()) for r in records])
 (O/'john-port-chat-hiring.bytes').write_bytes(out)
 (O/'john-port-chat-hiring.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 print(json.dumps(report))
if __name__=='__main__':build()
