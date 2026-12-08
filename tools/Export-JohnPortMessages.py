"""Explicitly reauthorized read-only MESSAGE/PAT extraction for port UI.
No execution, saves/cache or original writes. Only the two fixed resources below.
"""
from pathlib import Path
import hashlib, importlib.util, struct
s=importlib.util.spec_from_file_location('font',Path(__file__).with_name('Extract-OriginalSkills.py'))
f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
root=Path('F:/test/DHH2')
msg=(root/'MESSAGE.DAT').read_bytes();pat=(root/'1.PAT').read_bytes()
assert hashlib.sha256(msg).hexdigest()=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
assert hashlib.sha256(pat).hexdigest()==f.FONT_SHA
ids=[0x0a,0x0b,0x0c,0x15,0x1a,0x1b,0x1c,0x353,0x354]
entries=[];codes=set()
def slot(code):
 hi,lo=code>>8,code&255
 if hi==0x82 and 0xa0<=lo<=0xf3:return ((lo+0x60)&255)+0xeb
 if hi==0x81:
  if 0x30<=lo<=0x39:return lo-0x30+1
  if 0x41<=lo<=0x5a:return lo-0x41+11
  if 0x61<=lo<=0x7a:return lo-0x61+37
  if lo>=0x80:return lo-0x80+63
  raise ValueError(hex(code))
 return f.number(code)
for id in ids:
 at=int.from_bytes(msg[id*2:id*2+2],'big');raw=msg[at:msg.index(0,at)]
 i=0
 while i<len(raw):
  if raw[i]<0x80:i+=1;continue
  assert i+1<len(raw)
  codes.add(int.from_bytes(raw[i:i+2],'big'));i+=2
 entries.append((id,raw))
bank=b'S2PORTM1'+struct.pack('<H',len(entries))
for id,raw in entries:bank+=struct.pack('<HH',id,len(raw))+raw
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):
 at=f.offset(slot(code));glyph=pat[at:at+28];assert len(glyph)==28
 bank+=struct.pack('<H',code)+glyph
out=Path('Assets/StreamingAssets/OriginalCity/john-port-messages.bytes')
out.write_bytes(bank)
for id,raw in entries:print(f'MESSAGE {id:04x} raw={raw.hex()}')
print(f'PASS port messages={len(entries)} glyphs={len(codes)} bytes={len(bank)} SHA={hashlib.sha256(bank).hexdigest()}; fixed MESSAGE/PAT only, original unchanged')
