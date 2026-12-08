"""Bounded SNR1 slot9 initial MSGAD (referenced file7AE..7F9); no whole MES."""
from pathlib import Path
import struct,json,hashlib
from Facility1Resources import font_slot,font_offset,codes_in
root=Path('F:/test/DHH2');out=Path('Assets/StreamingAssets/OriginalCity')
with (root/'SNR1.MES').open('rb') as f:
 f.seek(0xad*4);ptr=f.read(4);assert len(ptr)==4
 offset=struct.unpack('>I',ptr)[0];f.seek(offset);raw=bytearray()
 for i in range(256):
  v=f.read(1);assert v,'bounded MSGAD EOF'
  if v==b'\0':break
  raw+=v
 else:raise ValueError('MSGAD no NUL within256')
codes=codes_in(raw);pat=(root/'1.PAT').read_bytes()
assert hashlib.sha256(pat).hexdigest()=='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
b=bytearray(b'S2JF9E01'+struct.pack('<HH',0xad,len(raw))+raw+struct.pack('<H',len(codes)))
for c in sorted(codes):
 p=font_offset(font_slot(c));g=pat[p:p+28];assert len(g)==28
 b+=struct.pack('<H',c)+g
(out/'john-facility9-entrance.bytes').write_bytes(b)
report=dict(sha256=hashlib.sha256(b).hexdigest(),bytes=len(b),id=0xad,pointer=ptr.hex(),offset=offset,raw=raw.hex(),glyphs=len(codes))
(out/'john-facility9-entrance.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(json.dumps(report))
