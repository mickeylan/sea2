"""Required row4 fragments only: 0000:7EAC..7F06 and MESSAGE138/PAT.
Read-only originals; never execute originals or access saves. Preserve prior files.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/ServicePresentation');assert not out.exists()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+0x7eac);owner=f.read(0x7f06-0x7eac);assert len(owner)==90
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 f.seek(2*0x138);pointer=f.read(2);assert len(pointer)==2
 at=int.from_bytes(pointer,'big');f.seek(at);raw=bytearray()
 for _ in range(256):
  b=f.read(1);assert b
  if b==b'\0':break
  raw+=b
 else:raise ValueError('Required bounded message138')
codes=sorted(set(codes_in(bytes(raw))));bank=bytearray(b'S2SVMSG1'+struct.pack('<HH',0x138,len(raw))+raw+struct.pack('<H',len(codes)));glyphs=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in codes:
  offset=font_offset(font_slot(code));f.seek(offset);g=f.read(28);assert len(g)==28
  bank+=struct.pack('<H',code)+g;glyphs.append(dict(code=code,offset=offset,sha256=hashlib.sha256(g).hexdigest()))
out.mkdir();(out/'record7eac.bin').write_bytes(owner);(out/'message138.bytes').write_bytes(bank)
m=dict(ownerStart=0x7eac,ownerBytes=len(owner),ownerSHA=hashlib.sha256(owner).hexdigest(),message=dict(id=0x138,offset=at,raw=bytes(raw).hex()),glyphs=glyphs,bankSHA=hashlib.sha256(bank).hexdigest())
(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n')
print('PASS required row4 7EAC90B SHA='+m['ownerSHA']+'/MSG138/'+str(len(codes))+'PAT SHA='+m['bankSHA']+'; no execution/save/unrelated whole bank')
