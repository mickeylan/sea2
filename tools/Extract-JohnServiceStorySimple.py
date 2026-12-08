"""One-shot required MSG24A/24B/24D and referenced PAT only; originals read-only.
Authenticates retained complete719F owner; never executes originals or reads saves.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/ServiceStorySimple');assert not out.exists()
owner=Path('Builds/PortEntryEvidence/ServiceCallbacks/information.bin').read_bytes()
assert len(owner)==757 and hashlib.sha256(owner).hexdigest()=='a7c3147b152b6ea10799c34fabd4eb5d83a7322c5d262c9fb76b93b1626c1daf'
# Main-reviewed simple paths: WORD D74 9/10/5 =>24A/24B/24D, 7FFC/490B/RETF.
assert owner[0x71c4-0x719f:0x71c7-0x719f]==bytes.fromhex('b84a02')
assert owner[0x71dd-0x719f:0x71e2-0x719f]==bytes.fromhex('b84b02ebe5')
assert owner[0x7273-0x719f:0x7280-0x719f]==bytes.fromhex('b84d02e94eff833e740d0574f3')
records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for mid in (0x24a,0x24b,0x24d):
  f.seek(2*mid);pointer=f.read(2);assert len(pointer)==2
  at=int.from_bytes(pointer,'big');f.seek(at);raw=bytearray()
  for _ in range(256):
   b=f.read(1);assert b
   if b==b'\0':break
   raw+=b
  else:raise ValueError('Required message exceeds bounded256')
  assert raw and 37 not in raw,'Unexpected formatting; do not guess arguments'
  records.append(dict(id=mid,offset=at,raw=bytes(raw).hex()))
codes=sorted(set(c for r in records for c in codes_in(bytes.fromhex(r['raw']))))
bank=bytearray(b'S2SVST01'+struct.pack('<H',len(records)))
for r in records:
 raw=bytes.fromhex(r['raw']);bank+=struct.pack('<HH',r['id'],len(raw))+raw
bank+=struct.pack('<H',len(codes));glyphs=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in codes:
  offset=font_offset(font_slot(code));f.seek(offset);raw=f.read(28);assert len(raw)==28
  bank+=struct.pack('<H',code)+raw;glyphs.append(dict(code=code,offset=offset,sha256=hashlib.sha256(raw).hexdigest()))
out.mkdir();(out/'story-simple.bytes').write_bytes(bank)
m=dict(ownerSHA=hashlib.sha256(owner).hexdigest(),messages=records,glyphs=glyphs,bytes=len(bank),bankSHA=hashlib.sha256(bank).hexdigest())
(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n',encoding='utf-8')
print('PASS required simple719F threeMSG/'+str(len(codes))+'PAT/'+str(len(bank))+'B SHA='+m['bankSHA']+'; no original execution/saves/whole reads')
