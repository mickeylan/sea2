"""Bounded MENU0/1FD9:9032..9511 referenced MESSAGE/PAT resources only.
No MES/KAO/TRANSIT/save access or original execution. DE6=1 owner slice.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
ROOT=Path('F:/test/DHH2');OUT=Path('Assets/StreamingAssets/OriginalCity')
IDS=tuple(range(0x64,0x79))+(0x95,0xa4)
def bounded(f,at):
 f.seek(at);out=bytearray()
 for _ in range(256):
  b=f.read(1)
  if not b:raise ValueError('Referenced string EOF')
  if b==b'\0':return bytes(out)
  out+=b
 raise ValueError('No NUL in permitted256')
def build():
 records=[]
 with (ROOT/'MESSAGE.DAT').open('rb') as f:
  for ident in IDS:
   f.seek(2*ident);p=f.read(2)
   if len(p)!=2:raise ValueError('Pointer bounds')
   at=struct.unpack('>H',p)[0];records.append(dict(kind=0,id=ident,offset=at,raw=bounded(f,at)))
 with (ROOT/'MENU.DAT').open('rb') as f:
  p=f.read(4)
  if len(p)!=4:raise ValueError('MENU0 pointers')
  start,end=struct.unpack('>HH',p)
  if not 2<end-start<256:raise ValueError('MENU0 extent')
  f.seek(start);raw=f.read(end-start)
  if raw[-1]!=0 or len(raw[2:].split(b'\0')[:-1])!=4:raise ValueError('MENU0 four rows')
  records.append(dict(kind=1,id=0,offset=start,raw=raw))
 data=bytearray(b'S2SLT8R1'+struct.pack('<H',len(records)));codes=set()
 for r in records:
  codes.update(codes_in(r['raw'][2:] if r['kind']==1 else r['raw']))
  data+=struct.pack('<BHH',r['kind'],r['id'],len(r['raw']))+r['raw']
 # Only referenced 28-byte glyphs, no whole-font export.
 with (ROOT/'1.PAT').open('rb') as f:
  data+=struct.pack('<H',len(codes))
  for code in sorted(codes):
   f.seek(font_offset(font_slot(code)));g=f.read(28)
   if len(g)!=28:raise ValueError('Referenced PAT bounds')
   data+=struct.pack('<H',code)+g
 report=dict(bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),glyphs=len(codes),records=[dict(r,raw=r['raw'].hex()) for r in records])
 (OUT/'john-slot8-resources.bytes').write_bytes(data)
 (OUT/'john-slot8-resources.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 print(json.dumps(report))
if __name__=='__main__':build()
