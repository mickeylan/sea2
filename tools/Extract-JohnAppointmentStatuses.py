"""One-shot required6F24 statuses3..9 five MSG and referenced PAT, no MAIN read."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/AppointmentStatuses');assert not out.exists()
source=Path('Builds/PortEntryEvidence/ServiceHelpers/appointment-positive.bin').read_bytes()
assert source[0x704b-0x6e4c:0x705f-0x6e4c]==bytes.fromhex('5f705f705f70707081708c708c708c709d70ae70')
records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for mid in (0x21f,0x224,0x225,0x226,0x227):
  f.seek(2*mid);ptr=f.read(2);assert len(ptr)==2;at=int.from_bytes(ptr,'big');f.seek(at);raw=bytearray()
  for _ in range(256):
   b=f.read(1);assert b
   if b==b'\0':break
   raw+=b
  else:raise ValueError('bounded status MSG')
  assert raw;records.append((mid,at,bytes(raw)))
codes=sorted(set(c for _,_,r in records for c in codes_in(r)));bank=bytearray(b'S2APST01'+struct.pack('<H',len(records)))
for mid,_,r in records:bank+=struct.pack('<HH',mid,len(r))+r
bank+=struct.pack('<H',len(codes))
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for c in codes:
  f.seek(font_offset(font_slot(c)));g=f.read(28);assert len(g)==28;bank+=struct.pack('<H',c)+g
out.mkdir();(out/'statuses.bytes').write_bytes(bank);m=dict(bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),messages=[dict(id=i,offset=a,raw=r.hex()) for i,a,r in records],codes=codes,sourceSHA=hashlib.sha256(source).hexdigest());(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n',encoding='utf-8')
print('PASS5statusMSG/'+str(len(codes))+'PAT/'+str(len(bank))+'B SHA='+m['sha256']+'; no MAIN/execution/saves')
