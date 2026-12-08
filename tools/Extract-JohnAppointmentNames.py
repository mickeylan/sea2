"""Only natural country0/detail0 result surname6..9 and port0 name PAT."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/AppointmentResultNames');assert not out.exists();reads=[]
def read(f,at,n,why):
 f.seek(at);b=f.read(n);assert len(b)==n;reads.append(dict(file=Path(f.name).name,offset=at,bytes=n,purpose=why,sha256=hashlib.sha256(b).hexdigest()));return b
names=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for at,expected in [(0x12b6+50*6+13,'a07693a5a1ed'),(0x12b6+50*7+13,'99eea076a273'),(0x12b6+50*8+13,'93f59bd5'),(0x12b6+50*9+13,'a188a4749772'),(0x5f54+4,'967aa07693da')]:
  raw=read(f,0x3d350+at,len(bytes.fromhex(expected))+1,'bounded live-observed result name '+hex(at));assert raw==bytes.fromhex(expected)+b'\0';names.append((at,raw[:-1]))
codes=sorted(set().union(*(codes_in(raw) for _,raw in names)));bank=bytearray(b'S2APNM01'+struct.pack('<H',len(names)))
for at,raw in names:bank+=struct.pack('<HH',at,len(raw))+raw
bank+=struct.pack('<H',len(codes))
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in codes:bank+=struct.pack('<H',code)+read(f,font_offset(font_slot(code)),28,'referenced dynamic name PAT '+hex(code))
out.mkdir();(out/'names.bytes').write_bytes(bank);(out/'manifest.json').write_text(json.dumps(dict(reads=reads,names=[dict(ds=at,raw=raw.hex()) for at,raw in names],glyphs=len(codes),bankSHA=hashlib.sha256(bank).hexdigest()),indent=2)+'\n')
print('PASS five bounded actual-observed names/'+str(len(codes))+'PAT/SHA='+hashlib.sha256(bank).hexdigest()+'; no original execution/save or whole-bank read')
