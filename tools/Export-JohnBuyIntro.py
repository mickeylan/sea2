"""Fixed read-only source21 MESSAGE02FA/02FB glyph bank; no target execution."""
from pathlib import Path
import importlib.util, hashlib, struct
s=importlib.util.spec_from_file_location('font',Path(__file__).with_name('Extract-OriginalSkills.py'))
f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
root=Path('F:/test/DHH2');msg=(root/'MESSAGE.DAT').read_bytes();font=(root/'1.PAT').read_bytes()
assert hashlib.sha256(msg).hexdigest()=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
assert hashlib.sha256(font).hexdigest()==f.FONT_SHA
expected={0x2fa:'953294b39543a133acfc813193aa93899543a1338134',0x2fb:'95f394b39543a133acfc97faae5798e9ab71a1b89d4e98c19b8c81319a6d943782a282a081e797faab71a1b8a1338134'}
entries=[];codes=set()
for id,h in expected.items():
 a=int.from_bytes(msg[2*id:2*id+2],'big');raw=msg[a:msg.index(0,a)];assert raw.hex()==h
 entries.append((id,raw));codes.update(int.from_bytes(raw[i:i+2],'big') for i in range(0,len(raw),2))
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
bank=b'S2JBUY21'+struct.pack('<H',len(entries))
for id,raw in entries:bank+=struct.pack('<HH',id,len(raw))+raw
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):
 at=f.offset(slot(code));g=font[at:at+28];assert len(g)==28;bank+=struct.pack('<H',code)+g
out=Path('Assets/StreamingAssets/OriginalCity/john-buy-intro.bytes');out.write_bytes(bank)
assert len(entries)==2 and len(codes)>20
print('PASS two exact source21 buy intros, original glyphs='+str(len(codes))+' bank='+str(len(bank))+' SHA='+hashlib.sha256(bank).hexdigest())
