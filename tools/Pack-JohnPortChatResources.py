"""Only MENU4 chat8E73/8CEB and TABLE86 referenced text prerequisites.
Bounded source strings max256/NUL; no KAO, MES, TRANSIT, saves or execution.
Actor85/96 name fields are the two previously evidenced initial port candidates,
not a blanket actor/name table exporter.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
ROOT=Path('F:/test/DHH2');OUT=Path('Assets/StreamingAssets/OriginalCity')
IDS=(0x43,0x44,0x45,0x46,0x47,0x48,0x49,0x4a,0x4b,0x35b,0x35c)
def bounded(f,at):
 f.seek(at);b=bytearray()
 for _ in range(256):
  c=f.read(1)
  if not c:raise ValueError('Referenced text EOF')
  if c==b'\0':return bytes(b)
  b+=c
 raise ValueError('NUL outside permitted256')
def build():
 records=[]
 with (ROOT/'MESSAGE.DAT').open('rb') as f:
  for ident in IDS:
   f.seek(2*ident);p=f.read(2)
   if len(p)!=2:raise ValueError('Message pointerbounds')
   at=struct.unpack('>H',p)[0];records.append(dict(kind=0,id=ident,offset=at,raw=bounded(f,at)))
 with (ROOT/'MAIN.EXE').open('rb') as f:
  records.append(dict(kind=1,id=0xa1a6,offset=0x3d350+0xa1a6,raw=bounded(f,0x3d350+0xa1a6)))
  for actor in (85,96):
   for field in (0,0xd):
    at=0x3d350+0x12b6+50*actor+field
    raw=bounded(f,at)
    if len(raw)>12 or len(raw)%2:raise ValueError('Actually referenced namefield bounds')
    records.append(dict(kind=3 if field==0 else 4,id=actor,offset=at,raw=raw))
 with (ROOT/'MENU.DAT').open('rb') as f:
  for ident in (2,3,0x2f):
   f.seek(2*ident);p=f.read(4)
   if len(p)!=4:raise ValueError('MENU pointerbounds')
   start,end=struct.unpack('>HH',p)
   if not 2<end-start<256:raise ValueError('MENU bounds')
   f.seek(start);raw=f.read(end-start)
   if raw[-1]!=0:raise ValueError('MENU terminal')
   if ident==0x2f:
    rows=raw[2:].split(b'\0')[:-1]
    if len(rows)<=6:raise ValueError('MENU2F TABLE title6')
    records.append(dict(kind=5,id=6,offset=start+2+sum(len(x)+1 for x in rows[:6]),raw=rows[6]))
   else:records.append(dict(kind=2,id=ident,offset=start,raw=raw))
 data=bytearray(b'S2PCHAT1'+struct.pack('<H',len(records)));codes=set()
 for r in records:
  codes.update(codes_in(r['raw'][2:] if r['kind']==2 else r['raw']))
  data+=struct.pack('<BHH',r['kind'],r['id'],len(r['raw']))+r['raw']
 pat=(ROOT/'1.PAT').read_bytes()
 if hashlib.sha256(pat).hexdigest()!='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c':raise ValueError('PAT identity')
 data+=struct.pack('<H',len(codes))
 for code in sorted(codes):
  at=font_offset(font_slot(code));g=pat[at:at+28]
  if len(g)!=28:raise ValueError('PATbounds')
  data+=struct.pack('<H',code)+g
 report=dict(bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),glyphs=len(codes),records=[dict(r,raw=r['raw'].hex()) for r in records])
 (OUT/'john-port-chat.bytes').write_bytes(data)
 (OUT/'john-port-chat.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 print(json.dumps(report))
if __name__=='__main__':build()
