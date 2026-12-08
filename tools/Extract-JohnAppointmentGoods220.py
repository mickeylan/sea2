"""One-shot6F24 required MSG220 and its referenced PAT, no MAIN read."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/AppointmentGoods220');assert not out.exists()
source=Path('Builds/PortEntryEvidence/ServiceHelpers/appointment-positive.bin').read_bytes()
assert source[0x70db-0x6e4c:0x70df-0x6e4c]==bytes.fromhex('b8200250')
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 f.seek(2*0x220);at=int.from_bytes(f.read(2),'big');f.seek(at);raw=bytearray()
 for _ in range(256):
  b=f.read(1);assert b
  if b==b'\0':break
  raw+=b
 else:raise ValueError('bounded MSG220')
assert raw and bytes(raw).count(b'%s')==1
codes=sorted(codes_in(raw));bank=bytearray(b'S2APGD01'+struct.pack('<HH',0x220,len(raw))+raw+struct.pack('<H',len(codes)))
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for c in codes:
  f.seek(font_offset(font_slot(c)));g=f.read(28);assert len(g)==28;bank+=struct.pack('<H',c)+g
out.mkdir();(out/'goods220.bytes').write_bytes(bank);m=dict(bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),message=raw.hex(),messageOffset=at,codes=codes,sourceSHA=hashlib.sha256(source).hexdigest());(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n',encoding='utf-8')
print('PASS MSG220/'+str(len(codes))+'PAT/'+str(len(bank))+'B SHA='+m['sha256']+'; no MAIN/execution/saves')
