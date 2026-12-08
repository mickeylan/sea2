"""Bounded ready-result0..2 resource delta, read-only original fragments only."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/AppointmentResult');assert not out.exists()
reads=[]
def read(f,at,n,purpose):
 f.seek(at);b=f.read(n);assert len(b)==n;reads.append(dict(file=Path(f.name).name,offset=at,bytes=n,purpose=purpose,sha256=hashlib.sha256(b).hexdigest()));return b
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:ranges=read(f,0x3d350+0xaf52,4,'6F24 three detail range boundaries AF52..AF55')
messages=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for mid in (0x21b,0x21c,0x21d,0x21e,0x220,0x229,0x22a,0x22c):
  ptr=read(f,mid*2,2,'result message pointer '+hex(mid));at=int.from_bytes(ptr,'big');raw=bytearray()
  for i in range(256):
   b=read(f,at+i,1,'bounded result text '+hex(mid));
   if b==b'\0':break
   raw+=b
  else:raise ValueError('Unterminated required result message')
  messages.append((mid,bytes(raw)))
codes=sorted(set().union(*(codes_in(raw) for _,raw in messages)));glyphs=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in codes:g=read(f,font_offset(font_slot(code)),28,'referenced result PAT '+hex(code));glyphs.append((code,g))
bank=bytearray(b'S2APRS01'+ranges+struct.pack('<H',len(messages)))
for mid,raw in messages:bank+=struct.pack('<HH',mid,len(raw))+raw
bank+=struct.pack('<H',len(glyphs))
for code,g in glyphs:bank+=struct.pack('<H',code)+g
out.mkdir();(out/'result.bytes').write_bytes(bank)
manifest=dict(reads=reads,ranges=ranges.hex(),messages=[dict(id=mid,raw=raw.hex()) for mid,raw in messages],glyphs=len(glyphs),bankSHA=hashlib.sha256(bank).hexdigest())
(out/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
print('PASS bounded ready-result8messages/'+str(len(glyphs))+'PAT/AF52..55='+ranges.hex()+'/bankSHA='+manifest['bankSHA']+'; NO live fleet/name assumptions or original execution/save reads')
