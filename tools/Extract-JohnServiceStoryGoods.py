"""One-shot required719F2/6 three messages and referenced PAT only."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/ServiceStoryGoods');assert not out.exists()
owner=Path('Builds/PortEntryEvidence/ServiceCallbacks/information.bin').read_bytes()
assert len(owner)==757 and hashlib.sha256(owner).hexdigest()=='a7c3147b152b6ea10799c34fabd4eb5d83a7322c5d262c9fb76b93b1626c1daf'
assert owner[0x73b9-0x719f:0x73bc-0x719f]==bytes.fromhex('b89001')
records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for mid in (0xca,0xcb,0x190):
  f.seek(2*mid);ptr=f.read(2);assert len(ptr)==2;at=int.from_bytes(ptr,'big');f.seek(at);raw=bytearray()
  for _ in range(256):
   b=f.read(1);assert b
   if b==b'\0':break
   raw+=b
  else:raise ValueError('Required message exceeds256')
  assert raw;records.append(dict(id=mid,offset=at,raw=bytes(raw).hex()))
codes=sorted(set(c for r in records for c in codes_in(bytes.fromhex(r['raw']))))
bank=bytearray(b'S2SVGD01'+struct.pack('<H',len(records)))
for r in records:
 raw=bytes.fromhex(r['raw']);bank+=struct.pack('<HH',r['id'],len(raw))+raw
bank+=struct.pack('<H',len(codes));glyphs=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in codes:
  offset=font_offset(font_slot(code));f.seek(offset);raw=f.read(28);assert len(raw)==28
  bank+=struct.pack('<H',code)+raw;glyphs.append(dict(code=code,offset=offset,sha256=hashlib.sha256(raw).hexdigest()))
out.mkdir();(out/'story-goods.bytes').write_bytes(bank)
m=dict(messages=records,glyphs=glyphs,bytes=len(bank),bankSHA=hashlib.sha256(bank).hexdigest());(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n',encoding='utf-8')
print('PASS required719F2-6 threeMSG/'+str(len(codes))+'PAT/'+str(len(bank))+'B SHA='+m['bankSHA']+'; no MAIN read/original execution/saves/whole reads')
