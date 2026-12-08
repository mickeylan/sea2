"""Fixed source21 goods GRAPH22, MAIN names/header and MESSAGE3..5. Data only."""
from pathlib import Path
import importlib.util,hashlib,struct
def load(name):
 s=importlib.util.spec_from_file_location(name,Path(__file__).with_name(name+'.py'));m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
f=load('Extract-OriginalSkills');bg=load('Extract-OriginalBackground')
root=Path('F:/test/DHH2');main=(root/'MAIN.EXE').read_bytes();assert hashlib.sha256(main).hexdigest()==f.MAIN_SHA
ds=main[0x5200+0x38150:]
g=(root/'GRAPH.DAT').read_bytes();assert hashlib.sha256(g).hexdigest()=='bbb0762c1452e56d40aebdcc9c03763159b6146b5aecdb904dbeaad9555b720a'
a,b=struct.unpack_from('>II',g,22*4);w,h,pixels,stats=bg.decode_graph(g[a:b],encoding='dictionary');assert(w,h)==(368,152)
font=(root/'1.PAT').read_bytes();assert hashlib.sha256(font).hexdigest()==f.FONT_SHA
msg=(root/'MESSAGE.DAT').read_bytes();assert hashlib.sha256(msg).hexdigest()=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
def nul(b,a):return b[a:b.index(0,a)]
entries=[]
# Bounded port0 catalog only. Other names include unclosed 2.PAT pages (e.g.C94C).
for good in (11,12,14,15,21,24,25,41,44,16):
 at=int.from_bytes(ds[0x728+2*good:0x72a+2*good],'little');entries.append((good,nul(ds,at)))
header=nul(ds,0xae52);assert header.hex()=='1b43369d4e98c1947420202020a6a39ba91b4330'
for id in range(3,6):entries.append((0x100+id,nul(msg,int.from_bytes(msg[2*id:2*id+2],'big'))))
assert entries[0][1].hex()=='9687a5fa98c1'
entries.append((0x200,header));codes=set()
for id,raw in entries:
 i=0
 while i<len(raw):
  c=raw[i]
  if c==27:i+=3
  elif c<128:i+=1
  else:codes.add(int.from_bytes(raw[i:i+2],'big'));i+=2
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
bank=b'S2JGRD21'+pixels+struct.pack('<H',len(entries))
for id,raw in entries:bank+=struct.pack('<HH',id,len(raw))+raw
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):
 at=f.offset(slot(code));glyph=font[at:at+28];assert len(glyph)==28;bank+=struct.pack('<H',code)+glyph
Path('Assets/StreamingAssets/OriginalCity/john-goods-grid.bytes').write_bytes(bank)
print('PASS GRAPH22 original368x152 +10 current-port names/MESSAGE3..5/header/Chinese glyphs; no ASCII font substitution; bytes='+str(len(bank))+' SHA='+hashlib.sha256(bank).hexdigest())
